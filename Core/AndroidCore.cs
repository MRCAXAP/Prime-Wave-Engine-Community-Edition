using System.Drawing;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
namespace PrimeWave;

// ═════════ Android (Beta): touch input, on-screen controls and the compatibility check — no UI here, so it is tested on its own ═════════

public class AndroidCfg
{
    public bool Enabled;                         // the project is made for Android: test runs use a phone screen and touch input
    public string Orientation = "Landscape";     // Landscape | Portrait
    public bool ShowControls = true;             // on-screen stick and two buttons (they press keys, so keyboard games keep working)
    public string ButtonA = "Space", ButtonB = "E";   // keys pressed by the buttons
    public float ControlsOpacity = 0.35f;
    /// <summary>size of the test window (client area) for the chosen orientation</summary>
    [JsonIgnore] public Size TestSize => Orientation == "Portrait" ? new Size(450, 800) : new Size(1000, 562);
}

/// <summary>one finger</summary>
public class TouchPoint
{
    public int Id; public float X, Y, StartX, StartY; public long StartMs; public string Control;   // Control: "stick", "A", "B" or null (a finger of the game)
    public bool Pressed, Multi;                                                                        // Pressed: began in this frame; Multi: another finger was down at the same time (no tap / swipe)
    public bool Captured => Control != null;
}

/// <summary>Fingers, gestures (tap, swipe, pinch) and the on-screen stick / buttons. The engine feeds Down / Move / Up (mouse in the editor test, real touches on a phone) and calls EndFrame() once per frame.</summary>
public class TouchState
{
    public const float TapMaxMove = 24, SwipeMin = 60; public const long TapMaxMs = 350, SwipeMaxMs = 700; public const float Dead = 0.12f, KeyThreshold = 0.4f;
    public int W = 1280, H = 720; public bool ControlsOn = true; public Func<long> Clock = () => Environment.TickCount64;
    readonly List<TouchPoint> pts = new(); readonly List<TouchPoint> freed = new();
    bool tap, releasedFree; float tapX, tapY; string swipe = ""; float pinch = 1, prevDist = -1; readonly HashSet<string> btnPressed = new();

    // ───── geometry of the on-screen controls (also used to draw them) ─────
    public record struct Pad(PointF Stick, float StickR, PointF A, PointF B, float BtnR);
    public Pad Layout() { float m = Math.Min(W, H), R = Math.Clamp(m * 0.14f, 56f, 120f), r = Math.Clamp(m * 0.075f, 30f, 60f); return new Pad(new PointF(R * 1.35f, H - R * 1.35f), R, new PointF(W - r * 2.3f, H - r * 2.3f), new PointF(W - r * 5.0f, H - r * 1.7f), r); }
    static float Dist(float ax, float ay, float bx, float by) => MathF.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

    // ───── input ─────
    public void Down(int id, float x, float y)
    {
        if (pts.Any(p => p.Id == id)) return; var p = new TouchPoint { Id = id, X = x, Y = y, StartX = x, StartY = y, StartMs = Clock() };
        if (ControlsOn) { var l = Layout(); if (Dist(x, y, l.Stick.X, l.Stick.Y) <= l.StickR * 1.5f) p.Control = "stick"; else if (Dist(x, y, l.A.X, l.A.Y) <= l.BtnR * 1.25f) p.Control = "A"; else if (Dist(x, y, l.B.X, l.B.Y) <= l.BtnR * 1.25f) p.Control = "B"; }
        if (p.Control == "A" || p.Control == "B") btnPressed.Add(p.Control);
        if (!p.Captured) { p.Pressed = true; if (Free.Count >= 1) { foreach (var f in Free) f.Multi = true; p.Multi = true; } }
        pts.Add(p); if (!p.Captured && Free.Count == 2) prevDist = Dist(Free[0].X, Free[0].Y, Free[1].X, Free[1].Y);
    }
    public void Move(int id, float x, float y)
    {
        var p = pts.FirstOrDefault(q => q.Id == id); if (p == null) return; p.X = x; p.Y = y;
        if (!p.Captured && Free.Count == 2 && prevDist > 1) { float d = Dist(Free[0].X, Free[0].Y, Free[1].X, Free[1].Y); if (d > 1) { pinch *= d / prevDist; prevDist = d; } }
    }
    public void Up(int id, float x, float y)
    {
        var p = pts.FirstOrDefault(q => q.Id == id); if (p == null) return; p.X = x; p.Y = y; pts.Remove(p);
        if (p.Captured) return;
        releasedFree = true; freed.Add(p); prevDist = -1;
        if (p.Multi) return;
        long ms = Clock() - p.StartMs; float mv = Dist(p.StartX, p.StartY, x, y);
        if (mv <= TapMaxMove && ms <= TapMaxMs) { tap = true; tapX = x; tapY = y; }
        else if (mv >= SwipeMin && ms <= SwipeMaxMs) { float dx = x - p.StartX, dy = y - p.StartY; swipe = Math.Abs(dx) >= Math.Abs(dy) ? (dx > 0 ? "right" : "left") : (dy > 0 ? "down" : "up"); }
    }
    /// <summary>two-finger zoom made by the mouse wheel in the editor test (1.1 = fingers moved apart by 10%)</summary>
    public void AddPinch(float factor) { if (factor > 0) pinch *= factor; }
    /// <summary>call once per frame, after the scripts have run: frame events are cleared</summary>
    public void EndFrame() { foreach (var p in pts) p.Pressed = false; freed.Clear(); tap = false; releasedFree = false; swipe = ""; pinch = 1; btnPressed.Clear(); }
    public void Reset() { pts.Clear(); freed.Clear(); EndFrame(); prevDist = -1; }

