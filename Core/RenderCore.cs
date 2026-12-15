using System.Drawing;
using System.Numerics;
namespace PrimeWave.Rendering;

// ═════════ PWE Graphics API — one interface for every platform ═════════
// Game code calls Graphics.* and Camera.*; they talk to an IRenderBackend:
//   Windows → DirectXBackend (Direct2D, see DirectXBackend.cs)      Android → a Vulkan backend (separate Android player project; it only has to implement IRenderBackend)
// This file has no UI or platform code, so it is tested on its own (Tests\RenderTests.cs).
// Everything here runs on the render thread (the one that draws frames); it is not thread safe.
// NOTE: the class is called Graphics on purpose (PWE API). It lives in PrimeWave.Rendering, so it never clashes with System.Drawing.Graphics.

public enum RenderApi { None, DirectX, Vulkan }

/// <summary>what a backend can do by itself. Brightness and Shadow are done by Graphics for every backend.</summary>
[Flags]
public enum RenderFeature { None = 0, Textures = 1, Blur = 2, Glow = 4, Shaders = 8, Antialiasing = 16, VSync = 32, Brightness = 64, Shadow = 128 }

public struct GpuInfo { public string Name, Vendor, Driver; public long MemoryMB; public override string ToString() => $"{Name} ({Vendor}), {MemoryMB} MB, driver {Driver}"; }
public struct RendererInfo { public RenderApi Api; public string ApiVersion, BackendName; public RenderFeature Features; public int MaxTextureSize; public override string ToString() => $"{BackendName} {Api} {ApiVersion}, features: {Features}, max texture {MaxTextureSize}"; }

/// <summary>effects that stay switched on for the following draw calls (Brightness and Shadow are applied by Graphics itself, the rest go to the backend)</summary>
public struct EffectState
{
    public float Brightness;                       // 1 = unchanged
    public float Blur;                             // radius in pixels, 0 = off
    public bool Shadow; public float ShadowDx, ShadowDy; public Color ShadowColor;
    public float Glow; public Color GlowColor;     // 0 = off
    public int Shader;                             // 0 = none
    public bool Antialiasing;
    public static EffectState Default => new() { Brightness = 1, ShadowColor = Color.FromArgb(120, 0, 0, 0), GlowColor = Color.White, Antialiasing = true };
}

public interface IRenderBackend : IDisposable
{
    string Name { get; }
    RenderApi Api { get; }
    RenderFeature Features { get; }
    void Initialize(int width, int height);
    void Resize(int width, int height);
    void SetVSync(bool on);
    void BeginFrame();
    void EndFrame();
    void Clear(Color c);
    /// <summary>matrix (row vectors, like System.Numerics) from drawing coordinates to screen pixels; valid until the next call</summary>
    void SetTransform(Matrix3x2 m);
    void FillRect(RectangleF r, Color c);
    void FillEllipse(RectangleF r, Color c);
    void StrokeRect(RectangleF r, Color c, float width);
    void StrokeEllipse(RectangleF r, Color c, float width);
    void DrawLine(PointF a, PointF b, Color c, float width);
    void DrawText(string text, float size, PointF pos, Color c, bool bold);
    SizeF MeasureText(string text, float size, bool bold);
    int LoadTexture(string path);                  // returns a backend handle > 0
    void UnloadTexture(int handle);
    SizeF TextureSize(int handle);
    /// <param name="src">part of the texture; RectangleF.Empty = the whole texture</param>
    void DrawTexture(int handle, RectangleF src, RectangleF dst, Color tint, float opacity);
    int LoadShader(string source);                 // returns a handle > 0; Shaders feature only
    void UnloadShader(int handle);
    void SetEffects(in EffectState fx);            // Blur, Glow, Shader, Antialiasing (what the backend declared in Features)
    GpuInfo GetGpuInfo();
    RendererInfo GetRendererInfo();
}

