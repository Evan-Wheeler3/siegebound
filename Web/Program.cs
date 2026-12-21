using System;
using System.IO;
using System.Runtime.InteropServices.JavaScript;
using Siegebound;
using V = System.Numerics.Vector2;

[System.Runtime.Versioning.SupportedOSPlatform("browser")]
public static partial class Field
{
    static Defender run = new();
    static Battle B => run.Field;
    static readonly int[] tiles = new int[Battle.Cells];
    static int structures;
    const string Path = "/camp";
    public static void Main() {}

    [JSExport]
    public static string Save()
    {
        if (run.State!=Phase.Planning) return "";
        if (File.Exists(Path)) File.Delete(Path);
        run.Save(Path);
        return Convert.ToBase64String(File.ReadAllBytes(Path));
    }

    [JSExport]
    public static bool Reset(string data)
    {
        if (data=="") run=new Defender();
        else
        {
            try {
                File.WriteAllBytes(Path,Convert.FromBase64String(data));
                var restored=Defender.Load(Path);
                if(restored==null) return false;
                run=restored;
            } catch (FormatException) {return false;}
        }
        Refresh();
        return true;
    }
    static void Refresh()
    {
        structures=0;
        for(int i=0;i<Battle.Cells;i++)
            if(B.Original[i]!=0) tiles[structures++]=i;
    }
    [JSExport]
    public static int[] Map()
    {
        var map=new int[Battle.Cells+B.Heights.Length];
        for(int i=0;i<Battle.Cells;i++) map[i]=(int)B.Land[i];
        for(int i=0;i<B.Heights.Length;i++) map[Battle.Cells+i]=(int)(100*B.Heights[i]);
        return map;
    }

    [JSExport]
    public static bool Plan(int tool,int from,int to,bool commit)
    {
        bool ok=run.Plan((Order)tool,from,to,commit);
        if(ok && commit) Refresh();
        return ok;
    }

    [JSExport] public static void Cancel()=>run.Cancel();
    [JSExport] public static bool Expand()=>run.Expand();
    [JSExport] public static int Deployed()=>run.Deployed;
    [JSExport] public static int Capacity()=>run.Capacity;
    [JSExport] public static int Cooldown()=>run.RefillSeconds;
    [JSExport] public static bool Recruit(int tool)=>run.Recruit((Order)tool);
    [JSExport] public static bool Forge()=>run.Upgrade();
    [JSExport] public static void Begin()=>run.Begin();
    [JSExport] public static bool Fire(double x,double z)=>run.Fire(new V((float)x,(float)z));
    [JSExport] public static string Message()=>run.Message;
    [JSExport] public static void Tick(int count){for(int i=0;i<count;i++) run.Step();}

    // A single marshalled snapshot per simulation update. World coordinates use centi-units.
    [JSExport]
    public static int[] Read()
    {
        int units=0;
        for(int i=0;i<B.Used;i++)
        {
            ref Soldier a=ref B.Army[i];
            if(a.HP>0 || a.Death>0 && B.Tick-a.Death<25) units++;
        }
        int[] data=new int[21+3*structures+run.Length+units*11+B.Flying*7];
        int k=0;
        void Put(int value)=>data[k++]=value;
        void Point(V p){Put((int)(p.X*100));Put((int)(p.Y*100));}
        Put((int)run.State);Put(run.Wave);Put(run.Gold);Put(run.Friends);Put(run.Enemies);
        Put(run.Incoming);Put(run.Level);Put(run.UpgradeCost);Put(run.Kills);Put(B.Tick);
        Put(B.Ready);Put(B.BurnUntil);Point(B.Fire);Put(run.Archers);Put(run.Price);
        Put(run.Length);Put(structures);Put(units);Put(B.Flying);Put(B.Alive);
        for(int i=0;i<run.Length;i++) Put(run.Preview[i]);
        for(int i=0;i<structures;i++)
        {
            int c=tiles[i];Put(c);Put(B.Walls[c]);Put(B.Original[c]);
        }
        for(int i=0;i<B.Used;i++)
        {
            ref Soldier a=ref B.Army[i];
            if(a.HP<=0 && (a.Death==0 || B.Tick-a.Death>=25)) continue;
            Put(i); Put(a.Team+(a.Bow?2:0)); Point(a.Previous);Point(a.Position);
            Put(a.HP);Put(a.Death);Point(a.Velocity);Put(a.Target);
        }
        for(int i=0;i<B.Flying;i++)
        {
            ref Shot s=ref B.Shots[i];
            Point(s.From);Point(s.To);Put(s.Start);Put(s.End);Put(s.Target);
        }
        return data;
    }
}
