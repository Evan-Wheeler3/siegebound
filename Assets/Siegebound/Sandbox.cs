using UnityEngine;
using UnityEngine.Rendering;
using V = System.Numerics.Vector2;
namespace Siegebound
{
    public sealed partial class Sandbox : MonoBehaviour
    {
        sealed class Batch
        {
            readonly Matrix4x4[] transforms = new Matrix4x4[500];
            readonly Mesh mesh;
            readonly RenderParams parameters;
            int used;
            public Batch(Mesh model, Material material)
            {
                mesh = model;
                parameters = new RenderParams(material)
                {
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    lightProbeUsage = LightProbeUsage.Off
                };
            }
            public void Add(Vector3 p, float scale = 1, float yaw = 0, float tumble = 0)
            {
                transforms[used++] = Matrix4x4.TRS(p, Quaternion.Euler(tumble, yaw, 0), Vector3.one * scale);
                if (used == transforms.Length) Flush();
            }
            public void Flush()
            {
                if (used != 0) Graphics.RenderMeshInstanced(parameters, mesh, 0, transforms, used);
                used = 0;
            }
            public void Release() => Object.Destroy(mesh);
        }

        Vector3 World(V v, float h = 0) => new Vector3(v.X, game.Height(v) + h, v.Y);
        readonly Batch[] models = new Batch[20];
        readonly int[] sizes = { 100, 500, 1000, 2500, 5000, 10000 };
        Battle game;
        Material mat;
        Camera view;
        Vector3 focus = new Vector3(96, 0, 96), last;
        float distance = 92, yaw, lag, elapsed;
        int frames;
        double milliseconds;
        string stats = "";
        bool pause, aim, drag;
        V mark = new V(96, 108);
        readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
        void Start()
        {
            Application.targetFrameRate = 60;
            view = gameObject.AddComponent<Camera>();
            view.backgroundColor = new Color(.62f, .78f, .82f);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.fieldOfView = 50;
            mat = new Material(Resources.Load<Shader>("Diorama")) { enableInstancing = true };
            for (int i = 0; i < 4; i++) models[i] = new Batch(Sculpt.Guard(i % 2 == 0 ? 0x1979ad : 0xc93525, i >= 2), mat);
            models[4] = new Batch(Sculpt.Meadow(), mat);
            models[5] = new Batch(Sculpt.Rampart(false, false), mat);
            models[12] = new Batch(Sculpt.Rampart(false, true), mat);
            models[13] = new Batch(Sculpt.Rampart(true, false), mat);
            models[14] = new Batch(Sculpt.Rampart(true, true), mat);
            var rubble = new Sculpt();
            for (int i = 0; i < 12; i++)
                rubble.Ring(Mathf.Sin(i * 7) * .8f, 0, Mathf.Cos(i * 3) * .81f, .31f,
                    .1f + .08f * (i % 4), .25f, .7f, i % 2 == 0 ? 0x81776b : 0xb2a896, 5);
            models[15] = new Batch(rubble.Finish(), mat);
            int[] palette = { 0xff6815, 0xffdf4c, 0x63595a, 0x513525, 0x587239 };
            for (int i = 0; i < 5; i++)
            {
                var m = new Sculpt();
                m.Ring(0, 0, 0, 1, i == 4 ? .018f : 1.7f, 1, i == 4 ? 1 : .35f, palette[i], 5);
                models[6 + i] = new Batch(m.Finish(), mat);
            }
            var engine = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                engine.Ring(s, 0, 0, .46f, .74f, 2.7f, 1, 0x633c27, 4);
                engine.Ring(s, .68f, 0, .31f, 2, .4f, 1, 0xa06a34, 4);
            }
            engine.Ring(0, 2, 0, .32f, .5f, 4, 1, 0x603921, 4);
            engine.Ring(0, 2.5f, -2, .84f, .55f, .84f, 1.2f, 0xab763f);
            models[11] = new Batch(engine.Finish(), mat);
            models[17] = new Batch(Sculpt.Keep(), mat);
            models[18] = new Batch(Sculpt.Marker(0x64e9c2), mat);
            models[19] = new Batch(Sculpt.Marker(0xff5436), mat);
            StartRun(true);
        }
        void OnDestroy()
        {
            foreach (var batch in models) batch?.Release();
            Destroy(mat);
        }
        void ResetBattle(int n, Trial mode)
        {
            run = null;
            bool changed = game == null || game.Mode != mode;
            game = new Battle(n, mode);
            if (changed)
            {
                models[16]?.Release();
                models[16] = mode == Trial.Mixed ? new Batch(Sculpt.Crossing(game), mat) : null;
            }
            pause = aim = false; lag = elapsed = 0; frames = 0; milliseconds = 0; stats = "";
        }
        void Update()
        {
            CameraInput();
            watch.Restart();
            if (!pause && (run == null || run.State == Phase.Assault)) lag = Mathf.Min(.16f, lag + Time.unscaledDeltaTime * speed);
            while (lag >= .04f)
            {
                lag -= .04f;
                if (run == null) game.Step();
                else
                {
                    run.Step();
                    if (run.State != Phase.Assault)
                    {
                        Checkpoint();
                        Select(Order.Pan);
                        lag = 0;
                        speed = 1;
                        if (run.Cleared > record)
                        {
                            record = run.Cleared;
                            PlayerPrefs.SetInt("DefenderBestV1", record);
                            PlayerPrefs.Save();
                        }
                        break;
                    }
                }
            }
            watch.Stop();
            milliseconds += watch.Elapsed.TotalMilliseconds;
            frames++; elapsed += Time.unscaledDeltaTime;
            if (elapsed > .5f)
            {
                stats = $"{frames / elapsed:F0} fps   {milliseconds / frames:F2} ms sim/frame   {game.Alive} alive   {game.Flying} shots";
                frames = 0; elapsed = 0; milliseconds = 0;
            }
            Draw();
        }
        float Scale => Mathf.Min(Screen.safeArea.width / 800, Screen.safeArea.height / 360);
        void CameraInput()
        {
            if (confirm || run?.State == Phase.Fallen) return;
            bool finger = Input.touchCount == 1;
            Touch touch = finger ? Input.GetTouch(0) : default;
            if (finger && touch.phase == TouchPhase.Canceled) { CancelGesture(); return; }
            Vector3 p = finger ? (Vector3)touch.position : Input.mousePosition;
            bool down = finger ? touch.phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
            bool up = finger ? touch.phase == TouchPhase.Ended : Input.GetMouseButtonUp(0);
            Rect safe = Screen.safeArea;
            if (Input.touchCount >= 2)
            {
                CancelGesture();
                Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
                Vector2 d = a.position - b.position, old = d - a.deltaPosition + b.deltaPosition;
                distance *= old.magnitude / Mathf.Max(1, d.magnitude);
                yaw -= Vector2.SignedAngle(old, d);
            }
            else
            {
                distance -= Input.mouseScrollDelta.y * 5;
                if (down)
                    drag = safe.Contains(p) && p.y > safe.yMin + 62 * Scale && p.y < safe.yMax - 60 * Scale;
                if (drag && down) firstCell = -1;
                if (drag && (finger || Input.GetMouseButton(0) || up))
                {
                    if (aim || (run != null && order != Order.Pan))
                    {
                        var ray = view.ScreenPointToRay(p);
                        if (new Plane(Vector3.up, 0).Raycast(ray, out float t))
                        {
                            float low = 0;
                            for (float probe = 0; probe < t && probe < 600; probe += 1)
                            {
                                var sample = ray.GetPoint(probe);
                                if (sample.y <= game.Height(new V(sample.x, sample.z))) { t = probe; break; }
                                low = probe;
                            }
                            for (int k = 0; k < 8; k++)
                            {
                                float mid = (low + t) * .5f;
                                var sample = ray.GetPoint(mid);
                                if (sample.y > game.Height(new V(sample.x, sample.z))) low = mid;
                                else t = mid;
                            }
                            var q = ray.GetPoint(t);
                            mark = new V(q.x, q.z);
                            if (run != null && run.State == Phase.Planning)
                            {
                                bool release = up;
                                if (mark.X < 0 || mark.X >= 192 || mark.Y < 0 || mark.Y >= 192 ||
                                    !safe.Contains(p) || p.y <= safe.yMin + 62 * Scale || p.y >= safe.yMax - 60 * Scale)
                                    CancelGesture();
                                else
                                {
                                    int cell = Battle.Cell(mark);
                                    if (firstCell < 0) firstCell = cell;
                                    valid = run.Plan(order, firstCell, cell, release);
                                    if (release && valid && run.Selected < 0) Checkpoint();
                                }
                            }
                        }
                    }
                    else if (!down)
                        focus += Quaternion.Euler(0, yaw, 0) * new Vector3(last.x - p.x, 0, last.y - p.y) * distance / Screen.height;
                }
                if (up) { drag = false; firstCell = -1; }
                last = p;
            }
            focus.x = Mathf.Clamp(focus.x, 12, 180); focus.z = Mathf.Clamp(focus.z, 12, 180);
            distance = Mathf.Clamp(distance, 9, 215);
            view.transform.rotation = Quaternion.Euler(Mathf.Lerp(32, 68, distance / 160), yaw, 0);
            focus.y = game.Height(new V(focus.x, focus.z));
            view.transform.position = focus - view.transform.forward * distance;
        }