public static class Graphics
{
    static IRenderBackend be; static int sw, sh;
    static float px, py, rot, scx = 1, scy = 1, ox, oy, opacity = 1; static Color color = Color.White; static EffectState fx = EffectState.Default;
    static bool vsync = true, useCamera = true; static int fpsLimit; static long frameStart; static bool inFrame;
    static readonly Dictionary<string, int> images = new(); static readonly Dictionary<string, (int h, int refs)> tex = new(); static readonly Dictionary<int, string> texPath = new(); static readonly HashSet<int> shaders = new();
    static readonly Stack<(float, float, float, float, float, float, float, float, Color, EffectState, bool)> stack = new();
    /// <summary>time source and sleep, replaceable for tests</summary>
    public static Func<long> Clock = () => System.Diagnostics.Stopwatch.GetTimestamp() * 1000 / System.Diagnostics.Stopwatch.Frequency;
    public static Action<int> Sleep = ms => Thread.Sleep(ms);
    public static event Action<int, int> ScreenResized;

    public static IRenderBackend Backend => be;
    public static bool IsInitialized => be != null;
    static IRenderBackend B => be ?? throw new InvalidOperationException("Graphics.Initialize() has not been called");
    static void CheckSize(int w, int h) { if (w < 1 || h < 1 || w > 16384 || h > 16384) throw new ArgumentOutOfRangeException(nameof(w), $"Screen size must be from 1x1 to 16384x16384, got {w}x{h}"); }

    // ───── 1. screen ─────
    public static void Initialize(IRenderBackend backend, int width, int height)
    {
        if (backend == null) throw new ArgumentNullException(nameof(backend)); CheckSize(width, height);
        if (be != null && !ReferenceEquals(be, backend)) Shutdown();
        inFrame = false; be = backend; sw = width; sh = height; be.Initialize(width, height); ResetState(); Camera.Reset(); fpsLimit = 0; vsync = true;
    }
    public static void Shutdown() { if (be == null) return; try { be.Dispose(); } finally { inFrame = false; be = null; tex.Clear(); texPath.Clear(); shaders.Clear(); images.Clear(); ResetState(); } }
    public static void SetResolution(int width, int height) { var b = B; CheckSize(width, height); sw = width; sh = height; b.Resize(width, height); ScreenResized?.Invoke(width, height); }
    public static Size GetScreenSize() => new(sw, sh);
    public static void SetVSync(bool on) { var b = B; if (!b.Features.HasFlag(RenderFeature.VSync)) throw new NotSupportedException(Unsupported("VSync")); vsync = on; b.SetVSync(on); }
    /// <summary>0 = no limit. With VSync on the monitor limits the frames anyway.</summary>
    public static void SetFPSLimit(int fps) { if (fps < 0 || fps > 1000) throw new ArgumentOutOfRangeException(nameof(fps), "FPS limit must be 0 (no limit) or 1..1000"); fpsLimit = fps; }
    public static int GetFPSLimit() => fpsLimit;
    public static void Clear(Color c) { var b = B; b.Clear(c); }

    // frame: BeginFrame() … draw … EndFrame() (EndFrame waits so that the FPS limit is kept; returns the milliseconds it waited)
    public static void BeginFrame() { var b = B; frameStart = Clock(); b.BeginFrame(); inFrame = true; Apply(); }
    public static int EndFrame()
    {
        var b = B; b.EndFrame(); inFrame = false; int waited = 0;
        if (fpsLimit > 0 && !vsync) { long target = 1000 / fpsLimit, used = Clock() - frameStart; if (used < target) { waited = (int)(target - used); Sleep(waited); } }
        return waited;
    }

