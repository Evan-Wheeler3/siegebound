using System;
using System.IO;
using Siegebound;
static class Trace
{
    public static void Record()
    {
        var game = new Battle(2500, Trial.Mixed) { Automatic = false };
        using var output = new BinaryWriter(Console.OpenStandardOutput());
        for (int frame = 0; frame < 225; frame++)
        {
            if (frame == 48) game.Launch(new System.Numerics.Vector2(96, 103));
            game.Step();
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