    // ───── what scripts read ─────
    List<TouchPoint> Free => pts.Where(p => !p.Captured).ToList();
    /// <summary>fingers on the game (fingers on the stick and the buttons are not counted)</summary>
    public int Count => Free.Count;
    public TouchPoint Point(int i) { var f = Free; return i >= 0 && i < f.Count ? f[i] : null; }
    public bool PressedAny => Free.Any(p => p.Pressed);
    public bool ReleasedAny => releasedFree;
    public bool Tap(out float x, out float y) { x = tapX; y = tapY; return tap; }
    public string Swipe => swipe;
    /// <summary>zoom of two fingers in this frame: &gt; 1 apart, &lt; 1 together, 1 = nothing</summary>
    public float Pinch => pinch;
    public PointF Stick
    {
        get
        {
            var p = pts.FirstOrDefault(q => q.Control == "stick"); if (p == null) return PointF.Empty; var l = Layout();
            float dx = (p.X - l.Stick.X) / l.StickR, dy = (p.Y - l.Stick.Y) / l.StickR, len = MathF.Sqrt(dx * dx + dy * dy); if (len > 1) { dx /= len; dy /= len; len = 1; }
            if (len < Dead) return PointF.Empty; float k = (len - Dead) / (1 - Dead) / len; return new PointF(dx * k, dy * k);
        }
    }
    public bool ButtonDown(string b) => pts.Any(p => p.Control == b); public bool ButtonPressed(string b) => btnPressed.Contains(b);
    /// <summary>a keyboard key as it is "pressed" on the phone: arrows and WASD = the stick, ButtonA / ButtonB keys = the buttons, LButton = a finger. null = this key cannot be pressed on a phone.</summary>
    public bool? KeyDown(string key, AndroidCfg cfg)
    {
        var k = (key ?? "").ToLowerInvariant(); var s = Stick;
        if (k is "left" or "a") return s.X < -KeyThreshold; if (k is "right" or "d") return s.X > KeyThreshold; if (k is "up" or "w") return s.Y < -KeyThreshold; if (k is "down" or "s") return s.Y > KeyThreshold;
        if (k == (cfg.ButtonA ?? "").ToLowerInvariant()) return ButtonDown("A"); if (k == (cfg.ButtonB ?? "").ToLowerInvariant()) return ButtonDown("B");
        if (k == "lbutton") return Count > 0; if (k == "escape") return false;   // Escape = the Android Back button (the player handles it)
        return null;
    }
}

// ═════════ compatibility check ═════════
public enum Sev { Info, Warning, Error }
public record Issue(Sev Level, string Code, string Message, string Where);

/// <summary>what the check needs to know about a project; the editor builds it from the real project (AndroidScan in AndroidUi.cs), tests build it by hand</summary>
public class ProjectScan
{
    public List<(string where, string code)> Scripts = new();      // every module script: where it is + its text
    public List<(string name, long bytes)> Sounds = new();        // files in Sounds and Assets that are played
    public List<(string name, int w, int h)> Images = new();      // textures
    public int ObjectCount; public bool ConsoleEnabled; public int DesignW = 1280, DesignH = 720;
}

public static class AndroidCheck
{
    public static readonly string[] SoundOk = { ".mp3", ".wav", ".ogg" };
    public const int MaxTexture = 4096, ReallyTooBig = 8192, MinTouch = 48, ManyObjects = 1500;
    static readonly HashSet<string> Effects = new() { "bloom", "filter", "blur", "edge_glow", "vignette", "saturation", "fog", "ambient" };