    // ───── 2. drawing (coordinates are local to the transform set by SetPosition / SetRotation / SetScale / SetOrigin) ─────
    static Matrix3x2 Local() => Matrix3x2.CreateTranslation(-ox, -oy) * Matrix3x2.CreateScale(scx, scy) * Matrix3x2.CreateRotation(rot * MathF.PI / 180f) * Matrix3x2.CreateTranslation(px, py);
    /// <summary>drawing coordinates → screen pixels (local transform, then the camera)</summary>
    public static Matrix3x2 GetMatrix() => useCamera ? Local() * Camera.GetMatrix(sw, sh) : Local();
    static void Apply() { B.SetTransform(GetMatrix()); B.SetEffects(in fx); }
    static Color Tint(Color c) { int a = (int)(c.A * opacity); float k = fx.Brightness; return Color.FromArgb(Math.Clamp(a, 0, 255), Br(c.R, k), Br(c.G, k), Br(c.B, k)); }
    static int Br(int v, float k) => Math.Clamp((int)MathF.Round(v * k), 0, 255);
    static Color Shade(Color c) { int a = (int)(c.A * opacity); return Color.FromArgb(Math.Clamp(a, 0, 255), c); }
    static void NeedFrame() { if (!inFrame) throw new InvalidOperationException("Draw calls are allowed between Graphics.BeginFrame() and Graphics.EndFrame()"); }
    // shadow = the same shape once more, moved and drawn first
    static void WithShadow(Action<PointF, Color> draw, Color own)
    {
        if (fx.Shadow) { var m = GetMatrix(); B.SetTransform(Matrix3x2.CreateTranslation(fx.ShadowDx, fx.ShadowDy) * m); draw(PointF.Empty, Color.FromArgb((int)(fx.ShadowColor.A * opacity), fx.ShadowColor)); B.SetTransform(m); }
        draw(PointF.Empty, own);
    }
    public static void DrawRect(float x, float y, float w, float h, bool filled = true, float lineWidth = 1f)
    { NeedFrame(); var r = new RectangleF(x, y, w, h); WithShadow((_, c) => { if (filled) B.FillRect(r, c); else B.StrokeRect(r, c, lineWidth); }, Tint(color)); }
    public static void DrawCircle(float cx, float cy, float radius, bool filled = true, float lineWidth = 1f)
    { NeedFrame(); if (radius < 0) throw new ArgumentOutOfRangeException(nameof(radius), "Radius cannot be negative"); var r = new RectangleF(cx - radius, cy - radius, radius * 2, radius * 2); WithShadow((_, c) => { if (filled) B.FillEllipse(r, c); else B.StrokeEllipse(r, c, lineWidth); }, Tint(color)); }
    public static void DrawLine(float x1, float y1, float x2, float y2, float lineWidth = 1f)
    { NeedFrame(); WithShadow((_, c) => B.DrawLine(new PointF(x1, y1), new PointF(x2, y2), c, lineWidth), Tint(color)); }
    public static void DrawText(string text, float x, float y, float size = 16, bool bold = false)
    { NeedFrame(); if (string.IsNullOrEmpty(text)) return; WithShadow((_, c) => B.DrawText(text, size, new PointF(x, y), c, bold), Tint(color)); }
    public static SizeF MeasureText(string text, float size = 16, bool bold = false) => B.MeasureText(text ?? "", size, bold);
    /// <summary>sprite = a loaded texture at (x, y), its own size or w × h</summary>
    public static void DrawSprite(int texture, float x, float y, float w = 0, float h = 0) => DrawTexture(texture, RectangleF.Empty, RectangleF.Empty, x, y, w, h);
    /// <summary>a part (src) of a texture into the rectangle dst</summary>
    public static void DrawTexture(int texture, RectangleF src, RectangleF dst) => DrawTexture(texture, src, dst, 0, 0, 0, 0);
    static void DrawTexture(int texture, RectangleF src, RectangleF dst, float x, float y, float w, float h)
    {
        NeedFrame(); if (!texPath.ContainsKey(texture)) throw new ArgumentException($"Unknown texture handle {texture} (Graphics.LoadTexture returns the handles)", nameof(texture));
        if (dst == RectangleF.Empty) { var s = B.TextureSize(texture); var sz = src == RectangleF.Empty ? s : src.Size; dst = new RectangleF(x, y, w > 0 ? w : sz.Width, h > 0 ? h : sz.Height); }
        var tint = Tint(Color.FromArgb(255, color)); var sh0 = fx.Shadow;
        if (sh0) { var m = GetMatrix(); B.SetTransform(Matrix3x2.CreateTranslation(fx.ShadowDx, fx.ShadowDy) * m); B.DrawTexture(Map(texture), src, dst, Color.FromArgb(255, fx.ShadowColor.R, fx.ShadowColor.G, fx.ShadowColor.B), opacity * fx.ShadowColor.A / 255f); B.SetTransform(m); }
        B.DrawTexture(Map(texture), src, dst, Color.FromArgb(255, tint), opacity * color.A / 255f);
    }
    /// <summary>convenience: loads the file once (cached by path) and draws it</summary>
    public static void DrawImage(string path, float x, float y, float w = 0, float h = 0)
    { var key = (path ?? "").ToLowerInvariant(); if (!images.TryGetValue(key, out var t)) images[key] = t = LoadTexture(path); DrawSprite(t, x, y, w, h); }
    /// <summary>unloads the images that DrawImage kept in memory</summary>
    public static void ReleaseImages() { foreach (var t in images.Values.ToList()) UnloadTexture(t); images.Clear(); }
    static int Map(int pub) => pub;   // public handles are the backend handles

