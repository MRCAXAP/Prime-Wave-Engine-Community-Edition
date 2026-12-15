using System.Drawing.Drawing2D;
namespace PrimeWave;

// ═════════ PWE Achievements — editor section, settings window and the in-game notification ═════════

public static class AchImg
{
    static readonly Dictionary<string, Bitmap> cache = new();
    public static void Clear() => cache.Clear();
    /// <summary>icon from the project's Assets (older projects: project folder, Textures); the built-in PWE.PNG if the file is missing</summary>
    public static Bitmap Load(string dir, string name)
    {
        var key = dir + "|" + name; if (cache.TryGetValue(key, out var b)) return b; Bitmap r = null;
        foreach (var d in new[] { Path.Combine(dir ?? "", "Assets"), dir ?? "", Path.Combine(dir ?? "", "Textures") })
            try { var f = Path.Combine(d, name ?? ""); if (!string.IsNullOrEmpty(name) && File.Exists(f)) { using var fs = File.OpenRead(f); using var raw = Image.FromStream(fs); r = new Bitmap(raw); break; } } catch { }
        if (r == null) { using var ms = new MemoryStream(DefaultAssets.Png); using var raw = Image.FromStream(ms); r = new Bitmap(raw); }
        return cache[key] = r;
    }
}

public static class AchPaint
{
    static float MeasureGdi(string t, float px, bool bold) { using var f = new Font("Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); return TextRenderer.MeasureText(t, f, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width; }
    public static SizeF SizeOf(Ach a, float s) { var L = AchCard.Layout(a, s, MeasureGdi); return new SizeF(L.W, L.H); }
    static readonly Color Soft = Color.FromArgb(200, 200, 206);

    /// <summary>editor preview (GDI+)</summary>
    public static void Gdi(Graphics g, Ach a, Image icon, float x, float y, float s)
    {
        var L = AchCard.Layout(a, s, MeasureGdi); g.SmoothingMode = SmoothingMode.AntiAlias; float rad = 12 * s; var r = new RectangleF(x, y, L.W, L.H);
        using (var path = T.RR(r, rad)) using (var br = new SolidBrush(AchCard.CardColor)) g.FillPath(br, path);
        { float bw = AchCard.BorderW * s; using var path = T.RR(RectangleF.Inflate(r, -bw / 2, -bw / 2), Math.Max(1, rad - bw / 2)); using var pen = new Pen(AchCard.BorderColor, bw); g.DrawPath(pen, path); }
        if (L.HasIcon && icon != null) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(icon, new RectangleF(x + L.Icon.X, y + L.Icon.Y, L.Icon.Width, L.Icon.Height)); }
        float ty = y + L.TextTop;
        using (var ft = new Font("Segoe UI", L.TitlePx, FontStyle.Bold, GraphicsUnit.Pixel)) foreach (var ln in L.TitleL) { TextRenderer.DrawText(g, ln, ft, new Point((int)(x + L.TextX), (int)ty), Color.White, TextFormatFlags.NoPadding); ty += L.TitleLine; }
        if (L.TitleL.Count > 0 && L.DescL.Count > 0) ty += L.Gap;
        using (var fd = new Font("Segoe UI", L.DescPx, FontStyle.Regular, GraphicsUnit.Pixel)) foreach (var ln in L.DescL) { TextRenderer.DrawText(g, ln, fd, new Point((int)(x + L.TextX), (int)ty), Soft, TextFormatFlags.NoPadding); ty += L.DescLine; }
    }

    /// <summary>notification in the game (Direct2D)</summary>
    public static SizeF Draw2D(Gfx g, Ach a, Image icon, float x, float y, float s, float alpha, AchCard.Lay L = null)
    {
        L ??= AchCard.Layout(a, s, (t, px, b) => Gfx.Measure(t, px, b).Width); int al = (int)(255 * Math.Clamp(alpha, 0, 1)); float rad = 12 * s; var r = new RectangleF(x, y, L.W, L.H);
        g.FillRound(r, rad, Color.FromArgb(al, AchCard.CardColor));
        { float bw = AchCard.BorderW * s; g.StrokeRound(RectangleF.Inflate(r, -bw / 2, -bw / 2), Math.Max(1, rad - bw / 2), Color.FromArgb(al, AchCard.BorderColor), bw); }
        if (L.HasIcon && icon != null) g.Draw(icon, new RectangleF(x + L.Icon.X, y + L.Icon.Y, L.Icon.Width, L.Icon.Height), alpha);
        float ty = y + L.TextTop;
        foreach (var ln in L.TitleL) { g.Text(ln, L.TitlePx, new PointF(x + L.TextX, ty), Color.FromArgb(al, Color.White), true); ty += L.TitleLine; }
        if (L.TitleL.Count > 0 && L.DescL.Count > 0) ty += L.Gap;
        foreach (var ln in L.DescL) { g.Text(ln, L.DescPx, new PointF(x + L.TextX, ty), Color.FromArgb(al, Soft), false); ty += L.DescLine; }
        return new SizeF(L.W, L.H);
    }
}

/// <summary>shows the notifications one after another; the card slides in from the screen edge nearest to the chosen corner</summary>
public class AchToaster
{
    readonly Queue<Ach> q = new(); Ach cur; long t0; readonly string dir;
    public AchToaster(string dir) { this.dir = dir; }
    public bool Active => cur != null || q.Count > 0;
    public void Enqueue(Ach a) { lock (q) q.Enqueue(a.Clone()); }   // a copy: the look at the moment the player got it
    static float EaseOut(float t) { t = Math.Clamp(t, 0, 1); return 1 - (1 - t) * (1 - t) * (1 - t); }
    public void Draw(Gfx g, int W, int H)
    {
        long now = Environment.TickCount64;
        if (cur == null) { lock (q) { if (q.Count == 0) return; cur = q.Dequeue(); } t0 = now; }
        float dIn = AchCard.AnimInMs, hold = AchCard.HoldMs, dOut = AchCard.AnimOutMs, el = now - t0;
        if (el >= dIn + hold + dOut) { cur = null; return; }
        float s = Math.Clamp(H / 720f, 0.8f, 2f); var L = AchCard.Layout(cur, s, (t, px, b) => Gfx.Measure(t, px, b).Width);
        float m = 20 * s;   // always the top-right corner
        float xT = W - L.W - m, y = m, k = 1;
        if (el < dIn) k = EaseOut(el / dIn); else if (el > dIn + hold) k = 1 - (1 - EaseOut(1 - (el - dIn - hold) / dOut));
        float xFrom = W + 4, x = xFrom + (xT - xFrom) * k;
        AchPaint.Draw2D(g, cur, AchImg.Load(dir, cur.Icon), x, y, s, 1f, L);
    }
}

// ───────── editor ─────────
class AchIconBox : Control
{
    static readonly Font hoverFont = T.Ui(9, FontStyle.Bold); public Func<Image> Img; bool hot;
    public AchIconBox() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); Size = new Size(84, 84); Cursor = Cursors.Hand; }
    protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.Clear(Parent?.BackColor ?? T.Bg);
        using var path = T.RR(new RectangleF(0, 0, Width - 1, Height - 1), 10); g.SetClip(path); using (var br = new SolidBrush(T.Bg)) g.FillRectangle(br, 0, 0, Width, Height);
        var im = Img?.Invoke(); if (im != null) g.DrawImage(im, new Rectangle(0, 0, Width, Height));
        if (hot) { using var br = new SolidBrush(Color.FromArgb(160, 0, 0, 0)); g.FillRectangle(br, 0, 0, Width, Height); TextRenderer.DrawText(g, Loc.T("Change icon"), hoverFont, ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); }
        g.ResetClip(); using var pen = new Pen(Color.FromArgb(70, 255, 255, 255)); g.DrawPath(pen, path);
    }
}

