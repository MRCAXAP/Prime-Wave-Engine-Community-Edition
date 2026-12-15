using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace PrimeWave;

// ═════════ ICONS: assets/icon.ico = window + exe icon, assets/icons/*.png = UI icons (emoji are only the fallback) ═════════
public static class Icons
{
    static readonly Dictionary<string, Bitmap> cache = new();
    static string root; static bool probed; static Icon app; static bool appTried;

    // the "assets" folder: next to the exe, or found above it when the game runs from Visual Studio (bin\Debug\...)
    public static string Root
    {
        get
        {
            if (probed) return root; probed = true;
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 7 && d != null; i++, d = d.Parent)
            {
                var a = Path.Combine(d.FullName, "assets");
                if (File.Exists(Path.Combine(a, "icon.ico")) || File.Exists(Path.Combine(a, "Start_Splash.png")) || Directory.Exists(Path.Combine(a, "icons"))) { root = a; break; }
            }
            return root;
        }
    }
    public static Icon App
    {
        get
        {
            if (appTried) return app; appTried = true;
            // 1) assets\icon.ico next to the exe / the project   2) the same file embedded into the exe at build time   3) the built-in PWE icon.
            // (Before beta 9 only step 1 existed: a downloaded exe without the assets folder showed the grey default icon in the window corner.)
            try { var f = Root == null ? null : Path.Combine(Root, "icon.ico"); if (f != null && File.Exists(f)) app = new Icon(f); } catch { }
            if (app == null) try { using var rs = typeof(Icons).Assembly.GetManifestResourceStream("PrimeWave.icon.ico"); if (rs != null) app = new Icon(rs); } catch { }
            if (app == null) try { using var ms = new MemoryStream(DefaultAssets.Ico); app = new Icon(ms); } catch { }
            return app;
        }
    }

    // emoji / symbols that used to be drawn as text  →  icon file name (assets/icons/<name>.png)
    public static readonly (string glyph, string name)[] Map =
    {
        ("▶", "play"), ("■", "stop"), ("⛶", "expand"), ("⚙", "settings"), ("🗑", "delete"), ("⌃", "collapse"), ("+", "add"),
        ("💡", "light"), ("☀", "light"), ("⚪", "circle"), ("⬜", "square"), ("✨", "particles"), ("🔊", "sound"), ("🏃", "player"),
        ("🟫", "ground"), ("🖼", "image"), ("🟩", "hitbox"), ("🎥", "camera"), ("🌍", "world"), ("📜", "module"), ("📁", "folder"),
        ("📄", "file"), ("💻", "console"), ("💾", "save"), ("↶", "undo"), ("↷", "redo"), ("▦", "layout"), ("←", "back"),
    };
    public static string NameOf(string glyph) { foreach (var m in Map) if (m.glyph == glyph) return m.name; return null; }

    // "💡  Light source" → glyph "💡", rest "Light source"   (one or two spaces after the glyph)
    public static bool Split(string text, out string glyph, out string rest)
    {
        glyph = rest = null; if (string.IsNullOrEmpty(text)) return false;
        foreach (var m in Map)
        {
            if (m.glyph == "+" || !text.StartsWith(m.glyph + " ", StringComparison.Ordinal)) continue;
            glyph = m.glyph; rest = text.Substring(m.glyph.Length).TrimStart(); return true;
        }
        return false;
    }
    static readonly Dictionary<string, Bitmap> assetCache = new();
    // a picture from the assets folder itself (icons loaded by name)
    public static Bitmap Asset(string name)
    {
        if (assetCache.TryGetValue(name, out var c)) return c; Bitmap b = null;
        try { if (Root != null) { var f = Path.Combine(Root, name + ".png"); if (File.Exists(f)) { using var fs = File.OpenRead(f); using var raw = Image.FromStream(fs); b = new Bitmap(raw); } } } catch { }
        assetCache[name] = b; return b;
    }
    public static Bitmap ForGlyph(string glyph, int px = 16) { var n = NameOf(glyph); return n == null ? null : Get(n, px); }
    // text without its emoji prefix — only when the icon file really exists (otherwise the emoji stays as a fallback)
    public static string Strip(string text) => Split(text, out var g, out var rest) && ForGlyph(g) != null ? rest : text;
    public static Bitmap ImageOf(string text, int px = 16) => Split(text, out var g, out _) ? ForGlyph(g, px) : null;

    public static Bitmap Get(string name, int px, Color? tint = null)
    {
        if (string.IsNullOrEmpty(name) || Root == null) return null;
        var key = name + "|" + px + "|" + (tint?.ToArgb() ?? 0);
        if (cache.TryGetValue(key, out var c)) return c;
        Bitmap res = null;
        try
        {
            string f = null;
            foreach (var ext in new[] { ".png", ".ico", ".bmp", ".jpg" }) { var t = Path.Combine(Root, "icons", name + ext); if (File.Exists(t)) { f = t; break; } }
            if (f != null)
            {
                Bitmap src;
                using (var fs = File.OpenRead(f))
                {
                    if (f.EndsWith(".ico", StringComparison.OrdinalIgnoreCase)) { using var ic = new Icon(fs, px, px); src = ic.ToBitmap(); }
                    else using (var raw = Image.FromStream(fs)) src = new Bitmap(raw);
                }
                res = new Bitmap(px, px, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(res))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.SmoothingMode = SmoothingMode.HighQuality; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    float k = Math.Min(px / (float)src.Width, px / (float)src.Height), w = src.Width * k, h = src.Height * k;
                    g.DrawImage(src, (px - w) / 2, (px - h) / 2, w, h);
                }
                src.Dispose();
                Color? tc = tint; if (tc == null && IsDarkMono(res)) tc = T.Text;   // black icons (e.g. Fluent) would be invisible on the dark theme
                if (tc != null) Tint(res, tc.Value);
            }
        }
        catch { res = null; }
        cache[key] = res; return res;
    }
    static bool IsDarkMono(Bitmap b)
    {
        double lum = 0, sat = 0; int n = 0;
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
        {
            var c = b.GetPixel(x, y); if (c.A < 128) continue;
            lum += 0.299 * c.R + 0.587 * c.G + 0.114 * c.B; sat += Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)); n++;
        }
        return n > 0 && lum / n < 90 && sat / n < 40;
    }
    static void Tint(Bitmap b, Color t)
    {
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) { var c = b.GetPixel(x, y); if (c.A > 0) b.SetPixel(x, y, Color.FromArgb(c.A, t.R, t.G, t.B)); }
    }
    // toolbar / menu items: a lone glyph becomes an image, "glyph  Text" keeps the text and gets the image
    public static void Decorate(ToolStripItem it, string srcText)
    {
        if (Split(srcText, out var g, out _) && ForGlyph(g) is Bitmap bm) { it.Image = bm; it.ImageScaling = ToolStripItemImageScaling.None; return; }
        var n = NameOf(srcText?.Trim() ?? "");
        if (n != null && srcText.Trim() != "+" && Get(n, 20) is Bitmap b2) { it.Image = b2; it.ImageScaling = ToolStripItemImageScaling.None; it.DisplayStyle = ToolStripItemDisplayStyle.Image; }
    }
}

