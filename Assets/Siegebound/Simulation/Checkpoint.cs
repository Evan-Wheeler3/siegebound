using System;
using System.IO;
using V = System.Numerics.Vector2;

namespace Siegebound
{
    public sealed partial class Defender
    {
        const int Version = 3;
        const int Signature = 0x53494745;

        // Only stable planning boundaries are persisted. Mid-wave termination
        // replays the assault from the pre-wave checkpoint, including its gold.
        public void Save(string path)
        {
            if (State != Phase.Planning) return;
            string pending = path + ".next";
            using (var stream = File.Create(pending))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Signature);
                writer.Write(Version);
                writer.Write(Wave);
                writer.Write(Gold);
                writer.Write(Level);
                writer.Write(Kills);
                writer.Write(Capacity);
                for (int c = 0; c < Battle.Cells; c++)
                {
                    if (Field.Original[c] == 0) continue;
                    writer.Write(c);
                    writer.Write(Field.Original[c]);
                    writer.Write(Field.Walls[c]);
                }
                writer.Write(-1);
                for (int i = 0; i < Slots; i++)
                {
                    ref Soldier a = ref Field.Army[i];
                    if (a.HP <= 0) continue;
                    writer.Write(i);
                    writer.Write(a.HP);
                    writer.Write(a.Bow);
                }
                writer.Write(-1);
                writer.Write(Signature);
                writer.Flush();
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(pending, path, path + ".prev");
            else File.Move(pending, path);
        }

        public static Defender Load(string path)
        {
            foreach (string file in new[] { path, path + ".prev" })
            {
                if (!File.Exists(file)) continue;
                try
                {
                    using (var input = new BinaryReader(File.OpenRead(file)))
                    {
                        Defender result = Read(input);
                        if (result != null) return result;
                    }
                }
                catch (IOException) { /* Torn or unavailable file. Try the backup. */ }
            }
            return null;
        }

        static Defender Read(BinaryReader input)
        {
            if (input.ReadInt32() != Signature) return null;
            int version = input.ReadInt32();
            if (version < 1 || version > Version) return null;
            var run = new Defender
            {
                Wave = input.ReadInt32(),
                Gold = input.ReadInt32(),
                Level = input.ReadInt32(),
                Kills = input.ReadInt32(),
                Friends = 0,
                Archers = 0
            };
            if (run.Wave < 1 || run.Gold < 0 || run.Level < 0 || run.Kills < 0) return null;
            if (version >= 3) run.Capacity = input.ReadInt32();
            Battle field = run.Field;
            field.Power = run.Level;
            field.Alive = 0;
            Array.Clear(field.Army, 0, field.Army.Length);
            Array.Clear(field.Walls, 0, Battle.Cells);
            Array.Clear(field.Original, 0, Battle.Cells);
            for (int c = input.ReadInt32(); c != -1; c = input.ReadInt32())
            {
                int max = input.ReadInt32(), hp = input.ReadInt32();
                if (c < 0 || c >= Battle.Cells || field.Original[c] != 0 || (max != 120 && max != 240) || hp < 0 || hp > max) return null;
                V p = Battle.Center(c);
                if (p.X < 61 || p.X > 133 || p.Y < 65 || p.Y > 97 || !run.Free(c)) return null;
                field.Original[c] = max;
                field.Walls[c] = hp;
            }
            // Compact sparse saves. Never allocate based on an untrusted slot ID.
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = input.ReadInt32(); i != -1; i = input.ReadInt32())
            {
                // Version one stored manual deployment coordinates. Preserve HP and class.
                if (version == 1) { input.ReadSingle(); input.ReadSingle(); }
                int hp = input.ReadInt32();
                bool bow = input.ReadBoolean();
                if (i < 0 || !seen.Add(i) || hp <= 0 || hp > 100) return null;
                run.EnsureSlots(run.Friends + 1);
                run.Enlist(run.Friends, bow, hp);
            }
            if (input.ReadInt32() != Signature || input.BaseStream.Position != input.BaseStream.Length) return null;
            if (version < 3) run.Capacity = Math.Max(20, run.Guards);
            if (run.Capacity < run.Guards) return null;
            field.Rebuild();
            run.Message = "Defenses restored. Prepare for the next assault.";
            return run;
        }
    }
}