class AchRow : Panel
{
    readonly Proj p; readonly Ach a; readonly string dir; readonly Action changed, rebuild; readonly TextBox name; readonly Label info;
    public AchRow(Proj p, Ach a, string dir, Action changed, Action rebuild)
    {
        this.p = p; this.a = a; this.dir = dir; this.changed = changed; this.rebuild = rebuild; Height = 124; Margin = new Padding(0, 0, 0, 10); BackColor = T.Panel; DoubleBuffered = true;
        var box = new AchIconBox { Location = new Point(16, 20), Img = () => AchImg.Load(dir, a.Icon) }; box.Click += (s, e) => PickIcon(box);
        name = new TextBox { Text = a.Name, Location = new Point(116, 20), Width = 300, Font = T.Ui(12, FontStyle.Bold), BackColor = T.Bg, ForeColor = T.Text, BorderStyle = BorderStyle.FixedSingle, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        name.TextChanged += (s, e) => a.Name = name.Text; name.Leave += (s, e) => changed(); name.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; changed(); Focus(); } };
        var idl = new Label { Text = "ID: " + a.Id, Location = new Point(118, 56), AutoSize = true, ForeColor = T.Dim, Font = T.Ui(9), Cursor = Cursors.Hand };
        idl.DoubleClick += (s, e) => { try { Clipboard.SetText(a.Id); } catch { } };
        info = new Label { Location = new Point(118, 78), Size = new Size(300, 22), ForeColor = T.Dim, Font = T.Ui(9), AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        RefreshInfo();
        var gear = new RBtn("⚙") { Size = new Size(40, 34), Location = new Point(Width - 56, 76), Anchor = AnchorStyles.Right | AnchorStyles.Bottom, Font = T.Ui(13) };
        gear.Click += (s, e) => { using var f = new AchSettingsForm(a, dir); if (f.ShowDialog(FindForm()) == DialogResult.OK) { RefreshInfo(); changed(); } };
        var tip = new ToolTip(); tip.SetToolTip(gear, Loc.T("Appearance of this achievement")); tip.SetToolTip(idl, Loc.T("The ID never changes. Double-click to copy it.")); tip.SetToolTip(name, Loc.T("Name of the achievement"));
        var m = new LMenu(); m.Items.Add(Loc.T("Delete achievement"), null, (s, e) => { if (MessageBox.Show(Loc.T("Delete this achievement? Scripts that use its ID will report an error."), "PWE Achievements", MessageBoxButtons.YesNo) == DialogResult.Yes) { p.Ach.Items.Remove(a); changed(); rebuild(); } });
        ContextMenuStrip = m; Controls.AddRange(new Control[] { box, name, idl, info, gear });
    }
    void RefreshInfo() => info.Text = Loc.T("Notification: ") + AchCard.ShownTitle(a);
    void PickIcon(Control at)
    {
        var m = new LMenu();
        foreach (var f in Frg.AssetFiles().Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase))) { var fn = f; m.Items.Add(fn, null, (s, e) => { a.Icon = fn; AchImg.Clear(); at.Invalidate(); changed(); }); }
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add(Loc.T("Import PNG…"), null, (s, e) =>
        {
            using var d = new OpenFileDialog { Filter = "PNG|*.png", Title = Loc.T("Choose a PNG icon") }; if (d.ShowDialog() != DialogResult.OK) return;
            try { var ad = Path.Combine(dir, "Assets"); Directory.CreateDirectory(ad); var fn = Path.GetFileName(d.FileName); var dst = Path.Combine(ad, fn); if (!string.Equals(Path.GetFullPath(d.FileName), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase)) File.Copy(d.FileName, dst, true); a.Icon = fn; AchImg.Clear(); at.Invalidate(); changed(); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        });
        m.Show(at, new Point(0, at.Height));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using var path = T.RR(new RectangleF(0, 0, Width - 1, Height - 1), 12); using var pen = new Pen(Color.FromArgb(60, 255, 255, 255)); e.Graphics.DrawPath(pen, path);
    }
}