    // ───── 3. transform and colour (they stay until changed; see ResetState / PushState) ─────
    public static void SetPosition(float x, float y) { px = x; py = y; if (inFrame) Apply(); }
    public static void SetRotation(float degrees) { rot = degrees; if (inFrame) Apply(); }
    public static void SetScale(float sx, float sy) { if (sx == 0 || sy == 0) throw new ArgumentOutOfRangeException(nameof(sx), "Scale cannot be 0"); scx = sx; scy = sy; if (inFrame) Apply(); }
    public static void SetOrigin(float x, float y) { ox = x; oy = y; if (inFrame) Apply(); }
    public static void SetOpacity(float a) { if (a < 0 || a > 1) throw new ArgumentOutOfRangeException(nameof(a), "Opacity must be from 0 to 1"); opacity = a; }
    public static void SetColor(Color c) { color = c; }
    public static void SetColor(int r, int g, int b, int a = 255) { foreach (var v in new[] { r, g, b, a }) if (v < 0 || v > 255) throw new ArgumentOutOfRangeException(nameof(r), "Colour values must be from 0 to 255"); color = Color.FromArgb(a, r, g, b); }
    /// <summary>false: the next draw calls ignore the camera (HUD, menus)</summary>
    public static void UseCamera(bool on) { useCamera = on; if (inFrame) Apply(); }
    public static void ResetState() { px = py = rot = ox = oy = 0; scx = scy = 1; opacity = 1; color = Color.White; fx = EffectState.Default; useCamera = true; stack.Clear(); if (inFrame) Apply(); }
    public static void PushState() => stack.Push((px, py, rot, scx, scy, ox, oy, opacity, color, fx, useCamera));
    public static void PopState() { if (stack.Count == 0) throw new InvalidOperationException("PopState() without PushState()"); (px, py, rot, scx, scy, ox, oy, opacity, color, fx, useCamera) = stack.Pop(); if (inFrame) Apply(); }