// ═════════ DARK SCROLLBARS (and title bar) for every standard control ═════════
public static class Dark
{
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string ids);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
    static readonly ConditionalWeakTable<Control, object> seen = new();
    public static void Attach(Control c)
    {
        if (c is Form f)
        {
            void title() { int v = 1; try { DwmSetWindowAttribute(f.Handle, 20, ref v, 4); DwmSetWindowAttribute(f.Handle, 19, ref v, 4); } catch { } }
            if (f.IsHandleCreated) title(); else f.HandleCreated += (s, e) => title();
        }
        Walk(c);
    }
    static void Walk(Control c)
    {
        if (seen.TryGetValue(c, out _)) return; seen.Add(c, new object());
        if (c is not Form && c is not RBtn)
        {
            void th() { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } }
            if (c.IsHandleCreated) th(); else c.HandleCreated += (s, e) => th();
        }
        c.ControlAdded += (s, e) => Walk(e.Control);
        foreach (Control k in c.Controls) Walk(k);
    }
}

// ═════════ PROJECT LIST for the launcher: own painting, thin dark scrollbar ═════════
public class PList : Control
{
    public List<string> Items = new(); public int Selected = -1; public Func<string, Image> Cover = _ => null;
    public event Action<int> ItemOpen, ItemDelete; public event Action<int, Point> ItemMenu;
    const int RowH = 76; float off; int hover = -1; bool dragBar; float dragDy;
    public PList() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true); TabStop = true; BackColor = T.Panel; Font = T.Ui(12); }
    float Total => Items.Count * RowH; float MaxOff => Math.Max(0, Total - Height);
    RectangleF Thumb()
    {
        if (MaxOff <= 0) return RectangleF.Empty;
        float h = Math.Max(30, Height * (float)Height / Total), y = off / MaxOff * (Height - h); return new RectangleF(Width - 10, y, 8, h);
    }
    public void SetItems(List<string> items) { Items = items; Selected = -1; off = 0; Invalidate(); }
    void Clamp() { off = Math.Clamp(off, 0, MaxOff); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); Clamp(); Invalidate(); }
    protected override void OnMouseWheel(MouseEventArgs e) { off -= e.Delta / 120f * 70; Clamp(); Invalidate(); }
    int IndexAt(Point p) { if (MaxOff > 0 && p.X >= Width - 14) return -1; int i = (int)((p.Y + off) / RowH); return i >= 0 && i < Items.Count ? i : -1; }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus(); var th = Thumb();
        if (e.Button == MouseButtons.Left && MaxOff > 0 && e.X >= Width - 14)
        {
            if (!th.Contains(e.Location)) { off = (e.Y - th.Height / 2) / (Height - th.Height) * MaxOff; Clamp(); th = Thumb(); }
            dragBar = true; dragDy = e.Y - th.Y; Invalidate(); return;
        }
        int i = IndexAt(e.Location); if (i >= 0) { Selected = i; Invalidate(); }
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragBar) { var th = Thumb(); off = (e.Y - dragDy) / Math.Max(1, Height - th.Height) * MaxOff; Clamp(); Invalidate(); return; }
        int h = IndexAt(e.Location); if (h != hover) { hover = h; Invalidate(); }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        dragBar = false;
        if (e.Button == MouseButtons.Right) { int i = IndexAt(e.Location); if (i >= 0) { Selected = i; Invalidate(); ItemMenu?.Invoke(i, e.Location); } }
    }
    protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); }
    protected override void OnDoubleClick(EventArgs e) { int i = IndexAt(PointToClient(Cursor.Position)); if (i >= 0) ItemOpen?.Invoke(i); }
    protected override bool IsInputKey(Keys k) => k == Keys.Up || k == Keys.Down || k == Keys.Delete || k == Keys.Enter || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Items.Count == 0) return;
        if (e.KeyCode == Keys.Down) Selected = Math.Min(Items.Count - 1, Selected + 1);
        else if (e.KeyCode == Keys.Up) Selected = Math.Max(0, Selected - 1);
        else if (e.KeyCode == Keys.Delete && Selected >= 0) { ItemDelete?.Invoke(Selected); return; }
        else if (e.KeyCode == Keys.Enter && Selected >= 0) { ItemOpen?.Invoke(Selected); return; }
        else return;
        float top = Selected * RowH; if (top < off) off = top; else if (top + RowH > off + Height) off = top + RowH - Height;
        Clamp(); Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(T.Panel); g.SmoothingMode = SmoothingMode.AntiAlias;
        if (Items.Count == 0) return;
        int first = Math.Max(0, (int)(off / RowH)), last = Math.Min(Items.Count - 1, (int)((off + Height) / RowH));
        float rw = Width - 8 - (MaxOff > 0 ? 12 : 0);
        for (int i = first; i <= last; i++)
        {
            float y = i * RowH - off; var r = new RectangleF(4, y + 3, rw, RowH - 6); bool sel = i == Selected, hv = i == hover;
            using (var rp = T.RR(r, 12)) using (var rb = new SolidBrush(sel ? T.Panel2 : hv ? Color.FromArgb(36, 36, 46) : T.Panel)) g.FillPath(rb, rp);
            var th = new RectangleF(r.X + 10, r.Y + 8, 96, 54); var cv = Cover(Items[i]); var name = Path.GetFileName(Items[i]);
            using (var tp = T.RR(th, 8))
            {
                if (cv != null) { var st = g.Save(); g.SetClip(tp, CombineMode.Intersect); g.DrawImage(cv, th); g.Restore(st); }
                else { using var gb = new SolidBrush(T.Panel2); g.FillPath(gb, tp); TextRenderer.DrawText(g, name.Length > 0 ? name.Substring(0, 1).ToUpper() : "?", T.Ui(18, FontStyle.Bold), Rectangle.Round(th), T.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); }
            }
            TextRenderer.DrawText(g, name, T.Ui(12.5f, FontStyle.Bold), new Point((int)th.Right + 16, (int)r.Y + 14), T.Text);
            TextRenderer.DrawText(g, Items[i], T.Ui(8.5f), new Point((int)th.Right + 16, (int)r.Y + 42), T.Dim);
        }
        var tb = Thumb();
        if (!tb.IsEmpty)
        {
            using var tp2 = T.RR(new RectangleF(tb.X + (dragBar ? 0 : 2), tb.Y, dragBar ? 8 : 4, tb.Height), 3);
            using var br = new SolidBrush(Color.FromArgb(dragBar ? 160 : 95, 160, 160, 185)); g.FillPath(br, tp2);
        }
    }
}

