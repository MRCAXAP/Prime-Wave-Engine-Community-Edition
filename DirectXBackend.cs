using System.Drawing;
using System.Numerics;
namespace PrimeWave.Rendering;

/// <summary>Windows backend of the PWE Graphics API: Direct2D through the engine's Gfx class.
/// Supported by itself: textures, antialiasing is always on. Not supported yet (Graphics throws NotSupportedException when they are switched on): Blur, Glow, Shaders, VSync switch.
/// Brightness and Shadow work on every backend (they are done by Graphics).</summary>
public class DirectXBackend : IRenderBackend
{
    readonly Gfx g; readonly Dictionary<int, Image> imgs = new(); readonly Dictionary<(int, RectangleF), Image> parts = new(); int next = 1;
    /// <param name="gfx">the Direct2D surface the scene is drawn on (SceneView creates it)</param>
    public DirectXBackend(Gfx gfx) { g = gfx ?? throw new ArgumentNullException(nameof(gfx)); }
    public string Name => "PWE DirectX (Direct2D)"; public RenderApi Api => RenderApi.DirectX; public RenderFeature Features => RenderFeature.Textures | RenderFeature.Antialiasing;
    public void Initialize(int width, int height) { if (g.Width != width || g.Height != height) g.Resize(width, height); }
    public void Resize(int width, int height) => g.Resize(width, height);
    public void SetVSync(bool on) { }
    public void BeginFrame() => g.Begin();
    public void EndFrame() => g.End(true);
    public void Clear(Color c) => g.Clear(c);
    public void SetTransform(Matrix3x2 m) => g.SetMatrix(m);
    public void FillRect(RectangleF r, Color c) => g.Fill(r, c);
    public void FillEllipse(RectangleF r, Color c) => g.FillEllipse(r, c);
    public void StrokeRect(RectangleF r, Color c, float width) => g.Stroke(r, c, width);
    public void StrokeEllipse(RectangleF r, Color c, float width) => g.StrokeEllipse(r, c, width);
    public void DrawLine(PointF a, PointF b, Color c, float width) => g.Line(a, b, c, width);
    public void DrawText(string text, float size, PointF pos, Color c, bool bold) => g.Text(text, size, pos, c, bold);
    public SizeF MeasureText(string text, float size, bool bold) => Gfx.Measure(text, size, bold);
    public int LoadTexture(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("Texture file not found: " + path);
        using var fs = File.OpenRead(path); using var raw = Image.FromStream(fs); var id = next++; imgs[id] = new Bitmap(raw); return id;
    }
    public void UnloadTexture(int handle)
    {
        if (imgs.Remove(handle, out var im)) { g.Forget(im); im.Dispose(); }
        foreach (var k in parts.Keys.Where(k => k.Item1 == handle).ToList()) { g.Forget(parts[k]); parts[k].Dispose(); parts.Remove(k); }
    }
    public SizeF TextureSize(int handle) => imgs.TryGetValue(handle, out var im) ? im.Size : throw new ArgumentException("Unknown texture " + handle);
    public void DrawTexture(int handle, RectangleF src, RectangleF dst, Color tint, float opacity)
    {
        if (!imgs.TryGetValue(handle, out var im)) throw new ArgumentException("Unknown texture " + handle);
        if (src != RectangleF.Empty)   // a part of the texture is cut out once and kept
        {
            if (!parts.TryGetValue((handle, src), out var part)) { var bmp = new Bitmap((int)Math.Max(1, src.Width), (int)Math.Max(1, src.Height)); using (var gr = System.Drawing.Graphics.FromImage(bmp)) gr.DrawImage(im, new RectangleF(0, 0, bmp.Width, bmp.Height), src, GraphicsUnit.Pixel); parts[(handle, src)] = part = bmp; }
            im = part;
        }
        if (tint.R == 255 && tint.G == 255 && tint.B == 255) g.Draw(im, dst, opacity); else g.DrawTinted(im, dst, tint, opacity);
    }
    public int LoadShader(string source) => throw new NotSupportedException("The DirectX backend does not support shaders yet");
    public void UnloadShader(int handle) { }
    public void SetEffects(in EffectState fx) { }
    public GpuInfo GetGpuInfo() => new() { Name = "Direct2D device", Vendor = "unknown (the engine does not query the adapter)", Driver = "n/a", MemoryMB = 0 };
    public RendererInfo GetRendererInfo() => new() { Api = RenderApi.DirectX, ApiVersion = "Direct2D 1.1", BackendName = Name, Features = Features, MaxTextureSize = 16384 };
    public void Dispose() { foreach (var im in imgs.Values) { g.Forget(im); im.Dispose(); } foreach (var im in parts.Values) { g.Forget(im); im.Dispose(); } imgs.Clear(); parts.Clear(); }
}
