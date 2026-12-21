using System;
using V = System.Numerics.Vector2;

namespace Siegebound
{
    public enum Phase { Planning, Assault, Fallen }
    public enum Order { Pan, Wall, Tower, Guard, Archer, Repair, Aim }
    public sealed partial class Defender
    {
        public const int Keep = 35 * Battle.Width + 48, InitialSlots = 128, GroupSize = 5000;
        public int Slots => reserve.Length;
        int pendingEnemies;
        void EnsureSlots(int required)
        {
            if (required <= Slots) return;
            int size = Math.Max(required, Slots * 2);
            Array.Resize(ref reserve, size);
            Field.Grow(size);
        }
        public const int WallCost = 25, TowerCost = 150, RefillCost = 50, BarracksCost = 200, ArcherCost = 35;
        public readonly Battle Field = new Battle(2, Trial.Mixed, true);
        public Phase State { get; private set; }
        public int Gold { get; private set; } = 1500;
        public int Wave { get; private set; } = 1;
        public int Cleared => Wave - 1;
        public int Incoming => Wave >= 65 ? 5017 + (Wave - 65) * 143 : 25 + (Wave - 1) * (Wave + 13);
        public int Enemies { get; private set; }
        public int Friends { get; private set; }
        public int Kills { get; private set; }
        public int Level { get; private set; }
        public int UpgradeCost => 150 + Level * 75;
        public int Archers { get; private set; }
        public int Deployed => State == Phase.Assault ? Friends - waiting : 0;
        public int Guards => Friends - Archers;
        public int Capacity { get; private set; } = 20;
        int refillReady;
        public int RefillSeconds => State == Phase.Assault ? Math.Max(0, refillReady - Field.Tick + Battle.Hz - 1) / Battle.Hz : 0;
        int deployed, nextRank, waiting;
        Soldier[] reserve = new Soldier[InitialSlots];
        public string Message { get; private set; } = "Defend the gold keep. Build south of the river.";
        public readonly int[] Preview = new int[Battle.Width];
        public int Length { get; private set; }
        public int Price { get; private set; }
        readonly int[] towers = new int[Battle.Cells];
        int towerCount;

        public Defender()
        {
            Field.Used = 0;
            for (int i = 0; i < Capacity + 6; i++) Enlist(i, i >= Capacity, 100);
        }

        // Planning slots contain only roster data. No unit occupies the map until Begin.
        void Enlist(int slot, bool bow, int hp)
        {
            Field.Army[slot] = new Soldier { HP = hp, Bow = bow, Target = -1 };
            Friends++;
            if (bow) Archers++;
        }

        public bool Expand()
        {
            if (State != Phase.Planning) return false;
            if (Gold < BarracksCost) return Fail("Not enough gold.");
            Gold -= BarracksCost;
            Capacity += 10;
            Message = $"Barracks expanded · Refill to field {Capacity} infantry";
            return true;
        }

        public bool Recruit(Order action)
        {
            if (State == Phase.Fallen || (action != Order.Guard && action != Order.Archer)) return false;
            Cancel();
            bool bow = action == Order.Archer;
            int count = bow ? 1 : Capacity - Guards;
            int cost = bow ? ArcherCost : RefillCost;
            if (count <= 0) return Fail("Infantry full.");
            if (!bow && RefillSeconds > 0) return Fail($"Refill in {RefillSeconds}s");
            if (Gold < cost) return Fail("Not enough gold.");
            EnsureSlots(Friends + count);
            Gold -= cost;
            int left = count;
            for (int i = 0; i < Slots && left > 0; i++)
            {
                if (Field.Army[i].HP > 0 || reserve[i].HP > 0) continue;
                Enlist(i, bow, 100);
                if (State == Phase.Assault) Queue(i);
                left--;
            }
            if (State == Phase.Assault)
            {
                deployed += count;
                if (!bow) refillReady = Field.Tick + 15 * Battle.Hz;
            }
            Message = bow ? $"+1 archer · {Archers} bows" : $"+{count} infantry · {Guards}/{Capacity} ready";
            return true;
        }

        void Queue(int slot)
        {
            reserve[slot] = Field.Army[slot];
            Field.Army[slot] = default;
            waiting++;
        }

        // Keep reserves outside the combat grid. Release two files through the north door.
        void March()
        {
            if (waiting == 0 || Field.Tick < nextRank) return;
            nextRank = Field.Tick + 10;
            for (int file = 0; file < 2 && waiting > 0; file++)
            {
                V door = new V(96.5f + file, 73.55f);
                bool clear = Field.Fits(door);
                for (int j = 0; clear && j < Field.Used; j++)
                    if (Field.Army[j].HP > 0 && V.DistanceSquared(door, Field.Army[j].Position) < Battle.Diameter * Battle.Diameter)
                        clear = false;
                if (!clear) continue;
                int slot = -1;
                for (int i = 0; i < Slots; i++)
                {
                    if (reserve[i].HP <= 0) continue;
                    slot = i;
                    if (!reserve[i].Bow) break;
                }
                Soldier a = reserve[slot];
                Field.Army[slot] = new Soldier { HP = a.HP, Bow = a.Bow, Target = -1, Position = door, Previous = door };
                reserve[slot] = default;
                waiting--;
                Field.Alive++;
            }
        }