// ═════════ APP VERSION MEMORY ═════════
public static class VerInfo
{
    // "0.8 beta 7" < "0.8 RC" < "0.8"      -1 = unknown
    public static int Order(string v)
    {
        if (string.IsNullOrWhiteSpace(v)) return -1;
        var m = Regex.Match(v.Trim(), @"^(\d+)\.(\d+)(?:\.(\d+))?\s*(?:(alpha|beta|rc)\s*(\d+)?)?$", RegexOptions.IgnoreCase);
        if (!m.Success) return -1;
        int major = int.Parse(m.Groups[1].Value), minor = int.Parse(m.Groups[2].Value), patch = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
        string st = m.Groups[4].Success ? m.Groups[4].Value.ToLower() : "release"; int stage = st == "alpha" ? 1 : st == "beta" ? 2 : st == "rc" ? 3 : 4;
        int n = m.Groups[5].Success ? int.Parse(m.Groups[5].Value) : 0;
        return (((major * 100 + minor) * 100 + patch) * 10 + stage) * 100 + n;
    }
    public static string ProjectVersion(string dir)
    {
        try { using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "project.json"))); foreach (var pr in d.RootElement.EnumerateObject()) if (string.Equals(pr.Name, "AppVersion", StringComparison.OrdinalIgnoreCase) && pr.Value.ValueKind == JsonValueKind.String) return pr.Value.GetString(); return ""; }
        catch { return ""; }
    }
    public static readonly string[] History = { "0.8 beta 7", "0.8", "0.9 beta 1", "0.9 beta 2", "0.9 beta 3", "0.9 beta 4", "0.9 beta 5" };
    // 0 = same version, -1 = project is older (or has no version at all), 1 = project is newer
    public static int Compare(string dir) { int a = Order(ProjectVersion(dir)), b = Order(Ver.FormatVersion); if (a < 0 || a < b) return -1; return a > b ? 1 : 0; }
    // true = open the project
    public static bool Confirm(IWin32Window owner, string dir)
    {
        if (Loc.S.HideVerWarn) return true; int c = Compare(dir); if (c == 0) return true;
        using var f = new VerWarnForm(c > 0); var r = f.ShowDialog(owner);
        if (f.Never) { Loc.S.HideVerWarn = true; Loc.Save(); }
        return r == DialogResult.OK;
    }
}
public class VerWarnForm : Form
{
    public bool Never;
    public VerWarnForm(bool newer)
    {
        Text = "Warning"; ClientSize = new Size(560, 300); StartPosition = FormStartPosition.CenterParent; BackColor = T.Bg; ForeColor = T.Text; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = T.Ui(11);
        var title = new Label { Text = "Warning!", Dock = DockStyle.Top, Height = 62, Font = T.Ui(20, FontStyle.Bold), ForeColor = Color.FromArgb(255, 170, 70), Padding = new Padding(26, 18, 0, 0) };
        var body = new Label
        {
            Dock = DockStyle.Fill, Padding = new Padding(26, 0, 26, 0), Font = T.Ui(11.5f),
            Text = newer ? "This project was made with a newer version of the app. Some data may be ignored or break. We recommend making a copy before opening.\nOpen at your own risk!"
                         : "This project was made with an older version of the app. Some features may break. We recommend making a copy before opening.\nOpen at your own risk!"
        };
        var bar = new DBPanel { Dock = DockStyle.Bottom, Height = 70, Padding = new Padding(20, 14, 20, 14) };
        var cancel = new RBtn("Cancel") { Dock = DockStyle.Right, Width = 110, DialogResult = DialogResult.Cancel };
        var open = new RBtn("Open", true) { Dock = DockStyle.Right, Width = 120, DialogResult = DialogResult.OK };
        var cbNever = new CheckBox { Text = "Don't show this window again", Dock = DockStyle.Left, Width = 290, ForeColor = T.Text, Font = T.Ui(10) };   // a check mark instead of a button
        open.Click += (s, e) => { Never = cbNever.Checked; };
        bar.Controls.Add(cbNever); bar.Controls.Add(cancel); bar.Controls.Add(new DBPanel { Dock = DockStyle.Right, Width = 10 }); bar.Controls.Add(open);
        Controls.Add(body); Controls.Add(bar); Controls.Add(title); AcceptButton = open; CancelButton = cancel; Loc.Apply(this);
    }
}

