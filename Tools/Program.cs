using System;
using System.Diagnostics;
using System.Numerics;
using Siegebound;

if (args.Length > 0 && args[0] == "trace") { Trace.Record(); return; }
static void Check(bool ok, string name) { if (!ok) throw new Exception(name); }
var river = new Battle(500, Trial.Mixed) { Automatic = false };
int wet = 52 * Battle.Width + 48, bridge = 52 * Battle.Width + 42, ford = 52 * Battle.Width + 55;
Check(river.Blocked(wet) && river.Cost(0, wet) == int.MaxValue, "water");
Check(river.Speed(bridge) > river.Speed(ford) && river.Speed(ford) > 0, "crossing speeds");
Check(river.Cost(0, bridge) < int.MaxValue && river.Cost(1, ford) < int.MaxValue, "two crossings");
int tower = 48 * Battle.Width + 44;
Check(river.Launch(Battle.Center(tower)), "target tower");
for (int i = 0; i < 30; i++) river.Step();
Check(river.Walls[tower] == 90 && river.Blocked(tower) && !river.Blocked(tower - 1), "partial collapse");
while (river.Tick < river.Ready) river.Step();
Check(river.Launch(Battle.Center(tower)), "second shot");
for (int i = 0; i < 30; i++) river.Step();
Check(!river.Blocked(tower) && river.Cost(0, tower) < int.MaxValue, "tower breach");
var crossing = new Battle(2500, Trial.Mixed) { Automatic = false };
bool usedBridge = false, usedFord = false;
for (int tick = 0; tick < 220; tick++)
{
    crossing.Step();
    foreach (var soldier in crossing.Army)
    {
        int cell = Battle.Cell(soldier.Position);
        Check(!crossing.Blocked(cell), "river or wall collision");
        usedBridge |= crossing.Land[cell] == Ground.Bridge;
        usedFord |= crossing.Land[cell] == Ground.Ford;
    }
}
Check(usedBridge && usedFord, "both crossings used under load");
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
