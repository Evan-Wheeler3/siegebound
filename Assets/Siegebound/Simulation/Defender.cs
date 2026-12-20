using System;
using V = System.Numerics.Vector2;

namespace Siegebound
{
    public enum Phase { Planning, Assault, Fallen }
    public enum Order { Pan, Wall, Tower, Guard, Archer, Repair, Move, Aim }
    public sealed partial class Defender
    {
        public const int Keep = 35 * Battle.Width + 48, Slots = 128;
        public const int WallCost = 25, TowerCost = 150, GuardCost = 25, ArcherCost = 35;
        public readonly Battle Field = new Battle(2, Trial.Mixed, true);
        public Phase State { get; private set; }
        public int Gold { get; private set; } = 1500;
        public int Wave { get; private set; } = 1;
        public int Cleared => Wave - 1;
        public int Incoming => Wave >= 66 ? 5000 : Math.Min(5000, 25 + (Wave - 1) * 14 + (Wave - 1) * (Wave - 1));
        public int Enemies { get; private set; }
        public int Friends { get; private set; }
        public int Kills { get; private set; }
        public int Level { get; private set; }
        public int UpgradeCost => 150 + Level * 75;
        public int Selected { get; private set; } = -1;
        public string Message { get; private set; } = "Defend the gold keep. Build south of the river.";
        public readonly int[] Preview = new int[Battle.Width];
        public int Length { get; private set; }
        public int Price { get; private set; }
        readonly int[] towers = new int[Battle.Cells];
        int towerCount;

        public Defender()
        {
            for (int i = 0; i < 12; i++)
                Deploy(i, new V(92 + i % 6 * 2, i < 6 ? 91 : 87), i >= 6);
            Friends = 12;
        }

        void Deploy(int i, V point, bool bow)
        {
            Field.Army[i] = new Soldier { HP = 100, Position = point, Previous = point, Bow = bow, Target = -1 };
            Field.Alive++;
        }

        bool Fail(string reason) { Message = reason; return false; }
        public void Cancel() { Selected = -1; Length = 0; Price = 0; }
        bool Free(int cell, int except = -1)
        {
            V p = Battle.Center(cell);
            if (Field.Blocked(cell) || Field.Land[cell] == Ground.Bridge ||
                Field.Height(p) > .1f || V.DistanceSquared(p, Battle.Center(Keep)) < 16) return false;
            for (int i = 0; i < Slots; i++)
                if (i != except && Field.Army[i].HP > 0 && V.DistanceSquared(p, Field.Army[i].Position) < 2.25f)
                    return false;
            return true;
        }

        public bool Plan(Order action, int start, int end, bool commit)
        {
            Length = Price = 0;
            if (State != Phase.Planning || start < 0 || end < 0 || start >= Battle.Cells || end >= Battle.Cells) return false;
            int dx = end % Battle.Width - start % Battle.Width;
            int dz = end / Battle.Width - start / Battle.Width;
            int step = Math.Abs(dx) >= Math.Abs(dz) ? Math.Sign(dx) : Math.Sign(dz) * Battle.Width;
            int count = action == Order.Wall ? 1 + Math.Max(Math.Abs(dx), Math.Abs(dz)) : 1;
            if (action == Order.Move && Selected < 0)
            {
                if (!commit) return false;
                for (int i = 0; i < Slots; i++)
                    if (Field.Army[i].HP > 0 && V.DistanceSquared(Field.Army[i].Position, Battle.Center(end)) < 2.1f)
                    { Selected = i; Message = "Tap a new defensive position."; return true; }
                return Fail("Tap a blue soldier first.");
            }
            int slot = Array.FindIndex(Field.Army, 0, Slots, s => s.HP <= 0);
            for (int i = 0; i < count; i++)
            {
                int c = action == Order.Wall ? start + i * step : end;
                Preview[Length++] = c;
                V p = Battle.Center(c);
                if (p.X < 61 || p.X > 133 || p.Y < 65 || p.Y > 97) return Fail("Build between the hills, south of the river.");
                if (action == Order.Repair)
                {
                    int lost = Field.Original[c] - Field.Walls[c];
                    if (lost <= 0) return Fail("Select damaged masonry or rubble.");
                    if (Field.Walls[c] == 0 && !Free(c)) return Fail("Clear the rubble first.");
                    Price = Math.Max(1, (int)Math.Ceiling(lost * (Field.Original[c] == 240 ? .5 : .16)));
                    continue;
                }
                if (!Free(c, action == Order.Move ? Selected : -1)) return Fail("Occupied, steep or too near the keep.");
                switch (action)
                {
                    case Order.Wall: Price += WallCost; break;
                    case Order.Tower: Price = TowerCost; break;
                    case Order.Guard: Price = GuardCost; break;
                    case Order.Archer: Price = ArcherCost; break;
                    case Order.Move: break;
                    default: return false;
                }
            }
            if (Price > Gold) return Fail("Not enough gold.");
            if ((action == Order.Guard || action == Order.Archer) && slot < 0) return Fail("Garrison full.");
            if (!commit) return true;
            Gold -= Price;
            for (int i = 0; i < Length; i++)
            {
                int c = Preview[i];
                if (action == Order.Repair) Field.Walls[c] = Field.Original[c];
                else if (action == Order.Wall || action == Order.Tower)
                    Field.Walls[c] = Field.Original[c] = action == Order.Wall ? 120 : 240;
                else if (action == Order.Move)
                {
                    ref Soldier a = ref Field.Army[Selected];
                    a.Previous = a.Position = Battle.Center(c);
                }
                else { Deploy(slot, Battle.Center(c), action == Order.Archer); Friends++; }
            }
            Message = Price == 0 ? "Position assigned." : $"{action}  −{Price} gold";
            Cancel();
            return true;
        }

