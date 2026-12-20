using System;
using System.Diagnostics;
using System.Numerics;
using Siegebound;

if (args.Length > 0 && args[0] == "trace") { Trace.Record(); return; }
DefenderTests.Run();
static void Check(bool ok, string name) { if (!ok) throw new Exception(name); }
var river = new Battle(500, Trial.Mixed) { Automatic = false };
int wet = 52 * Battle.Width + 48, bridge = 52 * Battle.Width + 42, east = 52 * Battle.Width + 55;
Check(river.Blocked(wet) && river.Cost(0, wet) == int.MaxValue, "water");
Check(river.Speed(bridge) == river.Speed(east) && river.Speed(east) > 0, "crossing speeds");
Check(river.Cost(0, bridge) < int.MaxValue && river.Cost(1, east) < int.MaxValue, "two crossings");
Check(river.Height(new Vector2(67, 79)) > 5 && river.Speed(Battle.Cell(new Vector2(73, 79))) < 3.6f, "hill grade");
var cut = new Battle(100, Trial.Mixed);
for (int c = 0; c < Battle.Cells; c++)
    if (cut.Land[c] == Ground.Bridge) cut.Land[c] = Ground.Water;
cut.Rebuild();
Check(cut.Cost(0, Battle.Cell(new Vector2(97, 80))) == int.MaxValue &&
      cut.Cost(1, Battle.Cell(new Vector2(97, 120))) == int.MaxValue, "no crossing without bridges");
int tower = 48 * Battle.Width + 44;
Check(river.Launch(Battle.Center(tower)), "target tower");
for (int i = 0; i < 30; i++) river.Step();
Check(river.Walls[tower] == 90 && river.Blocked(tower) && !river.Blocked(tower - 1), "partial collapse");
while (river.Tick < river.Ready) river.Step();
Check(river.Launch(Battle.Center(tower)), "second shot");
for (int i = 0; i < 30; i++) river.Step();
Check(!river.Blocked(tower) && river.Cost(0, tower) < int.MaxValue, "tower breach");
var crossing = new Battle(2500, Trial.Mixed) { Automatic = false };
bool usedBridge = false, usedEast = false;
var slots = new int[Battle.Cells];
var links = new int[crossing.Army.Length];
int crossed = 0;
for (int tick = 0; tick < 220; tick++)
{
    crossing.Step();
    Array.Clear(slots);
    for (int index = 0; index < crossing.Army.Length; index++)
    {
        var soldier = crossing.Army[index];
        if (soldier.HP <= 0) continue;
        int cell = Battle.Cell(soldier.Position);
        Check(crossing.Fits(soldier.Position), "river or wall collision");
        if (soldier.Team == 1 && soldier.Position.Y < 100) crossed++;
        for (int row = -1; row <= 1; row++)
            for (int dx = -1; dx <= 1; dx++)
                for (int other = slots[cell + row * Battle.Width + dx] - 1; other >= 0; other = links[other] - 1)
                    Check(Vector2.Distance(soldier.Position, crossing.Army[other].Position) >= Battle.Diameter - .001f, "crowd overlap");
        links[index] = slots[cell];
        slots[cell] = index + 1;
        usedBridge |= crossing.Land[cell] == Ground.Bridge && cell % Battle.Width < 48;
        usedEast |= crossing.Land[cell] == Ground.Bridge && cell % Battle.Width > 48;
    }
}
Check(usedBridge && usedEast && crossed > 0, "both crossings used under load");
var siege = new Battle(500, Trial.Breach);
int origin = Battle.Cell(new Vector2(97, 80));
Check(siege.Cost(0, origin) == int.MaxValue, "closed");
for (int i = 0; i < 31; i++) siege.Step();
Check(siege.Breaches > 0 && siege.Cost(0, origin) < int.MaxValue, "opened");
var bomb = new Battle(500, Trial.Idle);
var point = bomb.Army[0].Position;
Check(bomb.Launch(point) && !bomb.Launch(point), "reload");
for (int i = 0; i < 29; i++) bomb.Step();
Check(bomb.Alive == 500, "early");
bomb.Step();
Check(bomb.Alive < 500 && bomb.Army[0].Velocity.Length() > 0, "blast");
Console.WriteLine("mode,spawn,end_alive,end_projectiles,breaches,mean_ms,p99_ms,thread_bytes,managed_heap_bytes,gen0");
foreach (int n in new[] { 100, 500, 1000, 2500, 5000, 10000 })
    foreach (Trial mode in Enum.GetValues<Trial>())
    {
        var b = new Battle(n, mode);
        var times = new double[150];
        for (int t = 0; t < 10; t++) b.Step();
        int gc = GC.CollectionCount(0);
        long start = GC.GetAllocatedBytesForCurrentThread();
        double total = 0;
        for (int t = 0; t < times.Length; t++)
        {
            long stamp = Stopwatch.GetTimestamp();
            b.Step();
            total += times[t] = Stopwatch.GetElapsedTime(stamp).TotalMilliseconds;
        }
        long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        int collections = GC.CollectionCount(0) - gc;
        Array.Sort(times);
        int alive = 0;
        foreach (var a in b.Army)
        {
            if (a.HP <= 0) continue;
            alive++;
            Check(float.IsFinite(a.Position.Length()) && !b.Blocked(Battle.Cell(a.Position)), "collision");
        }
        Check(alive == b.Alive, "counts");
        if (mode == Trial.Melee || mode == Trial.Volley) Check(alive < n, "combat " + mode);
        if (mode == Trial.Idle || mode == Trial.March) Check(alive == n, "peace");
        Console.WriteLine(FormattableString.Invariant($"{mode},{n},{alive},{b.Flying},{b.Breaches},{total / times.Length:F4},{times[148]:F4},{bytes},{GC.GetTotalMemory(false)},{collections}"));
    }