    public record Call(string Name, List<string> Args, int Line);
    static string StripComment(string s) { char q = '\0'; for (int k = 0; k < s.Length; k++) { char c = s[k]; if (q != '\0') { if (c == '\\') k++; else if (c == q) q = '\0'; } else if (c == '"' || c == '\'') q = c; else if (c == '#') return s.Substring(0, k); } return s; }
    static readonly Regex CallRx = new(@"(?<![\w.])([A-Za-z_]\w*)\s*\(", RegexOptions.Compiled);
    static List<string> SplitArgs(string a)
    {
        var res = new List<string>(); var cur = new System.Text.StringBuilder(); char q = '\0'; int depth = 0;
        foreach (char c in a) { if (q != '\0') { cur.Append(c); if (c == q) q = '\0'; } else if (c == '"' || c == '\'') { q = c; cur.Append(c); } else if (c == '(' || c == '[' || c == '{') { depth++; cur.Append(c); } else if (c == ')' || c == ']' || c == '}') { depth--; cur.Append(c); } else if (c == ',' && depth == 0) { res.Add(cur.ToString().Trim()); cur.Clear(); } else cur.Append(c); }
        if (cur.ToString().Trim() != "" || res.Count > 0) res.Add(cur.ToString().Trim()); return res;
    }
    /// <summary>function calls of a script with their literal arguments (comments are ignored; calls inside calls are found too)</summary>
    public static List<Call> Calls(string code)
    {
        var res = new List<Call>(); var lines = (code ?? "").Replace("\r", "").Split('\n');
        for (int n = 0; n < lines.Length; n++) { var l = StripComment(lines[n]); foreach (Match m in CallRx.Matches(l))
            {   // the arguments end at the matching ")" (strings may contain brackets; a call that is not closed on this line takes the rest of the line)
                int d = 1, k = m.Index + m.Length; char q = '\0';
                for (; k < l.Length && d > 0; k++) { char c = l[k]; if (q != '\0') { if (c == '\\') k++; else if (c == q) q = '\0'; } else if (c == '"' || c == '\'') q = c; else if (c == '(') d++; else if (c == ')') d--; }
                int end = d == 0 ? k - 1 : l.Length; res.Add(new Call(m.Groups[1].Value, SplitArgs(l.Substring(m.Index + m.Length, Math.Max(0, end - m.Index - m.Length))), n + 1));
            } }
        return res;
    }
    static string Lit(string a) => a != null && a.Length >= 2 && (a[0] == '"' || a[0] == '\'') && a[^1] == a[0] ? a.Substring(1, a.Length - 2) : null;
    static bool Num(string a, out double v) => double.TryParse(a, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v);

