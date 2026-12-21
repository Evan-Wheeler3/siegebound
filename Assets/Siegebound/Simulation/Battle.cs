using System;
using V = System.Numerics.Vector2;

namespace Siegebound
{
    public enum Ground : byte { Grass, Road, Mud, Water, Bridge }
    public enum Trial { Mixed, Idle, March, Choke, Melee, Volley, Siege, Breach }
    public struct Soldier
    {
        public V Position, Previous, Velocity, Steer;
        public int HP, Team, Target, Ready, Death;
        public bool Bow;
    }
    public struct Shot
    {
        public V From, To;
        public int Start, End, Target;
        public float Progress(int tick) => (tick - Start) / (float)(End - Start);
    }

    public sealed partial class Battle
    {
        public const int Width = 96, Cells = Width * Width, Hz = 25;
        public const float Radius = 8;
        public static readonly V Engine = new V(96, 24);
        public Soldier[] Army;
        public int Used { get; internal set; }
        public readonly Shot[] Shots = new Shot[8192];
        public readonly Ground[] Land = new Ground[Cells];
        public readonly int[] Original = new int[Cells];
        readonly bool[] queued = new bool[Cells];
        static readonly int[] travel = { 10, 8, 17, 0, 10 };
        public bool Blocked(int c) => Walls[c] > 0 || Land[c] == Ground.Water;
        public float Speed(int c) => Blocked(c) ? 0 : 36f / effort[c];
        public readonly int[] Walls = new int[Cells];
        public readonly Trial Mode;
        public int Tick, Alive, Flying, Ready, BurnUntil, Breaches;
        public V Fire;
        public bool Automatic = true;
        int[] next, damage;
        readonly int[] head = new int[Cells], queue = new int[Cells];
        readonly int[][] distance = { new int[Cells], new int[Cells] };
        static readonly int[] steps = { 1, -1, Width, -Width };
        public static int Cell(V p) => (int)(p.X / 2) + Width * (int)(p.Y / 2);
        public static V Center(int c) => new V(2 * (c % Width) + 1, 2 * (c / Width) + 1);
        public int Cost(int team, int c) => distance[team][c];

        internal int EnemyStart = Defender.InitialSlots;
        // Friendly IDs stay stable. Rebase live enemy references when a purchase grows the roster.
        internal void Grow(int slots)
        {
            int shift = slots - EnemyStart;
            int size = slots + Defender.GroupSize;
            var larger = new Soldier[size];
            Array.Copy(Army, larger, EnemyStart);
            if (Used > EnemyStart)
            {
                Array.Copy(Army, EnemyStart, larger, slots, Used - EnemyStart);
                Used += shift;
                for (int i = 0; i < Used; i++)
                    if (larger[i].Target >= EnemyStart) larger[i].Target += shift;
                for (int i = 0; i < Flying; i++)
                    if (Shots[i].Target >= EnemyStart) Shots[i].Target += shift;
            }
            Army = larger;
            next = new int[size];
            damage = new int[size];
            EnemyStart = slots;
        }

