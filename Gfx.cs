// ═════════ Gfx — DirectX 2D (Direct2D 1.1 + Direct3D 11 + DirectWrite) ═════════
// Prime Wave Engine 0.9 beta 4: the scene is drawn on the GPU. EVERYTHING that touches DirectX lives in this file;
// SceneView only calls the small API below (Fill / Line / Draw / Text / Push / Post …).
// Library: Vortice.Windows 3.x (Vortice.Direct2D1, Vortice.Direct3D11, Vortice.DirectWrite, Vortice.DXGI).
// If your Vortice version names something differently, fix it here — nowhere else.
using System.Drawing.Imaging;
using System.Numerics;
using System.Runtime.InteropServices;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DirectWrite;
using Vortice.DXGI;

namespace PrimeWave;

public enum Ln { Solid, Dash, Dot }

public sealed class Gfx : IDisposable
{
    // ── tiny conversion helpers (the only places that depend on Vortice's rect/color structs) ──
    static Vortice.RawRectF Rc(RectangleF r) => new(r.Left, r.Top, r.Right, r.Bottom);
    static Vortice.Mathematics.Color4 Col(Color c, float a = 1f) => new(c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f * a);
    static Vector2 V(PointF p) => new(p.X, p.Y);
    static Vortice.DCommon.PixelFormat PF => new(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
    static Vortice.Mathematics.Matrix5x4 M5(System.Drawing.Imaging.ColorMatrix m) => new(
        m[0, 0], m[0, 1], m[0, 2], m[0, 3], m[1, 0], m[1, 1], m[1, 2], m[1, 3], m[2, 0], m[2, 1], m[2, 2], m[2, 3],
        m[3, 0], m[3, 1], m[3, 2], m[3, 3], m[4, 0], m[4, 1], m[4, 2], m[4, 3]);   // GDI+ and Direct2D use the same row layout; D2D just has no last column

    ID3D11Device dev; ID3D11DeviceContext ctx; IDXGISwapChain1 sc; ID2D1Factory1 fac; ID2D1Device d2dDev; ID2D1DeviceContext dc;
    ID2D1Bitmap1 back, off, staging; ID2D1SolidColorBrush brush; ID2D1StrokeStyle dash, dot; ID2D1BitmapBrush chk;
    int W, H; readonly Stack<Matrix3x2> mats = new();
    class Ent { public ID2D1Bitmap1 B; public int W, H; }
    readonly Dictionary<Image, Ent> ents = new();
    static Bitmap checker;

    public int Width => W; public int Height => H;

    public Gfx(IntPtr hwnd, int w, int h)
    {
        W = Math.Max(1, w); H = Math.Max(1, h);
        var levels = new[] { FeatureLevel.Level_11_1, FeatureLevel.Level_11_0, FeatureLevel.Level_10_1, FeatureLevel.Level_10_0 };
        var r = D3D11.D3D11CreateDevice(null, DriverType.Hardware, DeviceCreationFlags.BgraSupport, levels, out dev, out _, out ctx);
        if (r.Failure) r = D3D11.D3D11CreateDevice(null, DriverType.Warp, DeviceCreationFlags.BgraSupport, levels, out dev, out _, out ctx);   // no GPU → software DirectX
        if (r.Failure) throw new InvalidOperationException("DirectX 11 device: " + r);
        using var dxgiDev = dev.QueryInterface<IDXGIDevice>();
        using var adapter = dxgiDev.GetAdapter();
        using var dxf = adapter.GetParent<IDXGIFactory2>();
        var desc = new SwapChainDescription1
        {
            Width = W, Height = H, Format = Format.B8G8R8A8_UNorm, SampleDescription = new SampleDescription(1, 0), BufferUsage = Usage.RenderTargetOutput,
            BufferCount = 2, Scaling = Scaling.Stretch, SwapEffect = SwapEffect.FlipSequential, AlphaMode = Vortice.DXGI.AlphaMode.Ignore
        };
        sc = dxf.CreateSwapChainForHwnd(dev, hwnd, desc);
        fac = Vortice.Direct2D1.D2D1.D2D1CreateFactory<ID2D1Factory1>();
        d2dDev = fac.CreateDevice(dxgiDev);
        dc = d2dDev.CreateDeviceContext(DeviceContextOptions.None);
        dc.UnitMode = UnitMode.Pixels; dc.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
        brush = dc.CreateSolidColorBrush(new Vortice.Mathematics.Color4(1, 1, 1, 1));
        dash = fac.CreateStrokeStyle(new StrokeStyleProperties { DashStyle = Vortice.Direct2D1.DashStyle.Dash });
        dot = fac.CreateStrokeStyle(new StrokeStyleProperties { DashStyle = Vortice.Direct2D1.DashStyle.Dot });
        MakeTarget();
    }

    void MakeTarget()
    {
        using var surf = sc.GetBuffer<IDXGISurface>(0);
        back = dc.CreateBitmapFromDxgiSurface(surf, new BitmapProperties1(PF, 96, 96, BitmapOptions.Target | BitmapOptions.CannotDraw));
        dc.Target = back;
    }

    public void Resize(int w, int h)
    {
        w = Math.Max(1, w); h = Math.Max(1, h); if (w == W && h == H) return;
        W = w; H = h; dc.Target = null; back?.Dispose(); back = null; off?.Dispose(); off = null; staging?.Dispose(); staging = null;
        sc.ResizeBuffers(0, W, H, Format.Unknown, SwapChainFlags.None); MakeTarget();
    }

    // ── frame ──
    public void Begin() { dc.Target = back; dc.BeginDraw(); mats.Clear(); dc.Transform = Matrix3x2.Identity; }
    /// <summary>false = the GPU device was lost/removed: the owner must dispose this Gfx and create a new one.</summary>
    public bool End(bool present = true)
    {
        try { dc.EndDraw(); if (present && sc.Present(0, PresentFlags.None).Failure) return false; return true; } catch { return false; }
    }

    // ── shapes ──
    void B(Color c, float a = 1f) { brush.Color = Col(c, a); }
    ID2D1StrokeStyle St(Ln l) => l == Ln.Dash ? dash : l == Ln.Dot ? dot : null;
    public void Clear(Color c) => dc.Clear(Col(c));
    public void Fill(RectangleF r, Color c) { B(c); dc.FillRectangle(Rc(r), brush); }
    public void FillEllipse(RectangleF r, Color c) { B(c); dc.FillEllipse(new Ellipse(new Vector2(r.X + r.Width / 2, r.Y + r.Height / 2), r.Width / 2, r.Height / 2), brush); }
    public void FillRound(RectangleF r, float rad, Color c) { B(c); dc.FillRoundedRectangle(new RoundedRectangle(Rc(r), rad, rad), brush); }
    public void Stroke(RectangleF r, Color c, float w = 1f, Ln l = Ln.Solid) { B(c); dc.DrawRectangle(Rc(r), brush, w, St(l)); }
    public void StrokeRound(RectangleF r, float rad, Color c, float w = 1f, Ln l = Ln.Solid) { B(c); dc.DrawRoundedRectangle(new RoundedRectangle(Rc(r), rad, rad), brush, w, St(l)); }
    public void StrokeEllipse(RectangleF r, Color c, float w = 1f, Ln l = Ln.Solid) { B(c); dc.DrawEllipse(new Ellipse(new Vector2(r.X + r.Width / 2, r.Y + r.Height / 2), r.Width / 2, r.Height / 2), brush, w, St(l)); }
    public void Line(PointF a, PointF b, Color c, float w = 1f, Ln l = Ln.Solid) { B(c); dc.DrawLine(V(a), V(b), brush, w, St(l)); }

    /// <summary>Missing-texture placeholder: acid green + black checker (same as before).</summary>
    public void FillChecker(RectangleF r, bool ellipse)
    {
        if (chk == null)
        {
            if (checker == null)
            {
                checker = new Bitmap(16, 16, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using var g = Graphics.FromImage(checker); g.Clear(Color.Black); using var b = new SolidBrush(Color.FromArgb(57, 255, 20)); g.FillRectangle(b, 0, 0, 8, 8); g.FillRectangle(b, 8, 8, 8, 8);
            }
            chk = dc.CreateBitmapBrush(Get(checker, false), new BitmapBrushProperties { ExtendModeX = ExtendMode.Wrap, ExtendModeY = ExtendMode.Wrap, InterpolationMode = BitmapInterpolationMode.NearestNeighbor });
        }
        chk.Transform = Matrix3x2.CreateTranslation(r.X, r.Y);
        if (ellipse) dc.FillEllipse(new Ellipse(new Vector2(r.X + r.Width / 2, r.Y + r.Height / 2), r.Width / 2, r.Height / 2), chk); else dc.FillRectangle(Rc(r), chk);
    }

    // ── transform / clip ──
    /// <summary>Move to (x,y) and rotate by deg — like TranslateTransform + RotateTransform. Pop() restores.</summary>
    public void Push(float x, float y, float deg) { var cur = dc.Transform; mats.Push(cur); dc.Transform = Matrix3x2.CreateRotation(deg * MathF.PI / 180f) * Matrix3x2.CreateTranslation(x, y) * cur; }
    public void Pop() { if (mats.Count > 0) dc.Transform = mats.Pop(); }
    /// <summary>beta 8: sets the whole transform (used by PrimeWave.Rendering.DirectXBackend)</summary>
    public void SetMatrix(System.Numerics.Matrix3x2 m) { dc.Transform = m; }
    public void PushClip(RectangleF r) => dc.PushAxisAlignedClip(Rc(r), Vortice.Direct2D1.AntialiasMode.PerPrimitive);
    public void PopClip() => dc.PopAxisAlignedClip();

    // ── pictures (System.Drawing images are uploaded to the GPU once and cached) ──
    ID2D1Bitmap1 Get(Image im, bool refresh)
    {
        if (ents.TryGetValue(im, out var e))
        {
            if (e.W == im.Width && e.H == im.Height) { if (refresh) Upload(im, e.B); return e.B; }
            e.B.Dispose(); ents.Remove(im);
        }
        var bm = im as Bitmap ?? new Bitmap(im); var rect = new Rectangle(0, 0, bm.Width, bm.Height);
        var d = bm.LockBits(rect, ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        try { var nb = dc.CreateBitmap(new Vortice.Mathematics.SizeI(bm.Width, bm.Height), d.Scan0, d.Stride, new BitmapProperties1(PF, 96, 96, BitmapOptions.None)); ents[im] = new Ent { B = nb, W = bm.Width, H = bm.Height }; return nb; }
        finally { bm.UnlockBits(d); if (!ReferenceEquals(bm, im)) bm.Dispose(); }
    }
    void Upload(Image im, ID2D1Bitmap1 target)
    {
        var bm = im as Bitmap ?? new Bitmap(im); var d = bm.LockBits(new Rectangle(0, 0, bm.Width, bm.Height), ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        try { target.CopyFromMemory(d.Scan0, d.Stride); } finally { bm.UnlockBits(d); if (!ReferenceEquals(bm, im)) bm.Dispose(); }
    }
    /// <summary>Forget the GPU copy of an image (call when the picture is replaced or disposed).</summary>
    public void Forget(Image im) { if (im != null && ents.Remove(im, out var e)) e.B.Dispose(); }
    /// <param name="refresh">the pixels of im changed since last time → upload again</param>
    public void Draw(Image im, RectangleF dst, float opacity = 1f, bool smooth = true, bool refresh = false)
    {
        if (im == null) return;
        dc.DrawBitmap(Get(im, refresh), Rc(dst), opacity, smooth ? Vortice.Direct2D1.InterpolationMode.Linear : Vortice.Direct2D1.InterpolationMode.NearestNeighbor, null, null);
    }
    /// <summary>A picture that only gives its shape: every pixel gets the colour tint, alpha is multiplied by alpha (edge glow).</summary>
    public void DrawTinted(Image im, RectangleF dst, Color tint, float alpha)
    {
        using var fx = new Vortice.Direct2D1.Effects.ColorMatrix(dc);
        fx.SetInput(0, Get(im, false), true);
        fx.Matrix = new Vortice.Mathematics.Matrix5x4(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, alpha, tint.R / 255f, tint.G / 255f, tint.B / 255f, 0);
        fx.AlphaMode = Vortice.Direct2D1.ColorMatrixAlphaMode.Straight;
        var cur = dc.Transform; dc.Transform = Matrix3x2.CreateScale(dst.Width / im.Width, dst.Height / im.Height) * Matrix3x2.CreateTranslation(dst.X, dst.Y) * cur;
        dc.DrawImage(fx); dc.Transform = cur;
    }

    // ── text (DirectWrite) ──
    static IDWriteFactory dw; static readonly Dictionary<(string, int, bool), IDWriteTextFormat> fmts = new();
    static IDWriteTextFormat Fmt(string family, float px, bool bold)
    {
        dw ??= Vortice.DirectWrite.DWrite.DWriteCreateFactory<IDWriteFactory>();
        var key = (family, (int)MathF.Round(px * 10), bold);
        if (!fmts.TryGetValue(key, out var f)) fmts[key] = f = dw.CreateTextFormat(family, bold ? FontWeight.Bold : FontWeight.Normal, Vortice.DirectWrite.FontStyle.Normal, FontStretch.Normal, px);
        return f;
    }
    /// <summary>points → pixels (the old code used GDI+ point sizes)</summary>
    public static float Px(float pt) => pt * 96f / 72f;
    public static SizeF Measure(string t, float px, bool bold = false, string family = "Segoe UI")
    {
        var f = Fmt(family, px, bold); using var l = dw.CreateTextLayout(t ?? "", f, 100000f, 100000f); var m = l.Metrics;
        return new SizeF(m.WidthIncludingTrailingWhitespace, m.Height);
    }
    public void Text(string t, float px, PointF p, Color c, bool bold = false, string family = "Segoe UI")
    {
        if (string.IsNullOrEmpty(t)) return; B(c); using var l = dw.CreateTextLayout(t, Fmt(family, px, bold), 100000f, 100000f);
        dc.DrawTextLayout(V(p), l, brush, DrawTextOptions.EnableColorFont);
    }
    public void TextBox(string t, float px, RectangleF r, Color c, bool bold, bool center, string family = "Segoe UI")
    {
        if (string.IsNullOrEmpty(t)) return; B(c); using var l = dw.CreateTextLayout(t, Fmt(family, px, bold), Math.Max(1, r.Width), Math.Max(1, r.Height));
        l.TextAlignment = center ? TextAlignment.Center : TextAlignment.Leading; l.ParagraphAlignment = center ? ParagraphAlignment.Center : ParagraphAlignment.Near;
        dc.DrawTextLayout(new Vector2(r.X, r.Y), l, brush, DrawTextOptions.EnableColorFont);
    }

    // ── post-processing: render the scene into an off-screen picture, then put it on screen through GPU effects ──
    public void UseOffscreen(bool on)
    {
        if (on) { off ??= dc.CreateBitmap(new Vortice.Mathematics.SizeI(W, H), IntPtr.Zero, 0, new BitmapProperties1(PF, 96, 96, BitmapOptions.Target)); dc.Target = off; }
        else dc.Target = back;
    }
    /// <summary>The off-screen frame goes to the screen through a colour matrix (filters, saturation).</summary>
    public void PresentFiltered(System.Drawing.Imaging.ColorMatrix m)
    {
        using var fx = new Vortice.Direct2D1.Effects.ColorMatrix(dc); fx.SetInput(0, off, true); fx.Matrix = M5(m); fx.AlphaMode = Vortice.Direct2D1.ColorMatrixAlphaMode.Straight;
        dc.DrawImage(fx);
    }
    /// <summary>Blurred copy of the off-screen frame drawn over the screen with the given opacity.</summary>
    public void BlurOver(float sigma, float opacity)
    {
        using var bl = new Vortice.Direct2D1.Effects.GaussianBlur(dc) { StandardDeviation = Math.Clamp(sigma, 0.3f, 200f) }; bl.SetInput(0, off, true);
        float op = Math.Clamp(opacity, 0, 1);   // premultiplied colours: all four channels are scaled
        using var al = new Vortice.Direct2D1.Effects.ColorMatrix(dc) { Matrix = new Vortice.Mathematics.Matrix5x4(op, 0, 0, 0, 0, op, 0, 0, 0, 0, op, 0, 0, 0, 0, op, 0, 0, 0, 0) };
        al.SetInputEffect(0, bl); dc.DrawImage(al);
    }
    /// <summary>Bloom: bright parts of the off-screen frame (matrix = threshold), blurred twice, added on top.</summary>
    public void Bloom(System.Drawing.Imaging.ColorMatrix bright, float sigmaSmall, float sigmaBig)
    {
        using var br = new Vortice.Direct2D1.Effects.ColorMatrix(dc); br.SetInput(0, off, true); br.Matrix = M5(bright); br.AlphaMode = Vortice.Direct2D1.ColorMatrixAlphaMode.Straight;
        using var b2 = new Vortice.Direct2D1.Effects.GaussianBlur(dc) { StandardDeviation = Math.Clamp(sigmaBig, 0.3f, 200f) }; b2.SetInputEffect(0, br);
        using var b1 = new Vortice.Direct2D1.Effects.GaussianBlur(dc) { StandardDeviation = Math.Clamp(sigmaSmall, 0.3f, 200f) }; b1.SetInputEffect(0, br);
        dc.DrawImage(b2); dc.DrawImage(b1);
    }
    /// <summary>Copy of the off-screen frame as a normal Bitmap (cover screenshot). Call after End(false).</summary>
    public Bitmap ReadOffscreen()
    {
        if (off == null) return null;
        staging ??= dc.CreateBitmap(new Vortice.Mathematics.SizeI(W, H), IntPtr.Zero, 0, new BitmapProperties1(PF, 96, 96, BitmapOptions.CpuRead | BitmapOptions.CannotDraw));
        staging.CopyFromBitmap(off); var map = staging.Map(MapOptions.Read);
        try
        {
            var bmp = new Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); var d = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            var row = new byte[W * 4]; for (int y = 0; y < H; y++) { Marshal.Copy(map.Bits + y * map.Pitch, row, 0, row.Length); Marshal.Copy(row, 0, d.Scan0 + y * d.Stride, row.Length); }
            bmp.UnlockBits(d); return bmp;
        }
        finally { staging.Unmap(); }
    }

    public void Dispose()
    {
        try { dc.Target = null; } catch { }
        foreach (var e in ents.Values) e.B?.Dispose(); ents.Clear();
        chk?.Dispose(); staging?.Dispose(); off?.Dispose(); back?.Dispose(); dot?.Dispose(); dash?.Dispose(); brush?.Dispose();
        dc?.Dispose(); d2dDev?.Dispose(); fac?.Dispose(); sc?.Dispose(); ctx?.Dispose(); dev?.Dispose();
    }
}
