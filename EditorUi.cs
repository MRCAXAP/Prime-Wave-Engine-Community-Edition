using System.Drawing.Drawing2D;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;
namespace PrimeWave;

// ═════════ DEBUG FLAGS (Ctrl+Shift+F12) ═════════
public static class Dbg
{
    public static bool Light => Loc.S.DbgLight;
    public static bool Bounds => Loc.S.DbgBounds;
    public static bool RunArrow => Loc.S.DbgRunArrow;
    public static bool Compact => Loc.S.DbgCompact;
    public static bool Quick => Loc.S.DbgQuick;   // Quick Action Module Control
    public static bool Marks => Loc.S.DbgMarks;   // Marks Available
}
public class DebugForm : Form
{
    public DebugForm(Action changed)
    {
        Text = "Debug"; ClientSize = new Size(480, 345); StartPosition = FormStartPosition.CenterParent; BackColor = T.Bg; ForeColor = T.Text; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = T.Ui(10.5f);
        int y = 18;
        void add(string text, Func<bool> get, Action<bool> set)
        {
            var cb = new CheckBox { Text = text, Left = 22, Top = y, Width = 440, Height = 30, Checked = get(), ForeColor = T.Text, Font = T.Ui(10.5f) };
            cb.CheckedChanged += (s, e) => { set(cb.Checked); Loc.Save(); changed?.Invoke(); };
            Controls.Add(cb); y += 42;
        }
        add("Force Light Mode", () => Loc.S.DbgLight, v => Loc.S.DbgLight = v);
        add("Show UI Bounds", () => Loc.S.DbgBounds, v => Loc.S.DbgBounds = v);
        add("Available Debug Run For Main Run Button", () => Loc.S.DbgRunArrow, v => Loc.S.DbgRunArrow = v);
        add("Compact View", () => Loc.S.DbgCompact, v => Loc.S.DbgCompact = v);
        add("Quick Action Module Control", () => Loc.S.DbgQuick, v => Loc.S.DbgQuick = v);
        add("Marks Available", () => Loc.S.DbgMarks, v => Loc.S.DbgMarks = v);
        Loc.Apply(this);
    }
}

// ═════════ LIGHT THEME (test) ═════════
public static class Theme
{
    static readonly (Color bg, Color panel, Color panel2, Color line, Color text, Color dim) dark = (T.Bg, T.Panel, T.Panel2, T.Line, T.Text, T.Dim);
    static readonly (Color bg, Color panel, Color panel2, Color line, Color text, Color dim) lite = (Color.FromArgb(243, 243, 247), Color.FromArgb(255, 255, 255), Color.FromArgb(232, 232, 240), Color.FromArgb(208, 208, 222), Color.FromArgb(28, 28, 36), Color.FromArgb(110, 110, 128));
    static bool light;
    public static void Init() { if (Loc.S.DbgLight) Set(true); }
    public static void Set(bool on, params Form[] forms)
    {
        if (on == light) return;
        var o = light ? lite : dark; var n = on ? lite : dark; light = on;
        T.Bg = n.bg; T.Panel = n.panel; T.Panel2 = n.panel2; T.Line = n.line; T.Text = n.text; T.Dim = n.dim;
        var map = new Dictionary<int, Color> { [o.bg.ToArgb()] = n.bg, [o.panel.ToArgb()] = n.panel, [o.panel2.ToArgb()] = n.panel2, [o.line.ToArgb()] = n.line, [o.text.ToArgb()] = n.text, [o.dim.ToArgb()] = n.dim };
        foreach (var f in forms) { Remap(f, map); f.Invalidate(true); }
    }
    static Color Map(Color c, Dictionary<int, Color> m) => m.TryGetValue(c.ToArgb(), out var r) ? r : c;
    static void Item(ToolStripItem it, Dictionary<int, Color> m)
    {
        it.ForeColor = Map(it.ForeColor, m); it.BackColor = Map(it.BackColor, m);
        if (it is ToolStripDropDownItem dd) foreach (ToolStripItem k in dd.DropDownItems) Item(k, m);
    }
    static void Remap(Control c, Dictionary<int, Color> m)
    {
        c.BackColor = Map(c.BackColor, m); c.ForeColor = Map(c.ForeColor, m);
        if (c is PropertyGrid pg) T.Grid(pg);
        if (c is ToolStrip ts) foreach (ToolStripItem it in ts.Items) Item(it, m);
        foreach (Control k in c.Controls) Remap(k, m);
    }
}