        internal int Power;
        readonly bool defense;
        bool broken;
        public Battle(int count, Trial mode, bool defender = false)
        {
            if (count < 2 || count > 10000 || count % 2 != 0) throw new ArgumentOutOfRangeException();
            Mode = mode;
            defense = defender;
            if (defense) { count = EnemyStart + Defender.GroupSize; Automatic = false; }
            Used = defense ? EnemyStart : count;
            Army = new Soldier[count]; next = new int[count]; damage = new int[count];
            Alive = defense ? 0 : count;
            int cols = (int)Math.Ceiling(Math.Sqrt(count * .8));
            for (int i = 0; !defense && i < count; i++)
            {
                int t = i % 2, slot = i / 2;
                float gap = mode == Trial.Melee ? .65f : mode == Trial.Volley ? 4 : mode == Trial.Mixed ? 15 : 11;
                V p = new V(96 + (slot % cols - (cols - 1) * .5f) * 1.15f, 96 + (2 * t - 1) * (gap + slot / cols * 1.1f));
                Army[i] = new Soldier
                {
                    Team = t,
                    HP = 100,
                    Position = p,
                    Previous = p,
                    Target = -1,
                    Bow = mode == Trial.Volley || (mode == Trial.Mixed && slot % 7 == 0),
                    Ready = slot % 17
                };
            }
            if (mode == Trial.Choke || mode == Trial.Breach || mode == Trial.Mixed)
                for (int x = 1; x < Width - 1; x++)
                    if (mode == Trial.Breach || Math.Abs(x - 48) > (mode == Trial.Mixed ? 3 : 2))
                        Walls[48 * Width + x] = Math.Abs(x - 48) % 12 == 4 && mode == Trial.Mixed ? 240 : 120;
            if (defense)
            {
                Array.Clear(Walls, 0, Cells);
                for (int x = 39; x <= 57; x++)
                    if (Math.Abs(x - 48) >= 4) Walls[48 * Width + x] = x == 44 || x == 52 ? 240 : 120;
            }
            Array.Copy(Walls, Original, Cells);
            if (mode == Trial.Mixed)
                for (int c = 0; c < Cells; c++)
                {
                    int x = c % Width, z = c / Width;
                    int bank = 51 + (int)Math.Round(Math.Sin((x - 48) * .24));
                    int side = z - bank;
                    bool bridge = Math.Abs(x - 42) <= 2;
                    bool east = Math.Abs(x - 55) <= 1;
                    if (side >= 0 && side < 3)
                        Land[c] = bridge || east ? Ground.Bridge : Ground.Water;
                    else if (z < 48 && Math.Abs(x - 48) <= 2 || side >= 3 && bridge)
                        Land[c] = Ground.Road;
                    else if ((side == -1 || side == 3) && z != 48) Land[c] = Ground.Mud;
                }
            if (mode == Trial.Mixed) RaiseHills();
            Rebuild();
        }

        // Reverse weighted flood. Each cell has at most one pending entry in the ring.
        public void Rebuild()
        {
            MeasureSlopes();
            for (int t = 0; t < 2; t++)
            {
                int[] d = distance[t];
                int end = 0;
                for (int c = 0; c < Cells; c++) d[c] = int.MaxValue;
                if (defense)
                {
                    d[Defender.Keep] = 0;
                    queued[Defender.Keep] = true;
                    queue[end++] = Defender.Keep;
                }
                else for (int x = 1; x < Width - 1; x++)
                    {
                        int c = (t == 0 ? 91 : 4) * Width + x;
                        if (!Blocked(c)) { d[c] = 0; queued[c] = true; queue[end++] = c; }
                    }
                Flood(d, end, defense, false);
            }
        }

        // One shared intercept field for the whole garrison, bounded to the south bank.
        internal void Rally()
        {
            int[] d = distance[0];
            Array.Fill(d, int.MaxValue);
            int end = 0;
            for (int i = EnemyStart; i < Used; i++)
            {
                ref Soldier enemy = ref Army[i];
                if (enemy.HP <= 0 || enemy.Position.Y >= 100) continue;
                int c = Cell(enemy.Position);
                if (queued[c]) continue;
                queue[end++] = c;
                queued[c] = true;
                d[c] = 0;
            }
            if (end == 0)
            {
                for (int x = 42; x <= 54; x++)
                {
                    int c = 46 * Width + x;
                    if (Blocked(c)) continue;
                    d[c] = 0;
                    queued[c] = true;
                    queue[end++] = c;
                }
            }
            Flood(d, end, false, true);
        }

        void Flood(int[] d, int end, bool attackWalls, bool rally)
        {
            for (int k = 0; k < end; k++)
            {
                int c = queue[k % Cells];
                queued[c] = false;
                foreach (int s in steps)
                {
                    int n = c + s;
                    if (rally && (n < Width * 26 || n >= Width * 50 || n % Width < 27 || n % Width > 69)) continue;
                    if (n < Width || n >= Cells - Width || n % Width == 0 || n % Width == Width - 1 ||
                       Land[n] == Ground.Water || (!attackWalls && Walls[n] != 0)) continue;
                    int cost = d[c] + effort[n] + (attackWalls ? Walls[n] : 0);
                    if (cost >= d[n]) continue;
                    d[n] = cost;
                    if (queued[n]) continue;
                    queued[n] = true;
                    queue[end++ % Cells] = n;
                }
            }
        }