// ═════════ .pws FILES: reading, damage detection, import ═════════
public static class Pws
{
    // plain text (even if it is not code) is fine. Damaged = binary garbage, NUL bytes, invalid UTF-8, control characters, unreadable file.
    public static string Read(string path, out bool corrupt)
    {
        corrupt = false;
        try { return ReadBytes(File.ReadAllBytes(path), out corrupt); } catch { corrupt = true; return ""; }
    }
    public static string ReadBytes(byte[] b, out bool corrupt)
    {
        corrupt = false;
        try
        {
            string t;
            if (b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE) t = Encoding.Unicode.GetString(b, 2, b.Length - 2);
            else if (b.Length >= 2 && b[0] == 0xFE && b[1] == 0xFF) t = Encoding.BigEndianUnicode.GetString(b, 2, b.Length - 2);
            else
            {
                int skip = b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF ? 3 : 0;
                for (int i = skip; i < b.Length; i++) if (b[i] == 0) { corrupt = true; return ""; }
                t = new UTF8Encoding(false, true).GetString(b, skip, b.Length - skip);
            }
            foreach (var ch in t) if (char.IsControl(ch) && ch != '\n' && ch != '\r' && ch != '\t' && ch != '\f') { corrupt = true; return ""; }
            return t.Replace("\r\n", "\n").Replace("\r", "\n");
        }
        catch { corrupt = true; return ""; }
    }
    public static Mod AddBytes(Graph g, string name, byte[] data)
    {
        var text = ReadBytes(data, out var bad); int id = g.Mods.Count == 0 ? 1 : g.Mods.Max(m => m.Id) + 1; string n = name; int k = 2; while (g.Mods.Any(m => m.Name == n)) n = name + " " + k++;
        int c = g.Mods.Count; var mod = new Mod { Id = id, Name = n, X = 40 + (c % 4) * 250, Y = 70 + (c / 4) * 150, Script = text, Corrupt = bad };
        if (!bad) mod.Error = ModuleCanvas.Check(text); g.Mods.Add(mod); return mod;
    }
    public static Mod Add(Graph g, string path, PointF? at = null)
    {
        var text = Read(path, out var bad); int id = g.Mods.Count == 0 ? 1 : g.Mods.Max(m => m.Id) + 1;
        string name = Path.GetFileNameWithoutExtension(path), n = name; int k = 2; while (g.Mods.Any(m => m.Name == n)) n = name + " " + k++;
        int c = g.Mods.Count; var pos = at ?? new PointF(40 + (c % 4) * 250, 70 + (c / 4) * 150);
        var mod = new Mod { Id = id, Name = n, X = pos.X, Y = pos.Y, Script = text, Corrupt = bad };
        if (!bad) mod.Error = ModuleCanvas.Check(text);
        g.Mods.Add(mod); return mod;
    }
    // <project>/Import/<Object name>/<Module>.pws   or   <project>/Import/<Module>.pws (→ Engine Systems). Done files move to Import/_imported
    public static int ScanFolder(Proj p, string dir)
    {
        var imp = Path.Combine(dir, "Import"); if (!Directory.Exists(imp)) return 0; int n = 0;
        foreach (var f in Directory.GetFiles(imp, "*.pws", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(imp, f); var parts = rel.Split(Path.DirectorySeparatorChar);
            if (parts[0] == "_imported") continue;
            Graph g = p.Systems;
            if (parts.Length > 1)
            {
                var o = p.Scene.FirstOrDefault(x => x.Name == parts[0]);
                if (o != null && o is not CamObj) g = o.G; else if (!string.Equals(parts[0], "Engine Systems", StringComparison.OrdinalIgnoreCase)) continue;
            }
            Add(g, f); n++;
            try { var done = Path.Combine(imp, "_imported", rel); Directory.CreateDirectory(Path.GetDirectoryName(done)); File.Move(f, done, true); } catch { }
        }
        return n;
    }
}

// ═════════ DRAG & DROP OVERLAY: dim the window, plus in the middle, hint text ═════════
public class DropOverlay : Form
{
    public Func<Point, (Rectangle zone, string label)> Probe; public Action<string[], Point> Dropped;
    Rectangle zone; string label = ""; readonly System.Windows.Forms.Timer watch = new() { Interval = 120 };
    public DropOverlay()
    {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; BackColor = Color.FromArgb(10, 10, 16); Opacity = 0.6; AllowDrop = true; DoubleBuffered = true;
        watch.Tick += (s, e) => { if (Visible && (Control.MouseButtons & MouseButtons.Left) == 0) HideNow(); };   // drag ended or was cancelled
    }
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x00000080; return cp; } }   // no activation, tool window
    public void ShowOver(Form owner)
    {
        if (Visible) return; Owner = owner; Bounds = owner.RectangleToScreen(owner.ClientRectangle); zone = Rectangle.Empty; label = ""; Show(owner); watch.Start();
    }
    public void HideNow() { watch.Stop(); if (Visible) Hide(); }
    static bool Files(DragEventArgs e) => e.Data.GetDataPresent(DataFormats.FileDrop);
    protected override void OnDragEnter(DragEventArgs e) { e.Effect = Files(e) ? DragDropEffects.Copy : DragDropEffects.None; Upd(); }
    protected override void OnDragOver(DragEventArgs e) { e.Effect = Files(e) ? DragDropEffects.Copy : DragDropEffects.None; Upd(); }
    protected override void OnDragLeave(EventArgs e) { if (Owner != null && !Owner.RectangleToScreen(Owner.ClientRectangle).Contains(Cursor.Position)) HideNow(); }
    protected override void OnDragDrop(DragEventArgs e)
    {
        var pt = Cursor.Position; var fs = e.Data.GetData(DataFormats.FileDrop) as string[]; HideNow();
        if (fs != null) Dropped?.Invoke(fs, pt);
    }
    void Upd()
    {
        if (Probe == null) return; var r = Probe(Cursor.Position);
        var nz = r.zone.IsEmpty ? Rectangle.Empty : new Rectangle(PointToClient(r.zone.Location), r.zone.Size);
        if (nz != zone || r.label != label) { zone = nz; label = r.label ?? ""; Invalidate(); }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(BackColor);
        if (!zone.IsEmpty)
        {
            using var pn = new Pen(T.Accent, 3) { DashStyle = DashStyle.Dash }; g.DrawRectangle(pn, zone.X + 2, zone.Y + 2, zone.Width - 4, zone.Height - 4);
            if (label != "") TextRenderer.DrawText(g, label, T.Ui(10.5f, FontStyle.Bold), new Rectangle(zone.X, zone.Y + 6, zone.Width, 26), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
        }
        int cx = Width / 2, cy = Height / 2 - 24;
        using (var pen = new Pen(Color.White, 7) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawLine(pen, cx - 38, cy, cx + 38, cy); g.DrawLine(pen, cx, cy - 38, cx, cy + 38); }
        TextRenderer.DrawText(g, Loc.T("Drag File Here to import to project"), T.Ui(17, FontStyle.Bold), new Rectangle(0, cy + 62, Width, 44), Color.White, TextFormatFlags.HorizontalCenter);
    }
}

