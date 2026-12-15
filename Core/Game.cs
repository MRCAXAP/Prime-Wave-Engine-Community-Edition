using System.Drawing;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace PrimeWave;

// ═════════ Game runtime (no UI): objects, modules, messages, physics, sound points, HUD data, touch, achievements ═════════
// It talks to the platform only through: Game.KeyProbe (keys), Game.AudioFactory (sound), the callbacks WindowReq / IconApply / AchGiven / ToWorldFn and the Log sink.
public class Game
{
    public Proj P; public List<SObj> Objs; public Graph Sys; public string Dir; Action<string> logSink; public Action<string, int, string> ModError; public Func<PointF> Mouse = () => new PointF();
    public float Darkness, GravityPx, BloomStrength; public ColorFilter Filter; public bool Quit, InputBlocked, Halted; public List<string> Lines = new(); public ParticleSim Sim = new(); public PhysWorld World; public FogCfg Fog; readonly PhysicsSolver solver = new(); IAudioEngine audio; float soundT; IAudioEngine A { get { if (audio == null) { audio = AudioFactory(); audio.Master = MasterVolume(); } return audio; } }
    class Inst { public Mod M; public SObj O; public Graph G; public PWS S; public bool On, Stopped; public string Err; public string Label => (O?.Name ?? "Systems") + "/" + M.Name; }
    class Msg { public string Name, From, To; public object Value; }
    List<Inst> insts = new(); List<Msg> pending = new(); float time, dt; Dictionary<string, float> timers = new(); Dictionary<string, bool> prevK = new(), curK = new();
    public Action<string, int, int> LinkFired;
    public Action<string, int, int> WindowReq; public Action<string> IconApply; public Action<Ach> AchGiven;
    public TouchState Touch = new(); public AndroidCfg Android => P.Android ?? (P.Android = new()); public Func<float, float, PointF> ToWorldFn;   // beta 9: Android (Beta)   // beta 6: window() / window_icon() — the form that shows the game applies them
    public float TimeScale = 1f, ScreenW = 1280, ScreenH = 720, MouseSx, MouseSy, MouseDx, MouseDy, Wheel, ShakeT, ShakeD = 1, ShakeP, Vignette, Saturation = 1f, BlurAmt, EdgeGlow;
    public string EdgeCol = "#FF0000"; public bool RestartReq, RestartKeep, SceneKeep; public string SceneName = "", SceneReq; public Dictionary<string, string> ExtraCmds = new(); public Func<string, float, float> TextWidth = (t, sz) => (t ?? "").Length * sz * 0.6f;
    Msg curMsg; string hitOther = ""; float hitX, hitY, hitNx, hitNy, hitSp, collideV = 60f, rayX, rayY, rayDist; readonly Dictionary<string, float> hitCool = new();
    public List<HudItem> Hud = new(); public Dictionary<string, object> Globals = new(); public bool MiniOn; public float MiniX, MiniY, MiniSize = 150, MiniRange = 600, CrashV = 220;
    HudItem HudGet(string id) { var h = Hud.FirstOrDefault(x => x.Id == id); if (h == null) Hud.Add(h = new HudItem { Id = id }); return h; }
    void Log(string s) { s = Txt.T(s); Lines.Add(s); if (Lines.Count > 300) Lines.RemoveAt(0); logSink?.Invoke(s); }
    readonly HashSet<string> oldNames = new();
    void WarnOld(Inst i, string text) { if (oldNames.Add(text)) Log("△ [" + i.Label + "] " + Txt.T(text)); }
    // ── beta 8: PWE Achievements ──
    Exception NoAch(string id) { var sg = PWS.Suggest(id, P.Ach.Items.Select(x => x.Id)); return new Exception(Txt.T("Achievement not found: ") + id + (sg != null ? ". " + Txt.T("Did you mean: ") + sg + "?" : "") + (P.Ach.Items.Count == 0 ? " " + Txt.T("(create achievements in the PWE Achievements section)") : "")); }
    void PlayAch(Ach a)
    {
        if (string.IsNullOrEmpty(a.Sound)) return;
        try { var f = Path.Combine(Dir, "Assets", a.Sound); if (!File.Exists(f)) { Log("△ " + Txt.T("Achievement sound not found: ") + a.Sound); return; } if (A.Play(f, false) == null) Log("△ " + Txt.F("Sound not found or unsupported: {0}", a.Sound)); }
        catch (Exception ex) { Log("△ " + ex.Message); }
    }
    /// <summary>list of dictionaries: id, name, title, description, icon, earned, time (time = when the player got it, "" if not)</summary>
    object AchList(bool onlyEarned)
    {
        var got = AchStore.Get(P.Name); var res = new List<object>();
        foreach (var a in P.Ach.Items.Where(x => !onlyEarned || got.ContainsKey(x.Id)).OrderBy(x => onlyEarned ? got[x.Id] : "", StringComparer.Ordinal))
            res.Add(new Dictionary<string, object> { ["id"] = a.Id, ["name"] = a.Name, ["title"] = AchCard.ShownTitle(a), ["description"] = a.Desc ?? "", ["icon"] = a.Icon, ["earned"] = got.ContainsKey(a.Id), ["time"] = got.TryGetValue(a.Id, out var tm) ? tm : "" });
        return res;
    }
    // ── beta 6: a typo in an object name no longer fails silently ──
    readonly HashSet<string> noObjWarned = new();
    void NoObj(string nm)
    {
        if (string.IsNullOrEmpty(nm) || !noObjWarned.Add(nm)) return;
        var sg = PWS.Suggest(nm, Objs.Select(q => q.Name));
        if (sg != null && sg != nm) Log("△ " + Txt.T("Object not found: ") + nm + ". " + Txt.T("Did you mean: ") + sg + "?");
    }
    // ── beta 6: save_data / load_data ──
    Dictionary<string, object> saveCache;
    /// <summary>folder of save_data files (the player of another platform sets its own)</summary>
    public static string SaveRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PrimeWave", "Saves");
    string SavePath => Path.Combine(SaveRoot, string.Concat((string.IsNullOrWhiteSpace(P?.Name) ? "game" : P.Name).Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch)) + ".json");
    Dictionary<string, object> SaveRead()
    {
        if (saveCache != null) return saveCache;
        saveCache = new();
        try { if (File.Exists(SavePath)) { using var jd = JsonDocument.Parse(File.ReadAllText(SavePath)); foreach (var pr in jd.RootElement.EnumerateObject()) saveCache[pr.Name] = FromJson(pr.Value); } }
        catch (Exception ex) { Log("⚠ save_data: " + ex.Message); }
        return saveCache;
    }
    void SaveWrite()
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(SavePath)); File.WriteAllText(SavePath, JsonSerializer.Serialize(saveCache, new JsonSerializerOptions { WriteIndented = true })); }
        catch (Exception ex) { Log("⚠ save_data: " + ex.Message); }
    }
    static object FromJson(JsonElement je) => je.ValueKind switch
    {
        JsonValueKind.Number => je.GetDouble(), JsonValueKind.String => je.GetString(), JsonValueKind.True => true, JsonValueKind.False => false,
        JsonValueKind.Array => je.EnumerateArray().Select(FromJson).ToList(), JsonValueKind.Object => je.EnumerateObject().ToDictionary(q => q.Name, q => FromJson(q.Value)), _ => null
    };
    static void CheckPlain(object o, int depth)
    {
        if (depth > 20) throw new Exception(Txt.T("save_data: value is nested too deeply"));
        if (o is null or double or string or bool) return;
        if (o is List<object> cl) { foreach (var x in cl) CheckPlain(x, depth + 1); return; }
        if (o is Dictionary<string, object> cd) { foreach (var x in cd.Values) CheckPlain(x, depth + 1); return; }
        throw new Exception(Txt.T("save_data can store numbers, strings, True/False, None, lists and dictionaries only"));
    }
    public void SendMessage(string s, object v = null) => pending.Add(new Msg { Name = s, Value = v, From = "Console" });
    public Game(Proj p, string dir, Action<string> log, Action<string, int, string> modErr, Action<string, int, int> fired = null, string scene = null)
    {
        P = p; Dir = dir; logSink = log; ModError = modErr; LinkFired = fired; Darkness = p.Darkness; GravityPx = p.Gravity; Filter = p.Filter; BloomStrength = p.Bloom ? p.BloomStrength : 0;
        World = JsonSerializer.Deserialize<PhysWorld>(JsonSerializer.Serialize(p.World, CoreJson.Opt), CoreJson.Opt); Fog = JsonSerializer.Deserialize<FogCfg>(JsonSerializer.Serialize(p.Fog, CoreJson.Opt), CoreJson.Opt);
        var srcObjs = p.Scene; var srcSys = p.Systems; SceneName = p.SceneName;   // the scene to play: the open one, or another one from p.Scenes
        if (!string.IsNullOrEmpty(scene) && !string.Equals(scene, p.SceneName, StringComparison.OrdinalIgnoreCase)) { var sd = p.Scenes.FirstOrDefault(q => string.Equals(q.Name, scene, StringComparison.OrdinalIgnoreCase)); if (sd != null) { srcObjs = sd.Scene; srcSys = sd.Systems; SceneName = sd.Name; } }
        Objs = JsonSerializer.Deserialize<List<SObj>>(JsonSerializer.Serialize(srcObjs, CoreJson.Opt), CoreJson.Opt);
        Sys = JsonSerializer.Deserialize<Graph>(JsonSerializer.Serialize(srcSys, CoreJson.Opt), CoreJson.Opt);
        foreach (var o in Objs.ToList()) if (!o.Prefab) Attach(o, o.G);
        Attach(null, Sys); foreach (var sp in Objs.OfType<SoundObj>().Where(q => q.Autoplay && !q.Prefab && !string.IsNullOrEmpty(q.Sound)).ToList()) StartPoint(sp);
        if (insts.Count == 0) Log("There are no modules. Select an object in the list on the left and create a module (right-click on the module field).");
    }
    void Try(Inst i, Action a)
    {
        try { i.S.G["self"] = i.O?.Name ?? ""; a(); }
        catch (Exception e) { var em = e.Message.Replace("\n  ", "  ←  ").Replace("\n", " "); if (i.Err != em) { i.Err = em; Log($"⚠ [{i.Label}] {em}"); ModError?.Invoke(i.O?.Name, i.M.Id, em); } }
    }
    void Attach(SObj o, Graph g)
    {
        var list = g.Mods.Where(m => !m.Corrupt).Select(m => new Inst { M = m, O = o, G = g, S = new PWS() }).ToList();
        PWS.KnownHost ??= new HashSet<string>(HostNames.All);
        foreach (var i in list) { var ii = i; ii.S.Host = (n, a) => Host(ii, n, a); ii.S.Warn = wmsg => Log("△ [" + ii.Label + "] " + wmsg); Try(ii, () => ii.S.Load(ii.M.Script ?? "")); foreach (var lwarn in ii.S.Lint) Log("△ [" + ii.Label + "] " + lwarn); }
        insts.AddRange(list);
        foreach (var i in list) if (!g.Links.Any(l => l.B == i.M.Id && l.Green)) Activate(i);
    }
    void Activate(Inst i)
    {
        if (i.On || i.Stopped) return; i.On = true; Try(i, () => i.S.RunMain());
        foreach (var l in i.G.Links.Where(l => !l.Green && (l.A == i.M.Id || l.B == i.M.Id)).ToList())
        { int id = l.A == i.M.Id ? l.B : l.A; var o = insts.FirstOrDefault(x => x.G == i.G && x.M.Id == id); if (o != null) Activate(o); }
    }
    public void Tick(float step)
    {
        float real = step; step *= TimeScale; dt = step; time += step; if (ShakeT > 0) ShakeT -= real; Touch.W = (int)Math.Max(1, ScreenW); Touch.H = (int)Math.Max(1, ScreenH); Touch.ControlsOn = Android.Enabled && Android.ShowControls;
        if (Halted) { if (step > 1e-5f) Sim.Update(Objs, step); curK.Clear(); Touch.EndFrame(); return; }
        for (int k = 0; k < 50 && pending.Count > 0; k++)
        {
            var ms = pending.ToList(); pending.Clear();
            foreach (var msg in ms) foreach (var i in insts.ToList()) if (i.On && !(i.O?.Asleep ?? false) && (msg.To == null || i.O?.Name == msg.To)) { curMsg = msg; Try(i, () => i.S.Handle(msg.Name)); }
        }
        curMsg = null;
        foreach (var i in insts.ToList()) if (i.On && !(i.O?.Asleep ?? false) && i.S.Has("update")) Try(i, () => i.S.Invoke("update", (double)step));
        if (step > 1e-5f) Physics(step);   // time_scale(0) freezes physics
        CamFollow(real); if (step > 1e-5f) Sim.Update(Objs, step); Children(); UpdateAudio(step);
        foreach (var kv in curK) prevK[kv.Key] = kv.Value; curK.Clear(); MouseDx = MouseDy = Wheel = 0; Touch.EndFrame();
    }
    // hitboxes: per-axis overlap threshold, so touching the floor does not push the object sideways
    static bool Ov(SObj a, SObj b, float mx = 0, float my = 0) { var x = a.HitRect(); var y = b.HitRect(); return x.Left < y.Right + mx && x.Right > y.Left - mx && x.Top < y.Bottom + my && x.Bottom > y.Top - my; }
    void Physics(float step)
    {
        foreach (var o in Objs.ToList()) if (o.Body == BodyType.Dynamic && !o.Prefab && o.Noclip) { o.X += o.Vx * step; o.Y += o.Vy * step; o.Ground = false; }
        solver.Step(Objs, World, step);
        if (hitCool.Count > 400) hitCool.Clear();
        foreach (var h in solver.Hits.ToList()) CollideEvent(h);   // on "collide": other(), hit_x(), hit_y(), hit_nx(), hit_ny(), hit_speed()
        foreach (var o in Objs.ToList())   // hard hit → "on crash:" in the modules of that object (impact() tells how hard)
            if (o.Impact > CrashV && !o.Prefab && time - o.CrashT > 0.25f) { o.CrashT = time; foreach (var i in insts.ToList()) if (i.On && i.O == o) Try(i, () => i.S.Handle("crash")); }
    }
    void CollideEvent(HitEv h)
    {
        if (h.Speed < collideV || h.A.Prefab || h.B.Prefab) return;
        string key = h.A.Name + "|" + h.B.Name; if (hitCool.TryGetValue(key, out var t0) && time - t0 < 0.12f) return; hitCool[key] = time;
        void fire(SObj me, SObj other, float nx, float ny)   // the normal points from the other object to me (the direction the hit pushes me)
        {
            foreach (var i in insts.ToList()) if (i.On && i.O == me && i.S.HasHandler("collide")) { hitOther = other.Name; hitX = h.X; hitY = h.Y; hitNx = nx; hitNy = ny; hitSp = h.Speed; Try(i, () => i.S.Handle("collide")); }
        }
        fire(h.A, h.B, -h.Nx, -h.Ny); fire(h.B, h.A, h.Nx, h.Ny);
    }
    // ── composite objects and geometry helpers ──
    List<SObj> Parts(SObj root)
    {
        var res = new List<SObj>(); var q = new Queue<SObj>(); q.Enqueue(root); int guard = 0;
        while (q.Count > 0 && guard++ < 500) { var c = q.Dequeue(); foreach (var k in Objs.Where(x => x.Parent == c.Name && x != c).ToList()) if (!res.Contains(k) && k != root) { res.Add(k); q.Enqueue(k); } }
        return res;
    }
    SObj RootObj(SObj o) { var q = o; for (int i = 0; i < 24 && q != null && !string.IsNullOrEmpty(q.Parent); i++) { var pn = q.Parent; var up = Objs.FirstOrDefault(y => y.Name == pn); if (up == null || up == q) break; q = up; } return q; }
    static bool BodyOk(SObj o) => o is not LightObj && o is not CamObj && o is not ParticleObj && o is not SoundObj && !o.Prefab;
    void Kid(SObj o)   // makes sure the part's offset (in the parent's frame) is known
    {
        if (kidOff.ContainsKey(o)) return; var pa = Objs.FirstOrDefault(x => x.Name == o.Parent); if (pa == null) { kidOff[o] = (0, 0); kidRot[o] = 0; return; }
        float pr = pa.Rotation * (float)Math.PI / 180f, c = (float)Math.Cos(pr), s = (float)Math.Sin(pr), wx = o.X - pa.X, wy = o.Y - pa.Y; kidOff[o] = (c * wx + s * wy, -s * wx + c * wy); kidRot[o] = o.Rotation - pa.Rotation;
    }
    static void Box(SObj o, out float cx, out float cy, out float hw, out float hh, out float c, out float s)
    {
        float w = o.HitW > 0 ? o.HitW : o.W, h = o.HitH > 0 ? o.HitH : o.H, r = o.Rotation * (float)Math.PI / 180f; c = (float)Math.Cos(r); s = (float)Math.Sin(r);
        cx = o.X + (c * o.HitOX - s * o.HitOY); cy = o.Y + (s * o.HitOX + c * o.HitOY); hw = w / 2; hh = h / 2;
    }
    static bool PointIn(SObj o, float px, float py)
    {
        Box(o, out var cx, out var cy, out var hw, out var hh, out var c, out var s); float dx = px - cx, dy = py - cy, lx = c * dx + s * dy, ly = -s * dx + c * dy;
        return o.Kind == "Круг" ? lx * lx + ly * ly <= hw * hw : Math.Abs(lx) <= hw && Math.Abs(ly) <= hh;
    }
    static float RayHit(SObj o, float x1, float y1, float x2, float y2)   // segment against a (rotated) box or circle: 0..1, or -1 if there is no hit
    {
        Box(o, out var cx, out var cy, out var hw, out var hh, out var c, out var s);
        float ax = c * (x1 - cx) + s * (y1 - cy), ay = -s * (x1 - cx) + c * (y1 - cy), bx = c * (x2 - cx) + s * (y2 - cy), by = -s * (x2 - cx) + c * (y2 - cy), dx = bx - ax, dy = by - ay;
        if (o.Kind == "Круг")
        {
            float qa = dx * dx + dy * dy, qb = 2 * (ax * dx + ay * dy), qc = ax * ax + ay * ay - hw * hw; if (qc <= 0) return 0; if (qa < 1e-9f) return -1;
            float disc = qb * qb - 4 * qa * qc; if (disc < 0) return -1; float u = (-qb - (float)Math.Sqrt(disc)) / (2 * qa); return u >= 0 && u <= 1 ? u : -1;
        }
        float t0 = 0, t1 = 1;
        for (int k = 0; k < 2; k++)
        {
            float pp = k == 0 ? ax : ay, dd = k == 0 ? dx : dy, hh2 = k == 0 ? hw : hh;
            if (Math.Abs(dd) < 1e-9f) { if (Math.Abs(pp) > hh2) return -1; }
            else { float u1 = (-hh2 - pp) / dd, u2 = (hh2 - pp) / dd; if (u1 > u2) (u1, u2) = (u2, u1); t0 = Math.Max(t0, u1); t1 = Math.Min(t1, u2); if (t0 > t1) return -1; }
        }
        return t0;
    }
    readonly Dictionary<SObj, (float x, float y)> kidOff = new(); readonly Dictionary<SObj, float> kidRot = new();
    void Children()   // parts of a composite object move and turn together with the parent
    {
        foreach (var o in Objs)
        {
            if (string.IsNullOrEmpty(o.Parent)) continue; var pa = Objs.FirstOrDefault(x => x.Name == o.Parent); if (pa == null || pa == o) continue;
            float pr = pa.Rotation * (float)Math.PI / 180f, c = (float)Math.Cos(pr), s = (float)Math.Sin(pr);
            if (!kidOff.TryGetValue(o, out var off)) { float wx = o.X - pa.X, wy = o.Y - pa.Y; kidOff[o] = off = (c * wx + s * wy, -s * wx + c * wy); kidRot[o] = o.Rotation - pa.Rotation; }   // offset is kept in the parent's own frame
            o.X = pa.X + c * off.x - s * off.y; o.Y = pa.Y + s * off.x + c * off.y; o.Rotation = pa.Rotation + kidRot[o];
        }
    }
    void CamFollow(float step)
    {
        foreach (var c in Objs.OfType<CamObj>()) { if (string.IsNullOrEmpty(c.Follow)) continue; var t = Objs.FirstOrDefault(o => o.Name == c.Follow); if (t == null) continue; float k = c.Smooth <= 0 ? 1 : Math.Min(1, step * 10 * (1 - Math.Min(0.95f, c.Smooth))); c.X += (t.X - c.X) * k; c.Y += (t.Y - c.Y) * k; }
    }
    static readonly Dictionary<string, string> alias = new() { ["color"] = "Col", ["physics"] = "PhysicsOn", ["drag"] = "LinearDrag", ["spin"] = "Av" };
    static PropertyInfo Prop(SObj o, string n) { if (alias.TryGetValue(n.ToLower(), out var an)) n = an; return o.GetType().GetProperty(n, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase); }
    void SetProp(SObj o, string n, object v)
    {
        switch (n.ToLower()) { case "vx": o.Vx = (float)PWS.D(v); return; case "vy": o.Vy = (float)PWS.D(v); return; case "av": case "spin": o.Av = (float)PWS.D(v); return; }   // velocities are fields, not properties
        var pi = Prop(o, n); if (pi == null || !pi.CanWrite) throw new Exception(Txt.F("No property \"{0}\" on object \"{1}\"", n, o.Name));
        pi.SetValue(o, pi.PropertyType == typeof(float) ? (float)PWS.D(v) : pi.PropertyType == typeof(bool) ? PWS.Tr(v) : pi.PropertyType == typeof(string) ? PWS.Str(v) : pi.PropertyType.IsEnum ? Enum.Parse(pi.PropertyType, PWS.Str(v), true) : v);
    }
    object GetProp(SObj o, string n) { switch (n.ToLower()) { case "vx": return (double)o.Vx; case "vy": return (double)o.Vy; case "av": case "spin": return (double)o.Av; } var v = Prop(o, n)?.GetValue(o); return v is float f ? (double)f : v is Enum ? v.ToString() : v; }
    /// <summary>how a keyboard key is read on this platform (the Windows editor and player set it; a phone uses the on-screen stick and buttons)</summary>
    public static Func<string, bool> KeyProbe = _ => false;
    /// <summary>creates the sound engine of the platform (the default plays nothing)</summary>
    public static Func<IAudioEngine> AudioFactory = () => new NullAudioEngine();
    public Func<float> MasterVolume = () => 1f;
    bool Down(string n)
    {
        if (InputBlocked) return false;
        if (Android.Enabled && Touch.KeyDown(n, Android) == true) return true;   // on-screen stick / buttons / a finger (the real keyboard still works too)
        return KeyProbe(n);
    }
    static bool SegHitsRect(float x0, float y0, float x1, float y1, SObj o)
    {
        double an = -o.Rotation * Math.PI / 180, c = Math.Cos(an), sn = Math.Sin(an); float ax = x0 - o.X, ay = y0 - o.Y, bx = x1 - o.X, by = y1 - o.Y;
        float lx0 = (float)(ax * c - ay * sn), ly0 = (float)(ax * sn + ay * c), lx1 = (float)(bx * c - by * sn), ly1 = (float)(bx * sn + by * c);
        float hw = o.W / 2, hh = o.H / 2, t0 = 0, t1 = 1, dx = lx1 - lx0, dy = ly1 - ly0;
        bool Clip(float pp, float qq) { if (pp == 0) return qq >= 0; float r = qq / pp; if (pp < 0) { if (r > t1) return false; if (r > t0) t0 = r; } else { if (r < t0) return false; if (r < t1) t1 = r; } return true; }
        return Clip(-dx, lx0 + hw) && Clip(dx, hw - lx0) && Clip(-dy, ly0 + hh) && Clip(dy, hh - ly0);
    }
    bool InLight(SObj t)   // is the object inside the light area (radius + shadows cast by obstacles)
    {
        foreach (var l in Objs.OfType<LightObj>().Where(q => !q.Prefab && q.Visible && q.Intensity > 0.01f))
        {
            float dx = t.X - l.X, dy = t.Y - l.Y; if (dx * dx + dy * dy > l.Radius * l.Radius) continue;
            if (!P.Shadows || !l.Shadows) return true; bool blocked = false;
            foreach (var o in Objs) { if (o == t || o is LightObj || o.Kind != "Квадрат" || !o.Solid || o.Prefab) continue; if (SegHitsRect(l.X, l.Y, t.X, t.Y, o)) { blocked = true; break; } }
            if (!blocked) return true;
        }
        return false;
    }
    public void Sync(SObj src)   // changes made in the editor reach the running debug session immediately
    {
        if (src == null) return; var o = Objs.FirstOrDefault(x => x.Name == src.Name); if (o == null || o.GetType() != src.GetType()) return;
        foreach (var pi in src.GetType().GetProperties()) if (pi.CanRead && pi.CanWrite && pi.Name != "G" && pi.Name != "Name" && pi.Name != "Color" && pi.Name != "Background" && pi.Name != "EndColor") pi.SetValue(o, pi.GetValue(src));
    }
    public void Dispose() { audio?.Dispose(); audio = null; }
    string SoundPath(string name) { var a = Path.Combine(Dir ?? "", "Sounds", name); if (File.Exists(a)) return a; var b = Path.Combine(Dir ?? "", name); return File.Exists(b) ? b : a; }
    void StartPoint(SoundObj sp)
    {
        var v = A.Play(SoundPath(sp.Sound), sp.Loop); if (v == null) { Log(Txt.F("Sound of point \"{0}\" not found: {1}", sp.Name, sp.Sound)); return; }
        v.Emitter = sp; v.Spatial = true; v.IsPoint = true; v.Radius = sp.Radius; v.Volume = sp.Volume; v.Echo = sp.Echo; v.EchoDelay = sp.EchoDelay; v.EchoFb = sp.EchoFeedback;
    }
    (float x, float y) Listener() { var pl = Objs.FirstOrDefault(o => o.Tag == "player" && !o.Prefab); if (pl != null) return (pl.X, pl.Y); var cam = Objs.OfType<CamObj>().FirstOrDefault(); return cam != null ? (cam.X, cam.Y) : (0f, 0f); }
    void UpdateAudio(float step)   // spatial sound: distance, panning, walls (conductivity), muffling
    {
        if (audio == null) return; soundT += step; if (soundT < 0.05f) return; soundT = 0; audio.Master = MasterVolume();
        var (lx, ly) = Listener(); var occ = Objs.Where(o => !o.Prefab && o.Kind == "Квадрат" && o.SoundCond < 99.5f).ToList();
        foreach (var v in audio.Active())
        {
            if (v.IsPoint && v.Emitter is SoundObj sp) { v.Echo = sp.Echo; v.EchoDelay = sp.EchoDelay; v.EchoFb = Math.Clamp(sp.EchoFeedback, 0f, 0.9f); v.Volume = sp.Volume; v.Radius = sp.Radius; }
            float m = audio.Master * v.Volume;
            if (!v.Spatial || v.Emitter == null) { v.TGain = m; v.TPan = 0; v.TCut = 18000f; continue; }
            float dx = v.Emitter.X - lx, dy = v.Emitter.Y - ly, d = (float)Math.Sqrt(dx * dx + dy * dy), rad = Math.Max(1f, v.Radius);
            if (d >= rad) { v.TGain = 0; continue; }
            float att = 1 - d / rad; att *= att; var (open, tm) = Occlusion(v.Emitter.X, v.Emitter.Y, lx, ly, v.Emitter, occ); float blocked = 1 - open;
            v.TGain = m * att * (open + blocked * tm); v.TPan = Math.Clamp(dx / rad * 2f, -1f, 1f); v.TCut = 18000f * (float)Math.Pow(450f / 18000f, blocked * (1f - 0.5f * tm));
        }
    }
    static float SegLen(float x0, float y0, float x1, float y1, SObj o)   // length of a segment inside a (rotated) rectangle
    {
        double an = -o.Rotation * Math.PI / 180, c = Math.Cos(an), sn = Math.Sin(an); float ax = x0 - o.X, ay = y0 - o.Y, bx = x1 - o.X, by = y1 - o.Y;
        float lx0 = (float)(ax * c - ay * sn), ly0 = (float)(ax * sn + ay * c), lx1 = (float)(bx * c - by * sn), ly1 = (float)(bx * sn + by * c);
        float hw = o.W / 2, hh = o.H / 2, t0 = 0, t1 = 1, dx = lx1 - lx0, dy = ly1 - ly0;
        bool Clip(float pp, float qq) { if (pp == 0) return qq >= 0; float r = qq / pp; if (pp < 0) { if (r > t1) return false; if (r > t0) t0 = r; } else { if (r < t0) return false; if (r < t1) t1 = r; } return true; }
        if (!(Clip(-dx, lx0 + hw) && Clip(dx, hw - lx0) && Clip(-dy, ly0 + hh) && Clip(dy, hh - ly0))) return 0;
        return Math.Max(0, t1 - t0) * (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
    }
    // A bundle of 5 rays from the source to the listener: gaps let sound through cleanly, walls dampen it by thickness and conductivity (exponential), what is left is a muffled sound
    static (float open, float tm) Occlusion(float ex, float ey, float lx, float ly, SObj emitter, List<SObj> occ)
    {
        if (occ.Count == 0) return (1f, 1f);
        float dx = lx - ex, dy = ly - ey, len = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy)), nx = -dy / len, ny = dx / len, sum = 0; const int K = 5; int openN = 0, blk = 0;
        for (int k = 0; k < K; k++)
        {
            float off = (k - (K - 1) / 2f) * 20f, x0 = ex + nx * off, y0 = ey + ny * off, x1 = lx + nx * off, y1 = ly + ny * off, tr = 1f;
            foreach (var o in occ) { if (o == emitter) continue; float ln = SegLen(x0, y0, x1, y1, o); if (ln > 0) tr *= (float)Math.Exp(Math.Log(Math.Max(o.SoundCond / 100f, 0.0005f)) * ln / 40f); }
            if (tr > 0.97f) openN++; else { blk++; sum += tr; }
        }
        return (openN / (float)K, blk > 0 ? sum / blk : 1f);
    }
    static object ParamOf(Inst i, string key)   // parameter of this module instance (Params: "name=value" per line)
    {
        foreach (var ln in (i.M.Params ?? "").Split('\n'))
        {
            var kv = ln.Trim().Split('=', 2); if (kv.Length != 2 || kv[0].Trim() != key) continue; var v = kv[1].Trim();
            if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d)) return d;
            if (v.Equals("true", StringComparison.OrdinalIgnoreCase)) return true; if (v.Equals("false", StringComparison.OrdinalIgnoreCase)) return false; return v;
        }
        return null;
    }
    void Kill(SObj o, int depth = 0) { if (depth < 20) foreach (var k in Objs.Where(x => x.Parent == o.Name && x != o).ToList()) Kill(k, depth + 1); Objs.Remove(o); insts.RemoveAll(x => x.O == o); kidOff.Remove(o); kidRot.Remove(o); audio?.Stop(v => v.Emitter == o); }
    object Host(Inst i, string n, object[] a)
    {
        string S(int k) => PWS.Str(a[k]); double N(int k) => PWS.D(a[k]); SObj Find(string nm) { var fo = Objs.FirstOrDefault(o => o.Name == nm); if (fo == null) NoObj(nm); return fo; }
        SObj Me() => i.O ?? throw new Exception(Txt.T("Engine Systems has no \"self\" — specify an object name: ") + n + Txt.T("(\"Name\", ...)"));
        switch (n)
        {
            case "print": Log($"[{i.Label}] " + string.Join(" ", a.Select(PWS.Str))); return null;
            case "move": { var o = a.Length == 2 ? Me() : Find(S(0)); int b = a.Length == 2 ? 0 : 1; if (o != null) { o.X += (float)N(b); o.Y += (float)N(b + 1); } return null; }
            case "set":
            {
                var o = a.Length == 2 ? Me() : Find(S(0)); int b = a.Length == 2 ? 0 : 1;
                if (o != null) { var pn = S(b).ToLower(); if (pn == "active") o.Asleep = !PWS.Tr(a[b + 1]); else { SetProp(o, S(b), a[b + 1]); if (pn == "parent") { kidOff.Remove(o); kidRot.Remove(o); } } }   // active=False puts an object to sleep (no modules, no physics)
                return null;
            }
            case "get": { var o = a.Length == 1 ? Me() : Find(S(0)); if (o == null) return null; var gn = S(a.Length == 1 ? 0 : 1); return gn.ToLower() == "active" ? !o.Asleep : GetProp(o, gn); }
            case "setv": { var o = a.Length == 2 ? Me() : Find(S(0)); int b = a.Length == 2 ? 0 : 1; if (o != null) (o.Vars ??= new())[S(b)] = a[b + 1]; return null; }   // your own values on an object
            case "getv": { var o = a.Length == 1 ? Me() : Find(S(0)); string vk = S(a.Length == 1 ? 0 : 1); if (o?.Vars != null && o.Vars.TryGetValue(vk, out var vv)) return vv; return a.Length > 2 ? a[2] : null; }
            case "key": return Down(S(0));
            case "pressed": { var c = Down(S(0)); curK[S(0)] = c; return c && !(prevK.TryGetValue(S(0), out var pv) && pv); }
            case "move_keys": { var o = Me(); float v = (float)N(0); float dx = (Down("Right") || Down("D") ? 1 : 0) - (Down("Left") || Down("A") ? 1 : 0), dy = (Down("Down") || Down("S") ? 1 : 0) - (Down("Up") || Down("W") ? 1 : 0); if (o.Body == BodyType.Dynamic) { o.Vx = dx * v; o.Vy = dy * v; } else { o.X += dx * v * dt; o.Y += dy * v * dt; } return null; }
            case "walk": { var o = Me(); float v = (float)N(0); float dx = (Down("Right") || Down("D") ? 1 : 0) - (Down("Left") || Down("A") ? 1 : 0); if (o.Body == BodyType.Dynamic) o.Vx = dx * v; else o.X += dx * v * dt; return null; }
            case "jump": { var o = Me(); if (o.Ground) { var gd = PhysicsSolver.GravDirXY(World); float f = (float)N(0), vp = o.Vx * gd.X + o.Vy * gd.Y; o.Vx -= gd.X * (vp + f); o.Vy -= gd.Y * (vp + f); o.Ground = false; } return null; }
            case "on_ground": return Me().Ground;
            case "touching": { var me = Me(); return Objs.Any(o => o != me && !o.Prefab && (o.Name == S(0) || o.Tag == S(0)) && Ov(me, o, 8, 8)); }
            case "collide": { var x = Find(S(0)); var y = Find(S(1)); return x != null && y != null && Ov(x, y); }
            case "follow": { var me = Me(); var t = Find(S(0)); if (t != null) { float dx = t.X - me.X, dy = t.Y - me.Y, d = (float)Math.Sqrt(dx * dx + dy * dy), stp = Math.Min(d, (float)N(1) * dt); if (d > 0.01f) { me.X += dx / d * stp; me.Y += dy / d * stp; } } return null; }
            case "spawn": { var o = ObjOps.MakeObj(S(0), (float)N(1), (float)N(2), Objs); if (a.Length > 3) o.Name = S(3); Objs.Add(o); return o.Name; }
            case "clone":   // clone(name, x, y [, rotation [, "param=value\nparam2=value2"]]) → new name. The modules of the copy have already run their start code when clone() returns.
            {
                var src = Find(S(0)); if (src is CamObj) return null; if (src == null) throw new Exception(Txt.F("No object \"{0}\" to clone", S(0)));
                var res = ObjOps.CloneGroup(Objs, src, (float)N(1) - src.X, (float)N(2) - src.Y, false, false); var rt = res[0];
                if (a.Length > 3 && a[3] != null)   // turn the whole copy around its root
                {
                    float da = (float)N(3) - src.Rotation, rr = da * (float)Math.PI / 180f, cc = (float)Math.Cos(rr), ss = (float)Math.Sin(rr);
                    foreach (var m in res) { if (m != rt) { float rx = m.X - rt.X, ry = m.Y - rt.Y; m.X = rt.X + cc * rx - ss * ry; m.Y = rt.Y + ss * rx + cc * ry; } m.Rotation += da; }
                }
                if (a.Length > 4 && a[4] != null) foreach (var m in rt.G.Mods) m.Params = (string.IsNullOrEmpty(m.Params) ? "" : m.Params + "\n") + S(4);
                foreach (var c in res) Objs.Add(c); foreach (var c in res) Attach(c, c.G); return rt.Name;
            }
            case "destroy": { var o = Find(S(0)); if (o != null && o is not CamObj) Kill(o); return null; }
            case "destroy_self": { var o = Me(); if (o is not CamObj) Kill(o); return null; }
            case "signal": WarnOld(i, "signal() is the same as send(): use send(\"name\")"); goto case "send";   // old name of send(), kept so that old games still run
            case "send": pending.Add(new Msg { Name = S(0), Value = a.Length > 1 ? a[1] : null, From = i.O?.Name ?? "Systems" }); return null;
            case "send_to": pending.Add(new Msg { To = S(0), Name = S(1), Value = a.Length > 2 ? a[2] : null, From = i.O?.Name ?? "Systems" }); return null;
            case "msg_value": return curMsg?.Value; case "msg_from": return curMsg?.From ?? "";
            case "other": return hitOther; case "hit_x": return (double)hitX; case "hit_y": return (double)hitY; case "hit_nx": return (double)hitNx; case "hit_ny": return (double)hitNy; case "hit_speed": return (double)hitSp;
            case "collide_threshold": collideV = (float)N(0); return null;
            case "time_scale": TimeScale = (float)Math.Clamp(N(0), 0, 4); return null;
            case "restart_game": RestartReq = true; RestartKeep = a.Length > 0 && PWS.Tr(a[0]); return null;
            case "load_scene":   // load_scene("Name"[, keep_data]) — switch to another scene of the project
            {
                var nm = S(0); string real = string.Equals(nm, P.SceneName, StringComparison.OrdinalIgnoreCase) ? P.SceneName : P.Scenes.FirstOrDefault(q => string.Equals(q.Name, nm, StringComparison.OrdinalIgnoreCase))?.Name;
                if (real == null) throw new Exception(Txt.F("No scene \"{0}\"", nm)); SceneReq = real; SceneKeep = a.Length > 1 && PWS.Tr(a[1]); return null;
            }
            case "scene": return SceneName;   // name of the scene that is running
            case "scenes": return P.Scenes.Select(q => (object)q.Name).Prepend(P.SceneName).ToList();
            case "Transfer.Module":   // the green wire only works through this call: the name must be a module this module is connected to
            {
                string target = S(0); var lk = i.G.Links.FirstOrDefault(q => q.Green && q.A == i.M.Id && i.G.Mods.Any(x => x.Id == q.B && x.Name == target));
                if (lk == null) { Log(Txt.F("⚠ [{0}] Transfer.Module(\"{1}\"): this module is not connected to a module named \"{1}\" by a green wire", i.Label, target)); return null; }
                var tm = insts.FirstOrDefault(x => x.G == i.G && x.M.Id == lk.B); if (tm != null) { LinkFired?.Invoke(i.O?.Name, lk.A, lk.B); Activate(tm); } return null;
            }
            case "next": Log(Txt.T("⚠ next() no longer starts modules: write Transfer.Module(\"Name\") at the end of the code (the module must be connected by a green wire)")); return null;
            case "objects": return Objs.Where(o => !o.Prefab && (o.Tag == S(0) || o.Name == S(0))).Select(o => (object)o.Name).ToList();
            case "count": return (double)Objs.Count(o => !o.Prefab && (o.Tag == S(0) || o.Name == S(0)));
            case "burst":   // burst(name, count [, x, y [, "#RRGGBB"]]) — without moving the emitter
            {
                if (Find(S(0)) is ParticleObj pe)
                {
                    float ox = pe.X, oy = pe.Y; var oc = pe.Color; if (a.Length > 3) { pe.X = (float)N(2); pe.Y = (float)N(3); } if (a.Length > 4) { try { pe.Color = ColorTranslator.FromHtml(S(4)); } catch { } }
                    Sim.Burst(pe, (int)N(1)); pe.X = ox; pe.Y = oy; pe.Color = oc;
                }
                return null;
            }
            case "timer": { var k = i.Label + ":" + (a.Length > 1 ? S(1) : ""); if (!timers.ContainsKey(k)) { timers[k] = time; return false; } if (time - timers[k] >= N(0)) { timers[k] = time; return true; } return false; }
            case "ambient": Darkness = (float)Math.Clamp(N(0), 0, 1); return null;
            case "bloom": BloomStrength = (float)Math.Clamp(N(0), 0, 2); return null;
            case "filter": Filter = Enum.TryParse<ColorFilter>(S(0), true, out var ff) ? ff : ColorFilter.None; return null;
            case "teleport": { var o = a.Length == 2 ? Me() : Find(S(0)); int b = a.Length == 2 ? 0 : 1; if (o != null) { o.X = (float)N(b); o.Y = (float)N(b + 1); o.Vx = o.Vy = 0; } return null; }
            case "hide": { var o = a.Length == 0 ? Me() : Find(S(0)); if (o != null) o.Visible = false; return null; }
            case "show": { var o = a.Length == 0 ? Me() : Find(S(0)); if (o != null) o.Visible = true; return null; }
            case "stop_all": Halted = true; return null;
            case "stop_module": case "start_module":
                {
                    var owner = a.Length > 1 ? Find(S(0)) : i.O; string mn = S(a.Length - 1); bool stop = n == "stop_module"; bool found = false;
                    foreach (var xi in insts.Where(q => q.O == owner && q.M.Name == mn).ToList()) { found = true; if (stop) { xi.On = false; xi.Stopped = true; } else { xi.Stopped = false; Activate(xi); } }
                    if (!found) throw new Exception(Txt.F("No module \"{0}\"", mn)); return null;
                }
            case "in_light": { var t = a.Length == 0 ? Me() : Find(S(0)); return t != null && InLight(t); }
            case "set_velocity": { var o = Me(); o.Vx = (float)N(0); o.Vy = (float)N(1); return null; }
            case "add_impulse": { var o = Me(); o.Vx += (float)N(0); o.Vy += (float)N(1); return null; }
            case "noclip": { var o = Me(); o.Noclip = PWS.Tr(a[0]); if (o.Noclip) { o.Vx = 0; o.Vy = 0; } return null; }
            case "spin": { Me().Av = (float)N(0); return null; }
            case "velocity_x": return (double)Me().Vx; case "velocity_y": return (double)Me().Vy;
            case "gravity_mode": World.Mode = S(0).ToLower() switch { "zero" or "zerogravity" => GravityMode.ZeroGravity, "reverse" => GravityMode.Reverse, "custom" => GravityMode.Custom, _ => GravityMode.Normal }; return null;
            case "gravity": World.Mode = GravityMode.Custom; World.DirX = (float)N(0); World.DirY = (float)N(1); if (a.Length > 2) World.Strength = (float)N(2); return null;
            case "gravity_strength": World.Strength = (float)N(0); return null;
            case "physics": World.Enabled = PWS.Tr(a[0]); return null;
            case "fog": Fog.Density = (float)Math.Clamp(N(0), 0, 1); Fog.Enabled = Fog.Density > 0.01f; return null;
            case "fog_color": Fog.Col = S(0); return null;
            case "param": { var pv = ParamOf(i, S(0)); return pv ?? (a.Length > 1 ? a[1] : null); }
            case "play_sound":
                {
                    string f = a.Length > 0 ? S(0) : (i.O as SoundObj)?.Sound; if (string.IsNullOrEmpty(f)) throw new Exception(Txt.T("Specify a file: play_sound(\"name.wav\")"));
                    if (i.O is SoundObj spo && a.Length == 0) { audio?.Stop(q => q.Emitter == spo); StartPoint(spo); return null; }
                    var v2 = A.Play(SoundPath(f), a.Length > 1 && PWS.Tr(a[1])); if (v2 == null) { Log(Txt.F("Sound not found or unsupported: {0}", f)); return null; }
                    v2.Emitter = i.O; v2.Spatial = i.O != null; v2.Volume = a.Length > 2 ? (float)N(2) : 1f; v2.Radius = a.Length > 3 ? (float)N(3) : 900f; if (a.Length > 4) v2.Id = S(4); return null;
                }
            case "stop_sound": { string f = a.Length > 0 ? S(0) : null; A.Stop(q => f == null ? q.Emitter == i.O : q.File.EndsWith(f, StringComparison.OrdinalIgnoreCase)); return null; }
            case "sound_volume": { foreach (var q in A.Active()) if (q.Emitter == i.O) q.Volume = (float)N(0); return null; }
            case "mouse_x": return (double)Mouse().X; case "mouse_y": return (double)Mouse().Y; case "time": return (double)time;
            case "gset": Globals[S(0)] = a[1]; return null;
            case "gget": return Globals.TryGetValue(S(0), out var gvv) ? gvv : (a.Length > 1 ? a[1] : null);
            case "hud_text": { var h = HudGet(S(0)); h.Kind = "text"; h.Text = PWS.Str(a[1]); h.X = (float)N(2); h.Y = (float)N(3); if (a.Length > 4) h.Size = (float)N(4); if (a.Length > 5) h.Col = S(5); return null; }
            case "hud_rect": { var h = HudGet(S(0)); h.Kind = "rect"; h.X = (float)N(1); h.Y = (float)N(2); h.W = (float)N(3); h.H = (float)N(4); if (a.Length > 5) h.Col = S(5); return null; }
            case "hud_image": { var h = HudGet(S(0)); h.Kind = "image"; h.File = S(1); h.X = (float)N(2); h.Y = (float)N(3); h.W = (float)N(4); h.H = (float)N(5); return null; }
            case "hud_button": { var h = HudGet(S(0)); h.Kind = "button"; h.Text = S(1); h.X = (float)N(2); h.Y = (float)N(3); h.W = (float)N(4); h.H = (float)N(5); h.Msg = S(6); if (a.Length > 7) h.Col = S(7); return null; }
            case "hud_align": HudGet(S(0)).Align = S(1).ToLower(); return null;
            case "hud_visible": { var h = Hud.FirstOrDefault(q => q.Id == S(0)); if (h != null) h.Visible = PWS.Tr(a[1]); return null; }
            case "text_width": return (double)TextWidth(S(0), a.Length > 1 ? (float)N(1) : 16f);
            case "hud_bar": { var h = HudGet(S(0)); h.Kind = "bar"; h.Val = (float)N(1); h.Max = (float)N(2); h.X = (float)N(3); h.Y = (float)N(4); h.W = (float)N(5); h.H = (float)N(6); if (a.Length > 7) h.Col = S(7); return null; }
            case "hud_remove": Hud.RemoveAll(q => q.Id == S(0)); return null;
            case "hud_clear": Hud.Clear(); MiniOn = false; return null;
            case "minimap": MiniOn = true; MiniX = (float)N(0); MiniY = (float)N(1); MiniSize = (float)N(2); MiniRange = (float)N(3); return null;
            case "minimap_off": MiniOn = false; return null;
            case "impact": { var io = a.Length == 0 ? Me() : Find(S(0)); return io == null ? 0.0 : (double)io.Impact; }
            case "crash_threshold": CrashV = (float)N(0); return null;
            case "speed": { var so = a.Length == 0 ? Me() : Find(S(0)); return so == null ? 0.0 : Math.Sqrt(so.Vx * so.Vx + so.Vy * so.Vy); }
            case "distance": { var me = Me(); var t = Find(S(0)); return t == null ? 1e9 : Math.Sqrt((t.X - me.X) * (t.X - me.X) + (t.Y - me.Y) * (t.Y - me.Y)); }
            case "angle_to": { var me = Me(); var t = Find(S(0)); return t == null ? 0.0 : Math.Atan2(t.Y - me.Y, t.X - me.X) * 180 / Math.PI; }
            case "detach":   // a part breaks off its parent and flies away as a free object
            {
                var o = a.Length == 0 ? Me() : Find(S(0)); if (o == null || string.IsNullOrEmpty(o.Parent)) return null;
                var pa = Objs.FirstOrDefault(x => x.Name == o.Parent); o.Parent = ""; kidOff.Remove(o); kidRot.Remove(o); o.Body = BodyType.Dynamic; o.Collisions = true;
                float ang = (float)(Random.Shared.NextDouble() * Math.PI * 2), sp = 120 + (float)Random.Shared.NextDouble() * 160;
                o.Vx = (pa?.Vx ?? 0) + (float)Math.Cos(ang) * sp; o.Vy = (pa?.Vy ?? 0) + (float)Math.Sin(ang) * sp; o.Av = (pa?.Av ?? 0) + (float)(Random.Shared.NextDouble() - 0.5) * 10; return null;
            }
            case "drive":   // arcade car: drive(gas -1..1, steer -1..1 [, maxSpeed, accel, turnDegPerSec, grip, handbrake 0..1])
            {
                var o = Me(); float gas = (float)Math.Clamp(N(0), -1, 1), steer = (float)Math.Clamp(N(1), -1, 1);
                float maxV = a.Length > 2 ? (float)N(2) : 520f, acc = a.Length > 3 ? (float)N(3) : 900f, turn = (a.Length > 4 ? (float)N(4) : 150f) * (float)Math.PI / 180f, grip = a.Length > 5 ? (float)N(5) : 8f, hb = a.Length > 6 ? (float)Math.Clamp(N(6), 0, 1) : 0f;
                float rad = o.Rotation * (float)Math.PI / 180f, fx = (float)Math.Cos(rad), fy = (float)Math.Sin(rad), rx = -fy, ry = fx;
                float vf = o.Vx * fx + o.Vy * fy, vs = o.Vx * rx + o.Vy * ry;
                if (gas != 0) { vf += gas * acc * dt; if (gas * vf < 0) vf += gas * acc * 0.8f * dt; }
                else vf -= Math.Sign(vf) * Math.Min(Math.Abs(vf), 260f * dt);
                if (hb > 0) { vf -= Math.Sign(vf) * Math.Min(Math.Abs(vf), hb * 700f * dt); grip *= 1f - 0.85f * hb; }   // handbrake: slows down and the rear slides
                vf = Math.Clamp(vf, -maxV * 0.5f, maxV); vs *= Math.Max(0f, 1f - grip * dt);
                float sf = Math.Clamp(vf / (maxV * 0.3f), -1f, 1f), av = steer * turn * sf; o.Steer = steer; o.Slip = Math.Abs(vs);
                if (o.Body == BodyType.Dynamic) { o.Av = av; o.Vx = fx * vf + rx * vs; o.Vy = fy * vf + ry * vs; }
                else { o.Rotation += av * 180f / (float)Math.PI * dt; o.X += (fx * vf + rx * vs) * dt; o.Y += (fy * vf + ry * vs) * dt; }
                return null;
            }
            case "camera": return Objs.OfType<CamObj>().FirstOrDefault()?.Name;
            case "screen_w": return (double)ScreenW; case "screen_h": return (double)ScreenH;
            case "world_to_screen_x": case "world_to_screen_y": case "screen_to_world_x": case "screen_to_world_y":
            {
                var cm = Objs.OfType<CamObj>().FirstOrDefault(); float sc = ScreenW / 1280f * Math.Max(0.1f, cm?.Zoom ?? 1f), cx = cm?.X ?? 0, cy = cm?.Y ?? 0;
                return n switch { "world_to_screen_x" => (double)((N(0) - cx) * sc + ScreenW / 2), "world_to_screen_y" => (double)((N(0) - cy) * sc + ScreenH / 2), "screen_to_world_x" => (double)((N(0) - ScreenW / 2) / sc + cx), _ => (double)((N(0) - ScreenH / 2) / sc + cy) };
            }
            case "cam_shake": ShakeP = (float)N(0); ShakeD = ShakeT = Math.Max(0.01f, (float)N(1)); return null;
            case "mouse_sx": return (double)MouseSx; case "mouse_sy": return (double)MouseSy; case "mouse_dx": return (double)MouseDx; case "mouse_dy": return (double)MouseDy; case "mouse_wheel": return (double)Wheel;
            case "vignette": Vignette = (float)Math.Clamp(N(0), 0, 1); return null;
            case "saturation": Saturation = (float)Math.Clamp(N(0), 0, 3); return null;
            case "blur": BlurAmt = (float)Math.Clamp(N(0), 0, 1); return null;
            case "edge_glow": EdgeGlow = (float)Math.Clamp(N(0), 0, 1); if (a.Length > 1) EdgeCol = S(1); return null;
            case "texture_exists": { var tf = S(0); return File.Exists(Path.Combine(Dir, tf)) || File.Exists(Path.Combine(Dir, "Textures", tf)); }
            case "sound_exists": return File.Exists(SoundPath(S(0)));
            case "console_add": ExtraCmds[S(0)] = S(1); return null;   // a console command that sends a message; the text typed after the command arrives as msg_value()
            case "stop_sound_id": { string sid = S(0); A.Stop(q => q.Id == sid); return null; }
            case "slip": { var so = a.Length == 0 ? Me() : Find(S(0)); return so == null ? 0.0 : (double)so.Slip; }
            case "steer_angle": { var so = a.Length == 0 ? Me() : Find(S(0)); return so == null ? 0.0 : (double)so.Steer; }
            case "parts": { var r = a.Length == 0 ? Me() : Find(S(0)); return r == null ? new List<object>() : Parts(r).Select(x => (object)x.Name).ToList(); }
            case "part":   // part("Bumper") / part("Car", "Bumper"): a part by its original name, name + number (clones) or tag
            {
                var r = a.Length > 1 ? Find(S(0)) : Me(); string key = S(a.Length - 1); if (r == null) return null; var ps = Parts(r);
                var f1 = ps.FirstOrDefault(x => x.Name == key) ?? ps.FirstOrDefault(x => x.Name.StartsWith(key) && x.Name.Substring(key.Length).All(char.IsDigit)) ?? ps.FirstOrDefault(x => x.Tag == key); return f1?.Name;
            }
            case "parent": { var o = a.Length == 0 ? Me() : Find(S(0)); return o?.Parent ?? ""; }
            case "root": { var o = a.Length == 0 ? Me() : Find(S(0)); return o == null ? "" : RootObj(o).Name; }
            case "attach": { var ch = a.Length > 1 ? Find(S(0)) : Me(); var pn = S(a.Length - 1); var pa = Find(pn); if (ch == null || pa == null || ch == pa) return null; ch.Parent = pn; kidOff.Remove(ch); kidRot.Remove(ch); return null; }
            case "part_move": { var o = Find(S(0)); if (o == null) return null; Kid(o); var k0 = kidOff[o]; kidOff[o] = (k0.x + (float)N(1), k0.y + (float)N(2)); return null; }
            case "part_set": { var o = Find(S(0)); if (o == null) return null; Kid(o); kidOff[o] = ((float)N(1), (float)N(2)); if (a.Length > 3) kidRot[o] = (float)N(3); return null; }
            case "part_rotate": { var o = Find(S(0)); if (o == null) return null; Kid(o); kidRot[o] += (float)N(1); return null; }
            case "part_get": { var o = Find(S(0)); if (o == null) return 0.0; Kid(o); var pw = S(1).ToLower(); return pw == "x" ? (double)kidOff[o].x : pw == "y" ? (double)kidOff[o].y : (double)kidRot[o]; }
            case "raycast":   // raycast(x1, y1, x2, y2 [, tag]) → name of the first object hit or None; ray_x(), ray_y(), ray_dist() give the hit point
            {
                var me = i.O; float x1 = (float)N(0), y1 = (float)N(1), x2 = (float)N(2), y2 = (float)N(3), best = 2f; string tg = a.Length > 4 ? S(4) : ""; SObj bo = null;
                var skip = me == null ? new HashSet<SObj>() : new HashSet<SObj>(Parts(me)) { me }; var myRoot = me == null ? null : RootObj(me);
                foreach (var o in Objs)
                {
                    if (!BodyOk(o) || skip.Contains(o) || (myRoot != null && RootObj(o) == myRoot) || (tg != "" && o.Tag != tg && o.Name != tg)) continue;
                    float u = RayHit(o, x1, y1, x2, y2); if (u >= 0 && u < best) { best = u; bo = o; }
                }
                float full = (float)Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1)); rayX = best <= 1 ? x1 + (x2 - x1) * best : x2; rayY = best <= 1 ? y1 + (y2 - y1) * best : y2; rayDist = best <= 1 ? best * full : -1; return bo?.Name;
            }
            case "ray_x": return (double)rayX; case "ray_y": return (double)rayY; case "ray_dist": return (double)rayDist;
            case "objects_in_radius": { float qx = (float)N(0), qy = (float)N(1), qr = (float)N(2); string tg = a.Length > 3 ? S(3) : ""; var me = i.O; return Objs.Where(o => BodyOk(o) && o != me && (tg == "" || o.Tag == tg || o.Name == tg) && Math.Sqrt((o.X - qx) * (o.X - qx) + (o.Y - qy) * (o.Y - qy)) <= qr + Math.Max(o.W, o.H) * 0.5f).Select(o => (object)o.Name).ToList(); }
            case "touching_list": { var me = Me(); return Objs.Where(o => o != me && BodyOk(o) && Ov(me, o, 8, 8)).Select(o => (object)o.Name).ToList(); }
            case "point_in": { var o = Find(S(0)); return o != null && PointIn(o, (float)N(1), (float)N(2)); }
            case "object_at": { float qx = (float)N(0), qy = (float)N(1); string tg = a.Length > 2 ? S(2) : ""; var me = i.O; for (int k = Objs.Count - 1; k >= 0; k--) { var o = Objs[k]; if (BodyOk(o) && o != me && (tg == "" || o.Tag == tg || o.Name == tg) && PointIn(o, qx, qy)) return o.Name; } return null; }
            case "nearest": { var me = i.O; string tg = S(0); float qx = a.Length > 2 ? (float)N(1) : (me?.X ?? 0), qy = a.Length > 2 ? (float)N(2) : (me?.Y ?? 0); SObj bo = null; double bd = double.MaxValue; foreach (var o in Objs) { if (!BodyOk(o) || o == me || (o.Tag != tg && o.Name != tg)) continue; double dd = (o.X - qx) * (o.X - qx) + (o.Y - qy) * (o.Y - qy); if (dd < bd) { bd = dd; bo = o; } } return bo?.Name; }
            // ── beta 9: Android (Beta) — touch. Positions are screen pixels; touch_world_x / _y are world positions. y grows downwards (stick_y < 0 = up) ──
            case "is_android": return Android.Enabled;
            case "touch_count": return (double)Touch.Count;
            case "touch_down": return Touch.Point(a.Length > 0 ? (int)N(0) : 0) != null;
            case "touch_pressed": { var tpp = Touch.Point(a.Length > 0 ? (int)N(0) : 0); return tpp != null && tpp.Pressed; }
            case "touch_released": return Touch.ReleasedAny;
            case "touch_x": { var tpx = Touch.Point(a.Length > 0 ? (int)N(0) : 0); return tpx == null ? 0.0 : (double)tpx.X; }
            case "touch_y": { var tpy = Touch.Point(a.Length > 0 ? (int)N(0) : 0); return tpy == null ? 0.0 : (double)tpy.Y; }
            case "touch_world_x": { var tpw = Touch.Point(a.Length > 0 ? (int)N(0) : 0); return tpw == null ? 0.0 : (double)(ToWorldFn?.Invoke(tpw.X, tpw.Y) ?? new PointF(tpw.X, tpw.Y)).X; }
            case "touch_world_y": { var tpv = Touch.Point(a.Length > 0 ? (int)N(0) : 0); return tpv == null ? 0.0 : (double)(ToWorldFn?.Invoke(tpv.X, tpv.Y) ?? new PointF(tpv.X, tpv.Y)).Y; }
            case "tap": return Touch.Tap(out _, out _);
            case "tap_x": { Touch.Tap(out var tax, out _); return (double)tax; }
            case "tap_y": { Touch.Tap(out _, out var tay); return (double)tay; }
            case "swipe": return Touch.Swipe;
            case "pinch": return (double)Touch.Pinch;
            case "stick_x": return (double)Touch.Stick.X;
            case "stick_y": return (double)Touch.Stick.Y;
            case "button": case "button_pressed":
            {
                var bnm = S(0).ToUpperInvariant(); if (bnm != "A" && bnm != "B") throw new Exception(Txt.T("The on-screen button must be \"A\" or \"B\", got ") + "\"" + S(0) + "\"");
                return n == "button" ? Touch.ButtonDown(bnm) : Touch.ButtonPressed(bnm);
            }
            // ── beta 8: PWE Achievements (the ID of an achievement is shown on its card in the "PWE Achievements" section) ──
            case "give_achievement": { var gid = S(0); var ga = P.Ach.Find(gid) ?? throw NoAch(gid); if (!AchStore.Give(P.Name, gid)) return false; PlayAch(ga); AchGiven?.Invoke(ga); return true; }
            case "remove_achievement": { var rid = S(0); if (P.Ach.Find(rid) == null) throw NoAch(rid); return AchStore.Remove(P.Name, rid); }
            case "has_achievement": { var hid = S(0); if (P.Ach.Find(hid) == null) throw NoAch(hid); return AchStore.Get(P.Name).ContainsKey(hid); }
            case "player_achievements": return AchList(true);
            case "all_achievements": return AchList(false);
            // ── beta 6: System Parameters ──
            case "window":   // window("Title") or window("Title", width, height);  window("[[NO_TITLE]]") makes a window without a title
            {
                var wtitle = S(0); if (string.IsNullOrWhiteSpace(wtitle)) throw new Exception(Txt.T("Window title cannot be empty. Use window(\"[[NO_TITLE]]\") for a window without a title"));
                int ww = 0, wh = 0;
                if (a.Length == 2) throw new Exception(Txt.T("window needs both width and height: window(\"Title\", 1280, 720)"));
                if (a.Length > 2) { ww = (int)N(1); wh = (int)N(2); if (ww < 160 || wh < 120 || ww > 7680 || wh > 4320) throw new Exception(Txt.T("Window size must be from 160x120 to 7680x4320, got ") + ww + "x" + wh); }
                if (Android.Enabled) return null;   // the phone screen is always full screen
                WindowReq?.Invoke(wtitle, ww, wh); return null;
            }
            case "window_icon": { var wic = AssetPaths.Resolve(Dir, S(0)); if (!Android.Enabled) IconApply?.Invoke(wic); return null; }   // window_icon("PWE.ICO") — a file from the project's Assets folder
            // ── beta 6: values that survive a restart of the game (%AppData%\PrimeWave\Saves\<project>.json) ──
            case "save_data": { CheckPlain(a[1], 0); var svd = SaveRead(); svd[S(0)] = FromJson(JsonSerializer.SerializeToElement(a[1])); SaveWrite(); return null; }   // save_data("key", value)
            case "load_data": { var svd = SaveRead(); if (!svd.TryGetValue(S(0), out var svv)) return a.Length > 1 ? a[1] : null; return FromJson(JsonSerializer.SerializeToElement(svv)); }   // load_data("key"[, default])
            case "has_data": return SaveRead().ContainsKey(S(0));
            case "delete_data": { var svd = SaveRead(); bool svHad = svd.Remove(S(0)); if (svHad) SaveWrite(); return svHad; }
            case "quit_game": Quit = true; return null;
        }
        { var sgf = PWS.Suggest(n, HostNames.All.Concat(PWS.Builtins)); throw new Exception(Txt.T("Unknown function: ") + n + (sgf != null ? ". " + Txt.T("Did you mean: ") + sgf + "?" : "")); }
    }
}
