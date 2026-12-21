using System;
using System.IO;
using Siegebound;
static class DefenderTests
{
    static void Verify(bool ok, string cause) { if (!ok) throw new Exception(cause); }
    static int Tile(int x, int z) => z * Battle.Width + x;
    public static void Run()
    {
        var run = new Defender();
        int start = Tile(45, 48), end = Tile(51, 48);
        Verify(!run.Plan(Order.Wall, start, end + 1, true) && run.Gold == 1500 && run.Field.Walls[start] == 0, "atomic wall");
        Verify(run.Plan(Order.Wall, start, end, false) && run.Price == 175 && run.Gold == 1500, "preview");
        Verify(run.Plan(Order.Wall, start, end, true) && run.Gold == 1325, "wall purchase");
        run.Field.Walls[start] = 40;
        Verify(run.Plan(Order.Repair, start, start, true) && run.Field.Walls[start] == 120 && run.Gold == 1312, "repair");
        Verify(!run.Plan(Order.Tower, Defender.Keep, Defender.Keep, true), "protect keep");
        Verify(run.Field.Used == 0 && !run.Plan(Order.Guard, start, start, true), "no manual deployment");
        for (int x = 43; x <= 53; x++) Verify(run.Plan(Order.Tower, Tile(x, 46), Tile(x, 46), true) == (x <= 50), "budget");
        run.Begin();
        Verify(!run.Plan(Order.Wall, start, end, true), "assault lock");
        Verify(run.Fire(Battle.Center(Tile(42, 52))) && !run.Fire(Battle.Center(end)), "manual fire");
        for (int i = 0; i < 2500 && run.State == Phase.Assault; i++) run.Step();
        Console.Error.WriteLine($"Hold: {run.State}, wave {run.Wave}, {run.Enemies} left, gold {run.Gold}");
        Verify(run.State == Phase.Planning && run.Wave == 2 && run.Kills == 25, "survival");
        int friends = run.Friends;
        Verify(run.Expand() && run.Capacity == 30, "upgrade");
        string save = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            run.Save(save);
            var restored = Defender.Load(save);
            Verify(restored != null && restored.Wave == 2 && restored.Level == 0 && restored.Capacity == 30 &&
                restored.Gold == run.Gold && restored.Friends == friends &&
                restored.Field.Walls[start] == run.Field.Walls[start], "planning checkpoint");
            restored.Save(save);
            restored.Save(save);
            File.WriteAllBytes(save, new byte[] { 1, 2, 3 });
            Verify(Defender.Load(save)?.Wave == 2, "backup recovery");
            run = restored;
        }
        finally { File.Delete(save); File.Delete(save + ".prev"); }
        run.Begin();
        Verify(run.Friends == friends && run.Enemies == 40, "carry and growth");
        for (int wave = 2; wave <= 6 && run.State != Phase.Fallen; wave++)
        {
            for (int tick = 0; tick < 3000 && run.State == Phase.Assault; tick++) run.Step();
            Console.Error.WriteLine($"Wave {wave}: {run.State}, {run.Enemies} left, {run.Friends} guards");
            Verify(run.State != Phase.Assault, "stalled assault");
            if (run.State == Phase.Planning && wave < 6) run.Begin();
        }
        Verify(new Defender().Upgrade(), "forge");
        var recruits = new Defender();
        Verify(recruits.Guards == 20 && !recruits.Recruit(Order.Guard) && recruits.Gold == 1500, "no charge at capacity");
        Verify(recruits.Expand() && recruits.Recruit(Order.Archer) && recruits.Gold == 1265, "expand and buy bow");
        recruits.Begin();
        Verify(recruits.Field.Alive == 27 && recruits.Field.Army[0].Position.Y == 73.55f, "first pair at keep");
        Verify(recruits.Recruit(Order.Guard) && recruits.Guards == 30 && recruits.Gold == 1215 &&
            recruits.RefillSeconds == 15 && recruits.Field.Alive == 27, "ten for fifty queued");
        recruits.Field.Army[0].HP = 0;
        recruits.Field.Alive--;
        recruits.Step();
        Verify(recruits.Guards == 29 && !recruits.Recruit(Order.Guard) && recruits.Gold == 1215, "cooldown");
        recruits.Field.Tick += 374;
        Verify(recruits.Recruit(Order.Guard) && recruits.Gold == 1165 && recruits.Guards == 30, "one for fifty");
        recruits.Field.Army[1].HP = 31;
        for (int i = recruits.Slots; i < recruits.Field.Used; i++) recruits.Field.Army[i].HP = 0;
        recruits.Field.Alive = 1;
        recruits.Step();
        Verify(recruits.State == Phase.Planning && recruits.Guards == 30 && recruits.Archers == 7, "keep queued survivors");
        recruits.Begin();
        Verify(recruits.RefillSeconds == 0 && recruits.Field.Army[1].HP == 31, "reset cooldown and keep wounds");
        for (int i = 0; i < 60; i++) recruits.Step();
        Verify(recruits.Field.Army[1].Position.Y > 75, "guards advance");
        // Start at a late planning checkpoint and cross both former ceilings.
        try
        {
            using (var w = new BinaryWriter(File.Create(save)))
                foreach (int n in new[] { 0x53494745, 3, 65, 10000, 4, 0, 120, -1, -1, 0x53494745 }) w.Write(n);
            var late = Defender.Load(save);
            Verify(late.Upgrade() && late.Level == 5 && late.Expand() && late.Capacity == 130, "unbounded upgrades");
            late.Begin();
            Verify(late.Enemies == 5017 && late.Field.Alive == 5000, "enemy reserves");
            late.Field.Shots[0] = new Shot { Target = late.Slots, End = 10 };
            late.Field.Flying = 1;
            Verify(late.Recruit(Order.Guard) && late.Guards == 130 && late.Field.Shots[0].Target == late.Slots, "grow during combat");
            late.Field.Flying = 0;
            for (int group = 0; group < 2; group++)
            {
                for (int j = late.Slots; j < late.Field.Used; j++) late.Field.Army[j].HP = 0;
                late.Field.Alive = late.Deployed;
                late.Step();
                if (group == 0) Verify(late.Enemies == 17 && late.Kills == 5000 && late.State == Phase.Assault, "second group");
            }
            Verify(late.Wave == 66 && late.Kills == 5017 && late.Incoming > 5017, "wave continues");
            late.Save(save);
            var loaded = Defender.Load(save);
            Verify(loaded.Guards == 130 && loaded.Level == 5 && loaded.Expand() && loaded.Upgrade(), "restore and continue");
        }
        finally { File.Delete(save); File.Delete(save + ".prev"); }
        var loss = new Defender();
        Array.Clear(loss.Field.Walls);
        Array.Clear(loss.Field.Army);
        loss.Begin();
        for (int i = 0; i < 1000 && loss.State == Phase.Assault; i++) loss.Step();
        Verify(loss.State == Phase.Fallen, "capture");
        var breach = new Defender();
        Array.Clear(breach.Field.Army);
        Array.Clear(breach.Field.Walls);
        for (int x = 1; x < Battle.Width - 1; x++) breach.Field.Walls[Tile(x, 41)] = 120;
        breach.Begin();
        for (int i = 0; i < 1500 && breach.State == Phase.Assault; i++) breach.Step();
        Verify(breach.State == Phase.Fallen && Array.IndexOf(breach.Field.Walls, 0, Tile(1, 41), 94) >= 0, "enemy breach");
    }
}