// ═════════ SHOW UI BOUNDS (debug) ═════════
public static class UiBounds
{
    static readonly Dictionary<Control, PaintEventHandler> hooked = new(); static bool on;
    static readonly Color[] cols = { Color.Red, Color.Orange, Color.Yellow, Color.LimeGreen, Color.Cyan, Color.DeepSkyBlue, Color.Violet };
    public static void Set(bool v, params Form[] forms) { on = v; foreach (var f in forms) Walk(f, 0); }
    static void Walk(Control c, int depth)
    {
        if (on && !hooked.ContainsKey(c)) { PaintEventHandler h = (s, e) => { using var pn = new Pen(cols[depth % cols.Length]); e.Graphics.DrawRectangle(pn, 0, 0, c.Width - 1, c.Height - 1); }; hooked[c] = h; c.Paint += h; }
        else if (!on && hooked.TryGetValue(c, out var h2)) { c.Paint -= h2; hooked.Remove(c); }
        c.Invalidate();
        foreach (Control k in c.Controls) Walk(k, depth + 1);
    }
}

// ═════════ FILE ICONS: .pws and .pweext show the app icon in Explorer ═════════
public static class FileAssoc
{
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int evt, int flags, IntPtr a, IntPtr b);
    public static void Register()
    {
        try
        {
            var exe = Environment.ProcessPath; if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return;
            string icon = exe + ",0"; bool ch = Reg(".pws", "PrimeWave.Script", "Prime Wave Script", icon, true);
            if (ch) SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);   // refresh Explorer icons
        }
        catch { }
    }
    static bool Reg(string ext, string prog, string desc, string icon, bool notepad)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + ext)) { var cur = k?.GetValue("") as string; if (!string.IsNullOrEmpty(cur) && cur != prog) return false; }   // another program owns this extension — leave it alone
        bool ch = false;
        void set(string path, string val) { using var k = Registry.CurrentUser.CreateSubKey(path); if ((k.GetValue("") as string) != val) { k.SetValue("", val); ch = true; } }
        set(@"Software\Classes\" + ext, prog); set(@"Software\Classes\" + prog, desc); set(@"Software\Classes\" + prog + @"\DefaultIcon", icon);
        if (notepad) set(@"Software\Classes\" + prog + @"\shell\open\command", "notepad.exe \"%1\"");
        return ch;
    }
}

// ═════════ TABS (Compact View) ═════════
public class TabStrip : Control
{
    public class Tab { public string Title; public Control View; public bool Closable; }
    public List<Tab> Tabs = new(); int cur; int hover = -1;
    public event Action<int> Changed, CloseReq;
    public int Current { get => cur; set { cur = Math.Clamp(value, 0, Math.Max(0, Tabs.Count - 1)); Invalidate(); } }
    public TabStrip() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); BackColor = T.Bg; Font = T.Ui(10); }
    List<Rectangle> Rects()
    {
        var r = new List<Rectangle>(); int x = 6;
        foreach (var t in Tabs) { int w = TextRenderer.MeasureText(t.Title, Font).Width + (t.Closable ? 46 : 30); r.Add(new Rectangle(x, 4, w, Height - 4)); x += w + 2; }
        return r;
    }
    Rectangle CloseBox(Rectangle r) => new Rectangle(r.Right - 24, r.Y + (r.Height - 16) / 2, 16, 16);
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(T.Bg); var rs = Rects();
        for (int i = 0; i < Tabs.Count; i++)
        {
            var r = rs[i]; bool sel = i == cur;
            using (var b = new SolidBrush(sel ? T.Panel : i == hover ? T.Panel2 : T.Bg)) g.FillRectangle(b, r);
            if (sel) using (var ac = new SolidBrush(T.Accent)) g.FillRectangle(ac, r.X, r.Y, r.Width, 2);
            TextRenderer.DrawText(g, Tabs[i].Title, Font, new Rectangle(r.X + 12, r.Y, r.Width - (Tabs[i].Closable ? 34 : 14), r.Height), sel ? T.Text : T.Dim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (Tabs[i].Closable) TextRenderer.DrawText(g, "×", T.Ui(12, FontStyle.Bold), CloseBox(r), i == hover ? T.Text : T.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        using var ln = new Pen(T.Line); g.DrawLine(ln, 0, Height - 1, Width, Height - 1);
    }
    int At(Point p) { var rs = Rects(); for (int i = 0; i < rs.Count; i++) if (rs[i].Contains(p)) return i; return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { int h = At(e.Location); if (h != hover) { hover = h; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        int i = At(e.Location); if (i < 0) return; var rs = Rects();
        if (Tabs[i].Closable && (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && CloseBox(rs[i]).Contains(e.Location)))) { CloseReq?.Invoke(i); return; }
        if (e.Button == MouseButtons.Left && i != cur) { cur = i; Invalidate(); Changed?.Invoke(i); }
    }
}
