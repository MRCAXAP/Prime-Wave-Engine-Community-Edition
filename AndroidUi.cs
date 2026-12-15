using System.Drawing.Drawing2D;
namespace PrimeWave;

// ═════════ Android (Beta): editor section, scan of the project for the compatibility check, on-screen controls ═════════

/// <summary>reads the real project into a ProjectScan (what AndroidCheck needs)</summary>
public static class AndroidScan
{
    static readonly string[] SoundExt = { ".mp3", ".wav", ".ogg", ".wma", ".flac", ".m4a", ".aac", ".mid", ".midi", ".aif", ".aiff", ".opus" };
    static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg", ".bmp", ".gif" };
    public static ProjectScan Build(Proj p, string dir)
    {
        var s = new ProjectScan { ConsoleEnabled = p.Console?.Enabled ?? false, ObjectCount = Math.Max(p.Scene.Count, p.Scenes.Count == 0 ? 0 : p.Scenes.Max(c => c.Scene.Count)) };
        void Mods(string owner, Graph g) { if (g != null) foreach (var m in g.Mods.Where(m => !m.Corrupt && !string.IsNullOrWhiteSpace(m.Script))) s.Scripts.Add((owner + " / " + m.Name, m.Script)); }
        void Scene(string name, List<SObj> objs, Graph sys) { foreach (var o in objs) Mods(name + ": " + o.Name, o.G); Mods(name + ": Engine Systems", sys); }
        Scene(p.SceneName, p.Scene, p.Systems); foreach (var sc in p.Scenes) Scene(sc.Name, sc.Scene, sc.Systems);
        try
        {
            foreach (var folder in new[] { "Sounds", "Assets", "" }) { var d = Path.Combine(dir, folder); if (!Directory.Exists(d)) continue; foreach (var f in Directory.GetFiles(d)) { var e = Path.GetExtension(f).ToLowerInvariant(); if (SoundExt.Contains(e) && !s.Sounds.Any(x => x.name == Path.GetFileName(f))) s.Sounds.Add((Path.GetFileName(f), new FileInfo(f).Length)); } }
            foreach (var folder in new[] { "Textures", "Assets" })
            {
                var d = Path.Combine(dir, folder); if (!Directory.Exists(d)) continue;
                foreach (var f in Directory.GetFiles(d).Where(f => ImageExt.Contains(Path.GetExtension(f).ToLowerInvariant()))) try { using var fs = File.OpenRead(f); using var im = Image.FromStream(fs, false, false); s.Images.Add((Path.GetFileName(f), im.Width, im.Height)); } catch { }
            }
        }
        catch { }
        return s;
    }
}

/// <summary>stick and buttons drawn over the game in the Android test (they are only drawn, the game reads them through TouchState)</summary>
public static class AndroidOverlay
{
    public static void Draw(Gfx g, TouchState t, float opacity)
    {
        var L = t.Layout(); int a = (int)(255 * Math.Clamp(opacity, 0.05f, 1f)); var st = t.Stick;
        g.FillEllipse(new RectangleF(L.Stick.X - L.StickR, L.Stick.Y - L.StickR, L.StickR * 2, L.StickR * 2), Color.FromArgb(a / 2, 255, 255, 255));
        g.StrokeEllipse(new RectangleF(L.Stick.X - L.StickR, L.Stick.Y - L.StickR, L.StickR * 2, L.StickR * 2), Color.FromArgb(a, 255, 255, 255), 2f);
        float kr = L.StickR * 0.42f, kx = L.Stick.X + st.X * L.StickR * 0.7f, ky = L.Stick.Y + st.Y * L.StickR * 0.7f; g.FillEllipse(new RectangleF(kx - kr, ky - kr, kr * 2, kr * 2), Color.FromArgb(Math.Min(255, a + 60), 255, 255, 255));
        void Btn(PointF c, string name) { bool on = t.ButtonDown(name); float r = L.BtnR; g.FillEllipse(new RectangleF(c.X - r, c.Y - r, r * 2, r * 2), Color.FromArgb(on ? Math.Min(255, a + 80) : a / 2, 255, 255, 255)); g.StrokeEllipse(new RectangleF(c.X - r, c.Y - r, r * 2, r * 2), Color.FromArgb(a, 255, 255, 255), 2f); var sz = Gfx.Measure(name, r * 0.9f, true); g.Text(name, r * 0.9f, new PointF(c.X - sz.Width / 2, c.Y - sz.Height / 2), Color.FromArgb(Math.Min(255, a + 100), on ? Color.Black : Color.White), true); }
        Btn(L.A, "A"); Btn(L.B, "B");
    }
}