// ═════════ CONSOLE: coloured by level, with filter ═════════
public enum LogLv { Info, Warn, Error }
public class LogView : Panel
{
    readonly RichTextBox box; readonly List<(DateTime t, LogLv lv, string s)> all = new(); readonly TextBox find; readonly RBtn bI, bW, bE;
    bool showI = true, showW = true, showE = true;
    static Color Col(LogLv l) => l == LogLv.Error ? Color.FromArgb(255, 105, 105) : l == LogLv.Warn ? Color.FromArgb(255, 195, 85) : Color.FromArgb(175, 175, 195);
    public LogView()
    {
        Height = 150; BackColor = T.Panel;
        box = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = T.Bg, ForeColor = T.Dim, BorderStyle = BorderStyle.None, Font = new Font("Consolas", 9), DetectUrls = false, WordWrap = false, ScrollBars = RichTextBoxScrollBars.Vertical };
        var bar = new DBPanel { Dock = DockStyle.Top, Height = 34, BackColor = T.Panel, Padding = new Padding(6, 4, 6, 4) };
        find = new TextBox { Dock = DockStyle.Fill, BackColor = T.Panel2, ForeColor = T.Text, BorderStyle = BorderStyle.FixedSingle, Font = T.Ui(9) };
        bI = new RBtn("Info", true) { Dock = DockStyle.Left, Width = 70, Font = T.Ui(9, FontStyle.Bold) }; bW = new RBtn("Warnings", true) { Dock = DockStyle.Left, Width = 100, Font = T.Ui(9, FontStyle.Bold) }; bE = new RBtn("Errors", true) { Dock = DockStyle.Left, Width = 80, Font = T.Ui(9, FontStyle.Bold) };
        bI.Click += (s, e) => { showI = !showI; bI.Primary = showI; bI.Invalidate(); Rebuild(); };
        bW.Click += (s, e) => { showW = !showW; bW.Primary = showW; bW.Invalidate(); Rebuild(); };
        bE.Click += (s, e) => { showE = !showE; bE.Primary = showE; bE.Invalidate(); Rebuild(); };
        find.TextChanged += (s, e) => Rebuild();
        bar.Controls.Add(find); bar.Controls.Add(new DBPanel { Dock = DockStyle.Left, Width = 14 }); bar.Controls.Add(bE); bar.Controls.Add(new DBPanel { Dock = DockStyle.Left, Width = 8 }); bar.Controls.Add(bW); bar.Controls.Add(new DBPanel { Dock = DockStyle.Left, Width = 8 }); bar.Controls.Add(bI);   // three separate buttons with gaps, search fills the rest
        Controls.Add(box); Controls.Add(bar);
    }
    bool Match((DateTime t, LogLv lv, string s) x) => (x.lv == LogLv.Info ? showI : x.lv == LogLv.Warn ? showW : showE) && (find.Text.Length == 0 || x.s.IndexOf(find.Text, StringComparison.OrdinalIgnoreCase) >= 0);
    void Append((DateTime t, LogLv lv, string s) x)
    {
        box.ReadOnly = false; box.SelectionStart = box.TextLength; box.SelectionLength = 0; box.SelectionColor = Col(x.lv);
        box.SelectedText = x.t.ToString("HH:mm:ss  ") + x.s + "\n"; box.ReadOnly = true;
    }
    public void Add(string s, LogLv lv)
    {
        var x = (DateTime.Now, lv, s); all.Add(x);
        if (all.Count > 1500) { all.RemoveRange(0, 500); Rebuild(); return; }
        if (!Match(x)) return; Append(x); box.SelectionStart = box.TextLength; box.ScrollToCaret();
    }
    public void ClearAll() { all.Clear(); box.Clear(); }
    void Rebuild()
    {
        box.SuspendLayout(); box.Clear(); foreach (var x in all) if (Match(x)) Append(x); box.SelectionStart = box.TextLength; box.ScrollToCaret(); box.ResumeLayout();
    }
}