        bool Fail(string reason) { Message = reason; return false; }
        public void Cancel() { Length = 0; Price = 0; }
        bool Free(int cell)
        {
            V p = Battle.Center(cell);
            return !Field.Blocked(cell) && Field.Land[cell] != Ground.Bridge &&
                Field.Height(p) <= .1f && V.DistanceSquared(p, Battle.Center(Keep)) >= 16;
        }

        public bool Plan(Order action, int start, int end, bool commit)
        {
            Length = Price = 0;
            if (State != Phase.Planning || start < 0 || end < 0 || start >= Battle.Cells || end >= Battle.Cells) return false;
            int dx = end % Battle.Width - start % Battle.Width;
            int dz = end / Battle.Width - start / Battle.Width;
            int step = Math.Abs(dx) >= Math.Abs(dz) ? Math.Sign(dx) : Math.Sign(dz) * Battle.Width;
            int count = action == Order.Wall ? 1 + Math.Max(Math.Abs(dx), Math.Abs(dz)) : 1;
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
                if (!Free(c)) return Fail("Occupied, steep or too near the keep.");
                switch (action)
                {
                    case Order.Wall: Price += WallCost; break;
                    case Order.Tower: Price = TowerCost; break;
                    default: return false;
                }
            }
            if (Price > Gold) return Fail("Not enough gold.");
            if (!commit) return true;
            Gold -= Price;
            for (int i = 0; i < Length; i++)
            {
                int c = Preview[i];
                if (action == Order.Repair) Field.Walls[c] = Field.Original[c];
                else if (action == Order.Wall || action == Order.Tower)
                    Field.Walls[c] = Field.Original[c] = action == Order.Wall ? 120 : 240;
            }
            Message = $"{action}  −{Price} gold";
            Cancel();
            return true;
        }

        public bool Upgrade()
        {
            if (State != Phase.Planning || Gold < UpgradeCost) return Fail("Upgrade unavailable.");
            Gold -= UpgradeCost;
            Field.Power = ++Level;
            Message = "Stronger guards and arrows.";
            return true;
        }

        public void Begin()
        {
            if (State != Phase.Planning) return;
            Cancel();
            refillReady = 0;
            deployed = Friends;
            nextRank = Field.Tick;
            for (int i = 0; i < Slots; i++)
                if (Field.Army[i].HP > 0) Queue(i);
            Enemies = Incoming;
            towerCount = 0;
            for (int c = 0; c < Battle.Cells; c++)
                if (Field.Original[c] == 240 && Field.Walls[c] > 0) towers[towerCount++] = c;
            Field.Rebuild();
            pendingEnemies = Enemies;
            Field.Alive = 0;
            SpawnGroup();
            March();
            State = Phase.Assault;
            Message = "Stop the red army before it reaches the keep.";
        }

        void SpawnGroup()
        {
            int count = Math.Min(GroupSize, pendingEnemies);
            pendingEnemies -= count;
            for (int i = 0; i < count; i++)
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
            Field.Used = Slots + count;
            Field.Alive += count;
            Field.Rally();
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
                for (int j = Slots; j < Field.Used; j++)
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
            March();
            if (Field.Tick % 23 == 0) TowerVolley();
            if (Field.Tick % 12 == 0 && Friends > 0) Field.Rally();
            Field.Step();
            int reds = 0;
            bool captured = false;
            for (int i = Slots; i < Field.Used; i++)
            {
                ref Soldier a = ref Field.Army[i];
                if (a.HP <= 0) continue;
                reds++;
                if (V.DistanceSquared(a.Position, Battle.Center(Keep)) < 6.25f) captured = true;
            }
            int fallen = Enemies - pendingEnemies - reds;
            Kills += fallen;
            Gold += fallen * 2;
            Enemies = reds + pendingEnemies;
            Friends = Field.Alive - reds + waiting;
            Archers = 0;
            for (int i = 0; i < Slots; i++)
                if ((Field.Army[i].HP > 0 && Field.Army[i].Bow) || (reserve[i].HP > 0 && reserve[i].Bow)) Archers++;
            if (captured) { State = Phase.Fallen; Message = "The keep has fallen."; return; }
            if (reds != 0 || Field.Flying != 0 || Field.Tick < Field.BurnUntil) return;
            if (pendingEnemies > 0) { SpawnGroup(); return; }
            int bonus = 120 + Wave * 15;
            Gold += bonus;
            Message = $"Wave {Wave} held!  +{bonus} gold · {deployed - Friends} lost · {Friends} ready";
            Wave++;
            Field.Ready = Field.Tick;
            for (int i = 0; i < Slots; i++)
            {
                ref Soldier a = ref Field.Army[i];
                if (reserve[i].HP > 0) { a = reserve[i]; reserve[i] = default; waiting--; }
                a = a.HP > 0 ? new Soldier { HP = a.HP, Bow = a.Bow, Target = -1 } : default;
            }
            Field.Alive = Field.Used = 0;
            State = Phase.Planning;
        }
    }
}
