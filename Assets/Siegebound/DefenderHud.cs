using UnityEngine;
using V = System.Numerics.Vector2;

namespace Siegebound
{
    public sealed partial class Sandbox
    {
        Defender run;
        Order order;
        int firstCell = -1, speed = 1, record;
        bool valid, confirm;
        static readonly string[] Tools = { "Pan", "Wall 25", "Tower 150", "+ Guard 25", "+ Bow 35", "Repair" };
        static readonly Color Ink = new Color(.048f, .11f, .12f, .96f);
        static readonly Color Brass = new Color(1, .79f, .35f);
        static readonly Color Teal = new Color(.12f, .47f, .43f);
        GUIStyle label, button;

        string CheckpointPath => System.IO.Path.Combine(Application.persistentDataPath, "rivergate.sav");
        bool saveFailed;
        void Checkpoint()
        {
            if (run == null) return;
            try
            {
                if (run.State == Phase.Fallen)
                {
                    System.IO.File.Delete(CheckpointPath + ".prev");
                    System.IO.File.Delete(CheckpointPath);
                }
                else run.Save(CheckpointPath);
                saveFailed = false;
            }
            catch (System.Exception e)
            {
                saveFailed = true;
                Debug.LogWarning("Checkpoint unavailable: " + e.Message);
            }
        }

        void StartRun(bool resume = false)
        {
            run = (resume ? Defender.Load(CheckpointPath) : null) ?? new Defender();
            game = run.Field;
            models[16]?.Release();
            models[16] = new Batch(Sculpt.Crossing(game), mat);
            record = PlayerPrefs.GetInt("DefenderBestV1", 0);
            speed = 1;
            lag = yaw = 0;
            pause = confirm = false;
            focus = new Vector3(97, 0, 91);
            distance = 74;
            mark = new V(85, 105);
            Select(Order.Pan);
        }

        void OnApplicationPause(bool suspended)
        {
            if (!suspended) return;
            Checkpoint();
            CancelGesture();
            if (run != null && run.State == Phase.Assault) pause = true;
        }

        void CancelGesture()
        {
            drag = false;
            firstCell = -1;
            run?.Cancel();
        }

        void Select(Order value)
        {
            CancelGesture();
            order = value;
            aim = value == Order.Aim;
        }

        static void Panel(Rect r, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        bool Key(float x, float y, float width, string text, bool active = false)
        {
            Rect r = new Rect(x, y, width, 50);
            Panel(r, active ? Teal : Ink);
            Panel(new Rect(x, y + 48, width, 2), active ? Brass : Teal);
            return GUI.Button(r, text, button);
        }

        void DefenderHud(float w, float h)
        {
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
                label.normal.textColor = Brass;
                button = new GUIStyle(GUIStyle.none) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                button.normal.textColor = Color.white;
                button.active.textColor = Brass;
            }
            bool planning = run.State == Phase.Planning;
            bool fallen = run.State == Phase.Fallen;
            Panel(new Rect(0, 0, w, 56), Ink);
            GUI.Label(new Rect(13, 0, w - 250, 28),
                $"WAVE {run.Wave}     {run.Gold} GOLD     {run.Friends} ALLIES     {(planning ? run.Incoming : run.Enemies)} {(planning ? "INCOMING" : "ENEMIES")}", label);
            string hint = run.Message;
            if (planning && drag && valid && run.Length > 0) hint = $"{order}   /   {run.Price} gold   /   Release to place";
            if (aim) hint = "Tap to aim. Fire damages both armies and your walls.";
            if (saveFailed) hint = "Checkpoint unavailable. Keep the app open.";
            GUI.Label(new Rect(13, 25, w - 260, 26), hint, label);
            if (fallen || confirm)
            {
                float x = w / 2 - 180, y = h / 2 - 80;
                Panel(new Rect(x, y, 360, 160), Ink);
                GUI.Label(new Rect(x + 18, y + 8, 330, 40), fallen ? "THE KEEP HAS FALLEN" : "Save and enter the benchmark?", label);
                GUI.Label(new Rect(x + 18, y + 51, 330, 30), $"Held {run.Cleared}   /   Kills {run.Kills}   /   Best {record}", label);
                if (Key(x + 12, y + 96, 163, fallen ? "New run" : "Stay", true))
                {
                    if (fallen) StartRun();
                    else confirm = false;
                }
                if (Key(x + 185, y + 96, 163, "Benchmark")) { Checkpoint(); speed = 1; Select(Order.Pan); ResetBattle(1000, Trial.Mixed); }
                return;
            }
            if (Key(w - 94, 3, 90, "Center")) { focus = new Vector3(97, 0, 91); distance = 74; yaw = 0; }
            float bottom = h - 55;
            if (planning)
            {
                if (Key(w - 205, 3, 106, "Lab")) { Select(Order.Pan); confirm = true; }
                float width = (w - 214) / Tools.Length;
                for (int i = 0; i < Tools.Length; i++)
                    if (Key(i * width, bottom, width - 3, Tools[i], (int)order == i))
                    {
                        Order action = (Order)i;
                        if (action == Order.Guard || action == Order.Archer)
                        {
                            Select(Order.Pan);
                            if (run.Recruit(action)) Checkpoint();
                        }
                        else Select(action);
                    }
                if (Key(w - 214, bottom, 103, run.Level == 4 ? "Max power" : $"Forge {run.UpgradeCost}") && run.Upgrade()) Checkpoint();
                if (Key(w - 107, bottom, 107, "Begin wave", true))
                {
                    Select(Order.Pan);
                    Checkpoint();
                    run.Begin();
                }
            }
            else
            {
                if (Key(w - 205, 3, 106, pause ? "Resume" : "Pause")) pause = !pause;
                if (Key(0, bottom, 80, $"{speed}×")) speed = speed == 4 ? 1 : speed * 2;
                GUI.Label(new Rect(99, bottom, w - 425, 50), $"Kills {run.Kills}    /    Forge {run.Level}    /    Best {record}", label);
                if (Key(w - 322, bottom, 157, aim ? "Cancel aim" : "Aim catapult", aim)) Select(aim ? Order.Pan : Order.Aim);
                int wait = game.Ready - game.Tick;
                GUI.enabled = aim && wait <= 0;
                if (Key(w - 158, bottom, 158, wait > 0 ? $"Reload {wait / 25f:F1}s" : "Fire", GUI.enabled) && run.Fire(mark)) Select(Order.Pan);
                GUI.enabled = true;
            }
        }
    }
}
