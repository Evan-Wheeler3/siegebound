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
        Verify(run.Upgrade(), "upgrade");
        string save = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            run.Save(save);
            var restored = Defender.Load(save);
            Verify(restored != null && restored.Wave == 2 && restored.Level == 1 &&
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
        var recruits = new Defender();
        Verify(recruits.Recruit(Order.Guard) && recruits.Recruit(Order.Archer) &&
            recruits.Gold == 1440 && recruits.Guards == 7 && recruits.Archers == 7 && recruits.Field.Used == 0, "reserve purchase");
        Verify(recruits.Plan(Order.Wall, Tile(48, 37), Tile(48, 37), true), "build on deployment tile");
        recruits.Begin();
        Verify(recruits.Field.Alive == 27 && recruits.Field.Army[0].Position.Y == 73.55f && recruits.Field.Army[6].HP == 0, "first pair at keep");
        Verify(recruits.Recruit(Order.Guard) && recruits.Friends == 15 && recruits.Gold == 1390 && recruits.Field.Alive == 27, "combat reserve");
        float initial = recruits.Field.Army[0].Position.Y;
        for (int i = 0; i < 160; i++) recruits.Step();
        Verify(recruits.Field.Army[14].HP > 0 && recruits.Field.Alive == recruits.Enemies + 15, "reinforcement marched out");
        for (int i = 0; i < 14; i++)
            Verify(recruits.Field.Fits(recruits.Field.Army[i].Position), "deployment avoids masonry");

        Verify(recruits.Field.Army[0].Position.Y > initial + 1, "guards advance");
        // Resolve a controlled end of wave with one casualty and one wounded archer.
        recruits.Field.Army[0].HP = 0;
        recruits.Field.Army[6].HP = 31;
        for (int i = Defender.Slots; i < recruits.Field.Used; i++) recruits.Field.Army[i].HP = 0;
        recruits.Field.Army[14].HP = 0;
        recruits.Field.Alive = 13;
        recruits.Field.Flying = 0;
        recruits.Step();
        Verify(recruits.State == Phase.Planning && recruits.Guards == 6 && recruits.Archers == 7 && recruits.Field.Used == 0, "casualties persist");
        Verify(recruits.Recruit(Order.Guard), "replace loss");
        recruits.Begin();
        for (int i = 0; i < 160; i++) recruits.Step();
        Verify(recruits.Field.Army[6].HP == 31 && recruits.Field.Army[0].HP == 100 && recruits.Friends == 14, "no free healing");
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
