using System;
using System.IO;
using Siegebound;
static class Trace
{
    public static void Record()
    {
        var game = new Battle(2500, Trial.Mixed) { Automatic = false };
        using var output = new BinaryWriter(Console.OpenStandardOutput());
        foreach (var tile in game.Land) output.Write((byte)tile);
        foreach (float height in game.Heights) output.Write(height);
        for (int frame = 0; frame < 300; frame++)
        {
            if (frame == 48 || frame == 158) game.Launch(new System.Numerics.Vector2(85, 97));
            game.Step();
            for (int x = 0; x < Battle.Width; x++) output.Write((byte)game.Walls[48 * Battle.Width + x]);
            output.Write(game.Alive);
            output.Write(game.Flying);
            for (int i = 0; i < game.Flying; i++)
            {
                var s = game.Shots[i];
                float t = s.Progress(game.Tick);
                var p = System.Numerics.Vector2.Lerp(s.From, s.To, t);
                output.Write(p.X); output.Write(p.Y); output.Write(t * (1 - t) * (s.Target < 0 ? 80 : 12) + 1);
                output.Write(s.Target);
            }
            foreach (var a in game.Army)
            {
                output.Write(a.Position.X); output.Write(a.Position.Y);
                output.Write(a.Velocity.X); output.Write(a.Velocity.Y);
                output.Write(a.Death);
            }
        }
    }
}