        public bool Upgrade()
        {
            if (State != Phase.Planning || Level >= 4 || Gold < UpgradeCost) return Fail("Upgrade unavailable.");
            Gold -= UpgradeCost;
            Field.Power = ++Level;
            Message = "Stronger guards and arrows.";
            return true;
        }

        public void Begin()
        {
            if (State != Phase.Planning) return;
            Cancel();
            Enemies = Incoming;
            towerCount = 0;
            for (int c = 0; c < Battle.Cells; c++)
                if (Field.Original[c] == 240 && Field.Walls[c] > 0) towers[towerCount++] = c;
            Field.Rebuild();
            for (int i = 0; i < Enemies; i++)
            {
                int lane = i % 2;
                int rank = i / 2;
                int columns = Math.Min(45, 7 + Wave * 2);
                float x = (lane == 0 ? 85 : 111) + (rank % columns - (columns - 1) * .5f) * 1.14f;
                if (columns > 21) x += lane == 0 ? -14 : 14;
                V p = new V(x, 115 + rank / columns * 1.12f);
                Field.Army[Slots + i] = new Soldier
                {
                    Team = 1,
                    Position = p,
                    Previous = p,
                    HP = 100,
                    Target = -1,
                    Bow = Wave >= 3 && i % 7 == 0,
                    Ready = Field.Tick + i % 11
                };
            }
            Field.Used = Slots + Enemies;
            Field.Alive = Friends + Enemies;
            State = Phase.Assault;
            Message = "Stop the red army before it reaches the keep.";
        }

        public bool Fire(V point) => State == Phase.Assault && Enemies > 0 && Field.Launch(point);

        void TowerVolley()
        {
            for (int t = 0; t < towerCount && Field.Flying < Field.Shots.Length; t++)
            {
                int c = towers[t];
                if (Field.Walls[c] <= 0) continue;
                V from = Battle.Center(c);
                float best = 22 * 22;
                int target = -1;
                for (int j = Slots; j < Slots + Incoming; j++)
                {
                    if (Field.Army[j].HP <= 0) continue;
                    float d = V.DistanceSquared(from, Field.Army[j].Position);
                    if (d < best) { best = d; target = j; }
                }
                if (target >= 0) Field.Shots[Field.Flying++] = new Shot
                {
                    Start = Field.Tick,
                    End = Field.Tick + 7,
                    From = from,
                    To = Field.Army[target].Position,
                    Target = target
                };
            }
        }

        public void Step()
        {
            if (State != Phase.Assault) return;
            if (Field.Tick % 23 == 0) TowerVolley();
            Field.Step();
            int reds = 0;
            bool captured = false;
            for (int i = Slots; i < Slots + Incoming; i++)
            {
                ref Soldier a = ref Field.Army[i];
                if (a.HP <= 0) continue;
                reds++;
                if (V.DistanceSquared(a.Position, Battle.Center(Keep)) < 6.25f) captured = true;
            }
            Kills += Enemies - reds;
            Gold += (Enemies - reds) * 2;
            Enemies = reds;
            Friends = Field.Alive - reds;
            if (captured) { State = Phase.Fallen; Message = "The keep has fallen."; return; }
            if (reds != 0 || Field.Flying != 0 || Field.Tick < Field.BurnUntil) return;
            int bonus = 120 + Wave * 15;
            Gold += bonus;
            Message = $"Wave {Wave} held!  +{bonus} gold";
            Wave++;
            Field.Ready = Field.Tick;
            for (int i = 0; i < Slots; i++)
            {
                ref Soldier a = ref Field.Army[i];
                a.Target = -1;
                a.Steer = a.Velocity = V.Zero;
                a.Ready = Field.Tick;
                a.Previous = a.Position;
            }
            Field.Used = Slots;
            State = Phase.Planning;
        }
    }
}