// ═════════ START SPLASH: assets/Start_Splash.png is shown while a project opens ═════════
public class StartSplash : Form
{
    readonly Bitmap img; readonly DateTime t0 = DateTime.UtcNow;
    public StartSplash()
    {
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen; ShowInTaskbar = false; BackColor = Color.FromArgb(12, 12, 18); DoubleBuffered = true; TopMost = true;
        try { var f = Icons.Root == null ? null : Path.Combine(Icons.Root, "Start_Splash.png"); if (f != null && File.Exists(f)) { using var fs = File.OpenRead(f); using var raw = Image.FromStream(fs); img = new Bitmap(raw); } } catch { img = null; }
        if (img != null) { float k = Math.Min(1f, 800f / img.Width); ClientSize = new Size(Math.Max(200, (int)(img.Width * k)), Math.Max(120, (int)(img.Height * k))); } else ClientSize = new Size(640, 360);
        if (Icons.App != null) Icon = Icons.App;
    }
    protected override bool ShowWithoutActivation => true;
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        if (img != null) { g.DrawImage(img, 0, 0, Width, Height); return; }
        using (var lg = new LinearGradientBrush(ClientRectangle, Color.FromArgb(14, 14, 26), Color.FromArgb(40, 24, 70), 40f)) g.FillRectangle(lg, ClientRectangle);   // no picture yet: simple abstract fallback
        using (var b1 = new SolidBrush(Color.FromArgb(40, T.Accent))) { g.FillEllipse(b1, -80, 160, 360, 360); g.FillEllipse(b1, Width - 260, -120, 380, 380); }
        TextRenderer.DrawText(g, "Prime Wave Engine", T.Ui(30, FontStyle.Bold), new Rectangle(0, Height / 2 - 40, Width, 70), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, Ver.Label, T.Ui(11), new Rectangle(0, Height / 2 + 30, Width, 30), Color.FromArgb(170, 170, 190), TextFormatFlags.HorizontalCenter);
    }
    public void Hold(int ms) { while ((DateTime.UtcNow - t0).TotalMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(15); } }
    public void FadeOut() { try { for (double o = 1; o > 0.05; o -= 0.1) { Opacity = o; Application.DoEvents(); Thread.Sleep(14); } Close(); } catch { } }
}