    public static List<Issue> Run(ProjectScan scan, AndroidCfg cfg)
    {
        var res = new List<Issue>(); var seen = new HashSet<string>(); var probe = new TouchState();
        void Add(Sev s, string code, string msg, string where, string key = null) { if (seen.Add(code + "|" + (key ?? where + msg))) res.Add(new Issue(s, code, msg, where)); }
        foreach (var (where, code) in scan.Scripts)
            foreach (var c in Calls(code))
            {
                string at = where + ", " + Txt.T("line ") + c.Line;
                switch (c.Name)
                {
                    case "key": case "pressed":
                    {
                        var k = c.Args.Count > 0 ? Lit(c.Args[0]) : null;
                        if (k == null) { Add(Sev.Warning, "key-dynamic", Txt.T("The key name is not a text in quotes, so it cannot be checked: ") + (c.Args.FirstOrDefault() ?? ""), at); break; }
                        if (probe.KeyDown(k, cfg) == null) Add(Sev.Warning, "key-unmapped", Txt.T("The key \"") + k + Txt.T("\" does not exist on a phone: the game will never see it pressed. Use the on-screen stick (arrows, WASD), the buttons (") + cfg.ButtonA + ", " + cfg.ButtonB + Txt.T(") or touch functions."), at, k.ToLowerInvariant());
                        else if (!cfg.ShowControls && !(k.Equals("LButton", StringComparison.OrdinalIgnoreCase) || k.Equals("Escape", StringComparison.OrdinalIgnoreCase))) Add(Sev.Warning, "controls-off", Txt.T("The game uses keys, but the on-screen controls are switched off in the Android settings: nothing can press them."), at, "controls-off");
                        break;
                    }
                    case "move_keys": if (!cfg.ShowControls) Add(Sev.Warning, "controls-off", Txt.T("The game uses keys, but the on-screen controls are switched off in the Android settings: nothing can press them."), at, "controls-off"); break;
                    case "mouse_wheel": Add(Sev.Warning, "wheel", Txt.T("A phone has no mouse wheel: mouse_wheel() always gives 0. Use pinch() for zooming."), at); break;
                    case "mouse_x": case "mouse_y": case "mouse_sx": case "mouse_sy": Add(Sev.Info, "mouse-as-touch", Txt.T("The mouse position is the position of the first finger on a phone (there is no hover: it changes only while the screen is touched)."), at, "mouse-as-touch"); break;
                    case "window": Add(Sev.Info, "window-ignored", Txt.T("window() has no effect on Android: the game always fills the screen."), at, "window-ignored"); break;
                    case "window_icon": Add(Sev.Info, "icon-ignored", Txt.T("window_icon() has no effect on Android (the app icon is a separate setting)."), at, "icon-ignored"); break;
                    case "quit_game": Add(Sev.Info, "quit", Txt.T("quit_game() closes the app on Android."), at, "quit"); break;
                    case "save_data": case "load_data": Add(Sev.Info, "save", Txt.T("save_data / load_data store the values in the private storage of the app on Android."), at, "save"); break;
                    case "hud_button":
                        if (c.Args.Count > 5 && Num(c.Args[4], out var bw) && Num(c.Args[5], out var bh) && Math.Min(bw, bh) < MinTouch) Add(Sev.Warning, "small-button", Txt.T("The button is too small for a finger (") + bw + "×" + bh + Txt.T(" px, at least ") + MinTouch + Txt.T(" are comfortable)."), at);
                        break;
                    default: if (Effects.Contains(c.Name)) Add(Sev.Warning, "effect", Txt.T("Effects (") + c.Name + Txt.T(") are not guaranteed to be supported by the Android renderer in this beta; the game still runs without them."), at, "effect-" + c.Name); break;
                }
            }
        if (scan.ConsoleEnabled) Add(Sev.Warning, "console", Txt.T("The Developer Console needs a keyboard; it is not available on a phone (turn it off in the project to hide this warning)."), Txt.T("Developer Console"), "console");
        foreach (var (name, bytes) in scan.Sounds) { var ext = Path.GetExtension(name).ToLowerInvariant(); if (!SoundOk.Contains(ext)) Add(Sev.Error, "sound-format", Txt.T("Android cannot play this sound format (") + (ext == "" ? "?" : ext) + Txt.T("); use MP3, WAV or OGG: ") + name, name); else if (bytes > 20_000_000) Add(Sev.Warning, "sound-big", Txt.T("The sound is very large (") + bytes / 1_000_000 + Txt.T(" MB), it makes the game big and slow to load: ") + name, name); }
        foreach (var (name, w, h) in scan.Images) { int m = Math.Max(w, h); if (m > ReallyTooBig) Add(Sev.Error, "texture-huge", Txt.T("The picture is larger than most phones can load (") + w + "×" + h + Txt.T(", the limit is about ") + ReallyTooBig + "): " + name, name); else if (m > MaxTexture) Add(Sev.Warning, "texture-big", Txt.T("The picture is bigger than ") + MaxTexture + Txt.T(" px on one side (") + w + "×" + h + Txt.T("); weak phones may fail to load it: ") + name, name); }
        if (scan.ObjectCount > ManyObjects) Add(Sev.Warning, "many-objects", Txt.T("There are ") + scan.ObjectCount + Txt.T(" objects in the scene; a phone handles about ") + ManyObjects + Txt.T(" comfortably."), Txt.T("Scene"));
        bool landscape = cfg.Orientation != "Portrait"; if (scan.DesignW > 0 && scan.DesignH > 0 && (scan.DesignW >= scan.DesignH) != landscape) Add(Sev.Warning, "orientation", Txt.T("The project is designed as ") + (scan.DesignW >= scan.DesignH ? Txt.T("landscape") : Txt.T("portrait")) + Txt.T(" but the Android orientation is ") + (landscape ? Txt.T("landscape") : Txt.T("portrait")) + ".", Txt.T("Android settings"));
        bool usesInput = scan.Scripts.Any(s => Calls(s.code).Any(c => c.Name is "key" or "pressed" or "move_keys" or "hud_button" or "mouse_x" or "mouse_sx" or "touch_count" or "tap" or "swipe" or "stick_x" or "button"));
        if (scan.Scripts.Count > 0 && !usesInput) Add(Sev.Warning, "no-input", Txt.T("No script reads any input (keys, mouse, touch, buttons): the player will not be able to do anything."), Txt.T("Scripts"));
        return res.OrderByDescending(i => i.Level).ThenBy(i => i.Code).ToList();
    }
    public static bool Compatible(IEnumerable<Issue> issues) => !issues.Any(i => i.Level == Sev.Error);
    public static string Report(IEnumerable<Issue> issues)
    {
        var l = issues.ToList(); var sb = new System.Text.StringBuilder();
        sb.AppendLine(Compatible(l) ? Txt.T("Compatible with Android (Beta)") + (l.Any(i => i.Level == Sev.Warning) ? Txt.T(", with warnings") : "") : Txt.T("NOT compatible with Android: fix the errors"));
        foreach (var i in l) sb.AppendLine($"[{(i.Level == Sev.Error ? Txt.T("ERROR") : i.Level == Sev.Warning ? Txt.T("warning") : "info")}] {i.Message}  ({i.Where})");
        return sb.ToString();
    }
}
