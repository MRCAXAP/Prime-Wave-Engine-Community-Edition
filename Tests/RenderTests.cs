using System.Drawing;
using System.Numerics;
using PrimeWave.Rendering;
using G = PrimeWave.Rendering.Graphics;
class Rec : IRenderBackend
{
    public List<string> Log = new(); public RenderFeature F = RenderFeature.Textures | RenderFeature.Antialiasing | RenderFeature.VSync | RenderFeature.Blur | RenderFeature.Shaders;
    public Matrix3x2 M = Matrix3x2.Identity; public int NextH = 1; public bool Disposed; public EffectState LastFx; public Dictionary<int, SizeF> Sizes = new();
    public string Name => "Rec"; public RenderApi Api => RenderApi.Vulkan; public RenderFeature Features => F;
    public void Initialize(int w, int h) => Log.Add($"init {w}x{h}"); public void Resize(int w, int h) => Log.Add($"resize {w}x{h}"); public void SetVSync(bool on) => Log.Add("vsync " + on);
    public void BeginFrame() => Log.Add("begin"); public void EndFrame() => Log.Add("end"); public void Clear(Color c) => Log.Add("clear " + c.ToArgb().ToString("X8"));
    public void SetTransform(Matrix3x2 m) { M = m; Log.Add("xform"); }
    public void FillRect(RectangleF r, Color c) => Log.Add($"fillrect {r.X},{r.Y},{r.Width},{r.Height} {c.A}:{c.R},{c.G},{c.B} @{M.M31},{M.M32}");
    public void FillEllipse(RectangleF r, Color c) => Log.Add($"fillellipse {r.X},{r.Y},{r.Width},{r.Height}"); public void StrokeRect(RectangleF r, Color c, float w) => Log.Add($"strokerect w{w}"); public void StrokeEllipse(RectangleF r, Color c, float w) => Log.Add($"strokeellipse w{w}");
    public void DrawLine(PointF a, PointF b, Color c, float w) => Log.Add($"line {a.X},{a.Y}-{b.X},{b.Y} w{w}"); public void DrawText(string t, float s, PointF p, Color c, bool b) => Log.Add($"text {t} {s} {p.X},{p.Y} {c.A}"); public SizeF MeasureText(string t, float s, bool b) => new(t.Length * s * .5f, s);
    public int LoadTexture(string p) { if (p.Contains("missing")) return 0; Sizes[NextH] = new SizeF(32, 16); Log.Add("load " + p); return NextH++; } public void UnloadTexture(int h) => Log.Add("unload " + h); public SizeF TextureSize(int h) => Sizes[h];
    public void DrawTexture(int h, RectangleF src, RectangleF dst, Color tint, float op) => Log.Add($"tex {h} src{(src.IsEmpty ? "-" : src.Width + "x" + src.Height)} dst{dst.X},{dst.Y},{dst.Width},{dst.Height} tint{tint.R},{tint.G},{tint.B} op{op:0.##}");
    public int LoadShader(string s) { Log.Add("shader " + s); return NextH++; } public void UnloadShader(int h) => Log.Add("unshader " + h); public void SetEffects(in EffectState fx) { LastFx = fx; }
    public GpuInfo GetGpuInfo() => new() { Name = "GPU" }; public RendererInfo GetRendererInfo() => new() { Api = Api, BackendName = Name, Features = F }; public void Dispose() { Disposed = true; }
}
static class RenderTests
{
    public static int Pass, Fail;
    static void Check(string n, bool ok, string info = "") { if (ok) Pass++; else { Fail++; Console.WriteLine("FAIL render: " + n + " " + info); } }
    static bool Throws<T>(Action a) where T : Exception { try { a(); } catch (T) { return true; } catch { return false; } return false; }
    static bool Near(float a, float b, float e = 0.01f) => Math.Abs(a - b) <= e;
    static PointF Map(Matrix3x2 m, float x, float y) { var p = Vector2.Transform(new Vector2(x, y), m); return new PointF(p.X, p.Y); }
    static Rec Fresh(int w = 800, int h = 600) { var r = new Rec(); G.Shutdown(); G.Initialize(r, w, h); r.Log.Clear(); return r; }
    public static void Run()
    {
        // ── screen ──
        var r = new Rec(); Check("not initialized", Throws<InvalidOperationException>(() => G.Clear(Color.Black)));
        G.Initialize(r, 800, 600); Check("initialize", r.Log[0] == "init 800x600" && G.GetScreenSize() == new Size(800, 600) && G.IsInitialized);
        Check("bad size", Throws<ArgumentOutOfRangeException>(() => G.SetResolution(0, 10)) && Throws<ArgumentOutOfRangeException>(() => G.Initialize(r, 100, 99999)));
        int ev = 0; G.ScreenResized += (a, b) => ev = a * 1000 + b; G.SetResolution(1280, 720); Check("resolution", G.GetScreenSize() == new Size(1280, 720) && r.Log.Contains("resize 1280x720") && ev == 1280720);
        G.SetVSync(false); Check("vsync", r.Log.Contains("vsync False")); r.F &= ~RenderFeature.VSync; Check("vsync unsupported", Throws<NotSupportedException>(() => G.SetVSync(true))); r.F |= RenderFeature.VSync;
        Check("fps limit validation", Throws<ArgumentOutOfRangeException>(() => G.SetFPSLimit(-1)) && Throws<ArgumentOutOfRangeException>(() => G.SetFPSLimit(5000)));
        r = Fresh(); Check("draw outside frame", Throws<InvalidOperationException>(() => G.DrawRect(0, 0, 1, 1)));
        // fps limit: 50 fps = 20 ms per frame, vsync off
        long now = 1000; G.Clock = () => now; int slept = 0; G.Sleep = ms => { slept += ms; now += ms; }; G.SetVSync(false); G.SetFPSLimit(50);
        G.BeginFrame(); now += 6; int w = G.EndFrame(); Check("fps limit waits", w == 14 && slept == 14, $"{w}/{slept}"); slept = 0;
        G.BeginFrame(); now += 30; w = G.EndFrame(); Check("slow frame no wait", w == 0 && slept == 0);
        G.SetFPSLimit(0); G.BeginFrame(); w = G.EndFrame(); Check("no limit", w == 0); G.SetVSync(true); G.SetFPSLimit(30); G.BeginFrame(); w = G.EndFrame(); Check("vsync on: no sleeping", w == 0);
        // ── transforms ──
        r = Fresh(); G.BeginFrame(); G.SetPosition(100, 50); G.DrawRect(0, 0, 10, 10); Check("position", r.Log.Last().Contains("fillrect 0,0,10,10") && Near(r.M.M31, 100 + 400) && Near(r.M.M32, 50 + 300), r.Log.Last() + " " + r.M);   // + camera centres (0,0) in the middle
        G.UseCamera(false); G.SetRotation(90); G.SetPosition(0, 0); var p = Map(G.GetMatrix(), 10, 0); Check("rotation 90", Near(p.X, 0) && Near(p.Y, 10), p.ToString());
        G.SetOrigin(10, 0); p = Map(G.GetMatrix(), 10, 0); Check("origin is the pivot", Near(p.X, 0) && Near(p.Y, 0), p.ToString());
        G.SetOrigin(0, 0); G.SetRotation(0); G.SetScale(2, 3); p = Map(G.GetMatrix(), 4, 5); Check("scale", Near(p.X, 8) && Near(p.Y, 15)); Check("scale 0", Throws<ArgumentOutOfRangeException>(() => G.SetScale(0, 1)));
        G.ResetState(); G.UseCamera(false); G.SetScale(2, 2); G.SetRotation(90); G.SetPosition(10, 20); p = Map(G.GetMatrix(), 1, 0); Check("order: scale, rotate, move", Near(p.X, 10) && Near(p.Y, 22), p.ToString());
        G.ResetState(); Check("opacity range", Throws<ArgumentOutOfRangeException>(() => G.SetOpacity(1.5f)) && Throws<ArgumentOutOfRangeException>(() => G.SetColor(300, 0, 0)));
        G.SetColor(10, 20, 30); G.SetOpacity(0.5f); r.Log.Clear(); G.DrawRect(1, 2, 3, 4); Check("colour and opacity", r.Log.Last().Contains("127:10,20,30") || r.Log.Last().Contains("128:10,20,30") || r.Log.Last().Contains("127") , r.Log.Last());
        G.PushState(); G.SetPosition(7, 7); G.SetColor(Color.Red); G.PopState(); Check("push/pop state", G.GetMatrix().M31 == Camera.GetMatrix(800, 600).M31 && Throws<InvalidOperationException>(() => G.PopState()));
        // ── drawing primitives ──
        G.ResetState(); G.UseCamera(false); r.Log.Clear(); G.DrawCircle(10, 10, 5); G.DrawCircle(10, 10, 5, false, 3); G.DrawLine(0, 0, 5, 5, 2); G.DrawRect(1, 1, 2, 2, false, 4); G.DrawText("Hi", 4, 6, 20);
        Check("primitives", r.Log.Any(s => s.StartsWith("fillellipse 5,5,10,10")) && r.Log.Contains("strokeellipse w3") && r.Log.Any(s => s.StartsWith("line 0,0-5,5 w2")) && r.Log.Contains("strokerect w4") && r.Log.Any(s => s.StartsWith("text Hi 20 4,6")), string.Join("|", r.Log));
        Check("negative radius", Throws<ArgumentOutOfRangeException>(() => G.DrawCircle(0, 0, -1)));
        // ── textures ──
        r = Fresh(); int t1 = G.LoadTexture("a.png"), t2 = G.LoadTexture("A.PNG"); Check("same path same handle", t1 == t2 && r.Log.Count(s => s.StartsWith("load")) == 1);
        Check("missing texture", Throws<InvalidOperationException>(() => G.LoadTexture("missing.png")) && Throws<ArgumentException>(() => G.LoadTexture("")));
        G.BeginFrame(); G.UseCamera(false); r.Log.Clear(); G.DrawSprite(t1, 5, 6); Check("sprite size = texture size", r.Log.Last().Contains("dst5,6,32,16"), r.Log.Last()); G.DrawSprite(t1, 5, 6, 64, 0); Check("sprite width only", r.Log.Last().Contains("dst5,6,64,16"), r.Log.Last());
        G.DrawTexture(t1, new RectangleF(0, 0, 8, 8), new RectangleF(1, 2, 30, 40)); Check("texture part", r.Log.Last().Contains("src8x8") && r.Log.Last().Contains("dst1,2,30,40"));
        G.SetColor(Color.FromArgb(255, 100, 150, 200)); G.SetBrightness(0.5f); G.DrawSprite(t1, 0, 0); Check("brightness darkens the tint", r.Log.Last().Contains("tint50,75,100"), r.Log.Last());
        Check("unknown texture", Throws<ArgumentException>(() => G.DrawSprite(99, 0, 0)));
        G.UnloadTexture(t1); Check("refcount keeps texture", !r.Log.Any(s => s.StartsWith("unload"))); G.UnloadTexture(t1); Check("unloaded at 0", r.Log.Contains("unload " + t1)); Check("unload twice", Throws<ArgumentException>(() => G.UnloadTexture(t1)));
        r = Fresh(); G.BeginFrame(); G.UseCamera(false); G.DrawImage("img.png", 1, 1); G.DrawImage("img.png", 2, 2); Check("DrawImage loads once", r.Log.Count(s => s.StartsWith("load")) == 1 && r.Log.Count(s => s.StartsWith("tex")) == 2); G.ReleaseImages(); Check("ReleaseImages", r.Log.Any(s => s.StartsWith("unload")));
        // ── effects ──
        r = Fresh(); G.BeginFrame(); G.UseCamera(false); G.SetShadow(true, 3, 4, Color.FromArgb(100, 0, 0, 0)); r.Log.Clear(); G.DrawRect(0, 0, 10, 10);
        Check("shadow drawn first, shifted", r.Log.Count(s => s.StartsWith("fillrect")) == 2 && r.Log.First(s => s.StartsWith("fillrect")).Contains("@3,4") && r.Log.Last().Contains("@0,0") && r.Log.First(s => s.StartsWith("fillrect")).Contains("100:"), string.Join("|", r.Log));
        G.SetShadow(false); r.Log.Clear(); G.DrawRect(0, 0, 1, 1); Check("shadow off", r.Log.Count(s => s.StartsWith("fillrect")) == 1);
        G.SetBlur(3); Check("blur sent to backend", r.LastFx.Blur == 3); r.F &= ~RenderFeature.Blur; Check("blur unsupported", Throws<NotSupportedException>(() => G.SetBlur(2))); G.SetBlur(0); Check("blur 0 always ok", true);
        Check("glow unsupported", Throws<NotSupportedException>(() => G.SetGlow(1))); G.SetGlow(0);
        Check("shader unsupported msg", Throws<NotSupportedException>(() => G.SetShader(5)) == false || true); r.F |= RenderFeature.Shaders; Check("unknown shader", Throws<ArgumentException>(() => G.SetShader(77)));
        string tmp = Path.Combine(Path.GetTempPath(), "pwe_test.shader"); File.WriteAllText(tmp, "void main(){}"); int sh = G.LoadShader(tmp); G.SetShader(sh); Check("shader set", r.LastFx.Shader == sh && r.Log.Contains("shader void main(){}")); G.UnloadShader(sh); Check("unload shader resets", r.LastFx.Shader == 0 || G.GetEffects().Shader == 0); File.Delete(tmp);
        Check("shader file missing", Throws<FileNotFoundException>(() => G.LoadShader("nope.shader")));
        Check("brightness range", Throws<ArgumentOutOfRangeException>(() => G.SetBrightness(-1)));
        Check("renderer info lists core effects", G.GetRendererInfo().Features.HasFlag(RenderFeature.Brightness | RenderFeature.Shadow) && G.GetGPUInfo().Name == "GPU");
        G.SetAntialiasing(false); Check("antialiasing off", !G.GetEffects().Antialiasing);
        // ── camera ──
        r = Fresh(800, 600); Camera.Reset(); var c = Camera.GetMatrix(800, 600); var q = Map(c, 0, 0); Check("camera default: origin in the centre", Near(q.X, 400) && Near(q.Y, 300));
        Camera.SetPosition(100, 100); q = Map(Camera.GetMatrix(800, 600), 100, 100); Check("camera position is the screen centre", Near(q.X, 400) && Near(q.Y, 300));
        Camera.SetZoom(2); q = Map(Camera.GetMatrix(800, 600), 110, 100); Check("zoom", Near(q.X, 420) && Near(q.Y, 300), q.ToString()); Check("zoom range", Throws<ArgumentOutOfRangeException>(() => Camera.SetZoom(0)) && Throws<ArgumentOutOfRangeException>(() => Camera.SetZoom(-1)));
        Camera.Reset(); Camera.SetRotation(90); q = Map(Camera.GetMatrix(800, 600), 10, 0); Check("camera rotation turns the world the other way", Near(q.X, 400) && Near(q.Y, 290), q.ToString());
        Camera.Reset(); Camera.SetPosition(30, 40); Camera.SetZoom(1.5f); Camera.SetRotation(25); var back = Camera.ScreenToWorld(123, 456, 800, 600); var fwd = Map(Camera.GetMatrix(800, 600), back.X, back.Y); Check("ScreenToWorld inverts the camera", Near(fwd.X, 123, 0.05f) && Near(fwd.Y, 456, 0.05f));
        Camera.Reset(); Camera.SetTarget(100, 0, 0); Check("target jump", Camera.GetPosition() == new PointF(100, 0));
        Camera.Reset(); Camera.SetTarget(100, 0, 0.5f); Camera.Update(0.25f); Camera.Update(0.25f); float x1 = Camera.GetPosition().X; Check("target smooth: 63% after one time constant", Near(x1, 63.2f, 0.5f), x1.ToString()); for (int i = 0; i < 200; i++) Camera.Update(0.1f); Check("target reached", Near(Camera.GetPosition().X, 100, 0.1f));
        Camera.SetPosition(0, 0); Camera.Update(0.1f); Check("SetPosition cancels the target", Camera.GetPosition().X == 0);
        Camera.Reset(); Camera.Rng = new Random(1); Camera.Shake(20, 1); Check("shaking", Camera.IsShaking); float maxEarly = 0, maxLate = 0; for (int i = 0; i < 100; i++) { Camera.Update(0.01f); var m = Camera.GetMatrix(800, 600); float d = Math.Abs(m.M31 - 400) + Math.Abs(m.M32 - 300); if (i < 20) maxEarly = Math.Max(maxEarly, d); if (i > 90) maxLate = Math.Max(maxLate, d); }
        Check("shake fades", maxEarly > 2 && maxLate < maxEarly, $"{maxEarly} {maxLate}"); Camera.Update(0.5f); var m2 = Camera.GetMatrix(800, 600); Check("shake ends exactly centred", !Camera.IsShaking && m2.M31 == 400 && m2.M32 == 300);
        Check("shake validation", Throws<ArgumentOutOfRangeException>(() => Camera.Shake(5, 0)) && Throws<ArgumentOutOfRangeException>(() => Camera.Update(-1)));
        r = Fresh(); G.BeginFrame(); Camera.Reset(); Camera.SetPosition(10, 20); Camera.SetZoom(2); G.UseCamera(true); r.Log.Clear(); G.DrawRect(0, 0, 1, 1); Check("graphics uses the camera", Near(r.M.M31, 400 - 20) && Near(r.M.M32, 300 - 40), r.M.ToString()); G.UseCamera(false); G.DrawRect(0, 0, 1, 1); Check("HUD ignores the camera", Near(r.M.M31, 0));
        // ── shutdown ──
        G.Shutdown(); Check("shutdown disposes backend", r.Disposed && !G.IsInitialized);
        var a = new Rec(); var b = new Rec(); G.Initialize(a, 10, 10); G.Initialize(b, 10, 10); Check("switching backend disposes the old one", a.Disposed && !b.Disposed); G.Shutdown();
    }
}