// ═════════ CRASH REPORT: no silent grey screens — the error is shown and written to %AppData%\PrimeWave\crash.log ═════════
public static class Crash
{
    public static string LogPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PrimeWave", "crash.log");
    static bool showing;
    public static void Report(Exception ex)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(LogPath)); File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + Ver.Label + "\r\n" + ex + "\r\n\r\n"); } catch { }
        if (showing) return; showing = true;
        try { MessageBox.Show(Loc.T("Something went wrong:") + "\n\n" + ex.GetType().Name + ": " + ex.Message + "\n\n" + Loc.T("Details saved to:") + "\n" + LogPath, "Prime Wave Engine", MessageBoxButtons.OK, MessageBoxIcon.Error); } catch { }
        showing = false;
    }
}

// (HudItem moved to Core\HudItem.cs)

// ═════════ beta 6: window / icon control for window() and window_icon() ═════════
public static class WinCtl
{
    public const string NoTitle = "[[NO_TITLE]]";
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    /// <summary>a file name is looked up in the project's Assets folder (never next to the engine exe); older projects: project folder, Textures</summary>
    public static string AssetPath(string projectDir, string name) => AssetPaths.Resolve(projectDir, name);   // the lookup lives in Core
    public static Icon LoadIcon(string path)
    {
        try
        {
            if (string.Equals(Path.GetExtension(path), ".ico", StringComparison.OrdinalIgnoreCase)) { using var fs = File.OpenRead(path); return new Icon(fs); }
            using var raw = Image.FromFile(path);
            int s = 64; using var bmp = new Bitmap(s, s, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.Clear(Color.Transparent);
                float k = Math.Min((float)s / raw.Width, (float)s / raw.Height); float w = raw.Width * k, h = raw.Height * k; g.DrawImage(raw, (s - w) / 2, (s - h) / 2, w, h);
            }
            var hi = bmp.GetHicon(); try { using var tmp = Icon.FromHandle(hi); return (Icon)tmp.Clone(); } finally { DestroyIcon(hi); }
        }
        catch (Exception ex) when (ex is not FileNotFoundException) { throw new Exception(Loc.T("Cannot use this file as an icon: ") + Path.GetFileName(path) + " (" + ex.Message + ")"); }
    }
    public static void ApplyIcon(Form f, Icon ic)
    {
        if (f == null || f.IsDisposed || ic == null) return;
        if (f.InvokeRequired) { f.BeginInvoke(new Action(() => ApplyIcon(f, ic))); return; }
        f.Icon = ic;
    }
    /// <summary>title: NoTitle gives a window without a title; w, h &gt; 0 gives the client size (a fullscreen window becomes a normal one)</summary>
    public static void ApplyWindow(Form f, string title, int w, int h)
    {
        if (f == null || f.IsDisposed) return;
        if (f.InvokeRequired) { f.BeginInvoke(new Action(() => ApplyWindow(f, title, w, h))); return; }
        f.Text = title == NoTitle ? "" : title;
        if (w > 0 && h > 0)
        {
            if (f.FormBorderStyle == FormBorderStyle.None) f.FormBorderStyle = FormBorderStyle.Sizable;
            f.WindowState = FormWindowState.Normal; f.ClientSize = new Size(w, h);
            var wa = Screen.FromControl(f).WorkingArea; f.Location = new Point(wa.X + Math.Max(0, (wa.Width - f.Width) / 2), wa.Y + Math.Max(0, (wa.Height - f.Height) / 2));
        }
    }
}