/// <summary>"PWE Achievements" section of the project tree: all achievements of the project, + creates a new one</summary>
public class AchPane : Panel
{
    readonly Proj p; readonly string dir; readonly Action changed; readonly FlowLayoutPanel flow; readonly Label empty;
    public AchPane(Proj p, string dir, Action changed)
    {
        this.p = p; this.dir = dir; this.changed = changed; BackColor = T.Bg;
        var head = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = T.Bg, Padding = new Padding(18, 14, 18, 0) };
        var title = new Label { Text = "PWE Achievements", Dock = DockStyle.Fill, ForeColor = T.Text, Font = T.Ui(13, FontStyle.Bold) };
        var plus = new RBtn("+", true) { Dock = DockStyle.Right, Width = 56, Font = T.Ui(16, FontStyle.Bold) }; plus.Click += (s, e) => { p.Ach.Add(); changed(); Reload(); flow.ScrollControlIntoView(flow.Controls[flow.Controls.Count - 1]); };
        var reset = new RBtn(Loc.T("Reset earned")) { Dock = DockStyle.Right, Width = 150, Margin = new Padding(0) };
        reset.Click += (s, e) => { if (MessageBox.Show(Loc.T("Take back all achievements earned in test runs of this project?"), "PWE Achievements", MessageBoxButtons.YesNo) == DialogResult.Yes) AchStore.Reset(p.Name); };
        var sp = new Panel { Dock = DockStyle.Right, Width = 10, BackColor = T.Bg };
        var tip = new ToolTip(); tip.SetToolTip(plus, Loc.T("New achievement")); tip.SetToolTip(reset, Loc.T("Achievements earned while testing are kept between runs; this takes them back"));
        head.Controls.Add(title); head.Controls.Add(reset); head.Controls.Add(sp); head.Controls.Add(plus);
        flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = T.Bg, Padding = new Padding(18, 6, 18, 18) };
        flow.SizeChanged += (s, e) => FitRows();
        empty = new Label { Text = Loc.T("No achievements yet. Press + to create the first one."), AutoSize = true, ForeColor = T.Dim, Font = T.Ui(10), Margin = new Padding(0, 8, 0, 0) };
        Controls.Add(flow); Controls.Add(head);
    }
    void FitRows() { foreach (Control c in flow.Controls) if (c is AchRow) c.Width = Math.Max(300, flow.ClientSize.Width - flow.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth); }
    public void Reload()
    {
        AchImg.Clear(); flow.SuspendLayout(); foreach (Control c in flow.Controls.Cast<Control>().ToList()) { flow.Controls.Remove(c); c.Dispose(); }
        if (p.Ach.Items.Count == 0) flow.Controls.Add(empty);
        foreach (var a in p.Ach.Items) flow.Controls.Add(new AchRow(p, a, dir, changed, Reload));
        FitRows(); flow.ResumeLayout(true);
    }
}