/// <summary>"Android (Beta)" section of the project tree</summary>
public class AndroidPane : Panel
{
    readonly Proj p; readonly string dir; readonly Action changed; readonly ListView list; readonly Label summary; List<Issue> last = new(); bool loading;
    CheckBox cbOn, cbCtl; ComboBox orient; ComboBox keyA, keyB; NumericUpDown opac;
    public AndroidPane(Proj p, string dir, Action changed)
    {
        this.p = p; this.dir = dir; this.changed = changed; BackColor = T.Bg; AutoScroll = false;
        var top = new Panel { Dock = DockStyle.Top, Height = 330, BackColor = T.Bg, Padding = new Padding(18, 14, 18, 0) }; int y = 12;
        top.Controls.Add(new Label { Text = "Android (Beta)", Location = new Point(18, y), AutoSize = true, ForeColor = T.Text, Font = T.Ui(13, FontStyle.Bold) }); y += 40;
        cbOn = new CheckBox { Text = Loc.T("This project is made for Android (the test run uses a phone screen and touch)"), Location = new Point(18, y), AutoSize = true, ForeColor = T.Text }; cbOn.CheckedChanged += (s, e) => Save(); top.Controls.Add(cbOn); y += 34;
        Label Lb(string t, int yy) => new Label { Text = Loc.T(t), Location = new Point(18, yy + 4), Size = new Size(230, 24), ForeColor = T.Text };
        top.Controls.Add(Lb("Screen orientation", y)); orient = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(250, y), Width = 180, BackColor = T.Panel, ForeColor = T.Text }; orient.Items.AddRange(new object[] { Loc.T("Landscape"), Loc.T("Portrait") }); orient.SelectedIndexChanged += (s, e) => Save(); top.Controls.Add(orient); y += 36;
        cbCtl = new CheckBox { Text = Loc.T("Show the on-screen stick and buttons"), Location = new Point(18, y), AutoSize = true, ForeColor = T.Text }; cbCtl.CheckedChanged += (s, e) => Save(); top.Controls.Add(cbCtl); y += 34;
        var keys = new object[] { "Space", "E", "Q", "F", "Z", "X", "C", "R", "Return", "ShiftKey", "ControlKey" };
        top.Controls.Add(Lb("Button A presses the key", y)); keyA = new ComboBox { Location = new Point(250, y), Width = 180, BackColor = T.Panel, ForeColor = T.Text }; keyA.Items.AddRange(keys); keyA.TextChanged += (s, e) => Save(); top.Controls.Add(keyA); y += 36;
        top.Controls.Add(Lb("Button B presses the key", y)); keyB = new ComboBox { Location = new Point(250, y), Width = 180, BackColor = T.Panel, ForeColor = T.Text }; keyB.Items.AddRange(keys); keyB.TextChanged += (s, e) => Save(); top.Controls.Add(keyB); y += 36;
        top.Controls.Add(Lb("Controls opacity", y)); opac = new NumericUpDown { Location = new Point(250, y), Width = 90, Minimum = 0.1m, Maximum = 1m, DecimalPlaces = 2, Increment = 0.05m, BackColor = T.Panel, ForeColor = T.Text }; opac.ValueChanged += (s, e) => Save(); top.Controls.Add(opac); y += 40;
        top.Controls.Add(new Label { Text = Loc.T("In the test run the mouse is a finger; Ctrl + mouse wheel = two-finger zoom (pinch). Stick = arrows and WASD, buttons = the keys above. Building an .apk is not available in this beta."), Location = new Point(18, y), Size = new Size(760, 44), ForeColor = T.Dim, Font = T.Ui(9) });
        var bar = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = T.Bg, Padding = new Padding(18, 10, 18, 6) };
        var check = new RBtn(Loc.T("Check compatibility"), true) { Dock = DockStyle.Left, Width = 230 }; check.Click += (s, e) => RunCheck();
        var copy = new RBtn(Loc.T("Copy report")) { Dock = DockStyle.Left, Width = 160 }; copy.Click += (s, e) => { if (last.Count > 0) try { Clipboard.SetText(AndroidCheck.Report(last)); } catch { } };
        summary = new Label { Dock = DockStyle.Fill, ForeColor = T.Dim, Font = T.Ui(11, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0) };
        bar.Controls.Add(summary); bar.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 10 }); bar.Controls.Add(copy); bar.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 10 }); bar.Controls.Add(check);
        list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BackColor = T.Panel, ForeColor = T.Text, BorderStyle = BorderStyle.None, HeaderStyle = ColumnHeaderStyle.Nonclustered, MultiSelect = false, OwnerDraw = false };
        list.Columns.Add("", 90); list.Columns.Add(Loc.T("What is wrong"), 640); list.Columns.Add(Loc.T("Where"), 300);
        list.SizeChanged += (s, e) => { if (list.Columns.Count == 3) list.Columns[1].Width = Math.Max(250, list.ClientSize.Width - 90 - 300); };
        Controls.Add(list); Controls.Add(bar); Controls.Add(top);
    }
    public void Reload() { loading = true; var c = p.Android; cbOn.Checked = c.Enabled; orient.SelectedIndex = c.Orientation == "Portrait" ? 1 : 0; cbCtl.Checked = c.ShowControls; keyA.Text = c.ButtonA; keyB.Text = c.ButtonB; opac.Value = (decimal)Math.Clamp(c.ControlsOpacity, 0.1f, 1f); loading = false; }
    void Save()
    {
        if (loading) return; var c = p.Android; c.Enabled = cbOn.Checked; c.Orientation = orient.SelectedIndex == 1 ? "Portrait" : "Landscape"; c.ShowControls = cbCtl.Checked;
        c.ButtonA = string.IsNullOrWhiteSpace(keyA.Text) ? "Space" : keyA.Text.Trim(); c.ButtonB = string.IsNullOrWhiteSpace(keyB.Text) ? "E" : keyB.Text.Trim(); c.ControlsOpacity = (float)opac.Value; changed();
    }
    void RunCheck()
    {
        last = AndroidCheck.Run(AndroidScan.Build(p, dir), p.Android); list.Items.Clear();
        foreach (var i in last) { var it = new ListViewItem(i.Level == Sev.Error ? "✖ " + Loc.T("Error") : i.Level == Sev.Warning ? "⚠ " + Loc.T("Warning") : "ℹ " + Loc.T("Info")) { ForeColor = i.Level == Sev.Error ? Color.FromArgb(255, 110, 100) : i.Level == Sev.Warning ? Color.FromArgb(255, 200, 80) : T.Dim }; it.SubItems.Add(i.Message); it.SubItems.Add(i.Where); list.Items.Add(it); }
        bool ok = AndroidCheck.Compatible(last); int e = last.Count(i => i.Level == Sev.Error), w = last.Count(i => i.Level == Sev.Warning);
        summary.ForeColor = ok ? (w > 0 ? Color.FromArgb(255, 200, 80) : Color.FromArgb(90, 210, 130)) : Color.FromArgb(255, 110, 100);
        summary.Text = ok ? Loc.T("Compatible") + (w > 0 ? " — " + w + " " + Loc.T("warnings") : "") : Loc.T("Not compatible") + " — " + e + " " + Loc.T("errors") + ", " + w + " " + Loc.T("warnings");
        if (last.Count == 0) summary.Text = Loc.T("Compatible — nothing found");
    }
}