        public bool Launch(V point)
        {
            if (Tick < Ready || !(V.DistanceSquared(point, Engine) <= 170 * 170) ||
               point.X < 2 || point.X > 190 || point.Y < 2 || point.Y > 190 || Flying == Shots.Length) return false;
            Shots[Flying++] = new Shot { From = Engine, To = point, Target = -1, Start = Tick, End = Tick + 30 };
            Ready = Tick + 105;
            return true;
        }

        void Impact(V p)
        {
            Fire = p; BurnUntil = Tick + 75;
            bool dirty = false;
            for (int c = 0; c < Cells; c++)
                if (Walls[c] > 0 && V.DistanceSquared(Center(c), p) < Radius * Radius)
                {
                    Walls[c] = Math.Max(0, Walls[c] - (V.DistanceSquared(Center(c), p) <= 16 ? 150 : 70));
                    if (Walls[c] == 0) { Breaches++; dirty = true; }
                }
            if (dirty) { Rebuild(); if (defense) Rally(); }
            for (int i = 0; i < Used; i++)
            {
                ref Soldier a = ref Army[i];
                V v = a.Position - p;
                if (a.HP <= 0 || v.LengthSquared() > Radius * Radius) continue;
                damage[i] += (int)(160 - 10 * v.Length());
                a.Velocity = v.LengthSquared() < .001f ? new V(12, 0) : V.Normalize(v) * 16;
            }
        }

        public void Step()
        {
            Tick++;
            Array.Clear(damage, 0, Used);
            if (Automatic && Mode == Trial.Breach) Launch(new V(97, 97));
            if (Automatic && Mode == Trial.Mixed) Launch(new V(85, 97));
            if (Automatic && Mode == Trial.Siege) Launch(new V(96, 108));
            for (int k = Flying - 1; k >= 0; k--)
            {
                Shot s = Shots[k];
                if (Tick < s.End) continue;
                if (s.Target < 0) Impact(s.To);
                else if (V.DistanceSquared(Army[s.Target].Position, s.To) < 4) damage[s.Target] += 34 + (Army[s.Target].Team == 1 ? Power * 5 : 0);
                Shots[k] = Shots[--Flying];
            }
            Array.Clear(head, 0, Cells);
            for (int i = 0; i < Used; i++)
            {
                ref Soldier a = ref Army[i];
                if (a.HP <= 0) continue;
                a.Previous = a.Position;
                int c = Cell(a.Position);
                next[i] = head[c]; head[c] = i + 1;
                if (Tick < BurnUntil && Tick % 5 == 0 && V.DistanceSquared(a.Position, Fire) < 25) damage[i] += 6;
            }
            for (int i = 0; i < Used; i++)
                if (Army[i].HP > 0 && Mode != Trial.Idle) Act(i);
            if (broken) { Rebuild(); Rally(); broken = false; }
            for (int i = 0; i < Used; i++)
            {
                ref Soldier a = ref Army[i];
                if (a.HP > 0 && (a.HP -= damage[i]) <= 0) { Alive--; a.Death = Tick; }
            }
        }

