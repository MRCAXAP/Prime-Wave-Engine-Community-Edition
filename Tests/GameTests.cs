using PrimeWave;
using System.Drawing;
// The game runtime without any window: objects, modules, messages, input, touch, sound, saving, achievements.
static class GameTests
{
    public static int Pass, Fail;
    static void Check(string n, bool ok, string info = "") { if (ok) Pass++; else { Fail++; Console.WriteLine("FAIL game: " + n + " " + info); } }
    class FakeAudio : IAudioEngine { public List<string> Plays = new(); public float Master { get; set; } = 1; public VoiceBase Play(string p, bool l) { Plays.Add(p); return new VoiceBase { File = p, Loop = l }; } public void Stop(Func<VoiceBase, bool> pred) { } public List<VoiceBase> Active() => new(); public void Dispose() { } }
    static string Tmp() { var d = Path.Combine(Path.GetTempPath(), "pwe_game_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }
    /// <summary>a project with one object per script, named A, B, C ...</summary>
    static Proj Make(params string[] scripts)
    {
        var p = new Proj { Name = "GameTest" }; int id = 1, n = 0;
        foreach (var s in scripts) { var o = ObjOps.MakeObj("Square", 0, 0, p.Scene); o.Name = ((char)('A' + n++)).ToString(); o.G = new Graph(); o.G.Mods.Add(new Mod { Id = id++, Name = "M", Script = s }); p.Scene.Add(o); }
        return p;
    }
    class Run
    {
        public Game G; public List<string> Log = new(); public List<string> Errors = new(); public string Dir;
        public Run(Proj p, string dir = null) { Dir = dir ?? Tmp(); G = new Game(p, Dir, s => Log.Add(s), (o, id, m) => Errors.Add(m)); }
        public void Ticks(int n) { for (int i = 0; i < n; i++) G.Tick(1f / 60f); }
        public SObj O(string name) => G.Objs.First(o => o.Name == name);
        public object Glob(string k) => G.Globals.TryGetValue(k, out var v) ? v : null;
    }
    static double D(object o) => PWS.D(o);
    public static void Run_()
    {
        Game.SaveRoot = Tmp(); AchStore.Dir = Tmp(); var oldKey = Game.KeyProbe; var oldAudio = Game.AudioFactory;
        // ── objects and scripts ──
        var r = new Run(Make("def update(dt):\n    set(\"X\", get(\"X\") + 10)")); r.Ticks(3); Check("update runs every frame", Math.Abs(r.O("A").X - 30) < 0.01f, r.O("A").X.ToString());
        r = new Run(Make("on \"go\":\n    set(\"X\", 99)", "send(\"go\")")); r.Ticks(3); Check("message reaches another object", r.O("A").X == 99, string.Join("|", r.Log));
        r = new Run(Make("on \"go\":\n    set(\"X\", 5)", "signal(\"go\")")); r.Ticks(3); Check("signal() is the old name of send()", r.O("A").X == 5 && r.Log.Any(l => l.Contains("send")), string.Join("|", r.Log));
        r = new Run(Make("gset(\"k\", 5)", "def update(dt):\n    set(\"Y\", gget(\"k\"))")); r.Ticks(3); Check("globals are shared", r.O("B").Y == 5 && D(r.Glob("k")) == 5);
        r = new Run(Make("spawn(\"Square\", 1, 2, \"bullet\")\ngset(\"n\", count(\"bullet\"))")); r.Ticks(2); Check("spawn and count", D(r.Glob("n")) == 1 && r.G.Objs.Any(o => o.Name == "bullet" && o.X == 1 && o.Y == 2), r.Log.LastOrDefault());
        r = new Run(Make("def update(dt):\n    if count(\"A\") > 0:\n        destroy(\"A\")\n        gset(\"gone\", 1)")); r.Ticks(3); Check("destroy removes the object", D(r.Glob("gone")) == 1 && !r.G.Objs.Any(o => o.Name == "A"));
        r = new Run(Make("hud_text(\"score\", \"Score 5\", 10, 20)")); r.Ticks(2); Check("HUD item", r.G.Hud.Any(h => h.Id == "score" && h.Text == "Score 5" && h.X == 10 && h.Y == 20));
        // ── errors tell the line ──
        r = new Run(Make("x = 1\ny = [1][5]\n")); r.Ticks(2); Check("script error has the line", r.Log.Concat(r.Errors).Any(l => l.Contains("Index out of range") && l.Contains("(line 2")), string.Join("|", r.Log.Concat(r.Errors)));
        r = new Run(Make("def update(dt):\n    mouse_yy()")); r.Ticks(1); Check("unknown function hint", r.Log.Concat(r.Errors).Any(l => l.Contains("Unknown function: mouse_yy") && l.Contains("mouse_y")), string.Join("|", r.Log.Concat(r.Errors)));
        // ── input ──
        Game.KeyProbe = n => n == "Space"; r = new Run(Make("def update(dt):\n    if key(\"Space\"):\n        set(\"X\", 7)\n    if key(\"Left\"):\n        set(\"Y\", 7)")); r.Ticks(2); Check("keys come from the platform", r.O("A").X == 7 && r.O("A").Y == 0); Game.KeyProbe = oldKey;
        // ── Android (Beta): touch ──
        var p = Make("def update(dt):\n    if tap():\n        set(\"X\", tap_x())\n    if swipe() == \"left\":\n        set(\"Y\", 3)\n    if is_android():\n        gset(\"android\", 1)"); p.Android.Enabled = true; p.Android.ShowControls = false;
        r = new Run(p); long clk = 0; r.G.Touch.Clock = () => clk; r.Ticks(1);
        r.G.Touch.Down(0, 300, 200); clk = 100; r.G.Touch.Up(0, 300, 200); r.Ticks(1); Check("tap reaches the script", r.O("A").X == 300 && D(r.Glob("android")) == 1);
        clk = 0; r.G.Touch.Down(1, 500, 300); clk = 200; r.G.Touch.Up(1, 300, 300); r.Ticks(1); Check("swipe reaches the script", r.O("A").Y == 3); r.O("A").Y = 0; r.Ticks(2); Check("events last one frame", r.O("A").Y == 0);
        p = Make("def update(dt):\n    if key(\"Right\"):\n        set(\"X\", 1)\n    if key(\"Space\"):\n        set(\"Y\", 1)"); p.Android.Enabled = true; r = new Run(p); r.G.Touch.W = 1000; r.G.Touch.H = 562; r.Ticks(1);
        var pad = r.G.Touch.Layout(); r.G.Touch.Down(0, pad.Stick.X + pad.StickR, pad.Stick.Y); r.G.Touch.Down(1, pad.A.X, pad.A.Y); r.Ticks(1); Check("stick and button press keys", r.O("A").X == 1 && r.O("A").Y == 1, $"{r.O("A").X} {r.O("A").Y} {r.G.Touch.W}x{r.G.Touch.H}");
        // ── window ──
        (string t, int w, int h)? req = null; r = new Run(Make("def update(dt):\n    window(\"My Game\", 800, 600)")); r.G.WindowReq = (t, w, h) => req = (t, w, h); r.Ticks(2); Check("window() reaches the platform", req is { t: "My Game", w: 800, h: 600 }, req?.ToString());
        req = null; p = Make("def update(dt):\n    window(\"My Game\", 800, 600)"); p.Android.Enabled = true; r = new Run(p); r.G.WindowReq = (t, w, h) => req = (t, w, h); r.Ticks(2); Check("window() is ignored on Android", req == null);
        r = new Run(Make("window(\"\")")); r.Ticks(1); Check("empty window title is an error", r.Log.Concat(r.Errors).Any(l => l.Contains("cannot be empty")));
        // ── sound ──
        var fa = new FakeAudio(); Game.AudioFactory = () => fa; var dir = Tmp(); Directory.CreateDirectory(Path.Combine(dir, "Sounds")); File.WriteAllText(Path.Combine(dir, "Sounds", "a.wav"), "x");
        r = new Run(Make("play_sound(\"a.wav\")"), dir); r.Ticks(2); Check("sound goes to the platform audio", fa.Plays.Count == 1 && fa.Plays[0].EndsWith("a.wav"), string.Join("|", r.Log)); Game.AudioFactory = oldAudio;
        // ── save_data ──
        r = new Run(Make("save_data(\"score\", 42)\nsave_data(\"list\", [1, 2, 3])")); r.Ticks(2); r = new Run(Make("gset(\"s\", load_data(\"score\", 0))\ngset(\"l\", load_data(\"list\"))\ngset(\"d\", load_data(\"nope\", 9))")); r.Ticks(2);
        Check("save_data survives a new game", D(r.Glob("s")) == 42 && r.Glob("l") is List<object> l && l.Count == 3 && D(r.Glob("d")) == 9, string.Join("|", r.Log));
        // ── achievements ──
        p = Make("done = False\ndef update(dt):\n    if not done:\n        done = True\n        gset(\"a\", give_achievement(\"achievement_1\"))\n        gset(\"b\", give_achievement(\"achievement_1\"))\n        gset(\"n\", len(player_achievements()))\n        gset(\"all\", len(all_achievements()))\n        gset(\"has\", has_achievement(\"achievement_1\"))"); p.Ach.Add(); p.Ach.Add();
        r = new Run(p); var given = new List<string>(); r.G.AchGiven = a => given.Add(a.Id); r.Ticks(2);
        Check("achievement given once", r.Glob("a") is true && r.Glob("b") is false && given.SequenceEqual(new[] { "achievement_1" }) && D(r.Glob("n")) == 1 && D(r.Glob("all")) == 2 && r.Glob("has") is true, string.Join("|", r.Log) + " " + string.Join(",", r.G.Globals.Select(k => k.Key + "=" + k.Value)));
        r = new Run(Make("give_achievement(\"achievment_1\")")); r.Ticks(1); Check("unknown achievement id", r.Log.Concat(r.Errors).Any(l => l.Contains("Achievement not found")));
        AchStore.Reset("GameTest");
        // ── scenes from the project (copy of the data, the project itself is not changed) ──
        p = Make("def update(dt):\n    set(\"X\", get(\"X\") + 1)"); r = new Run(p); r.Ticks(5); Check("playing does not change the project", p.Scene[0].X == 0 && r.O("A").X > 0);
        Game.KeyProbe = oldKey; Game.AudioFactory = oldAudio;
    }
}