    // ───── 4. effects ─────
    static string Unsupported(string what) => $"The {be?.Name ?? "current"} renderer ({be?.Api}) does not support {what}. Check Graphics.GetRendererInfo().Features before using it.";
    static void Need(RenderFeature f, string what) { if (!B.Features.HasFlag(f)) throw new NotSupportedException(Unsupported(what)); }
    /// <summary>1 = unchanged, 0 = black, 2 = twice as bright (done for every backend by changing the drawing colours)</summary>
    public static void SetBrightness(float b) { if (b < 0 || b > 4) throw new ArgumentOutOfRangeException(nameof(b), "Brightness must be from 0 to 4 (1 = unchanged)"); fx.Brightness = b; }
    public static void SetBlur(float radius) { if (radius < 0) throw new ArgumentOutOfRangeException(nameof(radius)); if (radius > 0) Need(RenderFeature.Blur, "Blur"); fx.Blur = radius; if (inFrame) Apply(); }
    public static void SetShadow(bool on, float dx = 4, float dy = 4, Color? color = null) { fx.Shadow = on; fx.ShadowDx = dx; fx.ShadowDy = dy; if (color.HasValue) fx.ShadowColor = color.Value; }
    public static void SetGlow(float intensity, Color? color = null) { if (intensity < 0) throw new ArgumentOutOfRangeException(nameof(intensity)); if (intensity > 0) Need(RenderFeature.Glow, "Glow"); fx.Glow = intensity; if (color.HasValue) fx.GlowColor = color.Value; if (inFrame) Apply(); }
    /// <param name="shader">a handle from LoadShader, 0 = no shader</param>
    public static void SetShader(int shader) { if (shader != 0) { Need(RenderFeature.Shaders, "Shaders"); if (!shaders.Contains(shader)) throw new ArgumentException($"Unknown shader handle {shader}", nameof(shader)); } fx.Shader = shader; if (inFrame) Apply(); }
    public static void SetAntialiasing(bool on) { if (!on && !B.Features.HasFlag(RenderFeature.Antialiasing)) { fx.Antialiasing = false; return; } if (on) Need(RenderFeature.Antialiasing, "Antialiasing"); fx.Antialiasing = on; if (inFrame) Apply(); }
    public static EffectState GetEffects() => fx;

    // ───── 6. resources ─────
    /// <summary>loads an image file; the same path returns the same handle (counted: every LoadTexture needs one UnloadTexture)</summary>
    public static int LoadTexture(string path)
    {
        var b = B; if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Texture path is empty", nameof(path)); var key = path.ToLowerInvariant();
        if (tex.TryGetValue(key, out var e)) { tex[key] = (e.h, e.refs + 1); return e.h; }
        int h = b.LoadTexture(path); if (h <= 0) throw new InvalidOperationException("The renderer could not load the texture: " + path);
        tex[key] = (h, 1); texPath[h] = key; return h;
    }
    public static void UnloadTexture(int handle)
    {
        var b = B; if (!texPath.TryGetValue(handle, out var key)) throw new ArgumentException($"Unknown texture handle {handle}", nameof(handle));
        var e = tex[key]; if (e.refs > 1) { tex[key] = (e.h, e.refs - 1); return; }
        tex.Remove(key); texPath.Remove(handle); b.UnloadTexture(handle);
    }
    public static SizeF GetTextureSize(int handle) { if (!texPath.ContainsKey(handle)) throw new ArgumentException($"Unknown texture handle {handle}", nameof(handle)); return B.TextureSize(handle); }
    /// <summary>loads a shader file (HLSL on Windows, SPIR-V / GLSL on Android: the backend decides)</summary>
    public static int LoadShader(string path)
    {
        var b = B; Need(RenderFeature.Shaders, "Shaders"); if (!File.Exists(path)) throw new FileNotFoundException("Shader file not found: " + path);
        int h = b.LoadShader(File.ReadAllText(path)); if (h <= 0) throw new InvalidOperationException("The renderer could not compile the shader: " + path); shaders.Add(h); return h;
    }
    public static void UnloadShader(int handle) { var b = B; if (!shaders.Remove(handle)) throw new ArgumentException($"Unknown shader handle {handle}", nameof(handle)); if (fx.Shader == handle) fx.Shader = 0; b.UnloadShader(handle); }
    public static GpuInfo GetGPUInfo() => B.GetGpuInfo();
    public static RendererInfo GetRendererInfo() { var i = B.GetRendererInfo(); i.Features |= RenderFeature.Brightness | RenderFeature.Shadow; return i; }
}