class AchPreview : Control
{
    public Ach A; public string Dir;
    public AchPreview() { DoubleBuffered = true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; const int sq = 14; using (var w = new SolidBrush(Color.FromArgb(236, 236, 238))) using (var gr = new SolidBrush(Color.FromArgb(186, 186, 190)))
            for (int y = 0; y * sq < Height; y++) for (int x = 0; x * sq < Width; x++) g.FillRectangle((x + y) % 2 == 0 ? w : gr, x * sq, y * sq, sq, sq);
        float s = 0.8f; var sz = AchPaint.SizeOf(A, s); float m = 14;
        AchPaint.Gdi(g, A, AchImg.Load(Dir, A.Icon), Width - sz.Width - m, m, s);
    }
}

public class AchSettingsForm : Form
{
    readonly Ach target, w; readonly string dir; readonly AchPreview prev; AudioEngine audio;
    public AchSettingsForm(Ach a, string dir)
    {
        target = a; w = a.Clone(); this.dir = dir; Text = Loc.T("Achievement appearance") + " — " + a.Name; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent;
        BackColor = T.Bg; ForeColor = T.Text; Font = T.Ui(10); ClientSize = new Size(600, 700);
        prev = new AchPreview { A = w, Dir = dir, Location = new Point(20, 20), Size = new Size(560, 170) }; Controls.Add(prev);
        int y = 206; const int lx = 20, cx = 250;
        void Row(string label, Control c) { Controls.Add(new Label { Text = Loc.T(label), Location = new Point(lx, y + 4), Size = new Size(220, 24), ForeColor = T.Text }); c.Location = new Point(cx, y); Controls.Add(c); y += 38; }
        TextBox Tb(string v, Action<string> set, bool multi = false) { var t = new TextBox { Text = v, Width = 330, BackColor = T.Panel, ForeColor = T.Text, BorderStyle = BorderStyle.FixedSingle, Multiline = multi, Height = multi ? 58 : 26 }; t.TextChanged += (s, e) => { set(t.Text); prev.Invalidate(); }; return t; }
        Row("Notification title", Tb(w.Title, v => w.Title = v));
        Row("Notification description", Tb(w.Desc, v => w.Desc = v, true)); y += 32;
        var snd = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 270, BackColor = T.Panel, ForeColor = T.Text }; var none = Loc.T("(no sound)"); snd.Items.Add(none);
        try { var ad = Path.Combine(dir, "Assets"); if (Directory.Exists(ad)) foreach (var f in Directory.GetFiles(ad, "*.mp3").Select(Path.GetFileName).OrderBy(f => f, StringComparer.OrdinalIgnoreCase)) snd.Items.Add(f); } catch { }
        if (!string.IsNullOrEmpty(w.Sound) && !snd.Items.Contains(w.Sound)) snd.Items.Add(w.Sound); snd.SelectedItem = string.IsNullOrEmpty(w.Sound) ? none : w.Sound; if (snd.SelectedIndex < 0) snd.SelectedIndex = 0;
        snd.SelectedIndexChanged += (s, e) => w.Sound = snd.SelectedIndex <= 0 ? "" : (string)snd.SelectedItem;
        var play = new RBtn("▶") { Size = new Size(50, 28), Location = new Point(cx + 278, y) }; play.Click += (s, e) => PlaySound();
        Controls.Add(play); Row("Sound (MP3 from Assets)", snd);
        var ok = new RBtn(Loc.T("Save"), true) { Size = new Size(120, 36), Location = new Point(ClientSize.Width - 270, ClientSize.Height - 56), DialogResult = DialogResult.OK };
        var cancel = new RBtn(Loc.T("Cancel")) { Size = new Size(120, 36), Location = new Point(ClientSize.Width - 140, ClientSize.Height - 56), DialogResult = DialogResult.Cancel };
        ok.Click += (s, e) => { Apply(); }; Controls.Add(ok); Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
        ClientSize = new Size(600, Math.Max(y + 70, 640)); ok.Top = cancel.Top = ClientSize.Height - 56;
        FormClosed += (s, e) => { try { audio?.Dispose(); } catch { } };
    }
    void PlaySound()
    {
        try
        {
            if (string.IsNullOrEmpty(w.Sound)) return; var f = Path.Combine(dir, "Assets", w.Sound); if (!File.Exists(f)) { MessageBox.Show(Loc.T("File not found in the project's Assets folder: ") + w.Sound); return; }
            audio ??= new AudioEngine(); if (audio.Play(f, false) == null) MessageBox.Show(Loc.T("Sound not found or unsupported: ") + w.Sound);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
    void Apply()
    {
        target.Title = w.Title; target.Desc = w.Desc; target.Sound = w.Sound;
    }
}
