using PrimeWave;
using System.Drawing;
using System.Text.Json;
static class AndroidTests
{
    public static int Pass, Fail;
    static void Check(string n, bool ok, string info = "") { if (ok) Pass++; else { Fail++; Console.WriteLine("FAIL android: " + n + " " + info); } }
    static bool Near(float a, float b, float e = 0.02f) => Math.Abs(a - b) <= e;
    static TouchState Mk(out long[] clock) { var c = new long[1]; clock = c; return new TouchState { W = 1000, H = 562, Clock = () => c[0] }; }
    static bool Has(List<Issue> l, string code, Sev? s = null) => l.Any(i => i.Code == code && (s == null || i.Level == s));
    static ProjectScan Scan(params string[] scripts) { var p = new ProjectScan(); int n = 0; foreach (var s in scripts) p.Scripts.Add(("Obj / M" + n++, s)); return p; }
    public static void Run()
    {
        var cfg = new AndroidCfg { Enabled = true };
        Check("test size", cfg.TestSize == new Size(1000, 562)); cfg.Orientation = "Portrait"; Check("portrait size", cfg.TestSize == new Size(450, 800)); cfg.Orientation = "Landscape";
        Check("cfg json has no Size", !JsonSerializer.Serialize(cfg, new JsonSerializerOptions { IncludeFields = true }).Contains("TestSize"));
        // ── tap / swipe ──
        var t = Mk(out var clk); t.ControlsOn = false;
        t.Down(0, 300, 200); Check("pressed this frame", t.PressedAny && t.Count == 1 && t.Point(0).Pressed); clk[0] = 100; t.Up(0, 302, 203); float tx, ty;
        Check("tap", t.Tap(out tx, out ty) && tx == 302 && ty == 203 && t.ReleasedAny && t.Count == 0); t.EndFrame(); Check("events end with the frame", !t.Tap(out _, out _) && !t.ReleasedAny && !t.PressedAny);
        clk[0] = 0; t.Down(0, 300, 200); clk[0] = 600; t.Up(0, 300, 200); Check("long press is not a tap", !t.Tap(out _, out _)); t.EndFrame();
        clk[0] = 0; t.Down(0, 300, 200); clk[0] = 100; t.Up(0, 335, 200); Check("moved too far for a tap, too short for a swipe", !t.Tap(out _, out _) && t.Swipe == ""); t.EndFrame();
        foreach (var (dx, dy, dir) in new[] { (150f, 10f, "right"), (-150f, -10f, "left"), (5f, -150f, "up"), (5f, 150f, "down") }) { clk[0] = 0; t.Down(0, 500, 300); clk[0] = 200; t.Up(0, 500 + dx, 300 + dy); Check("swipe " + dir, t.Swipe == dir && !t.Tap(out _, out _), t.Swipe); t.EndFrame(); }
        clk[0] = 0; t.Down(0, 100, 100); clk[0] = 1500; t.Up(0, 400, 100); Check("slow drag is not a swipe", t.Swipe == ""); t.EndFrame();
        // ── several fingers ──
        clk[0] = 0; t.Down(0, 300, 200); t.Down(1, 400, 200); Check("two fingers", t.Count == 2 && t.Point(1).Pressed); t.Up(1, 400, 200); t.Up(0, 300, 200); Check("two fingers: no tap", !t.Tap(out _, out _)); t.EndFrame();
        t.Down(0, 400, 200); t.Down(1, 500, 200); t.EndFrame(); Check("pinch starts at 1", t.Pinch == 1); t.Move(1, 600, 200); Check("fingers apart: pinch 2", Near(t.Pinch, 2f), t.Pinch.ToString()); t.Move(1, 500, 200); Check("and back: 1", Near(t.Pinch, 1f)); t.EndFrame(); Check("pinch resets", t.Pinch == 1);
        t.Move(1, 450, 200); Check("together < 1", t.Pinch < 1); t.Reset(); Check("reset", t.Count == 0 && t.Pinch == 1);
        t.AddPinch(1.1f); Check("wheel pinch", Near(t.Pinch, 1.1f)); t.EndFrame();
        Check("unknown finger ignored", Throws(() => { t.Move(9, 1, 1); t.Up(9, 1, 1); }) == false); t.Down(5, 1, 1); t.Down(5, 2, 2); Check("same id twice", t.Count == 1); t.Reset();
        // ── stick and buttons ──
        t = Mk(out clk); var L = t.Layout(); Check("layout inside the screen", L.Stick.X - L.StickR >= 0 && L.Stick.Y + L.StickR <= t.H && L.A.X + L.BtnR <= t.W && L.B.X - L.BtnR > L.Stick.X + L.StickR && L.A.Y + L.BtnR <= t.H && L.B.Y + L.BtnR <= t.H, L.ToString());
        t.Down(0, L.Stick.X, L.Stick.Y); Check("finger on the stick is not a game finger", t.Count == 0 && !t.PressedAny && t.Stick.IsEmpty);
        t.Move(0, L.Stick.X + L.StickR, L.Stick.Y); Check("stick right", Near(t.Stick.X, 1) && Near(t.Stick.Y, 0), t.Stick.ToString()); Check("keys follow the stick", t.KeyDown("Right", cfg) == true && t.KeyDown("D", cfg) == true && t.KeyDown("Left", cfg) == false && t.KeyDown("Up", cfg) == false);
        t.Move(0, L.Stick.X - L.StickR * 3, L.Stick.Y - L.StickR * 3); var s = t.Stick; Check("stick is limited to the circle", Near((float)Math.Sqrt(s.X * s.X + s.Y * s.Y), 1) && s.X < 0 && s.Y < 0); Check("up and left", t.KeyDown("W", cfg) == true && t.KeyDown("Left", cfg) == true);
        t.Move(0, L.Stick.X + 4, L.Stick.Y + 3); Check("dead zone", t.Stick.IsEmpty && t.KeyDown("Right", cfg) == false); t.Up(0, 0, 0); Check("stick released", t.Stick.IsEmpty && t.Count == 0 && !t.Tap(out _, out _) && !t.ReleasedAny);
        t.Down(1, L.A.X, L.A.Y); Check("button A", t.ButtonDown("A") && t.ButtonPressed("A") && !t.ButtonDown("B") && t.KeyDown("Space", cfg) == true && t.KeyDown("E", cfg) == false && t.Count == 0); t.EndFrame(); Check("pressed only in the first frame", t.ButtonDown("A") && !t.ButtonPressed("A")); t.Up(1, L.A.X, L.A.Y); Check("released", !t.ButtonDown("A"));
        t.Down(2, L.B.X, L.B.Y); Check("button B uses its own key", t.KeyDown("E", cfg) == true && t.KeyDown("space", cfg) == false); cfg.ButtonB = "Q"; Check("key can be changed", t.KeyDown("Q", cfg) == true && t.KeyDown("E", cfg) == null); cfg.ButtonB = "E"; t.Reset();
        t.Down(0, L.Stick.X + L.StickR, L.Stick.Y); t.Down(1, L.A.X, L.A.Y); t.Down(2, 500, 100); Check("stick, button and game finger at once", t.Stick.X > 0.9f && t.ButtonDown("A") && t.Count == 1 && t.Point(0).Id == 2 && !t.Point(0).Multi);
        t.Reset(); t.ControlsOn = false; t.Down(0, L.Stick.X, L.Stick.Y); Check("controls off: it is a game finger", t.Count == 1 && t.Stick.IsEmpty); t.Reset(); t.ControlsOn = true;
        Check("other keys: not available", t.KeyDown("F5", cfg) == null && t.KeyDown("Escape", cfg) == false); t.Down(0, 500, 100); Check("LButton = a finger", t.KeyDown("LButton", cfg) == true);
        var big = new TouchState { W = 2400, H = 1080 }; var bl = big.Layout(); Check("bigger screen, bigger controls (up to a limit)", bl.StickR > L.StickR && bl.StickR <= 120 && bl.BtnR <= 60);
        // ── compatibility check ──
        var c = new AndroidCfg { Enabled = true };
        var r = AndroidCheck.Run(Scan("def update(dt):\n    if key(\"Left\"):\n        move(\"p\", -1, 0)\n    if pressed(\"Space\"):\n        jump(1)"), c);
        Check("keys on the stick / buttons are fine", !Has(r, "key-unmapped") && AndroidCheck.Compatible(r), AndroidCheck.Report(r));
        r = AndroidCheck.Run(Scan("if key(\"F5\"):\n    pass\nif key(\"F5\"):\n    pass\nif pressed(\"Tab\"):\n    pass"), c);
        Check("unmapped keys, once per key", r.Count(i => i.Code == "key-unmapped") == 2 && AndroidCheck.Compatible(r) && r.First(i => i.Code == "key-unmapped").Where.Contains("line"), AndroidCheck.Report(r));
        r = AndroidCheck.Run(Scan("# if key(\"F9\"):\nx = 1  # key(\"F8\")\nprint(\"key(\\\"F7\\\")\")"), c); Check("comments are ignored", !Has(r, "key-unmapped"), AndroidCheck.Report(r));
        r = AndroidCheck.Run(Scan("k = \"Left\"\nif key(k):\n    pass"), c); Check("key from a variable cannot be checked", Has(r, "key-dynamic", Sev.Warning));
        r = AndroidCheck.Run(Scan("z = mouse_wheel()\nwindow(\"x\", 800, 600)\nwindow_icon(\"a.png\")\nquit_game()\nsave_data(\"a\", 1)\nx = mouse_x()"), c);
        Check("wheel warning, others info", Has(r, "wheel", Sev.Warning) && Has(r, "window-ignored", Sev.Info) && Has(r, "icon-ignored", Sev.Info) && Has(r, "quit", Sev.Info) && Has(r, "save", Sev.Info) && Has(r, "mouse-as-touch", Sev.Info));
        r = AndroidCheck.Run(Scan("hud_button(\"b\", \"Go\", 10, 10, 30, 30, \"go\")\nhud_button(\"c\", \"Big\", 10, 10, 120, 60, \"go\")\nhud_button(\"d\", \"Var\", 10, 10, w, 60, \"go\")"), c); Check("small touch button", r.Count(i => i.Code == "small-button") == 1 && r.First(i => i.Code == "small-button").Message.Contains("30"));
        r = AndroidCheck.Run(Scan("bloom(0.5)\nblur(3)\nfilter(\"Sepia\")\nbloom(0.7)"), c); Check("effects: one warning per effect", r.Count(i => i.Code == "effect") == 3 && AndroidCheck.Compatible(r));
        var sc = Scan("x = key(\"Left\")"); sc.Sounds.Add(("a.mp3", 1000)); sc.Sounds.Add(("b.WAV", 1000)); sc.Sounds.Add(("c.ogg", 1000)); sc.Sounds.Add(("d.wma", 10)); sc.Sounds.Add(("e.flac", 10)); sc.Sounds.Add(("f.mp3", 30_000_000));
        r = AndroidCheck.Run(sc, c); Check("sound formats", r.Count(i => i.Code == "sound-format" && i.Level == Sev.Error) == 2 && Has(r, "sound-big", Sev.Warning) && !AndroidCheck.Compatible(r) && !r.Any(i => i.Where == "a.mp3"));
        sc = Scan("x = key(\"Left\")"); sc.Images.Add(("ok.png", 512, 512)); sc.Images.Add(("big.png", 5000, 100)); sc.Images.Add(("huge.png", 100, 9000));
        r = AndroidCheck.Run(sc, c); Check("texture sizes", Has(r, "texture-big", Sev.Warning) && Has(r, "texture-huge", Sev.Error) && r.Count(i => i.Code.StartsWith("texture")) == 2 && !AndroidCheck.Compatible(r));
        sc = Scan("x = key(\"Left\")"); sc.ObjectCount = 2000; sc.ConsoleEnabled = true; r = AndroidCheck.Run(sc, c); Check("many objects, console", Has(r, "many-objects", Sev.Warning) && Has(r, "console", Sev.Warning));
        sc = Scan("x = key(\"Left\")"); r = AndroidCheck.Run(sc, new AndroidCfg { Enabled = true, Orientation = "Portrait" }); Check("orientation mismatch", Has(r, "orientation", Sev.Warning)); sc.DesignW = 720; sc.DesignH = 1280; r = AndroidCheck.Run(sc, new AndroidCfg { Orientation = "Portrait" }); Check("orientation matches", !Has(r, "orientation"));
        r = AndroidCheck.Run(Scan("x = 1\nprint(x)"), c); Check("no input at all", Has(r, "no-input", Sev.Warning)); r = AndroidCheck.Run(new ProjectScan(), c); Check("empty project is fine", r.Count == 0 && AndroidCheck.Compatible(r));
        r = AndroidCheck.Run(Scan("if key(\"Left\"):\n    pass"), new AndroidCfg { Enabled = true, ShowControls = false }); Check("keys but no controls", Has(r, "controls-off", Sev.Warning));
        r = AndroidCheck.Run(Scan("if tap():\n    pass\nx = stick_x()"), new AndroidCfg { ShowControls = false }); Check("touch functions need no controls", !Has(r, "controls-off") && !Has(r, "no-input"));
        sc = Scan("x = key(\"F1\")"); sc.Sounds.Add(("bad.wma", 1)); r = AndroidCheck.Run(sc, c); Check("errors first", r[0].Level == Sev.Error); var rep = AndroidCheck.Report(r); Check("report", rep.StartsWith("NOT compatible") && rep.Contains("[ERROR]") && rep.Contains("[warning]"), rep);
        Check("report ok", AndroidCheck.Report(AndroidCheck.Run(Scan("x = key(\"Left\")"), c)).StartsWith("Compatible with Android"));
        var calls = AndroidCheck.Calls("a = f(1, \"x,y\", g(2))\nif key('Left'): pass"); Check("calls parser", calls.Any(k => k.Name == "f" && k.Args.Count == 3 && k.Args[1] == "\"x,y\"") && calls.Any(k => k.Name == "g") && calls.Any(k => k.Name == "key" && k.Line == 2));
    }
    static bool Throws(Action a) { try { a(); return false; } catch { return true; } }
}