/// <summary>5. camera: what part of the world is on the screen. Call Camera.Update(dt) once per frame (dt in seconds).</summary>
public static class Camera
{
    static float x, y, zoom = 1, rot, tx, ty, follow; static bool hasTarget; static float shakeI, shakeT, shakeLen; static Vector2 shake;
    /// <summary>random source of the shake (a fixed seed makes tests repeatable)</summary>
    public static Random Rng = new();
    public static void Reset() { x = y = rot = 0; zoom = 1; hasTarget = false; shakeI = shakeT = shakeLen = 0; shake = default; }
    /// <summary>the world point that is in the centre of the screen</summary>
    public static void SetPosition(float px, float py) { x = px; y = py; hasTarget = false; }
    public static PointF GetPosition() => new(x, y);
    public static void SetZoom(float z) { if (!(z > 0.01f && z <= 100f)) throw new ArgumentOutOfRangeException(nameof(z), "Zoom must be from 0.01 to 100 (1 = normal)"); zoom = z; }
    public static float GetZoom() => zoom;
    public static void SetRotation(float degrees) { rot = degrees; }
    /// <summary>follow a point; smoothness 0 = jump at once, otherwise the larger the value the slower the camera catches up (seconds to cover ~63% of the distance)</summary>
    public static void SetTarget(float targetX, float targetY, float smoothness = 0) { if (smoothness < 0) throw new ArgumentOutOfRangeException(nameof(smoothness)); tx = targetX; ty = targetY; follow = smoothness; hasTarget = true; if (smoothness == 0) { x = tx; y = ty; } }
    public static void ClearTarget() => hasTarget = false;
    /// <summary>shake in pixels; the strength fades out until the end of duration (seconds)</summary>
    public static void Shake(float intensity, float duration) { if (intensity < 0 || duration <= 0) throw new ArgumentOutOfRangeException(nameof(intensity), "Shake needs intensity >= 0 and duration > 0"); shakeI = intensity; shakeLen = shakeT = duration; }
    public static bool IsShaking => shakeT > 0;
    public static void Update(float dt)
    {
        if (dt < 0) throw new ArgumentOutOfRangeException(nameof(dt)); if (dt > 0.25f) dt = 0.25f;
        if (hasTarget && follow > 0) { float k = 1 - MathF.Exp(-dt / follow); x += (tx - x) * k; y += (ty - y) * k; } else if (hasTarget) { x = tx; y = ty; }
        if (shakeT > 0) { shakeT = Math.Max(0, shakeT - dt); float k = shakeLen > 0 ? shakeT / shakeLen : 0; float a = shakeI * k; shake = new Vector2((float)(Rng.NextDouble() * 2 - 1) * a, (float)(Rng.NextDouble() * 2 - 1) * a); if (shakeT == 0) shake = default; }
    }
    /// <summary>world → screen: the camera position goes to the screen centre, then rotation and zoom</summary>
    public static Matrix3x2 GetMatrix(int screenW, int screenH) =>
        Matrix3x2.CreateTranslation(-x, -y) * Matrix3x2.CreateRotation(-rot * MathF.PI / 180f) * Matrix3x2.CreateScale(zoom) * Matrix3x2.CreateTranslation(screenW / 2f + shake.X, screenH / 2f + shake.Y);
    /// <summary>screen pixel → world point (for the mouse and touches)</summary>
    public static PointF ScreenToWorld(float sx, float sy, int screenW, int screenH)
    { if (!Matrix3x2.Invert(GetMatrix(screenW, screenH), out var inv)) return new PointF(x, y); var p = Vector2.Transform(new Vector2(sx, sy), inv); return new PointF(p.X, p.Y); }
}