        bool ClearShot(V from, V to)
        {
            V delta = to - from;
            int count = (int)Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y)) + 1;
            for (int k = 1; k < count; k++)
                if (Walls[Cell(from + delta * (k / (float)count))] > 0) return false;
            return true;
        }

        void Act(int i)
        {
            ref Soldier a = ref Army[i];
            V p = a.Previous, push = V.Zero;
            int c = Cell(p), target = -1;
            bool scan = a.Bow && Tick >= a.Ready && (i + Tick) % 5 == 0;
            int r = scan ? 8 : 1;
            float best = scan ? 256 : 3.24f;
            for (int y = Math.Max(1, c / Width - r); y <= Math.Min(Width - 2, c / Width + r); y++)
                for (int x = Math.Max(1, c % Width - r); x <= Math.Min(Width - 2, c % Width + r); x++)
                    for (int j = head[y * Width + x] - 1; j >= 0; j = next[j] - 1)
                    {
                        if (i == j) continue;
                        ref Soldier b = ref Army[j];
                        V delta = p - b.Previous;
                        float d = delta.LengthSquared();
                        if (d < 1.21f) push += delta * (1.21f - d) * 4;
                        if (d < best && b.Team != a.Team && Mode != Trial.March &&
                            ClearShot(p, b.Previous)) { best = d; target = j; }
                    }
            a.Target = target;
            V move = V.Zero;
            if (target >= 0)
            {
                if (Tick >= a.Ready)
                {
                    if (a.Bow && Flying < Shots.Length)
                        Shots[Flying++] = new Shot { Start = Tick, End = Tick + 10, From = p, To = Army[target].Previous, Target = target };
                    else if (!a.Bow) damage[target] += 25 + (a.Team == 0 ? Power * 4 : 0);
                    a.Ready = Tick + (a.Bow ? 36 : 18);
                }
            }
            else if (!defense || a.Team != 0 || !a.Bow || distance[0][c] > 30)
            {
                int[] d = distance[a.Team];
                int dest = c;
                foreach (int s in steps) if (d[c + s] < d[dest]) dest = c + s;
                if (defense && a.Team == 1 && Walls[dest] > 0)
                {
                    if (Tick >= a.Ready)
                    {
                        Walls[dest] = Math.Max(0, Walls[dest] - 20);
                        broken |= Walls[dest] == 0;
                        a.Ready = Tick + 18;
                    }
                }
                else if (dest != c)
                {
                    if (defense)
                    {
                        move = V.Normalize(Center(dest) - p) * Speed(c);
                    }
                    else
                    {
                        // Keep ranks advancing while they converge, even when a road to
                        // the side makes a lateral step slightly cheaper.
                        int forward = a.Team == 0 ? Width : -Width;
                        int side = d[c - 1] < d[c + 1] ? -1 : 1;
                        if (d[c + forward] < d[c] && d[c + side] < d[c])
                            move = V.Normalize(new V(side * .42f, Math.Sign(forward)));
                        else
                            move = Math.Abs(dest - c) == Width ? new V(0, Math.Sign(dest - c)) : V.Normalize(Center(dest) - p);
                        move *= Speed(c);
                    }
                }
            }
            // Smooth steering independently from the short-lived blast impulse.
            if (push.LengthSquared() > 9) push = V.Normalize(push) * 3;
            a.Steer += (move + push - a.Steer) * .32f;
            V step = (a.Steer + a.Velocity) / Hz;
            if (step.LengthSquared() > .45f * .45f) step = V.Normalize(step) * .45f;
            a.Velocity *= .87f;

            // Slide along a packed rank instead of losing both movement axes.
            int contacts = 0;
            for (int y = c / Width - 1; y <= c / Width + 1; y++)
                for (int x = c % Width - 1; x <= c % Width + 1; x++)
                    for (int j = head[y * Width + x] - 1; j >= 0; j = next[j] - 1)
                    {
                        if (i == j) continue;
                        V away = p - Army[j].Position;
                        float square = away.LengthSquared();
                        if (square > 2) continue;
                        nearby[contacts++] = away;
                        float excess = -V.Dot(away, step) - (square - Diameter * Diameter) * .5f;
                        if (excess > 0 && square > 0) step += away * (excess / square);
                    }

            V q = V.Clamp(p + step, new V(2.4f), new V(189.6f));
            if (!Fits(new V(q.X, p.Y))) q.X = p.X;
            if (!Fits(new V(p.X, q.Y)) || !Fits(q)) q.Y = p.Y;
            step = q - p;
            if (step.LengthSquared() < .000001f) return;

            // Reserve a disc against already committed moves and the remaining
            // soldiers' old positions. Diameter + 2 * max step < one grid cell.
            float fraction = 1;
            for (int n = 0; n < contacts; n++)
            {
                V away = nearby[n];
                float square = away.LengthSquared();
                float approach = -V.Dot(away, step);
                if (approach <= 0) continue;
                // Project onto the separating plane. Never push neighbours backwards.
                float limit = (square - Diameter * Diameter) * .5f / approach;
                fraction = Math.Min(fraction, Math.Max(0, limit));
            }
            a.Position = p + step * fraction;
        }

        // Disc packing within sqrt(2) bounds contacts to fewer than 32.
        readonly V[] nearby = new V[32];
        public const float Diameter = .92f;
        public bool Fits(V p)
        {
            const float pad = .36f;
            return !Blocked(Cell(new V(p.X - pad, p.Y - pad))) && !Blocked(Cell(new V(p.X + pad, p.Y - pad))) &&
                   !Blocked(Cell(new V(p.X - pad, p.Y + pad))) && !Blocked(Cell(new V(p.X + pad, p.Y + pad)));
        }
    }
}