        void Draw()
        {
            float alpha = run != null && run.State != Phase.Assault ? 1 : lag * 25;
            if (run != null)
            {
                models[17].Add(World(Battle.Center(Defender.Keep)));
                if (run.Selected >= 0) models[18].Add(World(game.Army[run.Selected].Position));
                if (drag && order != Order.Pan)
                    for (int i = 0; i < run.Length; i++)
                    {
                        int cell = run.Preview[i];
                        models[valid ? 18 : 19].Add(World(Battle.Center(cell), game.Walls[cell] > 0 ? 5.3f : .12f));
                    }
            }
            models[4].Add(Vector3.zero);
            models[11].Add(World(Battle.Engine));
            models[16]?.Add(Vector3.zero);
            for (int c = 0; c < Battle.Cells; c++)
            {
                int original = game.Original[c];
                if (original == 0) continue;
                bool damaged = game.Walls[c] < original;
                int model = game.Walls[c] == 0 ? 15 : original == 240 ? (damaged ? 14 : 13) : (damaged ? 12 : 5);
                models[model].Add(World(Battle.Center(c)));
            }
            for (int i = 0; i < game.Used; i++)
            {
                ref Soldier a = ref game.Army[i];
                if (a.HP <= 0 && (a.Death == 0 || game.Tick - a.Death > 25)) continue;
                Vector3 p = World(V.Lerp(a.Previous, a.Position, alpha));
                float rotation = a.Team * 180, spin = 0;
                if (a.HP <= 0)
                {
                    float age = (game.Tick - a.Death + alpha) / 25;
                    if (age > 1) continue;
                    p += new Vector3(a.Velocity.X, 0, a.Velocity.Y) * age * .6f;
                    p.y += age * (1 - age) * a.Velocity.Length();
                    spin = age * (a.Velocity.Length() > 1 ? 810 : 90);
                }
                else
                {
                    models[10].Add(p + new Vector3(.13f, .01f, .08f), .48f);
                    float gait = Mathf.Clamp01((a.Position - a.Previous).Length() * 7);
                    p.y += gait * .035f * Mathf.Abs(Mathf.Sin(i + (game.Tick + alpha) * .42f));
                    if (a.Target >= 0) spin = 7 * Mathf.Sin(i + (game.Tick + alpha) * .35f);
                }
                models[a.Team + (a.Bow ? 2 : 0)].Add(p, 1, rotation, spin);
            }
            for (int i = 0; i < game.Flying; i++)
            {
                Shot s = game.Shots[i];
                float t = s.Progress(game.Tick);
                bool fire = s.Target < 0;
                Vector3 p = World(V.Lerp(s.From, s.To, t), 1 + t * (1 - t) * (fire ? 80 : 12));
                models[fire ? 6 : 9].Add(p, fire ? 1 : .13f);
                if (fire) models[7].Add(p + Vector3.up, .7f);
            }
            float ageFire = 3 - (game.BurnUntil - game.Tick - alpha) / 25;
            if (ageFire < 3)
            {
                for (int i = 0; i < 120; i++)
                {
                    Vector3 dir = new Vector3(Mathf.Sin(i * 2.4f), 0, Mathf.Cos(i * 2.4f));
                    float t = (ageFire + i * .179f) % 1;
                    Vector3 p = World(game.Fire) + dir * (i % 7);
                    models[6 + i % 2].Add(p + Vector3.up * t * 2, (1 - t) * 1.35f);
                    if (i % 3 == 0) models[8].Add(p + new Vector3(t * 4, t * 9, 0), 1 - t * .65f);
                    if (ageFire < 1) models[9].Add(World(game.Fire) + dir * ageFire * (i % 17) + Vector3.up * ageFire * (1 - ageFire) * (i % 31), .31f);
                }
            }
            if (aim) for (int i = 0; i < 128; i++)
                {
                    V direction = new V(Mathf.Cos(i * Mathf.PI / 64), Mathf.Sin(i * Mathf.PI / 64));
                    models[7].Add(World(mark + direction * Battle.Radius), .19f);
                    models[7].Add(World(Battle.Engine + direction * 170), .45f);
                }
            foreach (var batch in models) batch?.Flush();
        }
        void OnGUI()
        {
            Rect safe = Screen.safeArea;
            float w = safe.width / Scale, h = safe.height / Scale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0), Quaternion.identity, Vector3.one * Scale);
            if (run != null) { DefenderHud(w, h); return; }
            GUI.Box(new Rect(0, 0, w, 54), "");
            if (GUI.Button(new Rect(0, 4, 96, 46), "Defender")) { StartRun(true); return; }
            GUI.Label(new Rect(104, 12, 334, 32), stats);
            if (GUI.Button(new Rect(w - 360, 4, 116, 46), game.Mode + "  >"))
                ResetBattle(game.Army.Length, (Trial)(((int)game.Mode + 1) % 8));
            if (GUI.Button(new Rect(w - 238, 4, 110, 46), pause ? "Resume" : "Pause")) pause = !pause;
            if (GUI.Button(new Rect(w - 122, 4, 116, 46), "Restart")) ResetBattle(game.Army.Length, game.Mode);
            for (int i = 0; i < sizes.Length; i++)
                if (GUI.Button(new Rect(i * 83, h - 54, 80, 50), sizes[i].ToString())) ResetBattle(sizes[i], game.Mode);
            if (GUI.Button(new Rect(w - 282, h - 54, 130, 50), aim ? "Cancel" : "Aim catapult")) aim = !aim;
            game.Automatic = !aim;
            GUI.enabled = aim && game.Tick >= game.Ready && V.Distance(mark, Battle.Engine) <= 170 &&
                mark.X >= 2 && mark.X <= 190 && mark.Y >= 2 && mark.Y <= 190;
            if (GUI.Button(new Rect(w - 148, h - 54, 145, 50), game.Tick < game.Ready ? $"Reload {(game.Ready - game.Tick) / 25f:F1}s" : "Fire") && game.Launch(mark)) aim = false;
            GUI.enabled = true;
        }
    }
}
