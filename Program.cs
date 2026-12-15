using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Design;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
namespace PrimeWave;

// ═════════ THEME (Apple-like). Change the accent here or in File → Accent Color ═════════
public static class T
{
    public static Color Accent = Color.FromArgb(181, 92, 246);   // violet-pink
    public static Color Bg = Color.FromArgb(18, 18, 24), Panel = Color.FromArgb(28, 28, 36), Panel2 = Color.FromArgb(44, 44, 56),
        Line = Color.FromArgb(58, 58, 72), Text = Color.FromArgb(236, 236, 245), Dim = Color.FromArgb(140, 140, 158);
    static string AF => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PrimeWave", "accent.txt");
    public static void Load() { try { Accent = ColorTranslator.FromHtml(File.ReadAllText(AF)); } catch { } }
    public static void SaveAccent(Color c) { Accent = c; Directory.CreateDirectory(Path.GetDirectoryName(AF)); File.WriteAllText(AF, ColorTranslator.ToHtml(c)); }
    public static Font Ui(float s, FontStyle st = FontStyle.Regular) => new("Segoe UI", s, st);
    public static GraphicsPath RR(RectangleF r, float rad)
    {
        var p = new GraphicsPath(); float d = Math.Max(0.1f, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
    }
    public static void Grid(PropertyGrid g)
    {
        g.ToolbarVisible = false; g.HelpVisible = false; g.PropertySort = PropertySort.Categorized; g.BackColor = Panel; g.ViewBackColor = Panel; g.ViewForeColor = Text;
        g.LineColor = Line; g.CategoryForeColor = Dim; g.CategorySplitterColor = Line; g.DisabledItemForeColor = Dim; g.Font = Ui(9.5f);
    }
}
class Cols : ProfessionalColorTable
{
    public override Color MenuItemSelected => T.Panel2; public override Color MenuItemSelectedGradientBegin => T.Panel2; public override Color MenuItemSelectedGradientEnd => T.Panel2;
    public override Color MenuItemBorder => T.Panel2; public override Color MenuBorder => T.Line; public override Color ToolStripDropDownBackground => T.Panel;
    public override Color ImageMarginGradientBegin => T.Panel; public override Color ImageMarginGradientMiddle => T.Panel; public override Color ImageMarginGradientEnd => T.Panel;
    public override Color SeparatorDark => T.Line; public override Color SeparatorLight => T.Line; public override Color MenuStripGradientBegin => T.Bg; public override Color MenuStripGradientEnd => T.Bg;
    public override Color ToolStripGradientBegin => T.Panel; public override Color ToolStripGradientMiddle => T.Panel; public override Color ToolStripGradientEnd => T.Panel; public override Color ToolStripBorder => T.Line;
    public override Color ButtonSelectedHighlight => T.Panel2; public override Color ButtonSelectedGradientBegin => T.Panel2; public override Color ButtonSelectedGradientMiddle => T.Panel2; public override Color ButtonSelectedGradientEnd => T.Panel2; public override Color ButtonSelectedBorder => T.Line;
    public override Color ButtonPressedGradientBegin => T.Line; public override Color ButtonPressedGradientMiddle => T.Line; public override Color ButtonPressedGradientEnd => T.Line; public override Color ButtonPressedBorder => T.Line; public override Color ButtonPressedHighlight => T.Line;
    public override Color CheckBackground => T.Panel2; public override Color CheckSelectedBackground => T.Panel2; public override Color CheckPressedBackground => T.Line;
    public override Color MenuItemPressedGradientBegin => T.Panel2; public override Color MenuItemPressedGradientMiddle => T.Panel2; public override Color MenuItemPressedGradientEnd => T.Panel2;
}
class DarkRenderer : ToolStripProfessionalRenderer
{
    public DarkRenderer() : base(new Cols()) { }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Enabled ? T.Text : T.Dim; base.OnRenderItemText(e); }
}
public class RBtn : Control, IButtonControl   // flat, square button (Microsoft style)
{
    public bool Primary, Ghost, TextLeft, Bare; public Color? Custom; bool hot;   // TextLeft: left-aligned text (dropdown-style buttons)
    public DialogResult DialogResult { get; set; } = DialogResult.None;
    public void NotifyDefault(bool value) { }
    public void PerformClick() { OnClick(EventArgs.Empty); }
    protected override void OnClick(EventArgs e) { base.OnClick(e); if (DialogResult != DialogResult.None && FindForm() is Form f) f.DialogResult = DialogResult; }
    public RBtn(string t, bool primary = false)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);   // full repaint on every resize → no stretching/tearing
        Text = t; Primary = primary; DoubleBuffered = true; Cursor = Cursors.Hand; Font = T.Ui(10.5f, FontStyle.Bold); Size = new Size(120, 38);
    }
    protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent?.BackColor ?? T.Bg);
        var c = Custom ?? (Primary ? T.Accent : T.Panel2); if (hot) c = ControlPaint.Light(c, 0.2f);
        var r = new Rectangle(0, 0, Width, Height);
        if (!Bare && (!Ghost || hot)) { using var b = new SolidBrush(Ghost ? T.Panel2 : c); g.FillRectangle(b, r); }
        if (!Primary && !Ghost) { using var pn = new Pen(T.Line); g.DrawRectangle(pn, 0, 0, Width - 1, Height - 1); }
        var col = Ghost ? (Primary ? T.Accent : T.Text) : Primary ? Color.White : T.Text; if (Bare && hot) col = T.Accent;
        var inm = Icons.NameOf(Text.Trim()); int ipx = Math.Clamp(Math.Min(Width, Height) - 16, 12, 28); if (Bare && hot) ipx = Math.Min(Math.Min(Width, Height) - 4, ipx + 4);
        if (inm != null && Icons.Get(inm, ipx) is Bitmap ibm) { g.DrawImage(ibm, (Width - ipx) / 2, (Height - ipx) / 2, ipx, ipx); return; }
        if (TextLeft) TextRenderer.DrawText(g, Text, Font, new Rectangle(12, 0, Math.Max(1, Width - 24), Height), col, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        else TextRenderer.DrawText(g, Text, Font, ClientRectangle, col, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

// ═════════ MODEL ═════════
// (the project data model — Mod, Graph, SObj, Proj ... — moved to Core\Model.cs)
public class SysProps   // settings of "Engine Systems"
{
    Proj p; public SysProps(Proj p) { this.p = p; }
    [Category("Rendering"), DisplayName("Dynamic lighting")] public bool Lighting { get => p.Lighting; set => p.Lighting = value; }
    [Category("Rendering"), DisplayName("Shadow system")] public bool Shadows { get => p.Shadows; set => p.Shadows = value; }
    [Category("Rendering"), DisplayName("Shadow quality")] public ShadowQuality ShadowQuality { get => p.ShadowQ; set => p.ShadowQ = value; }
    [Category("Rendering"), DisplayName("Scene darkness (0–1) when lights exist")] public float Darkness { get => p.Darkness; set => p.Darkness = Math.Clamp(value, 0, 1); }
    [Category("Rendering"), DisplayName("Show lighting in editor")] public bool PreviewLight { get => p.PreviewLight; set => p.PreviewLight = value; }
    [Category("Graphics"), DisplayName("Bloom (glow)")] public bool Bloom { get => p.Bloom; set => p.Bloom = value; }
    [Category("Graphics"), DisplayName("Bloom: strength")] public float BloomStrength { get => p.BloomStrength; set => p.BloomStrength = Math.Clamp(value, 0, 2); }
    [Category("Graphics"), DisplayName("Bloom: brightness threshold (0–0.95)")] public float BloomThreshold { get => p.BloomThreshold; set => p.BloomThreshold = Math.Clamp(value, 0, 0.95f); }
    [Category("Graphics"), DisplayName("Color filter")] public ColorFilter Filter { get => p.Filter; set => p.Filter = value; }
    [Category("Fog"), DisplayName("Fog and light in fog")] public FogCfg Fog => p.Fog;
}
public class HitProps   // object "Hitbox" settings
{
    SObj o; public HitProps(SObj o) { this.o = o; }
    [Category("Hitbox"), DisplayName("Width (0 = same as object)")] public float Width { get => o.HitW; set => o.HitW = Math.Max(0, value); }
    [Category("Hitbox"), DisplayName("Height (0 = same as object)")] public float Height { get => o.HitH; set => o.HitH = Math.Max(0, value); }
    [Category("Hitbox"), DisplayName("Offset X")] public float OffsetX { get => o.HitOX; set => o.HitOX = value; }
    [Category("Hitbox"), DisplayName("Offset Y")] public float OffsetY { get => o.HitOY; set => o.HitOY = value; }
    [Category("Hitbox"), DisplayName("Trigger (doesn't block, touch only)")] public bool Trigger { get => o.Trigger; set => o.Trigger = value; }
}
public class PhysProps  // object "Physics" settings
{
    SObj o; public PhysProps(SObj o) { this.o = o; }
    [Category("Physics"), DisplayName("Physics enabled")] public bool Enabled { get => o.PhysicsOn; set => o.PhysicsOn = value; }
    [Category("Physics"), DisplayName("Body (None / Static / Dynamic)")] public BodyType Body { get => o.Body; set => o.Body = value; }
    [Category("Physics"), DisplayName("Mass, kg (0 = from density)")] public float Mass { get => o.Mass; set => o.Mass = Math.Max(0, value); }
    [Category("Physics"), DisplayName("Density")] public float Density { get => o.Density; set => o.Density = Math.Max(0.01f, value); }
    [Category("Physics"), DisplayName("Friction")] public float Friction { get => o.Friction; set => o.Friction = Math.Max(0, value); }
    [Category("Physics"), DisplayName("Bounciness (0–1)")] public float Bounce { get => o.Bounce; set => o.Bounce = Math.Clamp(value, 0, 1); }
    [Category("Physics"), DisplayName("Air drag")] public float LinearDrag { get => o.LinearDrag; set => o.LinearDrag = Math.Max(0, value); }
    [Category("Physics"), DisplayName("Rotation drag")] public float AngularDrag { get => o.AngularDrag; set => o.AngularDrag = Math.Max(0, value); }
    [Category("Physics"), DisplayName("Gravity (multiplier)")] public float Gravity { get => o.Gravity; set => o.Gravity = value; }
    [Category("Physics"), DisplayName("Lock rotation")] public bool FixedRotation { get => o.FixedRotation; set => o.FixedRotation = value; }
    [Category("Collisions"), DisplayName("Collisions enabled")] public bool Collisions { get => o.Collisions; set => o.Collisions = value; }
    [Category("Collisions"), DisplayName("NoClip (through walls, no gravity)")] public bool Noclip { get => o.Noclip; set => o.Noclip = value; }
    [Category("Shadows"), DisplayName("Casts shadow")] public bool Solid { get => o.Solid; set => o.Solid = value; }
}
public class MultiEd : UITypeEditor
{
    public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext c) => UITypeEditorEditStyle.Modal;
    public override object EditValue(ITypeDescriptorContext c, IServiceProvider sp, object v)
    {
        using var f = new Form { Text = "Module parameters — one per line: name=value", Width = 460, Height = 340, StartPosition = FormStartPosition.CenterParent, BackColor = T.Bg, ForeColor = T.Text };
        var tb = new TextBox { Multiline = true, Dock = DockStyle.Fill, Text = ((string)v ?? "").Replace("\n", "\r\n"), BackColor = T.Panel2, ForeColor = T.Text, Font = new Font("Consolas", 11), AcceptsReturn = true };
        var ok = new RBtn("OK", true) { Dock = DockStyle.Bottom, Height = 40, DialogResult = DialogResult.OK }; f.Controls.Add(tb); f.Controls.Add(ok); f.AcceptButton = null;
        return f.ShowDialog() == DialogResult.OK ? tb.Text.Replace("\r", "") : v;
    }
}
public class ModProps   // settings of one module instance
{
    Mod m; public ModProps(Mod m) { this.m = m; }
    [Category("Module"), DisplayName("Title")] public string Name { get => m.Name; set => m.Name = value; }
    [Category("Module"), DisplayName("Parameters of this instance (in code: param(\"name\", default))"), Editor(typeof(MultiEd), typeof(UITypeEditor))] public string Params { get => m.Params; set => m.Params = value; }
    [Category("Module"), DisplayName("Status")] public string State => m.Error ?? "no errors";
}
public class Snap { public List<Mod> M; public List<Lnk> L; }
public class TexEd : UITypeEditor
{
    public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext c) => UITypeEditorEditStyle.Modal;
    public override object EditValue(ITypeDescriptorContext c, IServiceProvider s, object v)
    {
        using var d = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif" };
        if (d.ShowDialog() != DialogResult.OK) return v;
        var dest = Path.Combine(U.CurDir, "Textures"); Directory.CreateDirectory(dest);
        var n = Path.GetFileName(d.FileName); File.Copy(d.FileName, Path.Combine(dest, n), true); return "Textures/" + n;
    }
}
// Hides unneeded properties (for example, a camera has no color or texture)
// Property wrapper: names and categories are translated every time the grid asks for them (so a language switch just works)
public class LProp : PropertyDescriptor
{
    readonly PropertyDescriptor b;
    public LProp(PropertyDescriptor b) : base(b) { this.b = b; }
    public override string DisplayName => Loc.T(b.DisplayName);
    public override string Category => Loc.T(b.Category);
    public override string Description => Loc.T(b.Description);
    public override Type ComponentType => b.ComponentType;
    public override bool IsReadOnly => b.IsReadOnly;
    public override Type PropertyType => b.PropertyType;
    public override TypeConverter Converter => b.Converter;
    public override bool CanResetValue(object c) => b.CanResetValue(c);
    public override object GetValue(object c) => b.GetValue(c);
    public override void ResetValue(object c) => b.ResetValue(c);
    public override void SetValue(object c, object v) => b.SetValue(c, v);
    public override bool ShouldSerializeValue(object c) => b.ShouldSerializeValue(c);
    public override object GetEditor(Type t) => b.GetEditor(t);
}
public class LExpand : ExpandableObjectConverter   // nested settings (Fog, Physics World) get translated names too
{
    public override PropertyDescriptorCollection GetProperties(ITypeDescriptorContext c, object v, Attribute[] a)
    {
        var b = base.GetProperties(c, v, a); if (b == null) return null;
        return new PropertyDescriptorCollection(b.Cast<PropertyDescriptor>().Select(x => (PropertyDescriptor)new LProp(x)).ToArray());
    }
}
public class Filt : ICustomTypeDescriptor
{
    public object Target; HashSet<string> hide;
    public Filt(object t, params string[] h) { Target = t; hide = new(h); }
    public AttributeCollection GetAttributes() => TypeDescriptor.GetAttributes(Target, true);
    public string GetClassName() => TypeDescriptor.GetClassName(Target, true);
    public string GetComponentName() => TypeDescriptor.GetComponentName(Target, true);
    public TypeConverter GetConverter() => TypeDescriptor.GetConverter(Target, true);
    public EventDescriptor GetDefaultEvent() => TypeDescriptor.GetDefaultEvent(Target, true);
    public PropertyDescriptor GetDefaultProperty() => TypeDescriptor.GetDefaultProperty(Target, true);
    public object GetEditor(Type t) => TypeDescriptor.GetEditor(Target, t, true);
    public EventDescriptorCollection GetEvents(Attribute[] a) => TypeDescriptor.GetEvents(Target, a, true);
    public EventDescriptorCollection GetEvents() => TypeDescriptor.GetEvents(Target, true);
    public PropertyDescriptorCollection GetProperties(Attribute[] a) => new(TypeDescriptor.GetProperties(Target, a, true).Cast<PropertyDescriptor>().Where(x => !hide.Contains(x.Name)).Select(x => (PropertyDescriptor)new LProp(x)).ToArray());
    public PropertyDescriptorCollection GetProperties() => GetProperties(null);
    public object GetPropertyOwner(PropertyDescriptor pd) => Target;
}

// ═════════ FRAGMENTS: every fragment = one line of code, works in both directions ═════════
public record Fr(string Id, string Cat, string Title, string Tpl, string[] K, string[] D, string Icon);
public static class Frg
{
    static string[] A(params string[] s) => s;
    public static readonly Fr[] All =
    {
        new("upd", "Events", "Every frame", "def update(dt):", A(), A(), "loop.png"),
        new("on", "Events", "On message \"{0}\"", "on \"{0}\":", A("msg"), A(""), "wait.png"),
        new("a_tap", "Android (Beta)", "If the screen is tapped", "if tap():", A(), A(), "if.png"),
        new("a_swipe", "Android (Beta)", "If swipe {0}", "if swipe() == \"{0}\":", A("dir"), A("left"), "if.png"),
        new("a_btn", "Android (Beta)", "If on-screen button {0} is held", "if button(\"{0}\"):", A("abtn"), A("A"), "if.png"),
        new("a_sx", "Android (Beta)", "Variable \"{0}\" = stick X (-1 … 1)", "{0} = stick_x()", A("text"), A("sx"), "prop.png"),
        new("a_sy", "Android (Beta)", "Variable \"{0}\" = stick Y (-1 … 1)", "{0} = stick_y()", A("text"), A("sy"), "prop.png"),
        new("key", "Events", "If key {0} is held", "if key(\"{0}\"):", A("key"), A("Space"), "if.png"),
        new("pressed", "Events", "If key {0} was pressed", "if pressed(\"{0}\"):", A("key"), A("Space"), "if.png"),
        new("touch", "Events", "If touching \"{0}\"", "if touching(\"{0}\"):", A("obj"), A(""), "if.png"),
        new("ground", "Events", "If standing on ground", "if on_ground():", A(), A(), "if.png"),
        new("timer", "Events", "Every {0} sec.", "if timer({0}, \"{1}\"):", A("num", "id"), A("1", ""), "loop.png"),
        new("else", "Events", "Else", "else:", A(), A(), "if.png"),
        new("mk", "Movement", "Move with arrows · speed {0}", "move_keys({0})", A("num"), A("250"), "move.png"),
        new("walk", "Movement", "Walk left/right · speed {0}", "walk({0})", A("num"), A("250"), "move.png"),
        new("jump", "Movement", "Jump · force {0}", "jump({0})", A("num"), A("620"), "move.png"),
        new("move", "Movement", "Shift by x {0} y {1}", "move({0}, {1})", A("num", "num"), A("1", "0"), "move.png"),
        new("follow", "Movement", "Follow \"{0}\" · speed {1}", "follow(\"{0}\", {1})", A("obj", "num"), A("", "120"), "move.png"),
        new("cam_follow", "Camera", "Camera follows \"{0}\"", "set(\"follow\", \"{0}\")", A("obj"), A(""), "camera.png"),
        new("cam_zoom", "Camera", "Camera: zoom {0}", "set(\"zoom\", {0})", A("num"), A("1.5"), "camera.png"),
        new("snd", "Sound", "Play sound \"{0}\"", "play_sound(\"{0}\")", A("sound"), A(""), "send.png"),
        new("sndloop", "Sound", "Play sound \"{0}\" on loop", "play_sound(\"{0}\", True)", A("sound"), A(""), "send.png"),
        new("sndstop", "Sound", "Stop sound", "stop_sound()", A(), A(), "stop.png"),
        new("sp_play", "Sound Point", "Start point sound", "play_sound()", A(), A(), "send.png"),
        new("sp_stop", "Sound Point", "Stop point sound", "stop_sound()", A(), A(), "stop.png"),
        new("sp_vol", "Sound Point", "Point volume {0}", "set(\"volume\", {0})", A("num"), A("1"), "prop.png"),
        new("sp_rad", "Sound Point", "Hearing radius {0}", "set(\"radius\", {0})", A("num"), A("900"), "prop.png"),
        new("sp_echo", "Sound Point", "Echo: {0}", "set(\"echo\", {0})", A("bool"), A("True"), "prop.png"),
        new("sp_file", "Sound Point", "Change sound to \"{0}\"", "set(\"sound\", \"{0}\")", A("sound"), A(""), "send.png"),
        new("gmode", "World", "World gravity: {0}", "gravity_mode(\"{0}\")", A("gmode"), A("Normal"), "move.png"),
        new("fogd", "World", "Fog: density {0}", "fog({0})", A("num"), A("0.5"), "light.png"),
        new("fogc", "World", "Fog color {0}", "fog_color(\"{0}\")", A("text"), A("#9AA5B1"), "light.png"),
        new("spin", "Physics", "Spin at speed {0}", "spin({0})", A("num"), A("3"), "move.png"),
        new("noclip", "Physics", "NoClip: {0}", "set(\"noclip\", {0})", A("bool"), A("True"), "move.png"),
        new("collis", "Physics", "Collisions: {0}", "set(\"collisions\", {0})", A("bool"), A("True"), "move.png"),
        new("grav", "Physics", "Object gravity {0}", "set(\"gravity\", {0})", A("num"), A("1"), "move.png"),
        new("body", "Physics", "Body type: {0}", "set(\"body\", \"{0}\")", A("body"), A("Dynamic"), "move.png"),
        new("vel", "Physics", "Velocity x {0} y {1}", "set_velocity({0}, {1})", A("num", "num"), A("0", "0"), "move.png"),
        new("imp", "Physics", "Impulse x {0} y {1}", "add_impulse({0}, {1})", A("num", "num"), A("0", "-400"), "move.png"),
        new("tp", "Movement", "Teleport to X {0} Y {1}", "teleport({0}, {1})", A("num", "num"), A("0", "0"), "move.png"),
        new("hide", "Appearance", "Hide", "hide()", A(), A(), "spawn.png"),
        new("showf", "Appearance", "Show", "show()", A(), A(), "spawn.png"),
        new("stopall", "Modules", "Stop everything", "stop_all()", A(), A(), "stop.png"),
        new("stopmod", "Modules", "Stop module \"{0}\"", "stop_module(\"{0}\")", A("module"), A(""), "stop.png"),
        new("startmod", "Modules", "Start module \"{0}\"", "start_module(\"{0}\")", A("module"), A(""), "next.png"),
        new("inlight", "Events", "If object \"{0}\" is in light", "if in_light(\"{0}\"):", A("obj"), A(""), "if.png"),
        new("inlight_me", "Events", "If I am in light", "if in_light():", A(), A(), "if.png"),
        new("set", "Properties", "Set property \"{0}\" = {1}", "set(\"{0}\", {1})", A("prop", "raw"), A("color", "\"#FF0000\""), "prop.png"),
        new("send", "Messages", "Send message \"{0}\"", "send(\"{0}\")", A("msg"), A(""), "send.png"),
        new("clone", "Objects", "Clone \"{0}\" at ({1}, {2})", "clone(\"{0}\", {1}, {2})", A("obj", "num", "num"), A("", "0", "0"), "spawn.png"),
        new("spawn", "Objects", "Create {0} at ({1}, {2})", "spawn(\"{0}\", {1}, {2})", A("kind", "num", "num"), A("Square", "0", "0"), "spawn.png"),
        new("dself", "Objects", "Delete self", "destroy_self()", A(), A(), "del.png"),
        new("dobj", "Objects", "Delete object \"{0}\"", "destroy(\"{0}\")", A("obj"), A(""), "del.png"),
        new("burst", "Effects", "Emit particles \"{0}\" · {1} pcs", "burst(\"{0}\", {1})", A("obj", "num"), A("", "30"), "spawn.png"),
        new("filter", "Effects", "Color filter {0}", "filter(\"{0}\")", A("filter"), A("Sepia"), "light.png"),
        new("next", "Modules", "Transfer to module \"{0}\"", "Transfer.Module(\"{0}\")", A("text"), A("Module 2"), "next.png"),
        new("amb", "Systems", "Scene darkness {0} (0–1)", "ambient({0})", A("num"), A("0.4"), "light.png"),
        new("print", "Debug", "Print to console \"{0}\"", "print(\"{0}\")", A("text"), A("Hello"), "print.png"),
        new("repeat", "Events", "Repeat {0} times", "for i in range({0}):", A("num"), A("5"), "loop.png"),
        new("while", "Events", "While {0}", "while {0}:", A("raw"), A("True"), "loop.png"),
        new("ifv", "Events", "If {0}", "if {0}:", A("raw"), A("True"), "if.png"),
        new("ach_give", "PWE Achievements", "Give PWE achievement \"{0}\"", "give_achievement(\"{0}\")", A("ach"), A(""), "prop.png"),
        new("ach_remove", "PWE Achievements", "Remove PWE achievement \"{0}\"", "remove_achievement(\"{0}\")", A("ach"), A(""), "prop.png"),
        new("ach_list", "PWE Achievements", "PWE player achievement → variable \"{0}\"", "{0} = player_achievements()", A("text"), A("earned"), "prop.png"),
        new("rnd", "Variables", "\"{0}\" = random from {1} to {2}", "{0} = random({1}, {2})", A("text", "num", "num"), A("x", "0", "10"), "prop.png"),
        new("inc", "Variables", "Add {1} to \"{0}\"", "{0} += {1}", A("text", "raw"), A("x", "1"), "prop.png"),
        new("var", "Variables", "Variable \"{0}\" = {1}", "{0} = {1}", A("text", "raw"), A("x", "0"), "prop.png"),
        // ── beta 6: System Parameters ──
        new("win", "System Parameters", "Create window \"{0}\" size X {1} Y {2}", "window(\"{0}\", {1}, {2})", A("title", "num", "num"), A("My Game", "1280", "720"), "prop.png"),
        new("win_icon", "System Parameters", "Set window icon \"{0}\"", "window_icon(\"{0}\")", A("asset"), A("PWE.ICO"), "prop.png"),
    };
    public static readonly string[] KeyList = { "Space", "Left", "Right", "Up", "Down", "A", "D", "W", "S", "E", "Q", "F", "R", "Enter", "Escape", "ShiftKey", "ControlKey", "LButton" };
    public static readonly string[] Props = { "x", "y", "w", "h", "color", "texture", "tag", "body", "gravity", "solid", "radius", "intensity", "shadows", "zoom", "follow", "smooth" };
    public static readonly string[] KindList = { "Square", "Circle", "Light" };
    static readonly Dictionary<string, Regex> Rx = new();
    static Regex R(Fr f)
    {
        if (Rx.TryGetValue(f.Id, out var r)) return r;
        var s = Regex.Replace(Regex.Escape(f.Tpl), @"\\\{\d\}", "(.*?)"); return Rx[f.Id] = new Regex("^" + s + "$");
    }
    public static (Fr f, string[] a)? Parse(string line)
    {
        var t = line.Trim();
        foreach (var f in All)
        {
            var m = R(f).Match(t); if (!m.Success) continue;
            var a = new string[f.K.Length]; for (int i = 0; i < a.Length; i++) a[i] = m.Groups[i + 1].Value; return (f, a);
        }
        return null;
    }
    public static string Make(Fr f, string[] a) => string.Format(f.Tpl, a.Cast<object>().ToArray());
    public static string Describe(string line)
    {
        var pr = Parse(line); if (pr == null) return line.Trim();
        var (f, a) = pr.Value; return Regex.Replace(f.Title, @"\{(\d)\}", m => a[int.Parse(m.Groups[1].Value)]);
    }
    public static IEnumerable<Mod> AllMods(Proj p) => p.Scene.SelectMany(o => o.G.Mods).Concat(p.Systems.Mods);
    public static IEnumerable<string> SoundFiles()
    {
        try { var d = Path.Combine(U.CurDir, "Sounds"); return Directory.Exists(d) ? Directory.GetFiles(d).Where(f => new[] { ".wav", ".mp3", ".ogg", ".aiff", ".wma" }.Contains(Path.GetExtension(f).ToLower())).Select(f => Path.GetFileName(f)).ToList() : new List<string>(); }
        catch { return new List<string>(); }
    }
    /// <summary>images / icons from the project's Assets folder (for window_icon and achievements)</summary>
    public static IEnumerable<string> AssetFiles()
    {
        try { var d = Path.Combine(U.CurDir, "Assets"); return Directory.Exists(d) ? Directory.GetFiles(d).Where(f => new[] { ".ico", ".png", ".bmp", ".jpg", ".jpeg" }.Contains(Path.GetExtension(f).ToLower())).Select(f => Path.GetFileName(f)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList() : new List<string>(); }
        catch { return new List<string>(); }
    }
    public static bool Opens(Fr f) => f.Tpl.EndsWith(":");
    public static string DefaultObj(Proj p, SObj owner) => p.Scene.Where(o => o != owner && o is not CamObj).Select(o => o.Name).FirstOrDefault() ?? "";
    public static string DefaultMsg(Proj p) => Messages(p).FirstOrDefault() ?? "";
    public static List<string> ModuleNames(Proj p, SObj owner) => (owner != null ? owner.G.Mods : p.Systems.Mods).Select(m => m.Name).ToList();
    public static List<string> Messages(Proj p)   // all messages declared in the project
    {
        var l = new List<string>();
        foreach (var m in AllMods(p))
        {
            foreach (Match x in Regex.Matches(m.Script ?? "", "send\\(\"([^\"]*)\"\\)")) l.Add(x.Groups[1].Value);
            foreach (Match x in Regex.Matches(m.Script ?? "", "^\\s*on\\s+\"([^\"]*)\"\\s*:", RegexOptions.Multiline)) l.Add(x.Groups[1].Value);
        }
        l.AddRange(p.Console.Commands.Select(c => c.Message)); return l.Where(x => x != "").Distinct().ToList();
    }
    public static List<string> Names(Proj p) => p.Scene.Select(o => o.Name).Concat(p.Scene.Select(o => o.Tag)).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();
}

public static class U
{
    public static readonly JsonSerializerOptions Opt = new() { IncludeFields = true, WriteIndented = true };
    public static string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PrimeWaveProjects");
    public static string CurDir = "";
    static string RF => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PrimeWave", "recents.txt");
    public static string Asset(string rel) => Path.Combine(AppContext.BaseDirectory, "assets", rel);
    public static List<string> Recents() { try { return File.ReadAllLines(RF).Where(d => File.Exists(Path.Combine(d, "project.json"))).ToList(); } catch { return new(); } }
    public static void AddRecent(string d) { var l = Recents(); l.Remove(d); l.Insert(0, d); Directory.CreateDirectory(Path.GetDirectoryName(RF)); File.WriteAllLines(RF, l.Take(20)); }
    public static void RemoveRecent(string d) { var l = Recents(); l.Remove(d); try { File.WriteAllLines(RF, l); } catch { } }
    public static void ReplaceRecent(string a, string b) { var l = Recents(); int i = l.IndexOf(a); if (i >= 0) l[i] = b; else l.Insert(0, b); try { File.WriteAllLines(RF, l); } catch { } }
    public static string Ask(string title, string def)
    {
        var f = new Form { Text = title, Width = 340, Height = 130, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, BackColor = T.Bg, ForeColor = T.Text };
        var tb = new TextBox { Text = def, Dock = DockStyle.Top, BackColor = T.Panel2, ForeColor = T.Text, BorderStyle = BorderStyle.FixedSingle };
        var ok = new RBtn("OK", true) { DialogResult = DialogResult.OK, Dock = DockStyle.Bottom, Height = 36 };
        f.Controls.Add(ok); f.Controls.Add(tb); f.AcceptButton = ok; Loc.Apply(f);
        return f.ShowDialog() == DialogResult.OK && tb.Text.Trim() != "" ? tb.Text.Trim() : null;
    }
    // the object helpers are in Core (ObjOps); these wrappers keep the old call sites working
    public const string PlayerScript = ObjOps.PlayerScript, BoxScript = ObjOps.BoxScript;
    public static List<SObj> CloneGroup(List<SObj> all, SObj root, float dx, float dy, bool keepPrefab, bool keepParent) => ObjOps.CloneGroup(all, root, dx, dy, keepPrefab, keepParent);
    public static string NormKind(string k) => ObjOps.NormKind(k);
    public static string KindName(string k) => ObjOps.KindName(k);
    public static SObj MakeObj(string kind, float x, float y, IEnumerable<SObj> ex) => ObjOps.MakeObj(kind, x, y, ex);
    public const string TopDownScript = "# Player controls (top-down)\ndef update(dt):\n    move_keys(300)\n    if pressed(\"E\"):\n        send(\"hit\")\non \"Noclip\":\n    set(\"noclip\", not get(\"noclip\"))\n";
    public static void ApplyTemplate(Proj p, string t)   // project templates: Platformer / TopDown / Empty
    {
        p.Template = t; var cam = new CamObj { Name = "Camera", Kind = "Камера", X = 640, Y = 360 }; p.Scene.Add(cam);
        if (t == "Platformer") { p.Scene.Add(MakeObj("Земля", 640, 560, p.Scene)); var pl = MakeObj("Игрок", 640, 300, p.Scene); p.Scene.Add(pl); cam.Follow = pl.Name; }
        else if (t == "TopDown")
        {
            p.World.Mode = GravityMode.ZeroGravity; var pl = MakeObj("Игрок", 640, 360, p.Scene); pl.G.Mods[0].Script = TopDownScript; p.Scene.Add(pl); cam.Follow = pl.Name;
            foreach (var (x, y, w, h) in new[] { (640f, 120f, 900f, 30f), (640f, 600f, 900f, 30f), (190f, 360f, 30f, 480f), (1090f, 360f, 30f, 480f) }) { var g = MakeObj("Земля", x, y, p.Scene); g.W = w; g.H = h; g.Name = "Wall" + p.Scene.Count; p.Scene.Add(g); }
        }
    }
    public const string Template = "# Prime Wave Script\n# Code outside functions runs once when the module starts.\n# Every frame:   def update(dt):\n# Message:       on \"hit\":\n# Hint: open the \"Fragments\" tab.\n";
    public const string Help = "PRIME WAVE SCRIPT\n\nVariables, if/elif/else, while, for i in range(n), def, return, break, continue\n\ndef update(dt):     every frame (the module becomes looping)\non \"name\":         when the message send(\"name\") arrives\n\nModules belong to objects: inside a module \"self\" is your object.\nFunctions can be called without a name (about yourself) or with an object name:\n  move(dx, dy)   move(\"Name\", dx, dy)\n  set(\"x\", 5)    set(\"Name\", \"x\", 5)\n  get(\"x\")       get(\"Name\", \"x\")\n\nMovement: move_keys(v)  walk(v)  jump(force)  on_ground()  follow(\"target\", v)\nInput:    key(\"A\")  pressed(\"Space\")  mouse_x()  mouse_y()\nObjects:  spawn(\"Square\", x, y)  clone(\"Name\", x, y)  destroy(\"Name\")  destroy_self()\n          touching(\"name or tag\")  collide(\"A\",\"B\")  objects(\"tag\")  count(\"tag\")\nMessages: send(\"msg\")   next()   timer(sec, \"id\")\nEffects:  burst(\"Particles\", n)  filter(\"Sepia\")  bloom(0..2)  ambient(0..1)\nConsole:  a console command sends a message to the modules; set the commands up in the project → Console\nLook:     hide()  show()  teleport(x, y)   Physics: set_velocity(vx, vy)  add_impulse(ix, iy)  set(\"noclip\", True)\nModules:  stop_module(\"name\")  start_module(\"name\")  stop_all()   Light: in_light()  in_light(\"Name\")\nSystem:   time()  print(...)  quit_game()\nMath:     abs sqrt sin cos min max round int random";
}
static class Program
{
    [STAThread]
    static void Main()
    {
        PlatformServices.Init();   // translation, keys, sound and property-grid bindings for the platform-independent Core
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (s, e) => Crash.Report(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (s, e) => Crash.Report(e.ExceptionObject as Exception ?? new Exception("Unknown error"));
        T.Load(); Loc.Load(); Theme.Init(); ToolStripManager.Renderer = new DarkRenderer();
        var g = Path.Combine(AppContext.BaseDirectory, "game.json");
        if (File.Exists(g)) { Application.Run(new PlayerForm(g)); return; }
        StartSplash sp = null; try { sp = new StartSplash(); sp.Show(); sp.Refresh(); } catch { sp = null; }   // Start_Splash.png when the program starts
        FileAssoc.Register();   // .pws / .pweext show the app icon in Explorer
        var launcher = new Launcher();
        launcher.Shown += (s, e) => { try { sp?.Hold(1500); sp?.FadeOut(); } catch { } };
        Application.Run(launcher);
    }
}

// ═════════ LAUNCHER ═════════
public class DBPanel : Panel { public DBPanel() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true); } }
public class DBList : ListBox { public DBList() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true); } }
public class Launcher : Form
{
    PList list = new(); List<string> paths = new(); readonly Dictionary<string, Image> covers = new();
    static string San(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Trim(); }
    public Launcher()
    {
        Text = "Prime Wave Engine"; Size = new Size(920, 740); StartPosition = FormStartPosition.CenterScreen; BackColor = T.Bg; ForeColor = T.Text; Font = T.Ui(10); DoubleBuffered = true; ResizeRedraw = true;
        KeyPreview = true; KeyDown += (s, e) => { if (e.Control && e.Shift && e.KeyCode == Keys.F12) { using var df = new DebugForm(() => { var fs = Application.OpenForms.Cast<Form>().ToArray(); Theme.Set(Dbg.Light, fs); UiBounds.Set(Dbg.Bounds, fs); }); df.ShowDialog(this); e.Handled = true; } };
        var logo = new PictureBox { Dock = DockStyle.Top, Height = 180, SizeMode = PictureBoxSizeMode.Zoom, BackColor = T.Bg };
        try { logo.Image = Image.FromFile(U.Asset("logo.png")); } catch { }
        var row = new DBPanel { Dock = DockStyle.Top, Height = 88, Padding = new Padding(40, 16, 40, 16) };
        var create = new RBtn("Create New Project", true) { Dock = DockStyle.Fill, Font = T.Ui(14, FontStyle.Bold) };
        var open = new RBtn("Open Folder") { Dock = DockStyle.Right, Width = 200 }; var gear = new RBtn("⚙") { Dock = DockStyle.Right, Width = 52, Font = T.Ui(16) };
        row.Controls.Add(create); row.Controls.Add(new DBPanel { Dock = DockStyle.Right, Width = 14 }); row.Controls.Add(open); row.Controls.Add(new DBPanel { Dock = DockStyle.Right, Width = 14 }); row.Controls.Add(gear);
        var lbl = new Label { Text = "Recent Projects", Dock = DockStyle.Top, Height = 44, Font = T.Ui(12, FontStyle.Bold), Padding = new Padding(40, 14, 0, 0) };
        list.Dock = DockStyle.Fill; list.Cover = Cover;
        var wrap = new DBPanel { Dock = DockStyle.Fill, Padding = new Padding(40, 0, 40, 36) }; wrap.Controls.Add(list);
        Controls.Add(wrap); Controls.Add(lbl); Controls.Add(row); Controls.Add(logo); Reload();
        create.Click += (s, e) =>
        {
            using var d = new NewProjectForm(); if (d.ShowDialog(this) != DialogResult.OK) return;
            var dir = Path.Combine(U.Root, d.PName); Directory.CreateDirectory(dir); DefaultAssets.Ensure(dir); var p = new Proj { Name = d.PName, AppVersion = Ver.FormatVersion }; U.ApplyTemplate(p, d.Template);
            File.WriteAllText(Path.Combine(dir, "project.json"), JsonSerializer.Serialize(p, U.Opt)); OpenProject(dir);
        };
        open.Click += (s, e) =>
        {
            using var f = new FolderBrowserDialog(); if (f.ShowDialog() != DialogResult.OK) return;
            if (!File.Exists(Path.Combine(f.SelectedPath, "project.json"))) { MessageBox.Show(Loc.T("This folder has no project.json")); return; }
            OpenProject(f.SelectedPath);
        };
        gear.Click += (s, e) => { using var f = new SettingsForm(true); f.ShowDialog(this); Loc.Apply(this); Reload(); };
        list.ItemOpen += i => OpenProject(paths[i]);
        list.ItemMenu += (i, pt) =>
        {
            var dir = paths[i]; var m = new LMenu();
            m.Items.Add("Rename project", null, (a, b) => RenameProject(dir)); m.Items.Add("Remove from list", null, (a, b) => { U.RemoveRecent(dir); Reload(); });
            m.Items.Add("Delete project from disk…", null, (a, b) =>
            {
                if (MessageBox.Show(Loc.F("Delete project folder \"{0}\" with all its files?", Path.GetFileName(dir)), "Prime Wave Engine", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                try { Directory.Delete(dir, true); } catch (Exception ex) { MessageBox.Show(ex.Message); } U.RemoveRecent(dir); Reload();
            });
            m.Show(list, pt);
        };
        list.ItemDelete += i => { U.RemoveRecent(paths[i]); Reload(); };
        Loc.Apply(this);
    }
    Image Cover(string dir)
    {
        if (covers.TryGetValue(dir, out var c)) return c; var f = Path.Combine(dir, "cover.png"); Image im = null;
        try { if (File.Exists(f)) { using var fs = File.OpenRead(f); using var raw = Image.FromStream(fs); im = new Bitmap(raw); } } catch { }
        covers[dir] = im; return im;
    }
    void Reload() { foreach (var v in covers.Values) v?.Dispose(); covers.Clear(); paths = U.Recents(); list.SetItems(paths); }
    void RenameProject(string dir)
    {
        var n = U.Ask(Loc.T("Rename project"), Path.GetFileName(dir)); if (n == null) return; n = San(n); if (n == "") return;
        var nd = Path.Combine(Path.GetDirectoryName(dir), n); if (string.Equals(nd, dir, StringComparison.OrdinalIgnoreCase)) return; if (Directory.Exists(nd)) { MessageBox.Show(Loc.T("A folder with this name already exists.")); return; }
        try
        {
            Directory.Move(dir, nd); var pf = Path.Combine(nd, "project.json"); var pr = JsonSerializer.Deserialize<Proj>(File.ReadAllText(pf), U.Opt); pr.Name = n; File.WriteAllText(pf, JsonSerializer.Serialize(pr, U.Opt)); U.ReplaceRecent(dir, nd);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
        Reload();
    }
    void OpenProject(string dir)
    {
        if (!VerInfo.Confirm(this, dir)) return; U.AddRecent(dir); Hide();
        EditorForm ed = null;
        try { ed = new EditorForm(dir); ed.ShowDialog(); }
        catch (Exception ex) { Crash.Report(ex); }
        finally { try { ed?.Dispose(); } catch { } Show(); Reload(); }
    }
}
public class NewProjectForm : Form
{
    public string PName => tb.Text.Trim();
    public string Template { get; private set; } = "Empty";      // empty scene is the default
    public string Dimension { get; private set; } = "2D";        // 3D does not work yet
    TextBox tb = new() { Dock = DockStyle.Top, Font = T.Ui(12), BackColor = T.Panel2, ForeColor = T.Text, BorderStyle = BorderStyle.FixedSingle };
    RBtn tplBtn, dimBtn;
    static readonly (string key, string label)[] Tpls = { ("Empty", "Empty scene"), ("Platformer", "Platformer"), ("TopDown", "TopDown") };
    public NewProjectForm()
    {
        Text = "New Project"; Size = new Size(420, 340); StartPosition = FormStartPosition.CenterParent; BackColor = T.Bg; ForeColor = T.Text; FormBorderStyle = FormBorderStyle.FixedDialog; Font = T.Ui(11); MaximizeBox = false; MinimizeBox = false;
        var next = new RBtn("Next", true) { Dock = DockStyle.Bottom, Height = 46 };
        next.Click += (s, e) => { if (PName == "" || PName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) { MessageBox.Show(Loc.T("Enter a valid name")); return; } DialogResult = DialogResult.OK; };
        tplBtn = new RBtn("") { Dock = DockStyle.Top, Height = 40, TextLeft = true, Font = T.Ui(10.5f) }; dimBtn = new RBtn("") { Dock = DockStyle.Top, Height = 40, TextLeft = true, Font = T.Ui(10.5f) };
        tplBtn.Click += (s, e) =>   // button that expands into a list of templates
        {
            var m = new LMenu(); foreach (var t in Tpls) { var k = t.key; m.Items.Add(t.label, null, (a, b) => { Template = k; ShowTexts(); }); }
            m.Show(tplBtn, new Point(0, tplBtn.Height));
        };
        dimBtn.Click += (s, e) =>   // the same kind of list, separate from templates
        {
            var m = new LMenu(); m.Items.Add("2D", null, (a, b) => { Dimension = "2D"; ShowTexts(); }); m.Items.Add(new ToolStripMenuItem("3D (soon)") { Enabled = false });
            m.Show(dimBtn, new Point(0, dimBtn.Height));
        };
        Controls.Add(next);
        Controls.Add(dimBtn); Controls.Add(new Label { Text = "Dimension", Dock = DockStyle.Top, Height = 34, Padding = new Padding(0, 10, 0, 0) });
        Controls.Add(tplBtn); Controls.Add(new Label { Text = "Template", Dock = DockStyle.Top, Height = 34, Padding = new Padding(0, 10, 0, 0) });
        Controls.Add(tb); Controls.Add(new Label { Text = "Project name", Dock = DockStyle.Top, Height = 28 });
        Loc.Apply(this); ShowTexts();
    }
    void ShowTexts() { tplBtn.Text = Loc.T(Tpls.First(t => t.key == Template).label) + "   ▾"; dimBtn.Text = Dimension + "   ▾"; }
}

// ═════════ EDITOR ═════════
public record CompRef(SObj O, string Kind);
public record ModRef(SObj O, Mod M);
public class EditorForm : Form
{
    Proj p; string dir; ModuleCanvas cv; SceneView sv; TreeView tree = new(); PropertyGrid grid = new(); LogView console; GameWindow win; bool busy, syncing, gridDirty; int logN; AchPane achPane; AndroidPane androidPane; PropertyGrid sysGrid = new(); Panel sysPane = new() { Dock = DockStyle.Fill, Visible = false, BackColor = T.Bg }; Label sysHead = new();
    TreeNode sceneNode, dropHot, filesNode; SysProps sys; SObj cur; Panel content = new() { Dock = DockStyle.Fill }, scenePane = new(), tp = new() { BackColor = T.Bg };
    string lastMode, lastSnap; Stack<string> undoS = new(), redoS = new(); HashSet<SObj> expanded = new(); List<ToolStripMenuItem> alwaysItems = new();
    Label status = new() { Dock = DockStyle.Fill, ForeColor = T.Dim, Text = "  Ready", BackColor = T.Bg, TextAlign = ContentAlignment.MiddleLeft };
    Panel statusBar = new() { Dock = DockStyle.Bottom, Height = 26, BackColor = T.Bg }; Label verLabel = new() { Dock = DockStyle.Right, Width = 130, Text = Ver.Label, ForeColor = T.Dim, BackColor = T.Bg, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 0, 12, 0) };
    System.Windows.Forms.Timer coverTimer = new(); Random crnd = new();
    static object Wrap(SObj o) => o switch
    {
        CamObj => new Filt(o, "W", "H", "Texture", "Color", "Solid", "Body", "Gravity", "Tag", "Prefab", "Rotation", "Visible", "Rounding", "Parent", "SoundCond"),
        LightObj => new Filt(o, "W", "H", "Texture", "Solid", "Body", "Gravity", "Rotation", "Rounding", "SoundCond"),
        ParticleObj => new Filt(o, "W", "H", "Texture", "Solid", "Body", "Gravity", "Rounding", "SoundCond"),
        SoundObj => new Filt(o, "W", "H", "Texture", "Color", "Solid", "Body", "Gravity", "Rotation", "Rounding", "Visible", "SoundCond"),
        _ => new Filt(o, "Body", "Gravity")
    };
    static SObj Unwrap(object x) => x is Filt f ? f.Target as SObj : x as SObj;
    public EditorForm(string dir)
    {
        this.dir = dir; U.CurDir = dir; p = JsonSerializer.Deserialize<Proj>(File.ReadAllText(Path.Combine(dir, "project.json")), U.Opt); sys = new SysProps(p);
        if (!p.Scene.Any(o => o is CamObj)) p.Scene.Insert(0, new CamObj { Name = "Camera", Kind = "Камера", X = 640, Y = 360 });
        Text = $"Prime Wave Engine — {p.Name}"; WindowState = FormWindowState.Maximized; BackColor = T.Bg; ForeColor = T.Text; Font = T.Ui(10);
        var gridTimer = new System.Windows.Forms.Timer { Interval = 120 }; gridTimer.Tick += (s, e) => { if (gridDirty) { gridDirty = false; grid.Refresh(); } }; gridTimer.Start(); coverTimer.Tick += (s, e) => { coverTimer.Stop(); if (!TryCover()) { coverTimer.Interval = crnd.Next(20000, 45000); coverTimer.Start(); } };
        cv = new ModuleCanvas { Dock = DockStyle.Fill }; cv.Open += OpenModule; cv.Status += Log; cv.Changed += Commit; cv.UndoReq += Undo; cv.RedoReq += Redo;
        sysGrid.Dock = DockStyle.Fill; T.Grid(sysGrid); sysGrid.PropertyValueChanged += (s, e) => { sv.Invalidate(); Commit(); };
        sysHead = new Label { Dock = DockStyle.Top, Height = 78, ForeColor = T.Text, Font = T.Ui(13, FontStyle.Bold), Padding = new Padding(18, 14, 0, 0) };
        sysPane.Controls.Add(sysGrid); sysPane.Controls.Add(sysHead); cv.Controls.Add(sysPane);
        achPane = new AchPane(p, dir, Commit) { Dock = DockStyle.Fill, Visible = false }; cv.Controls.Add(achPane); androidPane = new AndroidPane(p, dir, Commit) { Dock = DockStyle.Fill, Visible = false }; cv.Controls.Add(androidPane);
        console = new LogView { Height = 150 };
        sv = new SceneView(p, true, dir) { Dock = DockStyle.Fill, Log = Log, ModError = OnModError, LinkFired = OnLinkFired };
        sv.Picked += o => { if (!busy && o != null) SelectObj(o, false); }; sv.Changed += () => gridDirty = true; sv.Committed += Commit;
        // scene mini-bar: ▶ (wider), ▾ (small and tall), ■, ⛶
        var bar = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = T.Bg, Padding = new Padding(0, 4, 0, 0) };
        var barL = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = T.Bg, WrapContents = false };
        var play = new RBtn("▶", true) { Width = 80, Font = T.Ui(13, FontStyle.Bold), Margin = new Padding(0, 0, 1, 0) };
        var drop = new RBtn("▾") { Width = 24, Font = T.Ui(11, FontStyle.Bold), Margin = new Padding(0, 0, 8, 0) };
        var stop = new RBtn("■") { Width = 38, Font = T.Ui(13), Margin = new Padding(0, 0, 8, 0) }; var big = new RBtn("⛶") { Width = 38, Font = T.Ui(13), Dock = DockStyle.Right, Ghost = true, Bare = true };
        var runMenu = MakeRunMenu();
        play.Click += (s, e) => RunDefault(false); drop.Click += (s, e) => runMenu.Show(drop, new Point(0, drop.Height)); stop.Click += (s, e) => { sv.StopPlay(); Log("Stopped"); }; big.Click += (s, e) => ExpandScene();
        Tip(play, "Run"); Tip(drop, "How to run the game"); Tip(stop, "Stop"); Tip(big, "Expand scene");
        barL.Controls.AddRange(new Control[] { play, drop, stop }); bar.Controls.Add(barL); bar.Controls.Add(big);   // ⛶ sits alone on the right
        scenePane.Controls.Add(sv); scenePane.Controls.Add(bar);
        // project (folder) with a "+" icon
        var head = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = T.Bg };
        var plus = new RBtn("+", true) { Ghost = true, Dock = DockStyle.Right, Width = 44, Font = T.Ui(22, FontStyle.Bold) };
        head.Controls.Add(new Label { Text = "Project", Dock = DockStyle.Fill, Font = T.Ui(11, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }); var colBtn = new RBtn("⌃", true) { Ghost = true, Dock = DockStyle.Right, Width = 40, Font = T.Ui(16, FontStyle.Bold) }; colBtn.Click += (s, e) => tree.CollapseAll(); Tip(colBtn, "Collapse all"); head.Controls.Add(colBtn); head.Controls.Add(plus);
        tree.Dock = DockStyle.Fill; tree.BackColor = T.Panel; tree.ForeColor = T.Text; tree.BorderStyle = BorderStyle.None; tree.Font = T.Ui(10.5f); tree.ItemHeight = 28; tree.ShowLines = false; tree.HideSelection = false;
        tree.DrawMode = TreeViewDrawMode.OwnerDrawAll; tree.FullRowSelect = true; tree.ShowPlusMinus = false; tree.ShowLines = false; tree.Indent = 22;
        tree.DrawNode += (s, e) =>   // hierarchy: lines from parent to children and the collapse button
        {
            var n = e.Node; var b = n.Bounds; if (b.Width <= 0 || b.Height <= 0) return; var g = e.Graphics; bool sel = (e.State & TreeNodeStates.Selected) != 0;
            using (var br = new SolidBrush(sel ? T.Panel2 : tree.BackColor)) g.FillRectangle(br, 0, b.Y, tree.ClientSize.Width, b.Height);
            int ind = tree.Indent, ax = b.X + 6, mid = b.Y + b.Height / 2;
            using (var pn = new Pen(Color.FromArgb(120, 110, 110, 130)))
            {
                int lv = n.Level;
                if (lv > 0)
                {
                    int x1 = ax - ind; g.DrawLine(pn, x1, b.Y, x1, n.NextNode != null ? b.Bottom : mid); g.DrawLine(pn, x1, mid, ax - 8, mid);
                    var anc = n.Parent; for (int j = 2; j <= lv; j++) { if (anc != null && anc.NextNode != null) g.DrawLine(pn, ax - j * ind, b.Y, ax - j * ind, b.Bottom); anc = anc?.Parent; }
                }
                if (n.IsExpanded && n.Nodes.Count > 0) g.DrawLine(pn, ax, mid + 8, ax, b.Bottom);
            }
            if (n.Nodes.Count > 0)
            {
                using var fb = new SolidBrush(T.Dim);
                var pts = n.IsExpanded ? new[] { new Point(ax - 4, mid - 2), new Point(ax + 4, mid - 2), new Point(ax, mid + 3) } : new[] { new Point(ax - 3, mid - 4), new Point(ax - 3, mid + 4), new Point(ax + 3, mid) };
                g.FillPolygon(fb, pts);
            }
            if (n == dropHot) { using var dp = new Pen(T.Accent, 2); g.DrawRectangle(dp, 1, b.Y, tree.ClientSize.Width - 3, b.Height - 1); }
            var nic = Icons.ImageOf(n.Text, 16);
            if (nic != null) { g.DrawImage(nic, ax + 12, b.Y + (b.Height - 16) / 2, 16, 16); TextRenderer.DrawText(g, Icons.Strip(n.Text), tree.Font, new Point(ax + 32, b.Y + 4), T.Text); }
            else TextRenderer.DrawText(g, n.Text, tree.Font, new Point(ax + 12, b.Y + 4), T.Text);
            if (n.Tag is string tg && tg == "module") TextRenderer.DrawText(g, "Module", T.Ui(9), new Point(tree.Width - 90, b.Y + 6), T.Dim);
        };
        tree.MouseDown += (s, e) => { var n = tree.GetNodeAt(e.X, e.Y); if (n != null && n.Nodes.Count > 0 && e.Button == MouseButtons.Left && e.X >= n.Bounds.X - 2 && e.X <= n.Bounds.X + 16) { if (n.IsExpanded) n.Collapse(); else n.Expand(); } };
        tp.Controls.Add(tree); tp.Controls.Add(head); T.Grid(grid);
        plus.Click += (s, e) =>
        {
            var m = new LMenu();
            m.Items.Add("💡  Light source", null, (a, b) => AddObj("Свет")); m.Items.Add("⚪  Circle", null, (a, b) => AddObj("Круг")); m.Items.Add("⬜  Square", null, (a, b) => AddObj("Квадрат")); m.Items.Add("✨  Particles", null, (a, b) => AddObj("Частицы")); m.Items.Add("🔊  Sound_Point", null, (a, b) => AddObj("Sound_Point"));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("🏃  Platformer Player", null, (a, b) => AddObj("Игрок")); m.Items.Add("🟫  Ground", null, (a, b) => AddObj("Земля"));
            m.Items.Add(new ToolStripSeparator()); m.Items.Add("🖼  Import file…", null, (a, b) => Import()); m.Items.Add("🔊  Import sound…", null, (a, b) => Import()); m.Show(plus, new Point(0, plus.Height));
        };
        tree.AfterSelect += (s, e) =>
        {
            if (busy) return;
            switch (e.Node.Tag) { case SObj o: SelectObj(o, true); break; case CompRef c: SelectComp(c); break; case ModRef mr: SelectObj(mr.O, true); cv.SelectMod(mr.M); grid.SelectedObject = new Filt(new ModProps(mr.M)); break; case SysProps _: SelectSystems(); break; case ConsoleCfg _: ShowSys(p.Console, "Developer Console"); break; case AchCfg _: ShowAch(); break; case AndroidCfg _: ShowAndroid(); break; case PhysWorld pw: ShowSys(pw, "Physics — physical world"); break; }
        };
        tree.AfterExpand += (s, e) => { if (e.Node.Tag is SObj o) expanded.Add(o); }; tree.AfterCollapse += (s, e) => { if (e.Node.Tag is SObj o) expanded.Remove(o); };
        tree.NodeMouseClick += (s, e) =>
        {
            if (e.Button != MouseButtons.Right || e.Node.Tag is not SObj o) return; tree.SelectedNode = e.Node; var m = new LMenu();
            if (o is not CamObj) m.Items.Add("Duplicate", null, (a, b) => Dup(o)); if (CanDel(o)) m.Items.Add("Delete", null, (a, b) => Del(o));
            if (o is not CamObj)
            {
                var par = new ToolStripMenuItem("Make child of"); par.DropDownItems.Add("(no parent)", null, (a, b) => { o.Parent = ""; RefreshTree(o); Commit(); });
                foreach (var tg in p.Scene.Where(x => x != o && x is not CamObj && !IsKid(x, o)).ToList()) par.DropDownItems.Add(tg.Name, null, (a, b) => { o.Parent = tg.Name; RefreshTree(o); Commit(); });
                m.Items.Add(par);
            }
            m.Show(tree, e.Location);
        };
        tree.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete && tree.SelectedNode?.Tag is SObj o && CanDel(o)) Del(o); };
        grid.PropertyValueChanged += (s, e) => { if (e.ChangedItem?.PropertyDescriptor?.Name == "Name" && cur != null && e.OldValue is string oldName && oldName != cur.Name) foreach (var ch in p.Scene.Where(x => x.Parent == oldName)) ch.Parent = cur.Name; if (cur != null) { RefreshTree(cur); cv.Title = Loc.F("Modules: {0}", cur.Name); cv.Invalidate(); sv.G?.Sync(cur); } sv.Invalidate(); Commit(); };
        // menu
        var ms = new MenuStrip { BackColor = T.Bg, ForeColor = T.Text, Padding = new Padding(8, 4, 0, 4) };
        ToolStripMenuItem M(string t, params ToolStripItem[] it) { var m = new ToolStripMenuItem(t); m.DropDownItems.AddRange(it); return m; }
        ToolStripMenuItem I(string t, string key, Action a) { var m = new ToolStripMenuItem(t) { ShortcutKeyDisplayString = key }; m.Click += (s, e) => a(); return m; }
        var delAll = I("Delete All Modules", "", cv.DeleteAll); var edit = M("Edit", I("Undo", "Ctrl+Z", Undo), I("Redo", "Ctrl+Y", Redo), new ToolStripSeparator(), I("New Module", "", () => cv.NewModule(200, 200)), delAll);
        edit.DropDownOpening += (s, e) => delAll.Text = Loc.F("Delete All Modules ({0})", cv.Mods.Count);
        var fileMenu = M("File", I("Save All", "Ctrl+S", SaveAll), I("Build To Exe…", "", Build), new ToolStripSeparator(), I("Accent Color…", "", PickAccent), I("Close Project", "", Close));
        ms.Items.Add(fileMenu);
        ms.Items.Add(edit);
        var sceneMenu = new ToolStripMenuItem("Scene");
        sceneMenu.DropDownOpening += (s, e) =>
        {
            sceneMenu.DropDownItems.Clear();
            foreach (var nm in SceneNames().ToList()) { var cn = nm; var it = new ToolStripMenuItem(nm) { Checked = nm == p.SceneName }; it.Click += (a, b) => SwitchScene(cn); sceneMenu.DropDownItems.Add(it); }
            sceneMenu.DropDownItems.Add(new ToolStripSeparator());
            sceneMenu.DropDownItems.Add("New Scene…", null, (a, b) => NewScene()); sceneMenu.DropDownItems.Add("Duplicate Scene", null, (a, b) => DuplicateScene());
            sceneMenu.DropDownItems.Add("Rename Scene…", null, (a, b) => RenameScene()); sceneMenu.DropDownItems.Add("Delete Scene", null, (a, b) => DeleteScene()).Enabled = p.Scenes.Count > 0;
            sceneMenu.DropDownItems.Add(new ToolStripSeparator());
            var st = new ToolStripMenuItem("Use As Start Scene") { Checked = p.StartScene == p.SceneName || (string.IsNullOrEmpty(p.StartScene) && p.Scenes.Count == 0) }; st.Click += (a, b) => { p.StartScene = p.SceneName; Log("Start scene: " + p.SceneName); }; sceneMenu.DropDownItems.Add(st);
        };
        ms.Items.Add(sceneMenu);
        ms.Items.Add(M("Run", I("Run", "F5", () => RunDefault(true)), I("Debug run (mini window)", "", RunDebug), I("Full run (window)", "", RunWindow), I("Stop", "", () => sv.StopPlay())));
        ms.Items.Add(M("Help", I("Prime Wave Script", "", () => MessageBox.Show(Loc.T(U.Help), "Prime Wave Script")), I("How to use", "", () => MessageBox.Show(Loc.T("1. Click \"+\" on the right → \"Platformer Player\" and \"Ground\".\n2. Select an object in the list or on the scene — ITS modules appear on the left.\n3. Click a module → write code or build it from \"Fragments\".\n4. ▶ — run. The arrow next to it chooses debug or full run.\n\nScene: wheel — zoom, MMB — pan, RMB — create, Shift while rotating — 15° steps.\nModule field: drag empty space, wheel — zoom.\nIn the game the console opens with the ~ key (commands — Project → Console)."), Loc.T("How to use")))));
        // top bar like in Visual Studio
        var ts = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden, BackColor = T.Panel, ForeColor = T.Text, Padding = new Padding(10, 6, 10, 6), Font = T.Ui(11), RenderMode = ToolStripRenderMode.ManagerRenderMode };
        var runTop = new ToolStripButton("▶  Run") { Font = T.Ui(13, FontStyle.Bold), ForeColor = T.Accent, Padding = new Padding(10, 6, 10, 6), ToolTipText = "Run game", DisplayStyle = ToolStripItemDisplayStyle.Text };
        runTop.Click += (s, e) => RunDefault(true);
        ToolStripButton B(string t, string tp2, Action a) { var b = new ToolStripButton(t) { ToolTipText = tp2, Font = T.Ui(14), Padding = new Padding(8, 5, 8, 5), DisplayStyle = ToolStripItemDisplayStyle.Text }; b.Click += (s, e) => a(); return b; }
        var layoutBtn = new ToolStripDropDownButton("▦  Layout") { Font = T.Ui(11), ToolTipText = "Panel layout" };
        layoutBtn.DropDownItems.Add("Standard  (modules on the left, scene top right)", null, (s, e) => ApplyLayout("Standard")); layoutBtn.DropDownItems.Add("Dynamic  (scene on top, modules bottom left, files bottom right)", null, (s, e) => ApplyLayout("Dynamic"));
        layoutBtn.DropDownOpening += (s, e) =>   // Compact only shows up when it is enabled in the debug menu
        {
            layoutBtn.DropDownItems.Clear();
            layoutBtn.DropDownItems.Add("Standard  (modules on the left, scene top right)", null, (a, b) => ApplyLayout("Standard"));
            layoutBtn.DropDownItems.Add("Dynamic  (scene on top, modules bottom left, files bottom right)", null, (a, b) => ApplyLayout("Dynamic"));
            if (Dbg.Compact) layoutBtn.DropDownItems.Add("Compact  (tabs like a browser, raw)", null, (a, b) => ApplyLayout("Compact"));
            Loc.Apply(ts);
        };
        var setBtn = B("⚙", "Settings", OpenSettings); setBtn.Alignment = ToolStripItemAlignment.Right;
        ts.Items.AddRange(new ToolStripItem[] { runTop, new ToolStripSeparator(), B("↶", "Step back (Ctrl+Z)", Undo), B("↷", "Step forward (Ctrl+Y)", Redo), B("💾", "Save all (Ctrl+S)", SaveAll), new ToolStripSeparator(), layoutBtn, setBtn });
        statusBar.Controls.Add(status); statusBar.Controls.Add(verLabel); Controls.Add(content); Controls.Add(statusBar); Controls.Add(ts); Controls.Add(ms); MainMenuStrip = ms; ApplyLayout("Standard"); SetupDnD();
        KeyPreview = true;
        KeyDown += (s, e) =>
        {
            bool typing = ActiveControl is TextBoxBase || ActiveControl is ComboBox;
            if (e.Control && e.Shift && e.KeyCode == Keys.F12) { OpenDebug(); e.Handled = true; return; }
            if (e.Control && e.KeyCode == Keys.S) SaveAll(); else if (e.KeyCode == Keys.F5) RunDefault(true);
            else if (e.Control && e.KeyCode == Keys.Z && !typing) { Undo(); e.Handled = true; } else if (e.Control && e.KeyCode == Keys.Y && !typing) { Redo(); e.Handled = true; }
        };
        FormClosing += (s, e) =>
        {
            using (var d = new SaveAskForm()) if (d.ShowDialog(this) != DialogResult.Yes) { e.Cancel = true; return; }
            Save(); try { win?.Close(); } catch { }
        };
        foreach (var g in AllGraphs()) cv.Recheck(g);
        RefreshTree(); SelectObj(p.Scene.FirstOrDefault(o => o is not CamObj) ?? p.Scene[0], false); lastSnap = Snap(); Loc.Apply(this);
    }
    // ── run ──
    ContextMenuStrip MakeRunMenu()
    {
        var m = new LMenu(); m.Items.Add("Debug run  (in mini window)", null, (a, b) => RunWith("debug", true)); m.Items.Add("Full run  (separate window)", null, (a, b) => RunWith("full", true));
        m.Items.Add(new ToolStripSeparator());
        var al = new ToolStripMenuItem("Always run this way") { CheckOnClick = true, Checked = alwaysItems.Count > 0 && alwaysItems[0].Checked }; alwaysItems.Add(al);
        al.CheckedChanged += (a, b) => { if (syncing) return; syncing = true; foreach (var x in alwaysItems) x.Checked = al.Checked; syncing = false; };
        m.Items.Add(al); return m;
    }
    void RunDefault(bool top) => RunWith(alwaysItems.Count > 0 && alwaysItems[0].Checked && lastMode != null ? lastMode : top ? "full" : "debug", false);
    void RunWith(string mode, bool remember) { if (remember) lastMode = mode; if (mode == "full") RunWindow(); else RunDebug(); }
    void RunDebug() { Prep(); try { win?.Close(); } catch { } sv.Away = false; sv.StopPlay(); sv.Play(); Log("Debug run in mini window"); }
    void RunWindow() { Prep(); Save(); try { win?.Close(); } catch { } sv.StopPlay(); sv.Away = true; sv.Invalidate(); win = new GameWindow(p, dir, Log, OnModError, OnLinkFired); win.FormClosed += (s, e) => { if (win == s) { sv.Away = false; sv.Invalidate(); } }; win.Show(this); Log("Full run (Esc — close window, ~ — console)"); }
    IEnumerable<Graph> AllGraphs() => p.Scene.Select(o => o.G).Append(p.Systems);
    void Prep() { cv.Sanitize(); foreach (var g in AllGraphs()) { ModuleCanvas.Clean(g); cv.Recheck(g); } cv.Invalidate(); }
    void OnLinkFired(string obj, int a, int b) { var g = obj == null ? p.Systems : p.Scene.FirstOrDefault(o => o.Name == obj)?.G; if (g != null) cv.Pulse(g, a, b); }
    void OnModError(string obj, int id, string msg)
    {
        var g = obj == null ? p.Systems : p.Scene.FirstOrDefault(o => o.Name == obj)?.G; var m = g?.Mods.FirstOrDefault(x => x.Id == id); if (m != null) { m.Error = msg; cv.Invalidate(); }
    }
    void OpenSettings() { using var f = new SettingsForm(); f.ShowDialog(this); ApplyLang(); }
    void ApplyLang()
    {
        Loc.Apply(this); RefreshTree(cur); foreach (var t in tips) tipTool.SetToolTip(t.c, Loc.T(t.en));
        foreach (var g in AllGraphs()) cv.Recheck(g);
        if (cur != null) cv.Title = Loc.F("Modules: {0}", cur.Name); else if (cv.Title != null && cv.Title.StartsWith("Engine Systems")) cv.Title = Loc.T("Engine Systems — background systems (lighting, physics, sound…)");
        foreach (var gr in new[] { grid, sysGrid }) { var o = gr.SelectedObject; gr.SelectedObject = null; gr.SelectedObject = o; }   // property names are translated when the grid asks for them
        cv.Invalidate(); sv.Invalidate();
    }
    bool IsKid(SObj x, SObj anc) { var q = x; for (int i = 0; i < 24 && q != null && !string.IsNullOrEmpty(q.Parent); i++) { if (q.Parent == anc.Name) return true; var pn = q.Parent; q = p.Scene.FirstOrDefault(y => y.Name == pn); } return false; }
    bool TryCover()   // hidden screenshot of the scene used as the project cover in the recent list
    {
        try
        {
            if (!Loc.S.Covers || sv.G != null || sv.Away || !sv.Visible || sv.Width < 80 || p.Scene.Count(o => o is not CamObj && o is not LightObj && o is not SoundObj) < 2) return false;
            using var bmp = sv.Snapshot(480, 270); if (bmp == null || !HasContent(bmp)) return false; bmp.Save(Path.Combine(dir, "cover.png"), System.Drawing.Imaging.ImageFormat.Png); return true;
        }
        catch { return false; }
    }
    static bool HasContent(Bitmap b)   // something must be visible in the scene
    {
        var bg = b.GetPixel(4, 4); int diff = 0, tot = 0, lum = 0;
        for (int y = 6; y < b.Height; y += 18) for (int x = 6; x < b.Width; x += 18) { var c = b.GetPixel(x, y); tot++; lum += (c.R + c.G + c.B) / 3; if (Math.Abs(c.R - bg.R) + Math.Abs(c.G - bg.G) + Math.Abs(c.B - bg.B) > 60) diff++; }
        return diff * 100 >= tot * 4 && lum / Math.Max(1, tot) > 14;
    }
    // ═════════ DRAG & DROP ═════════
    DropOverlay overlay; readonly HashSet<Control> dropHooked = new();
    void SetupDnD()
    {
        try { Directory.CreateDirectory(Path.Combine(dir, "Import")); } catch { }   // put ready .pws files here: Import/<Object name>/<Module>.pws
        overlay = new DropOverlay { Probe = DropProbe, Dropped = DropFiles };
        void hook(Control c)
        {
            if (!dropHooked.Add(c)) return; c.AllowDrop = true; c.DragEnter += OnAnyDragEnter; c.ControlAdded += (s, e) => hook(e.Control);
            foreach (Control k in c.Controls) hook(k);
        }
        hook(this);
        tree.ItemDrag += (s, e) => { if (e.Item is TreeNode n && ((n.Tag is SObj o && o is not CamObj) || n.Tag is ModRef || IsFileItem(n))) tree.DoDragDrop(n, DragDropEffects.Move); };
        cv.DragOut += (m, scr) => { var n = m == null ? null : ModTargetNode(scr); if (n != dropHot) { dropHot = n; tree.Invalidate(); } };
        cv.DropOut = (m, scr) =>
        {
            var n = ModTargetNode(scr); dropHot = null; tree.Invalidate(); if (n == null) return false;
            MoveModule(m, cv.Current, GraphOfNode(n)); cv.SelectMod(null); cv.Invalidate(); RefreshTree(ObjOfNode(n) ?? cur); Commit(); return true;
        };
        tree.AfterSelect += (s, e) => { if (compact && !busy && tree.SelectedNode?.Tag is ModRef mr) OpenModuleTab(mr.O); };
        tree.DragOver += TreeDragOver; tree.DragDrop += TreeDragDrop; tree.DragLeave += (s, e) => { dropHot = null; tree.Invalidate(); };
        Activated += (s, e) => ScanImport(); FormClosed += (s, e) => overlay.Close();
        ScanImport();
    }
    void OnAnyDragEnter(object s, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effect = DragDropEffects.Copy; overlay.ShowOver(this); }
        else if (e.Data.GetDataPresent(typeof(TreeNode))) e.Effect = DragDropEffects.Move;
    }
    bool InFiles(TreeNode n) { for (var q = n; q != null; q = q.Parent) if (q == filesNode) return true; return false; }
    bool IsFileItem(TreeNode n) => n != null && n != filesNode && InFiles(n) && (n.Text.StartsWith("📁", StringComparison.Ordinal) || n.Text.StartsWith("📄", StringComparison.Ordinal));
    bool IsFolderNode(TreeNode n) => n != null && (n == filesNode || (InFiles(n) && n.Text.StartsWith("📁", StringComparison.Ordinal)));
    string PathOf(TreeNode n)
    {
        if (n == filesNode) return dir; var parts = new List<string>();
        for (var q = n; q != null && q != filesNode; q = q.Parent) parts.Insert(0, q.Text.Substring(q.Text.IndexOf(' ') + 1));
        return Path.Combine(new[] { dir }.Concat(parts).ToArray());
    }
    Graph GraphOfNode(TreeNode n) => n.Tag is SysProps ? p.Systems : ObjOfNode(n)?.G;
    TreeNode ModTargetNode(Point scr)   // object (or Engine Systems) under the cursor that can receive a module
    {
        if (!tree.RectangleToScreen(tree.ClientRectangle).Contains(scr)) return null;
        var n = tree.GetNodeAt(tree.PointToClient(scr)); if (n == null || InFiles(n) && n.Tag is not SysProps) return null;
        var o = ObjOfNode(n); if (!(n.Tag is SysProps) && (o == null || o is CamObj)) return null;
        var g = GraphOfNode(n); return g == null || g == cv.Current ? null : n;
    }
    void MoveModule(Mod m, Graph from, Graph to)
    {
        if (m == null || from == null || to == null || from == to) return;
        from.Mods.Remove(m); from.Links.RemoveAll(l => l.A == m.Id || l.B == m.Id);
        m.Id = to.Mods.Count == 0 ? 1 : to.Mods.Max(q => q.Id) + 1; string nm = m.Name; int k = 2; while (to.Mods.Any(q => q.Name == m.Name)) m.Name = nm + " " + k++;
        int c = to.Mods.Count; m.X = 40 + (c % 4) * 250; m.Y = 70 + (c / 4) * 150; to.Mods.Add(m);
    }
    SObj ObjOfNode(TreeNode n) => n?.Tag switch { SObj o => o, ModRef mr => mr.O, CompRef c => c.O, _ => null };
    bool CanDrop(TreeNode src, TreeNode dst)
    {
        if (src == null || dst == null || src == dst) return false;
        if (IsFileItem(src))
        {
            if (!IsFolderNode(dst)) return false; var sp = PathOf(src); var dp = PathOf(dst);
            if (string.Equals(Path.GetDirectoryName(sp), dp, StringComparison.OrdinalIgnoreCase)) return false;
            return !(Directory.Exists(sp) && (dp + Path.DirectorySeparatorChar).StartsWith(sp + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        }
        if (src.Tag is SObj o) return dst == sceneNode ? !string.IsNullOrEmpty(o.Parent) : dst.Tag is SObj x && x != o && x is not CamObj && !IsKid(x, o);
        if (src.Tag is ModRef mr) return dst.Tag is SysProps || (dst.Tag is SObj y && y != mr.O && y is not CamObj);
        return false;
    }
    void TreeDragOver(object s, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(typeof(TreeNode))) return;
        var src = (TreeNode)e.Data.GetData(typeof(TreeNode)); var dst = tree.GetNodeAt(tree.PointToClient(new Point(e.X, e.Y)));
        bool ok = CanDrop(src, dst); e.Effect = ok ? DragDropEffects.Move : DragDropEffects.None;
        var hot = ok ? dst : null; if (hot != dropHot) { dropHot = hot; tree.Invalidate(); }
    }
    void TreeDragDrop(object s, DragEventArgs e)
    {
        dropHot = null; tree.Invalidate(); if (!e.Data.GetDataPresent(typeof(TreeNode))) return;
        var src = (TreeNode)e.Data.GetData(typeof(TreeNode)); var dst = tree.GetNodeAt(tree.PointToClient(new Point(e.X, e.Y))); if (!CanDrop(src, dst)) return;
        if (IsFileItem(src))   // move a file / folder inside the project
        {
            var sp = PathOf(src); var dp = Path.Combine(PathOf(dst), Path.GetFileName(sp));
            try
            {
                if (File.Exists(dp) || Directory.Exists(dp)) { LogAs(Loc.T("Could not move: a file with this name already exists"), LogLv.Warn); return; }
                if (Directory.Exists(sp)) Directory.Move(sp, dp); else File.Move(sp, dp);
            }
            catch (Exception ex) { LogAs(Loc.T("Could not move: ") + ex.Message, LogLv.Warn); return; }
            RefreshTree(cur); return;
        }
        if (src.Tag is SObj o) { o.Parent = dst == sceneNode ? "" : ((SObj)dst.Tag).Name; RefreshTree(o); Commit(); }   // drop on an object = child of it, on "Scene" = no parent
        else if (src.Tag is ModRef mr)
        {
            var to = dst.Tag is SysProps ? p.Systems : ((SObj)dst.Tag).G; MoveModule(mr.M, mr.O.G, to);
            cv.SelectMod(null); cv.Invalidate(); RefreshTree(dst.Tag as SObj ?? cur); Commit();
        }
    }
    (Rectangle, string) DropProbe(Point scr)
    {
        var tr = tree.RectangleToScreen(tree.ClientRectangle);
        if (tr.Contains(scr))
        {
            var n = tree.GetNodeAt(tree.PointToClient(scr)); var o = ObjOfNode(n);
            if (n != null && InFiles(n) && n.Tag is not SysProps) { var fn = IsFolderNode(n) ? n : n.Parent; return (tree.RectangleToScreen(new Rectangle(0, fn.Bounds.Y, tree.ClientSize.Width, fn.Bounds.Height)), Loc.F("Copy to \"{0}\"", fn == filesNode ? Path.GetFileName(dir) : fn.Text.Substring(fn.Text.IndexOf(' ') + 1))); }
            if (n != null && o != null && o is not CamObj) return (tree.RectangleToScreen(new Rectangle(0, n.Bounds.Y, tree.ClientSize.Width, n.Bounds.Height)), Loc.F("Attach to \"{0}\"", o.Name));
            if (n?.Tag is SysProps) return (tree.RectangleToScreen(new Rectangle(0, n.Bounds.Y, tree.ClientSize.Width, n.Bounds.Height)), Loc.T("Add to Engine Systems"));
            return (Rectangle.Empty, "");
        }
        var cr = cv.RectangleToScreen(cv.ClientRectangle);
        return cr.Contains(scr) ? (cr, Loc.T("Add module here")) : (Rectangle.Empty, "");
    }
    void DropFiles(string[] files, Point scr)
    {
        Graph target = null; PointF? at = null; var tr = tree.RectangleToScreen(tree.ClientRectangle); var cr = cv.RectangleToScreen(cv.ClientRectangle);
        if (tr.Contains(scr))
        {
            var n = tree.GetNodeAt(tree.PointToClient(scr));
            if (n != null && InFiles(n) && n.Tag is not SysProps)   // dropped on the project files: just copy the files into that folder
            {
                var fn = IsFolderNode(n) ? n : n.Parent; var dest = PathOf(fn); int cp = 0;
                foreach (var f in files) { if (Directory.Exists(f)) continue; try { File.Copy(f, Path.Combine(dest, Path.GetFileName(f)), true); cp++; } catch { } }
                RefreshTree(cur); ScanImport(); if (cp > 0) LogAs(Loc.F("Copied files: {0}", cp), LogLv.Info); return;
            }
            var o = ObjOfNode(n); if (o != null && o is not CamObj) target = o.G; else if (n?.Tag is SysProps) target = p.Systems;
        }
        else if (cr.Contains(scr)) { target = cv.Current ?? p.Systems; var w = cv.WorldAt(cv.PointToClient(scr)); at = new PointF(w.X - 105, w.Y - 16); }
        target ??= cv.Current ?? p.Systems;
        int mods = 0, assets = 0, bad = 0, skipped = 0; var snd = new[] { ".wav", ".mp3", ".ogg", ".aiff", ".wma" }; var img = new[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif" };
        foreach (var f in files)
        {
            if (Directory.Exists(f)) { skipped++; continue; } string ext = Path.GetExtension(f).ToLower();
            if (ext == ".pws") { var m = Pws.Add(target, f, at); mods++; if (m.Corrupt) bad++; if (at != null) at = new PointF(at.Value.X + 30, at.Value.Y + 30); }
            else if (snd.Contains(ext) || img.Contains(ext)) { var dest = Path.Combine(dir, snd.Contains(ext) ? "Sounds" : "Textures"); Directory.CreateDirectory(dest); File.Copy(f, Path.Combine(dest, Path.GetFileName(f)), true); assets++; }
            else skipped++;
        }
        if (mods > 0) { cv.Sanitize(); cv.Invalidate(); Commit(); }
        if (mods + assets > 0) RefreshTree(cur);
        if (mods > 0) LogAs(Loc.F("Imported modules: {0}", mods), LogLv.Info); if (bad > 0) LogAs(Loc.F("Damaged modules: {0}", bad), LogLv.Warn);
        if (assets > 0) LogAs(Loc.F("Imported files: {0}", assets), LogLv.Info); if (skipped > 0) LogAs(Loc.F("Skipped files: {0}", skipped), LogLv.Warn);
    }
    void ScanImport()
    {
        try { int n = Pws.ScanFolder(p, dir); if (n > 0) { cv.Sanitize(); cv.Invalidate(); RefreshTree(cur); Commit(); LogAs(Loc.F("Imported modules: {0}", n), LogLv.Info); } } catch { }
    }
    // ═════════ DEBUG MENU (Ctrl+Shift+F12) ═════════
    void OpenDebug() { using var f = new DebugForm(DebugChanged); f.ShowDialog(this); }
    void DebugChanged()
    {
        var fs = Application.OpenForms.Cast<Form>().ToArray(); Theme.Set(Dbg.Light, fs); UiBounds.Set(Dbg.Bounds, fs);
        if (compact && !Dbg.Compact) ApplyLayout("Standard"); else if (compact) ApplyLayout("Compact");   // rebuild: the run arrow may have changed
        cv.Invalidate(); foreach (var tc in tabCanvases) tc.Invalidate(); tree.Invalidate(); Invalidate(true);
    }
    // ═════════ COMPACT VIEW (raw): browser-like tabs; the first tab is the Scene ═════════
    bool compact; Panel tabHost; TabStrip tabs; RBtn cBack, cFwd, cRun, cArrow; readonly List<ModuleCanvas> tabCanvases = new();
    void BuildCompact()
    {
        compact = true; scenePane.Controls.Remove(sv);
        var left = new Panel { Dock = DockStyle.Fill };
        var top = new DBPanel { Dock = DockStyle.Top, Height = 40, BackColor = T.Panel, Padding = new Padding(8, 4, 8, 4) };
        cBack = new RBtn("←") { Dock = DockStyle.Left, Width = 38, Font = T.Ui(13, FontStyle.Bold) }; cFwd = new RBtn("→") { Dock = DockStyle.Left, Width = 38, Font = T.Ui(13, FontStyle.Bold) };
        cRun = new RBtn("Run", true) { Dock = DockStyle.Left, Width = 90, Font = T.Ui(11, FontStyle.Bold) }; cArrow = new RBtn("▾") { Dock = DockStyle.Left, Width = 28, Font = T.Ui(11, FontStyle.Bold), Visible = Dbg.RunArrow };
        cBack.Click += (s, e) => { if (tabs.Current > 0) SelectTab(tabs.Current - 1); }; cFwd.Click += (s, e) => { if (tabs.Current < tabs.Tabs.Count - 1) SelectTab(tabs.Current + 1); };
        cRun.Click += (s, e) => RunDefault(true); cArrow.Click += (s, e) => MakeRunMenu().Show(cArrow, new Point(0, cArrow.Height));
        top.Controls.Add(cArrow); top.Controls.Add(cRun); top.Controls.Add(new DBPanel { Dock = DockStyle.Left, Width = 10 }); top.Controls.Add(cFwd); top.Controls.Add(cBack);   // left → right: ← → Run ▾
        tabs = new TabStrip { Dock = DockStyle.Top, Height = 34 }; tabHost = new Panel { Dock = DockStyle.Fill };
        tabs.Tabs.Add(new TabStrip.Tab { Title = Loc.T("Scene"), View = sv, Closable = false }); sv.Dock = DockStyle.Fill; sv.Visible = true; tabHost.Controls.Add(sv);
        tabs.Changed += i => ShowTab(i); tabs.CloseReq += i => CloseTab(i);
        left.Controls.Add(tabHost); left.Controls.Add(console); left.Controls.Add(tabs); left.Controls.Add(top);
        var right = new Panel { Dock = DockStyle.Right, Width = 470, Padding = new Padding(10), BackColor = T.Bg }; grid.Height = 270; right.Controls.Add(tp); right.Controls.Add(grid);
        content.Controls.Add(left); content.Controls.Add(right); Loc.Apply(top);
    }
    void LeaveCompact()
    {
        compact = false; foreach (var c in tabCanvases.ToList()) c.Dispose(); tabCanvases.Clear();
        tabHost?.Controls.Remove(sv); sv.Visible = true; sv.Dock = DockStyle.Fill; scenePane.Controls.Add(sv); sv.BringToFront(); tabs = null; tabHost = null;
    }
    void ShowTab(int i) { if (tabs == null) return; for (int k = 0; k < tabs.Tabs.Count; k++) tabs.Tabs[k].View.Visible = k == i; tabs.Current = i; }
    void SelectTab(int i) { if (tabs == null) return; tabs.Current = i; ShowTab(i); }
    void CloseTab(int i)
    {
        if (tabs == null || i < 1 || i >= tabs.Tabs.Count) return; var t = tabs.Tabs[i]; tabs.Tabs.RemoveAt(i); tabHost.Controls.Remove(t.View);
        if (t.View is ModuleCanvas mc) { tabCanvases.Remove(mc); mc.Dispose(); } SelectTab(Math.Min(i, tabs.Tabs.Count - 1));
    }
    void CloseModuleTabs() { if (!compact || tabs == null) return; for (int i = tabs.Tabs.Count - 1; i >= 1; i--) CloseTab(i); }
    void OpenModuleTab(SObj o)
    {
        if (!compact || tabs == null || o == null || o is CamObj) return;
        int ex = tabs.Tabs.FindIndex(t => t.View is ModuleCanvas mc && mc.Current == o.G); if (ex >= 0) { SelectTab(ex); return; }
        var c = new ModuleCanvas { Dock = DockStyle.Fill }; c.Open += OpenModule; c.Status += Log; c.Changed += Commit; c.UndoReq += Undo; c.RedoReq += Redo;
        c.SetGraph(o.G, Loc.F("Modules: {0}", o.Name)); tabCanvases.Add(c); tabs.Tabs.Add(new TabStrip.Tab { Title = o.Name, View = c, Closable = true }); tabHost.Controls.Add(c); ShowTab(tabs.Tabs.Count - 1);
    }
    readonly ToolTip tipTool = new(); readonly List<(Control c, string en)> tips = new();
    void Tip(Control c, string en) { tips.Add((c, en)); tipTool.SetToolTip(c, Loc.T(en)); }
    static LogLv Classify(string s)
    {
        if (s.StartsWith("△")) return LogLv.Warn;   // beta 6: script warnings (division by zero, typo hints) are not errors
        if (s.StartsWith("⚠") || s.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || s.Contains("Infinite loop")) return LogLv.Error;
        if (s.Contains("can't") || s.Contains("not found") || s.Contains("Could not") || s.Contains("Damaged") || s.Contains("Skipped") || s.Contains("corrupt")) return LogLv.Warn;
        return LogLv.Info;
    }
    void Log(string s) => LogAs(s, Classify(s));
    void LogAs(string s, LogLv lv) { var t = Loc.T(s); console.Add(t, lv); status.Text = "  " + t; }
    void Repaint(Control c) { c.Invalidate(); foreach (Control k in c.Controls) Repaint(k); }
    void PickAccent() { using var d = new ColorDialog { Color = T.Accent, FullOpen = true }; if (d.ShowDialog() == DialogResult.OK) { T.SaveAccent(d.Color); Repaint(this); } }
    // ── panel layout ──
    void ApplyLayout(string mode)
    {
        if (compact) LeaveCompact();
        content.SuspendLayout(); content.Controls.Clear();
        scenePane.Dock = DockStyle.Top; tp.Dock = DockStyle.Fill; grid.Dock = DockStyle.Bottom; console.Dock = DockStyle.Bottom; cv.Dock = DockStyle.Fill;
        if (mode == "Compact") BuildCompact();
        else if (mode == "Dynamic")
        {
            scenePane.Height = 360; grid.Height = 260;
            var rcol = new Panel { Dock = DockStyle.Right, Width = 520, Padding = new Padding(10), BackColor = T.Bg }; rcol.Controls.Add(tp); rcol.Controls.Add(grid);
            var lower = new Panel { Dock = DockStyle.Fill }; lower.Controls.Add(cv); lower.Controls.Add(rcol);
            content.Controls.Add(lower); content.Controls.Add(scenePane); content.Controls.Add(console);
        }
        else
        {
            scenePane.Height = 310; grid.Height = 270;
            var left = new Panel { Dock = DockStyle.Fill }; left.Controls.Add(cv); left.Controls.Add(console);
            var right = new Panel { Dock = DockStyle.Right, Width = 470, Padding = new Padding(10), BackColor = T.Bg }; right.Controls.Add(tp); right.Controls.Add(grid); right.Controls.Add(scenePane);
            content.Controls.Add(left); content.Controls.Add(right);
        }
        content.ResumeLayout(true);
    }
    // ── history (undo / redo for the whole project) ──
    string Snap() => JsonSerializer.Serialize(p, U.Opt);
    void Commit()
    {
        var s = Snap(); if (s == lastSnap) return; undoS.Push(lastSnap); redoS.Clear(); lastSnap = s;
        if (Loc.S.Covers && !coverTimer.Enabled) { coverTimer.Interval = crnd.Next(25000, 100000); coverTimer.Start(); }   // cover: once per edit, at a random moment
    }
    void Undo() { if (undoS.Count == 0) return; redoS.Push(lastSnap); LoadSnap(undoS.Pop()); }
    void Redo() { if (redoS.Count == 0) return; undoS.Push(lastSnap); LoadSnap(redoS.Pop()); }
    void LoadSnap(string s)
    {
        var n = JsonSerializer.Deserialize<Proj>(s, U.Opt); lastSnap = s; var name = cur?.Name;
        p.Scene.Clear(); p.Scene.AddRange(n.Scene); p.Systems.Mods = n.Systems.Mods; p.Systems.Links = n.Systems.Links; p.Console = n.Console; p.Ach = n.Ach ?? new(); p.Android = n.Android ?? new(); achPane?.Reload(); androidPane?.Reload();
        p.World = n.World; p.Fog = n.Fog; p.ShadowQ = n.ShadowQ; p.Darkness = n.Darkness; p.Gravity = n.Gravity; p.Bloom = n.Bloom; p.BloomStrength = n.BloomStrength; p.BloomThreshold = n.BloomThreshold; p.Lighting = n.Lighting; p.Shadows = n.Shadows; p.PreviewLight = n.PreviewLight; p.Filter = n.Filter;
        var o = p.Scene.FirstOrDefault(x => x.Name == name) ?? p.Scene.FirstOrDefault(x => x is not CamObj) ?? p.Scene[0]; RefreshTree(o); SelectObj(o, false); sv.Invalidate(); if (compact) CloseModuleTabs();
    }
    // ── selection ──
    void SelectObj(SObj o, bool fromTree)
    {
        busy = true; sysPane.Visible = false; achPane.Visible = false; androidPane.Visible = false; cur = o; sv.Sel = o; grid.SelectedObject = Wrap(o); cv.SetGraph(o.G, Loc.F("Modules: {0}", o.Name));
        if (!fromTree && sceneNode != null) foreach (TreeNode n in sceneNode.Nodes) if (n.Tag == o) tree.SelectedNode = n;
        busy = false; sv.Invalidate();
    }
    void SelectComp(CompRef c)
    {
        busy = true; sysPane.Visible = false; achPane.Visible = false; androidPane.Visible = false; cur = c.O; sv.Sel = c.O; cv.SetGraph(c.O.G, Loc.F("Modules: {0}", c.O.Name));
        grid.SelectedObject = c.Kind == "hit" ? new HitProps(c.O) : c.Kind == "phys" ? new PhysProps(c.O) : Wrap(c.O); busy = false; sv.Invalidate();
    }
    void SelectSystems() { busy = true; sysPane.Visible = false; achPane.Visible = false; androidPane.Visible = false; cur = null; sv.Sel = null; grid.SelectedObject = new Filt(sys); cv.SetGraph(p.Systems, Loc.T("Engine Systems — background systems (lighting, physics, sound…)")); busy = false; sv.Invalidate(); }
    void ShowSys(object target, string title)   // system objects: instead of empty modules they get their own settings panel
    {
        busy = true; cur = null; sv.Sel = null; grid.SelectedObject = null; cv.SetGraph(null, Loc.T(title)); sysHead.Text = Loc.T(title) + Loc.T("\n\nThis object does not support regular modules.");
        sysGrid.SelectedObject = target; achPane.Visible = false; androidPane.Visible = false; sysPane.Visible = true; busy = false; sv.Invalidate();
    }
    void ShowAndroid()   // beta 9: Android (Beta) settings and the compatibility check
    {
        busy = true; cur = null; sv.Sel = null; grid.SelectedObject = null; sysPane.Visible = false; achPane.Visible = false; cv.SetGraph(null, "Android (Beta)"); androidPane.Reload(); androidPane.Visible = true; androidPane.BringToFront(); busy = false; sv.Invalidate();
    }
    void ShowAch()   // beta 8: PWE Achievements — list of cards instead of modules
    {
        busy = true; cur = null; sv.Sel = null; grid.SelectedObject = null; sysPane.Visible = false; cv.SetGraph(null, Loc.T("PWE Achievements")); achPane.Reload(); achPane.Visible = true; achPane.BringToFront(); busy = false; sv.Invalidate();
    }
    // ── objects ──
    void AddObj(string kind)
    {
        float y = kind == "Земля" ? 560 : 300; var o = U.MakeObj(kind, 640, y, p.Scene); p.Scene.Add(o);
        if (kind == "Игрок" && p.Scene.OfType<CamObj>().FirstOrDefault() is CamObj c && c.Follow == "") c.Follow = o.Name;
        RefreshTree(o); SelectObj(o, false); Commit();
    }
    bool CanDel(SObj o) => o is not CamObj || p.Scene.OfType<CamObj>().Count() > 1;   // the last camera stays; extra cameras (old projects) can be removed
    void Dup(SObj o) { if (o is CamObj) return; var res = U.CloneGroup(p.Scene, o, 40, 40, true, true); foreach (var c in res) p.Scene.Add(c); RefreshTree(res[0]); SelectObj(res[0], false); Commit(); }
    void Del(SObj o) { foreach (var ch in p.Scene.Where(x => x.Parent == o.Name)) ch.Parent = ""; p.Scene.Remove(o); RefreshTree(); SelectObj(p.Scene.FirstOrDefault(x => x is not CamObj) ?? p.Scene[0], false); Commit(); }
    void Import()
    {
        using var d = new OpenFileDialog { Filter = "All files|*.*", Multiselect = true }; if (d.ShowDialog() != DialogResult.OK) return;
        foreach (var f in d.FileNames)
        {
            bool snd = new[] { ".wav", ".mp3", ".ogg", ".aiff", ".wma" }.Contains(Path.GetExtension(f).ToLower()); var dest = Path.Combine(dir, snd ? "Sounds" : "Textures"); Directory.CreateDirectory(dest); File.Copy(f, Path.Combine(dest, Path.GetFileName(f)), true);
        }
        RefreshTree(cur);
    }
    static string Ico(SObj o) => o is SoundObj ? "🔊 " : o is LightObj ? "☀ " : o is CamObj ? "🎥 " : o is ParticleObj ? "✨ " : o.Kind == "Круг" ? "⚪ " : "⬜ ";
    void RefreshTree(SObj select = null)
    {
        busy = true; tree.BeginUpdate(); tree.Nodes.Clear();
        tree.Nodes.Add(new TreeNode("⚙  Engine Systems") { Tag = sys }); tree.Nodes.Add(new TreeNode("🌍  Physics") { Tag = p.World }); sceneNode = tree.Nodes.Add(Loc.T("Scene") + (p.Scenes.Count > 0 ? "  ·  " + p.SceneName : ""));
        var seen = new HashSet<SObj>();
        void Add(TreeNodeCollection into, SObj ob)
        {
            if (!seen.Add(ob)) return; var nd = new TreeNode(Ico(ob) + ob.Name) { Tag = ob };
            foreach (var md in ob.G.Mods) nd.Nodes.Add(new TreeNode("📜  " + md.Name) { Tag = new ModRef(ob, md) });
            if (ob is not LightObj && ob is not CamObj && ob is not ParticleObj && ob is not SoundObj) { nd.Nodes.Add(new TreeNode(Loc.T("🟩  Hitbox")) { Tag = new CompRef(ob, "hit") }); nd.Nodes.Add(new TreeNode(Loc.T("⚙  Physics (core)")) { Tag = new CompRef(ob, "phys") }); }
            foreach (var ch in p.Scene.Where(x => x.Parent == ob.Name && x != ob).ToList()) Add(nd.Nodes, ch);
            into.Add(nd); if (expanded.Contains(ob) || ob == select) nd.Expand();
        }
        foreach (var o in p.Scene.Where(x => string.IsNullOrEmpty(x.Parent) || x.Parent == x.Name || p.Scene.All(y => y.Name != x.Parent)).ToList()) Add(sceneNode.Nodes, o);
        foreach (var o in p.Scene) if (!seen.Contains(o)) Add(sceneNode.Nodes, o);
        var fl = tree.Nodes.Add(Loc.T("Project files")); filesNode = fl; fl.Nodes.Add(new TreeNode("💻  Developer Console") { Tag = p.Console }); fl.Nodes.Add(new TreeNode("🏆  PWE Achievements") { Tag = p.Ach }); fl.Nodes.Add(new TreeNode("📱  Android (Beta)") { Tag = p.Android }); AddFiles(fl, dir);
        sceneNode.Expand(); fl.Expand(); tree.EndUpdate();
        if (select != null)
        {
            TreeNode Find(TreeNodeCollection c) { foreach (TreeNode k in c) { if (k.Tag == select) return k; var r = Find(k.Nodes); if (r != null) return r; } return null; }
            var fnd = Find(sceneNode.Nodes); if (fnd != null) { tree.SelectedNode = fnd; fnd.EnsureVisible(); }
        }
        busy = false;
    }
    void AddFiles(TreeNode n, string d)
    {
        foreach (var s in Directory.GetDirectories(d)) { var c = n.Nodes.Add("📁 " + Path.GetFileName(s)); AddFiles(c, s); }
        foreach (var f in Directory.GetFiles(d)) { var nm = Path.GetFileName(f); if (nm == "project.json" || nm == "cover.png") continue; n.Nodes.Add(new TreeNode("📄 " + nm) { Tag = nm.EndsWith(".pws") ? "module" : null }); }
    }
    // ── saving: project.json + objects/*.json + modules/*.pws ──
    static string San(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s; }
    void ExportFiles()
    {
        var od = Path.Combine(dir, "objects"); var md = Path.Combine(dir, "modules");
        if (Directory.Exists(od)) Directory.Delete(od, true); if (Directory.Exists(md)) Directory.Delete(md, true); Directory.CreateDirectory(od); Directory.CreateDirectory(md);
        void Mods(string owner, Graph g) { var d = Path.Combine(md, San(owner)); foreach (var m in g.Mods) { Directory.CreateDirectory(d); var f = Path.Combine(d, San(m.Name) + ".pws"); if (File.Exists(f)) f = Path.Combine(d, San(m.Name) + "_" + m.Id + ".pws"); File.WriteAllText(f, m.Script ?? ""); } }
        foreach (var o in p.Scene) { File.WriteAllText(Path.Combine(od, San(o.Name) + ".json"), JsonSerializer.Serialize(o, typeof(SObj), U.Opt)); Mods(o.Name, o.G); }
        Mods("Engine Systems", p.Systems);
    }
    void Save() { try { ExportFiles(); } catch (Exception ex) { Log(Loc.T("Could not write objects/modules: ") + ex.Message); } p.AppVersion = Ver.FormatVersion; File.WriteAllText(Path.Combine(dir, "project.json"), JsonSerializer.Serialize(p, U.Opt)); status.Text = "  Saved"; }
    void SaveAll() { Save(); RefreshTree(cur); }
    // ═════════ SCENES (beta 5): the open scene lives in p.Scene / p.Systems, the other scenes in p.Scenes ═════════
    IEnumerable<string> SceneNames() => p.Scenes.Select(q => q.Name).Append(p.SceneName).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase);
    string UniqueSceneName(string b) { var n = b; int k = 2; while (SceneNames().Any(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase))) n = b + " " + k++; return n; }
    void ResetUndo() { undoS.Clear(); redoS.Clear(); lastSnap = Snap(); }   // undo does not cross scenes
    void StopRunForScene() { try { win?.Close(); } catch { } sv.Away = false; sv.StopPlay(); }
    void OpenSceneData(SceneData d)
    {
        p.Scene.Clear(); p.Scene.AddRange(d.Scene); p.Systems.Mods = d.Systems.Mods; p.Systems.Links = d.Systems.Links; p.SceneName = d.Name;
        if (!p.Scene.Any(o => o is CamObj)) p.Scene.Insert(0, new CamObj { Name = "Camera", Kind = "Камера", X = 640, Y = 360 });
        foreach (var g in AllGraphs()) cv.Recheck(g);
        var first = p.Scene.FirstOrDefault(x => x is not CamObj) ?? p.Scene[0]; RefreshTree(first); SelectObj(first, false); sv.Invalidate(); if (compact) CloseModuleTabs(); ResetUndo();
    }
    void SwitchScene(string name)
    {
        if (string.Equals(name, p.SceneName, StringComparison.OrdinalIgnoreCase)) return; var t = p.Scenes.FirstOrDefault(q => q.Name == name); if (t == null) return;
        StopRunForScene(); var now = new SceneData { Name = p.SceneName, Scene = p.Scene.ToList(), Systems = new Graph { Mods = p.Systems.Mods, Links = p.Systems.Links } };
        p.Scenes.Remove(t); p.Scenes.Add(now); OpenSceneData(t); Log("Scene: " + name);
    }
    void NewScene()
    {
        var n = U.Ask(Loc.T("New scene"), UniqueSceneName("Scene")); if (string.IsNullOrWhiteSpace(n)) return; n = UniqueSceneName(n.Trim());
        var d = new SceneData { Name = n }; d.Scene.Add(new CamObj { Name = "Camera", Kind = "Камера", X = 640, Y = 360 }); p.Scenes.Add(d); SwitchScene(n);
    }
    void DuplicateScene()
    {
        var n = UniqueSceneName(p.SceneName + " copy");
        var copy = JsonSerializer.Deserialize<SceneData>(JsonSerializer.Serialize(new SceneData { Name = n, Scene = p.Scene.ToList(), Systems = new Graph { Mods = p.Systems.Mods, Links = p.Systems.Links } }, U.Opt), U.Opt); p.Scenes.Add(copy); SwitchScene(n);
    }
    void RenameScene()
    {
        var n = U.Ask(Loc.T("Rename scene"), p.SceneName); if (string.IsNullOrWhiteSpace(n)) return; n = n.Trim(); if (n == p.SceneName) return;
        if (SceneNames().Any(x => x != p.SceneName && string.Equals(x, n, StringComparison.OrdinalIgnoreCase))) { Log("A scene with this name already exists"); return; }
        if (p.StartScene == p.SceneName) p.StartScene = n; p.SceneName = n; RefreshTree(cur); ResetUndo(); Log("Scene renamed");
    }
    void DeleteScene()
    {
        if (p.Scenes.Count == 0) { Log("The only scene can't be deleted"); return; }
        if (MessageBox.Show(this, Loc.F("Delete scene \"{0}\" with all its objects and modules?", p.SceneName), Loc.T("Delete scene"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        StopRunForScene(); var gone = p.SceneName; var next = p.Scenes[0]; p.Scenes.RemoveAt(0); OpenSceneData(next); if (p.StartScene == gone) p.StartScene = ""; Log("Scene deleted");
    }
    void ExpandScene()
    {
        using var f = new Form { Text = "Scene", WindowState = FormWindowState.Maximized, BackColor = T.Bg }; if (Icons.App != null) f.Icon = Icons.App; Dark.Attach(f);
        var big = new SceneView(p, true, dir) { Dock = DockStyle.Fill, Sel = sv.Sel }; var g2 = new PropertyGrid { Dock = DockStyle.Right, Width = 330 }; T.Grid(g2);
        var gd2 = false; var gt2 = new System.Windows.Forms.Timer { Interval = 120 }; gt2.Tick += (s2, e2) => { if (gd2) { gd2 = false; g2.Refresh(); } }; gt2.Start();
        big.Picked += o => g2.SelectedObject = o == null ? null : Wrap(o); big.Changed += () => gd2 = true; big.Committed += Commit; g2.PropertyValueChanged += (s, e) => { big.Invalidate(); Commit(); };
        f.Controls.Add(big); f.Controls.Add(g2); f.ShowDialog(this); gt2.Stop(); RefreshTree(cur); sv.Invalidate();
    }
    void OpenModule(Mod m, Rectangle screenRect)
    {
        var from = RectangleToClient(screenRect); int top = MainMenuStrip.Bottom;
        var ed = new ModEditor(m, p, from, new Rectangle(0, top, ClientSize.Width, ClientSize.Height - top));
        ed.Closed2 += () => { Controls.Remove(ed); ed.Dispose(); if (!string.IsNullOrWhiteSpace(m.Script)) m.Corrupt = false; m.Error = ModuleCanvas.Check(m.Script); cv.Sanitize(); RefreshTree(cur); Commit(); };
        Controls.Add(ed); ed.BringToFront();
    }
    void Build()
    {
        Prep(); Save(); using var d = new ExportForm(p.Name); if (d.ShowDialog(this) != DialogResult.OK) return; var cfg = d.Cfg;
        try
        {
            var o = Path.Combine(d.OutDir, cfg.ExeName); Directory.CreateDirectory(o); CopyDir(AppContext.BaseDirectory, o);
            var exeSrc = Path.Combine(o, "PrimeWaveEngine.exe"); var exeDst = Path.Combine(o, cfg.ExeName + ".exe");
            if (File.Exists(exeSrc) && !string.Equals(exeSrc, exeDst, StringComparison.OrdinalIgnoreCase)) File.Move(exeSrc, exeDst, true);
            var data = Path.Combine(o, "data"); CopyDir(dir, data); File.Delete(Path.Combine(data, "project.json"));
            if (!cfg.IncludeSources) foreach (var sub in new[] { "objects", "modules" }) { var sp = Path.Combine(data, sub); if (Directory.Exists(sp)) Directory.Delete(sp, true); }
            File.Copy(Path.Combine(dir, "project.json"), Path.Combine(o, "game.json"), true); File.WriteAllText(Path.Combine(o, "build.json"), JsonSerializer.Serialize(cfg, U.Opt));
            Log(Loc.T("Game built: ") + Path.Combine(o, cfg.ExeName + ".exe")); Process.Start("explorer.exe", o);
        }
        catch (Exception ex) { MessageBox.Show(Loc.T("Build error: ") + ex.Message); }
    }
    static void CopyDir(string a, string b)
    {
        Directory.CreateDirectory(b);
        foreach (var f in Directory.GetFiles(a)) if (!f.EndsWith(".pdb")) File.Copy(f, Path.Combine(b, Path.GetFileName(f)), true);
        foreach (var d in Directory.GetDirectories(a)) CopyDir(d, Path.Combine(b, Path.GetFileName(d)));
    }
}

// ═════════ MODULE CANVAS: moving with the mouse, zoom, errors ═════════
public class ModuleCanvas : Control
{
    Graph g = new(); public string Title = ""; bool unsupported; public List<Mod> Mods => g.Mods; public List<Lnk> Links => g.Links;
    public event Action<Mod, Rectangle> Open; public event Action<string> Status; public event Action Changed, UndoReq, RedoReq;
    const int W = 210, H = 120, TH = 32;
    float zoom = 1, panX = 20, panY = 54; Mod sel, hov; static Mod clip; enum Mode { None, Move, Wire, Pan } Mode mode; bool wireGreen; Mod wireFrom;
    PointF mouse, grab, down, lastClick = new(150, 150); Point lastS; bool moved, onTitle;
    static readonly Font FB = T.Ui(10, FontStyle.Bold), F9 = T.Ui(9), F8 = T.Ui(8), F85 = T.Ui(8.5f), FC = new("Consolas", 8.5f);
    Lnk hovL; readonly Dictionary<Lnk, (long start, bool again)> flows = new(); readonly System.Windows.Forms.Timer anim = new() { Interval = 16 }; const int FlowMs = 700;
    static readonly Color Red = Color.FromArgb(235, 70, 70);
    // ── beta 5: marks (colour labels) and quick actions — both switched on in the debug menu ──
    static readonly string[] MarkCols = { "#EB4646", "#FF9628", "#F0CD3C", "#50D278", "#3CC8D2", "#508CF5", "#AA64F0", "#F06EB4" };
    static Color MC(string hex) { try { return ColorTranslator.FromHtml(hex); } catch { return Color.Gray; } }
    string markFilter; bool filtHov; Mod quickMod;
    RectangleF MarkR(Mod m) => new(m.X + 9, m.Y + 9, 14, 14);
    RectangleF QSlot(Mod m, int i) => new(m.X + W - 66 + i * 20, m.Y + 8, 16, 16);
    RectangleF QArea(Mod m) => new(m.X + W - 70, m.Y + 4, 64, 24);
    Rectangle FilterBtn => new(16, 38, 24, 24);
    List<string> UsedMarks() => MarkCols.Where(c => Mods.Any(m => string.Equals(m.Mark, c, StringComparison.OrdinalIgnoreCase))).ToList();
    Rectangle FilterArea() { var b = FilterBtn; if (markFilter != null) return b; var u = UsedMarks(); return Rectangle.Union(b, new Rectangle(b.Right, b.Y, u.Count > 0 ? u.Count * 26 + 14 : 130, b.Height)); }
    public ModuleCanvas() { DoubleBuffered = true; BackColor = T.Bg; anim.Tick += (s, e) => FlowStep(); }
    public void SetGraph(Graph ng, string title) { unsupported = ng == null; g = ng ?? new Graph(); Title = title; sel = hov = null; hovL = null; markFilter = null; filtHov = false; quickMod = null; flows.Clear(); mode = Mode.None; Recheck(g); Invalidate(); }
    public void SelectMod(Mod m) { sel = m; Invalidate(); }
    public Graph Current => unsupported ? null : g; public PointF WorldAt(Point client) => ToW(client);
    public static string Check(string s) { try { new PWS().Load(s ?? ""); return null; } catch (Exception e) { return e.Message.Replace("\n  ", "  ←  ").Replace("\n", " "); } }
    public void Recheck(Graph gr) { foreach (var m in gr.Mods) m.Error = Check(m.Script); }
    void Push() { if (IsHandleCreated) BeginInvoke(new Action(() => Changed?.Invoke())); }
    PointF ToW(Point s) => new((s.X - panX) / zoom, (s.Y - panY) / zoom);
    int NextId() => Mods.Count == 0 ? 1 : Mods.Max(m => m.Id) + 1;
    public void NewModule(float x, float y) { if (unsupported) return; Push(); var m = new Mod { Id = NextId(), Name = "Module " + NextId(), X = x, Y = y }; Mods.Add(m); sel = m; Invalidate(); }
    public void DeleteAll() { if (Mods.Count == 0) return; Push(); Mods.Clear(); Links.Clear(); Invalidate(); }
    void Delete(Mod m) { Push(); Mods.Remove(m); Links.RemoveAll(l => l.A == m.Id || l.B == m.Id); if (sel == m) sel = null; hov = null; Invalidate(); }
    void Rename(Mod m) { var n = U.Ask(Loc.T("Rename module"), m.Name); if (n != null) { Push(); m.Name = n; Invalidate(); } }
    public static int Clean(Graph gr) { Mod F(int id) => gr.Mods.FirstOrDefault(m => m.Id == id); return gr.Links.RemoveAll(l => l.Green && (F(l.A)?.Loop == true || F(l.B)?.Loop == true)); }
    public void Sanitize() { if (Clean(g) > 0) Status?.Invoke("A looping module can't have a green wire — it was removed"); Invalidate(); }
    void Link(Mod a, Mod b, bool green)
    {
        if (a == b) return;
        if (green && (a.Loop || b.Loop)) { Status?.Invoke("A looping module can't have a green wire"); return; }
        Push(); Links.RemoveAll(l => l.A == a.Id && l.B == b.Id); Links.Add(new Lnk { A = a.Id, B = b.Id, Green = green }); Invalidate();
    }
    bool IsLinked(Mod m) => Links.Any(l => l.A == m.Id || l.B == m.Id);
    RectangleF R(Mod m) => new(m.X, m.Y, W, H); RectangleF HitR(Mod m) => new(m.X, m.Y, W + 16, H);
    RectangleF BtnDel(Mod m) => new(m.X + W - 30, m.Y + 8, 16, 16);
    PointF Port(Mod m, bool green) => new(m.X + W, m.Y + (green ? 58 : 90)); PointF InPt(Mod m) => new(m.X, m.Y + H / 2);
    Mod At(PointF pt) => Mods.LastOrDefault(m => HitR(m).Contains(pt));
    static float Dist(PointF a, PointF b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    protected override void OnPaint(PaintEventArgs e)
    {
        var gr = e.Graphics; gr.SmoothingMode = SmoothingMode.AntiAlias; gr.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        if (unsupported)
        {
            TextRenderer.DrawText(gr, "This object does not support regular modules.", T.Ui(14, FontStyle.Bold), ClientRectangle, T.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            TextRenderer.DrawText(gr, "No modules available.", T.Ui(11), new Rectangle(0, Height / 2 + 20, Width, 30), T.Dim, TextFormatFlags.HorizontalCenter); return;
        }
        gr.TranslateTransform(panX, panY); gr.ScaleTransform(zoom, zoom);
        int step = zoom < 0.6f ? 64 : 32; float x0 = -panX / zoom, y0 = -panY / zoom, x1 = (Width - panX) / zoom, y1 = (Height - panY) / zoom;
        using (var db = new SolidBrush(Color.FromArgb(30, 255, 255, 255))) for (float x = (float)Math.Floor(x0 / step) * step; x < x1; x += step) for (float y = (float)Math.Floor(y0 / step) * step; y < y1; y += step) gr.FillRectangle(db, x, y, 1.5f, 1.5f);
        foreach (var l in Links)
        {
            var a = Mods.FirstOrDefault(m => m.Id == l.A); var b = Mods.FirstOrDefault(m => m.Id == l.B); if (a == null || b == null) continue;
            Wire(gr, Port(a, l.Green), InPt(b), l.Green ? Color.FromArgb(80, 210, 120) : Color.FromArgb(255, 150, 40), l == hovL ? 5.5f : 3.5f);
        }
        DrawFlows(gr);
        if (mode == Mode.Wire) Wire(gr, Port(wireFrom, wireGreen), mouse, wireGreen ? Color.FromArgb(80, 210, 120) : Color.FromArgb(255, 150, 40));
        foreach (var m in Mods) DrawMod(gr, m);
        gr.ResetTransform();
        TextRenderer.DrawText(gr, Title, T.Ui(11, FontStyle.Bold), new Point(16, 10), T.Text);
        if (Mods.Count == 0) TextRenderer.DrawText(gr, "No modules here yet. Right-click → \"Create new module\"", T.Ui(10.5f), new Point(18, Dbg.Marks ? 74 : 44), T.Dim);
        DrawFilterUi(gr);
    }
    static PointF Bz(PointF a, PointF b, float t)
    {
        float d = Math.Max(50, Math.Abs(b.X - a.X) / 2), u = 1 - t, x1 = a.X + d, x2 = b.X - d;
        return new PointF(u * u * u * a.X + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t * t * t * b.X, u * u * u * a.Y + 3 * u * u * t * a.Y + 3 * u * t * t * b.Y + t * t * t * b.Y);
    }
    static float SegDist(PointF p, PointF a, PointF b)
    {
        float dx = b.X - a.X, dy = b.Y - a.Y, l2 = dx * dx + dy * dy, t = l2 < 1e-6f ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / l2, 0, 1);
        return Dist(p, new PointF(a.X + t * dx, a.Y + t * dy));
    }
    Lnk WireAt(PointF w)
    {
        Lnk best = null; float bd = Math.Max(7f, 9f / zoom);
        foreach (var l in Links)
        {
            var a = Mods.FirstOrDefault(m => m.Id == l.A); var b = Mods.FirstOrDefault(m => m.Id == l.B); if (a == null || b == null) continue;
            var pa = Port(a, l.Green); var pb = InPt(b); var prev = Bz(pa, pb, 0);
            for (int i = 1; i <= 40; i++) { var cur = Bz(pa, pb, i / 40f); float d = SegDist(w, prev, cur); if (d < bd) { bd = d; best = l; } prev = cur; }
        }
        return best;
    }
    ContextMenuStrip WireMenu(Lnk l)
    {
        var m = new LMenu(); m.Items.Add("Delete wire", null, (s, e) => { Push(); Links.Remove(l); flows.Remove(l); hovL = null; Invalidate(); }); return m;
    }
    // green wire: a light streak flows from module 1 to module 2 (like the Windows progress bar shimmer, wire-sized)
    public void Pulse(Graph gr, int a, int b)
    {
        if (gr != g) return; var l = Links.FirstOrDefault(x => x.Green && x.A == a && x.B == b); if (l == null) return;
        long now = Environment.TickCount64;
        if (flows.TryGetValue(l, out var f) && now - f.start < FlowMs) flows[l] = (f.start, true); else flows[l] = (now, false);
        if (!anim.Enabled) anim.Start();
    }
    void FlowStep()
    {
        long now = Environment.TickCount64;
        foreach (var l in flows.Keys.ToList()) { var f = flows[l]; if (now - f.start >= FlowMs) { if (f.again && Links.Contains(l)) flows[l] = (now, false); else flows.Remove(l); } }
        if (flows.Count == 0) anim.Stop(); Invalidate();
    }
    void DrawFlows(Graphics gr)
    {
        long now = Environment.TickCount64; const int N = 40; const float win = 0.3f;
        foreach (var kv in flows)
        {
            var l = kv.Key; var a = Mods.FirstOrDefault(m => m.Id == l.A); var b = Mods.FirstOrDefault(m => m.Id == l.B); if (a == null || b == null) continue;
            float head = Math.Clamp((now - kv.Value.start) / (float)FlowMs, 0, 1) * (1 + win); var pa = Port(a, true); var pb = InPt(b); var prev = Bz(pa, pb, 0);
            for (int i = 1; i <= N; i++)
            {
                var cur = Bz(pa, pb, i / (float)N); float tm = (i - 0.5f) / N;
                if (tm <= head && tm >= head - win)
                {
                    float k = 1 - Math.Abs(tm - (head - win / 2)) / (win / 2);
                    using var pen = new Pen(Color.FromArgb((int)(235 * Math.Clamp(k, 0, 1)), 215, 255, 228), 3.5f) { StartCap = LineCap.Flat, EndCap = LineCap.Flat };
                    gr.DrawLine(pen, prev, cur);
                }
                prev = cur;
            }
        }
    }
    void Wire(Graphics gr, PointF a, PointF b, Color c, float wd = 3.5f) { float d = Math.Max(50, Math.Abs(b.X - a.X) / 2); using var pen = new Pen(c, wd) { StartCap = LineCap.Round, EndCap = LineCap.Round }; gr.DrawBezier(pen, a, new PointF(a.X + d, a.Y), new PointF(b.X - d, b.Y), b); }
    public event Action<Mod, Point> DragOut; public Func<Mod, Point, bool> DropOut;
    void DrawMod(Graphics gr, Mod m)
    {
        if (mode == Mode.Move && m == sel) { var st = gr.Save(); float cx = m.X + W / 2f, cy = m.Y + H / 2f; gr.TranslateTransform(cx, cy); gr.ScaleTransform(1.04f, 1.04f); gr.TranslateTransform(-cx, -cy); DrawMod0(gr, m); gr.Restore(st); }
        else DrawMod0(gr, m);
        if (!m.Corrupt && Links.Any(l => l.Green && l.A == m.Id) && !(m.Script ?? "").Contains("Transfer.Module"))   // the green wire only works with Transfer.Module("Name")
        { var r = R(m); gr.DrawString(Loc.T("⚠ green wire: add Transfer.Module(\"Name\")"), F8, new SolidBrush(Color.FromArgb(255, 170, 70)), r.X + 12, r.Bottom - 22); }
    }
    void DrawMod0(Graphics gr, Mod m)
    {
        var r = R(m); bool bad = m.Corrupt, err = m.Error != null || bad; var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        bool qk = Dbg.Quick, mk = Dbg.Marks; bool fm = markFilter != null && string.Equals(m.Mark, markFilter, StringComparison.OrdinalIgnoreCase), fd = markFilter != null && !fm; Color fc = fm ? MC(markFilter) : Color.Empty;
        using (var sh = T.RR(new RectangleF(r.X, r.Y + 5, r.Width, r.Height), 14)) gr.FillPath(new SolidBrush(Color.FromArgb(70, 0, 0, 0)), sh);
        using var path = T.RR(r, 14);
        if (fm) for (int k = 3; k >= 1; k--) using (var gp = new Pen(Color.FromArgb(30 + (3 - k) * 8, fc), 4 + k * 5) { LineJoin = LineJoin.Round }) gr.DrawPath(gp, path);   // the module glows in the colour of its mark
        gr.FillPath(new SolidBrush(err ? Color.FromArgb(58, 30, 34) : m == sel ? Color.FromArgb(46, 46, 58) : T.Panel), path);
        gr.SetClip(path); gr.FillRectangle(new SolidBrush(err ? Color.FromArgb(86, 38, 44) : T.Panel2), r.X, r.Y, W, TH); gr.ResetClip();
        using (var pen = new Pen(fm ? fc : err ? Red : m.Loop ? Color.FromArgb(255, 150, 40) : T.Line, fm || err || m.Loop ? 2.5f : 1)) gr.DrawPath(pen, path);
        if (mk)   // empty circle on the header; a colour inside = the mark
        {
            var mr = MarkR(m); bool has = !string.IsNullOrEmpty(m.Mark);
            using (var rp = new Pen(has ? MC(m.Mark) : T.Dim, 1.6f)) gr.DrawEllipse(rp, mr.X + 1, mr.Y + 1, mr.Width - 2, mr.Height - 2);
            if (has) gr.FillEllipse(new SolidBrush(MC(m.Mark)), mr.X + 4, mr.Y + 4, mr.Width - 8, mr.Height - 8);
        }
        else gr.FillEllipse(new SolidBrush(err ? Red : T.Accent), r.X + 12, r.Y + 12, 8, 8);
        float nx = mk ? 30 : 26, right = err ? (qk ? W - 96 : W - 124) : (qk ? W - 72 : W - 34);
        gr.DrawString(m.Name, FB, new SolidBrush(T.Text), new RectangleF(r.X + nx, r.Y + 7, right - nx, 20), sf);
        if (err)
        {
            float bx = r.X + (qk ? W - 88 : W - 112);
            gr.FillEllipse(new SolidBrush(Red), bx, r.Y + 8, 16, 16);
            using (var wp = new Pen(Color.White, 2)) { gr.DrawLine(wp, bx + 4, r.Y + 12, bx + 12, r.Y + 20); gr.DrawLine(wp, bx + 12, r.Y + 12, bx + 4, r.Y + 20); }
            if (!qk) gr.DrawString(Loc.T("error"), FB, new SolidBrush(Red), bx + 20, r.Y + 7);
            gr.DrawString(bad ? Loc.T("Module corrupted") : m.Error, bad ? F9 : F8, new SolidBrush(Color.FromArgb(255, 150, 150)), new RectangleF(r.X + 14, r.Y + 40, W - 26, H - 48));
        }
        else
        {
            if (m.Loop) gr.DrawString(Loc.T("↻ runs continuously"), F85, new SolidBrush(Color.FromArgb(255, 170, 70)), r.X + 14, r.Y + 38);
            var lines = (m.Script ?? "").Split('\n').Where(s => s.Trim() != "" && !s.TrimStart().StartsWith("#")).Take(3).Select(s => s.TrimEnd().Replace("\t", "    ")).ToList();
            if (lines.Count == 0) gr.DrawString(Loc.T("empty — click to write code"), F9, new SolidBrush(T.Dim), r.X + 14, r.Y + 62);
            for (int i = 0; i < lines.Count; i++) gr.DrawString(lines[i], FC, Brushes.Silver, new RectangleF(r.X + 14, r.Y + 58 + i * 18, W - 26, 18), sf);
        }
        if (qk) DrawQuick(gr, m);
        if (hov == m && mode != Mode.Wire)
        {
            if (!qk)   // only the delete button (the quick actions replace it)
            {
                var d = BtnDel(m);
                gr.FillEllipse(new SolidBrush(Color.FromArgb(225, 70, 70)), d);
                var cf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                if (Icons.Get("delete", 12) is Bitmap dbm) gr.DrawImage(dbm, d.X + 2, d.Y + 2, 12, 12); else gr.DrawString("🗑", new Font("Segoe UI Emoji", 7), Brushes.White, d.X + 8, d.Y + 8, cf);
            }
            if (!m.Loop) { var pg = Port(m, true); gr.FillEllipse(new SolidBrush(Color.FromArgb(80, 210, 120)), pg.X - 7, pg.Y - 7, 14, 14); gr.DrawString(Loc.T("next"), F8, new SolidBrush(T.Dim), pg.X + 10, pg.Y - 8); }
            { var po = Port(m, false); gr.FillEllipse(new SolidBrush(Color.FromArgb(255, 150, 40)), po.X - 7, po.Y - 7, 14, 14); gr.DrawString(Loc.T("together"), F8, new SolidBrush(T.Dim), po.X + 10, po.Y - 8); }
        }
        if (mode == Mode.Wire && m != wireFrom && !(wireGreen && m.Loop)) { var ip = InPt(m); gr.FillEllipse(new SolidBrush(wireGreen ? Color.FromArgb(80, 210, 120) : Color.FromArgb(255, 150, 40)), ip.X - 8, ip.Y - 8, 16, 16); }
        if (fd) gr.FillPath(new SolidBrush(Color.FromArgb(150, T.Bg)), path);   // filter on: other modules are dimmed but still visible
    }
    // three grey dots on the header; hover → red / yellow / green buttons with icons (like the window buttons on macOS)
    void DrawQuick(Graphics gr, Mod m)
    {
        bool open = quickMod == m;
        for (int i = 0; i < 3; i++)
        {
            var sl = QSlot(m, i);
            if (!open) { gr.FillEllipse(new SolidBrush(Color.FromArgb(140, 128, 132, 142)), sl.X + 4, sl.Y + 4, 8, 8); continue; }
            gr.FillEllipse(new SolidBrush(i == 0 ? Color.FromArgb(235, 85, 80) : i == 1 ? Color.FromArgb(245, 190, 60) : Color.FromArgb(70, 200, 95)), sl);
            using var ip = new Pen(Color.FromArgb(150, 25, 25, 30), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }; float cx = sl.X + 8, cy = sl.Y + 8;
            if (i == 0) { gr.DrawLine(ip, cx - 3, cy - 3, cx + 3, cy + 3); gr.DrawLine(ip, cx + 3, cy - 3, cx - 3, cy + 3); }   // delete
            else if (i == 1) { gr.DrawLine(ip, cx - 3.5f, cy + 3.5f, cx + 2.5f, cy - 2.5f); gr.DrawLine(ip, cx + 0.5f, cy - 4.5f, cx + 4.5f, cy - 0.5f); }   // edit (pencil)
            else { gr.DrawRectangle(ip, cx - 4.5f, cy - 1.5f, 5.5f, 5.5f); gr.DrawRectangle(ip, cx - 1, cy - 4.5f, 5.5f, 5.5f); }   // duplicate
        }
    }
    // square button under the title: shows the colours that are really used; the chosen one dims the other modules; it turns into a cross
    void DrawFilterUi(Graphics gr)
    {
        if (!Dbg.Marks) return;
        if (markFilter != null && !Mods.Any(m => string.Equals(m.Mark, markFilter, StringComparison.OrdinalIgnoreCase))) markFilter = null;
        var b = FilterBtn; bool active = markFilter != null; var mc = active ? MC(markFilter) : T.Line;
        if (!active && filtHov)
        {
            var u = UsedMarks(); var ar = FilterArea();
            using (var pth = T.RR(new RectangleF(ar.X, ar.Y, ar.Width, ar.Height), 4)) { gr.FillPath(new SolidBrush(T.Panel2), pth); using var bp = new Pen(T.Line); gr.DrawPath(bp, pth); }
            if (u.Count == 0) TextRenderer.DrawText(gr, Loc.T("no marks yet.."), F9, new Point(b.Right + 8, b.Y + 4), T.Dim);
            else for (int i = 0; i < u.Count; i++) gr.FillEllipse(new SolidBrush(MC(u[i])), b.Right + 8 + i * 26, b.Y + 2, 20, 20);
        }
        gr.FillRectangle(new SolidBrush(active ? Color.FromArgb(70, mc) : T.Panel2), b);
        using (var bp = new Pen(active ? mc : T.Line, active ? 2 : 1)) gr.DrawRectangle(bp, b);
        using var ip = new Pen(T.Text, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        if (active) { gr.DrawLine(ip, b.X + 7, b.Y + 7, b.Right - 7, b.Bottom - 7); gr.DrawLine(ip, b.Right - 7, b.Y + 7, b.X + 7, b.Bottom - 7); }
        else { gr.DrawLine(ip, b.X + 5, b.Y + 7, b.Right - 5, b.Y + 7); gr.DrawLine(ip, b.X + 8, b.Y + 12, b.Right - 8, b.Y + 12); gr.DrawLine(ip, b.X + 10, b.Y + 17, b.Right - 10, b.Y + 17); }
    }
    void Duplicate(Mod t)
    {
        var n = JsonSerializer.Deserialize<Mod>(JsonSerializer.Serialize(t, U.Opt), U.Opt); Push(); n.Id = NextId(); n.Name += " copy"; n.X = t.X + 30; n.Y = t.Y + 30; Mods.Add(n); sel = n; Invalidate();
    }
    void ShowMarks(Mod m, Point at)
    {
        var dd = new ToolStripDropDown { AutoClose = true, Padding = Padding.Empty, Margin = Padding.Empty, DropShadowEnabled = false };
        var pick = new MarkPick(hex => { dd.Close(); Push(); m.Mark = hex ?? ""; Invalidate(); }, m.Mark);
        dd.Items.Add(new ToolStripControlHost(pick) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = pick.Size }); dd.Show(this, new Point(at.X, at.Y + 6));
    }
    sealed class MarkPick : Control   // a row of coloured circles; the first one clears the mark
    {
        readonly Action<string> pick; readonly string cur; int hot = -1;
        public MarkPick(Action<string> pick, string cur) { this.pick = pick; this.cur = cur ?? ""; DoubleBuffered = true; BackColor = T.Panel2; Size = new Size(14 + (MarkCols.Length + 1) * 28, 40); Cursor = Cursors.Hand; }
        Rectangle Slot(int i) => new(12 + i * 28, 9, 22, 22);
        int HitAt(Point p) { for (int i = 0; i <= MarkCols.Length; i++) if (Slot(i).Contains(p)) return i; return -1; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(T.Panel2); using (var bd = new Pen(T.Line)) g.DrawRectangle(bd, 0, 0, Width - 1, Height - 1);
            for (int i = 0; i <= MarkCols.Length; i++)
            {
                var r = Slot(i); if (i == hot) r.Inflate(2, 2);
                if (i == 0) { using var p1 = new Pen(T.Dim, 1.8f); g.DrawEllipse(p1, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2); g.DrawLine(p1, r.X + 5, r.Bottom - 5, r.Right - 5, r.Y + 5); }
                else { g.FillEllipse(new SolidBrush(MC(MarkCols[i - 1])), r); if (string.Equals(cur, MarkCols[i - 1], StringComparison.OrdinalIgnoreCase)) { using var wp = new Pen(Color.White, 2); g.DrawEllipse(wp, r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6); } }
            }
        }
        protected override void OnMouseMove(MouseEventArgs e) { int h = HitAt(e.Location); if (h != hot) { hot = h; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { int h = HitAt(e.Location); if (h >= 0) pick(h == 0 ? "" : MarkCols[h - 1]); }
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (unsupported) return; mouse = ToW(e.Location);
        if (mode == Mode.Pan) { panX += e.X - lastS.X; panY += e.Y - lastS.Y; lastS = e.Location; }
        else if (mode == Mode.Move && sel != null) { if (Dist(down, mouse) > 3) moved = true; sel.X = mouse.X - grab.X; sel.Y = mouse.Y - grab.Y; if (moved) DragOut?.Invoke(sel, PointToScreen(e.Location)); }
        else if (mode == Mode.None) { filtHov = Dbg.Marks && FilterArea().Contains(e.Location); hov = filtHov ? null : At(mouse); hovL = hov == null && !filtHov ? WireAt(mouse) : null; quickMod = Dbg.Quick && hov != null && QArea(hov).Contains(mouse) ? hov : null; } else if (Dist(down, mouse) > 3) moved = true;
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e) { if (mode == Mode.None) { hov = null; hovL = null; filtHov = false; quickMod = null; Invalidate(); } }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (unsupported) return; float nz = Math.Clamp(zoom * (e.Delta > 0 ? 1.1f : 1 / 1.1f), 0.3f, 2.5f);
        panX = e.X - (e.X - panX) * nz / zoom; panY = e.Y - (e.Y - panY) * nz / zoom; zoom = nz; Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (unsupported) return;
        if (e.Button == MouseButtons.Left && Dbg.Marks && FilterArea().Contains(e.Location))   // the mark filter (square button under the title)
        {
            if (markFilter != null) { if (FilterBtn.Contains(e.Location)) { markFilter = null; filtHov = false; Invalidate(); } return; }
            var used = UsedMarks(); var fb = FilterBtn;
            for (int k = 0; k < used.Count; k++) if (new Rectangle(fb.Right + 8 + k * 26, fb.Y + 2, 20, 20).Contains(e.Location)) { markFilter = used[k]; filtHov = false; Invalidate(); return; }
            return;
        }
        Focus(); lastS = e.Location; var wp = ToW(e.Location); lastClick = wp; down = wp; moved = false; var m = At(wp);
        if (e.Button == MouseButtons.Right)
        {
            if (m == null && WireAt(wp) is Lnk wl) { sel = null; WireMenu(wl).Show(this, e.Location); return; }   // right-click a wire → delete it
            sel = m; (m == null ? CanvasMenu() : ModMenu(m)).Show(this, e.Location); return;
        }
        if (e.Button == MouseButtons.Middle) { mode = Mode.Pan; return; }
        sel = m; Invalidate(); if (m == null) { mode = Mode.Pan; return; }
        if (Dbg.Marks && MarkR(m).Contains(wp)) { ShowMarks(m, e.Location); return; }   // the circle on the header → pick a mark
        if (Dbg.Quick) for (int qi = 0; qi < 3; qi++) if (QSlot(m, qi).Contains(wp)) { if (qi == 0) Delete(m); else if (qi == 1) ModMenu(m).Show(this, e.Location); else Duplicate(m); return; }   // quick actions: delete / edit (same menu as right click) / duplicate
        foreach (bool green in new[] { true, false })
            if ((!green || !m.Loop) && Dist(Port(m, green), wp) < 12) { mode = Mode.Wire; wireFrom = m; wireGreen = green; return; }
        if (!Dbg.Quick && BtnDel(m).Contains(wp)) { Delete(m); return; }
        onTitle = wp.Y < m.Y + TH; mode = Mode.Move; grab = new PointF(wp.X - m.X, wp.Y - m.Y);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (unsupported) return; var wp = ToW(e.Location);
        if (mode == Mode.Wire) { var t = At(wp); if (t != null && t != wireFrom) Link(wireFrom, t, wireGreen); }
        else if (mode == Mode.Move && sel != null)
        {
            if (moved && DropOut != null && DropOut(sel, Cursor.Position)) { DragOut?.Invoke(null, Point.Empty); mode = Mode.None; hov = null; Invalidate(); return; }   // moved to another object
            if (moved) Push();
            else if (onTitle) Rename(sel);
            else Open?.Invoke(sel, RectangleToScreen(new Rectangle((int)(sel.X * zoom + panX), (int)(sel.Y * zoom + panY), (int)(W * zoom), (int)(H * zoom))));
        }
        DragOut?.Invoke(null, Point.Empty); mode = Mode.None; hov = At(wp); Invalidate();
    }
    ContextMenuStrip CanvasMenu()
    {
        var m = new LMenu();
        m.Items.Add("Create new module", null, (s, e) => NewModule(lastClick.X, lastClick.Y));
        m.Items.Add(Loc.F("Delete all modules ({0})", Mods.Count), null, (s, e) => DeleteAll());
        m.Items.Add("Paste", null, (s, e) => Paste(lastClick)).Enabled = clip != null;
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add("Undo (Ctrl+Z)", null, (s, e) => UndoReq?.Invoke()); m.Items.Add("Redo (Ctrl+Y)", null, (s, e) => RedoReq?.Invoke());
        return m;
    }
    ContextMenuStrip ModMenu(Mod t)
    {
        var m = new LMenu(); Mod Copy() => JsonSerializer.Deserialize<Mod>(JsonSerializer.Serialize(t, U.Opt), U.Opt);
        m.Items.Add("Rename", null, (s, e) => Rename(t)); m.Items.Add("Delete", null, (s, e) => Delete(t));
        m.Items.Add("Copy", null, (s, e) => clip = Copy());
        m.Items.Add("Paste", null, (s, e) => Paste(new PointF(t.X + 30, t.Y + 30))).Enabled = clip != null;
        m.Items.Add("Duplicate", null, (s, e) => { clip = Copy(); Paste(new PointF(t.X + 30, t.Y + 30)); });
        var link = new ToolStripMenuItem("Link with…");
        foreach (var o in Mods.Where(x => x != t))
        {
            var it = new ToolStripMenuItem(o.Name);
            it.DropDownItems.Add("Green (pass on)", null, (s, e) => Link(t, o, true)); it.DropDownItems.Add("Orange (work together)", null, (s, e) => Link(t, o, false)); link.DropDownItems.Add(it);
        }
        link.Enabled = link.DropDownItems.Count > 0; m.Items.Add(link); m.Items.Add(new ToolStripSeparator());
        m.Items.Add("Run module separately", null, (s, e) => Status?.Invoke(IsLinked(t) ? Loc.F("\"{0}\" is linked — separate run doesn't work", t.Name) : Loc.F("Module \"{0}\" will start together with the game", t.Name)));
        return m;
    }
    void Paste(PointF at)
    {
        if (clip == null) return; Push(); var n = JsonSerializer.Deserialize<Mod>(JsonSerializer.Serialize(clip, U.Opt), U.Opt);
        n.Id = NextId(); n.Name += " copy"; n.X = at.X; n.Y = at.Y; Mods.Add(n); sel = n; Invalidate();
    }
}

// ═════════ MODULE EDITOR: Script ⇄ Fragments (the same line of code) ═════════
public class ModEditor : Panel
{
    public event Action Closed2; Mod m; Proj p; SObj owner; Rectangle from, to; float t; System.Windows.Forms.Timer timer = new() { Interval = 15 }; Random rnd = new();
    CodeEditor script = new() { Dock = DockStyle.Fill, Checker = ModuleCanvas.Check };   // beta 9: syntax highlighting, line numbers, live error check
    Panel elPane = new() { Dock = DockStyle.Fill, Visible = false }; FlowLayoutPanel flow = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(20), BackColor = T.Bg };
    List<string> lines = new(); List<Fr> map = new(); List<string> cats = new();
    public ModEditor(Mod m, Proj p, Rectangle from, Rectangle to)
    {
        this.m = m; this.p = p; this.from = from; this.to = to; owner = p.Scene.FirstOrDefault(o => o.G.Mods.Contains(m)); Bounds = from; BackColor = T.Bg;
        var top = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = T.Panel, Padding = new Padding(10) };
        var back = new RBtn("←  Back") { Dock = DockStyle.Left, Width = 110 };
        var tabS = new RBtn("Script", true) { Dock = DockStyle.Left, Width = 110 }; var tabE = new RBtn("Fragments") { Dock = DockStyle.Left, Width = 130 };
        top.Controls.Add(tabE); top.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 8 }); top.Controls.Add(tabS); top.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 20 });
        top.Controls.Add(new Label { Text = m.Name, Dock = DockStyle.Left, Width = 200, ForeColor = T.Text, Font = T.Ui(12, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
        top.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 8 }); top.Controls.Add(back);
        var pal = new ListBox { Dock = DockStyle.Left, Width = 340, BackColor = T.Panel, ForeColor = T.Text, BorderStyle = BorderStyle.None, ItemHeight = 30, IntegralHeight = false, DrawMode = DrawMode.OwnerDrawFixed };
        foreach (var grp in Frg.All.Where(x => x.Cat != "Sound Point" || owner is SoundObj).GroupBy(x => x.Cat))
        {
            pal.Items.Add(Loc.T(grp.Key).ToUpper()); map.Add(null); cats.Add(grp.Key);
            foreach (var fr in grp) { pal.Items.Add(Regex.Replace(Loc.T(fr.Title), @"\{\d\}", "…")); map.Add(fr); cats.Add(grp.Key); }
        }
        pal.DrawItem += (s, e) =>
        {
            if (e.Index < 0) return; var g = e.Graphics; var fr = map[e.Index]; var col = BlockRow.CatColor(cats[e.Index]); bool sel = (e.State & DrawItemState.Selected) != 0 && fr != null;
            using (var br = new SolidBrush(sel ? T.Panel2 : T.Panel)) g.FillRectangle(br, e.Bounds);
            if (fr == null) TextRenderer.DrawText(g, (string)pal.Items[e.Index], T.Ui(8.5f, FontStyle.Bold), new Point(e.Bounds.X + 10, e.Bounds.Y + 9), col);
            else { using (var br = new SolidBrush(col)) g.FillEllipse(br, e.Bounds.X + 12, e.Bounds.Y + 11, 8, 8); TextRenderer.DrawText(g, (string)pal.Items[e.Index], T.Ui(10.5f), new Point(e.Bounds.X + 28, e.Bounds.Y + 5), T.Text); }
        };
        pal.DoubleClick += (s, e) => { if (pal.SelectedIndex >= 0 && map[pal.SelectedIndex] != null) AddFr(map[pal.SelectedIndex]); };
        elPane.Controls.Add(flow); elPane.Controls.Add(pal);
        elPane.Controls.Add(new Label { Text = "Double-click an item on the left to add a block. Right-click a block — delete, move up/down, nest. Fragments and Script are the same code: edit here, it changes there. A red field means there's no such object in the scene.", Dock = DockStyle.Bottom, ForeColor = T.Dim, Height = 44, Padding = new Padding(10, 8, 0, 0) });
        script.Text = (m.Script ?? "").Trim() == "" ? Loc.T(U.Template).Replace("\n", "\r\n") : m.Script.Replace("\n", "\r\n"); script.SelectionStart = script.Text.Length;
        Controls.Add(elPane); Controls.Add(script); Controls.Add(top);
        tabS.Click += (s, e) => { elPane.Visible = false; script.Visible = true; tabS.Primary = true; tabE.Primary = false; tabS.Invalidate(); tabE.Invalidate(); };
        tabE.Click += (s, e) => { Load(); Rebuild(); script.Visible = false; elPane.Visible = true; tabS.Primary = false; tabE.Primary = true; tabS.Invalidate(); tabE.Invalidate(); };
        back.Click += (s, e) => Finish();
        Loc.Apply(this); timer.Tick += (s, e) => { t += 0.12f; float k = 1 - (float)Math.Pow(1 - Math.Min(t, 1), 3); Bounds = Lerp(from, to, k); if (t >= 1) timer.Stop(); }; timer.Start();
    }
    static Rectangle Lerp(Rectangle a, Rectangle b, float k) => new((int)(a.X + (b.X - a.X) * k), (int)(a.Y + (b.Y - a.Y) * k), (int)(a.Width + (b.Width - a.Width) * k), (int)(a.Height + (b.Height - a.Height) * k));
    void Finish() { timer.Stop(); var txt = script.Text.Replace("\r", ""); m.Script = Loc.Variants(U.Template).Any(v => v.Trim() == txt.Trim()) || txt.Trim() == "" ? "" : txt; Closed2?.Invoke(); }
    void Load() => lines = script.Text.Replace("\r", "").Split('\n').ToList();
    void Sync() => script.Text = string.Join("\r\n", lines);
    static int Ind(string l) => l.Length - l.TrimStart().Length;
    static bool Blank(string l) => l.Trim() == "" || l.Trim().StartsWith("#");
    int End(int i) { int j = i + 1; while (j < lines.Count && (lines[j].Trim() == "" || Ind(lines[j]) > Ind(lines[i]))) j++; return j; }
    void Rebuild()
    {
        flow.SuspendLayout(); foreach (Control c in flow.Controls.Cast<Control>().ToList()) { flow.Controls.Remove(c); c.Dispose(); }
        for (int i = 0; i < lines.Count; i++)
        {
            if (Blank(lines[i])) continue; int idx = i; var b = new BlockRow(p, owner, lines[i], idx);
            b.Edited += (k, nl) => { lines[k] = nl; Sync(); }; b.ContextMenuStrip = BlockMenu(idx); flow.Controls.Add(b);
        }
        flow.ResumeLayout();
    }
    ContextMenuStrip BlockMenu(int i)
    {
        var mn = new LMenu();
        void Do(Action a) { a(); Sync(); Rebuild(); }
        mn.Items.Add("Delete block", null, (s, e) => Do(() => lines.RemoveRange(i, End(i) - i)));
        mn.Items.Add("Up", null, (s, e) => Do(() =>
        {
            int ind = Ind(lines[i]), k = i - 1; while (k >= 0 && (Blank(lines[k]) || Ind(lines[k]) > ind)) k--; if (k < 0 || Ind(lines[k]) != ind) return;
            int j = End(i); var blk = lines.GetRange(i, j - i); lines.RemoveRange(i, j - i); lines.InsertRange(k, blk);
        }));
        mn.Items.Add("Down", null, (s, e) => Do(() =>
        {
            int j = End(i); if (j >= lines.Count || Ind(lines[j]) != Ind(lines[i])) return; int j2 = End(j);
            var blk = lines.GetRange(i, j - i); lines.RemoveRange(i, j - i); lines.InsertRange(j2 - blk.Count, blk);
        }));
        mn.Items.Add("Nest (indent +)", null, (s, e) => Do(() => { for (int k = i; k < End(i); k++) if (lines[k].Trim() != "") lines[k] = "    " + lines[k]; }));
        mn.Items.Add("Un-nest", null, (s, e) => Do(() => { if (Ind(lines[i]) < 4) return; for (int k = i; k < End(i); k++) if (lines[k].StartsWith("    ")) lines[k] = lines[k].Substring(4); }));
        return mn;
    }
    // Adding a block: opening blocks get a body (pass) at once, the next block replaces it - the code is always valid
    void AddFr(Fr f)
    {
        var a = new string[f.K.Length];
        for (int i = 0; i < a.Length; i++) a[i] = f.K[i] == "id" ? "t" + rnd.Next(100, 999) : f.K[i] == "obj" ? Frg.DefaultObj(p, owner) : f.K[i] == "msg" ? Frg.DefaultMsg(p) : f.K[i] == "module" ? (Frg.ModuleNames(p, owner).FirstOrDefault() ?? "") : f.K[i] == "ach" ? (p.Ach.Items.FirstOrDefault()?.Id ?? "") : f.D[i];
        Load(); while (lines.Count > 0 && lines[^1].Trim() == "") lines.RemoveAt(lines.Count - 1);
        int ind = 0, lastIdx = lines.FindLastIndex(l => !Blank(l)); bool top = f.Id == "upd" || f.Id == "on";
        if (lastIdx >= 0 && !top)
        {
            var last = lines[lastIdx];
            if (last.Trim() == "pass" && lastIdx > 0)
            {
                int pi = lines.FindLastIndex(lastIdx - 1, l => !Blank(l));
                if (pi >= 0 && lines[pi].TrimEnd().EndsWith(":") && Ind(lines[pi]) < Ind(last)) { lines.RemoveAt(lastIdx); lastIdx = pi; last = lines[pi]; }
            }
            ind = Ind(last); if (last.TrimEnd().EndsWith(":")) ind += 4;
        }
        if (top && lastIdx >= 0) lines.Add("");
        lines.Add(new string(' ', ind) + Frg.Make(f, a));
        if (Frg.Opens(f)) lines.Add(new string(' ', ind + 4) + "pass");
        Sync(); Rebuild();
    }
}
// One block look: dark card, colored stripe and category icon, fields in one style
class BlockRow : Panel
{
    public event Action<int, string> Edited; Image img; Fr f; Color cat = Color.FromArgb(142, 142, 147);
    public static Color CatColor(string c) => c switch
    {
        "Events" => Color.FromArgb(255, 159, 10), "Movement" => Color.FromArgb(10, 132, 255), "Physics" => Color.FromArgb(255, 112, 67), "Camera" => Color.FromArgb(100, 210, 255),
        "Properties" => Color.FromArgb(191, 90, 242), "Messages" => Color.FromArgb(48, 209, 88), "Objects" => Color.FromArgb(255, 69, 58), "Modules" => Color.FromArgb(172, 142, 104),
        "Systems" => Color.FromArgb(255, 214, 10), "Effects" => Color.FromArgb(255, 105, 180), "Appearance" => Color.FromArgb(64, 200, 224), "Variables" => Color.FromArgb(120, 130, 255), "World" => Color.FromArgb(52, 199, 89), "Sound" => Color.FromArgb(90, 200, 250), "Sound Point" => Color.FromArgb(90, 200, 250), "System Parameters" => Color.FromArgb(175, 130, 255), "PWE Achievements" => Color.FromArgb(255, 196, 64), "Android (Beta)" => Color.FromArgb(61, 220, 132), _ => Color.FromArgb(142, 142, 147)
    };
    static string Glyph(string c) => c switch { "Events" => "⚡", "Movement" => "➜", "Physics" => "◎", "Camera" => "◉", "Properties" => "⚙", "Messages" => "✉", "Objects" => "▣", "Modules" => "❖", "Systems" => "☼", "Effects" => "✦", "Appearance" => "◐", "Variables" => "=", "System Parameters" => "▭", "PWE Achievements" => "★", "Android (Beta)" => "▯", _ => "›" };
    public BlockRow(Proj proj, SObj owner, string line, int idx)
    {
        int ind = line.Length - line.TrimStart().Length; var text = line.Trim();
        Height = 48; Width = 900; Margin = new Padding(ind / 4 * 32, 0, 0, 6); DoubleBuffered = true; BackColor = T.Bg; int x = 54;
        var pr = Frg.Parse(text);
        if (pr == null)
        {
            var tb = Edit(text, "raw", proj, owner); tb.SetBounds(x, 10, 660, 28); tb.Font = new Font("Consolas", 10);
            tb.TextChanged += (s, e) => Edited?.Invoke(idx, new string(' ', ind) + tb.Text); Controls.Add(tb);
        }
        else
        {
            f = pr.Value.f; cat = CatColor(f.Cat); var a = pr.Value.a; try { img = Image.FromFile(Path.Combine(U.Asset("Icons"), f.Icon)); } catch { }
            foreach (var part in Regex.Split(Loc.T(f.Title), @"(\{\d\})"))
            {
                if (part == "") continue; var mt = Regex.Match(part, @"^\{(\d)\}$");
                if (!mt.Success) { int w = TextRenderer.MeasureText(part, T.Ui(10.5f)).Width; Controls.Add(new Label { Text = part, Left = x, Top = 0, Width = w, Height = 48, TextAlign = ContentAlignment.MiddleLeft, ForeColor = T.Text, Font = T.Ui(10.5f), BackColor = T.Panel2 }); x += w - 4; }
                else
                {
                    int k = int.Parse(mt.Groups[1].Value); string kind = f.K[k]; var c = Edit(a[k], kind, proj, owner); c.Left = x; c.Top = 10; Controls.Add(c); x += c.Width + 6; Validate(c, kind, proj);
                    c.TextChanged += (s, e) => { a[k] = c.Text; Validate(c, kind, proj); Edited?.Invoke(idx, new string(' ', ind) + Frg.Make(f, a)); };
                }
            }
        }
    }
    static void Validate(Control c, string kind, Proj proj)
    {
        bool bad = kind == "obj" ? c.Text == "" || !Frg.Names(proj).Contains(c.Text) : kind is "msg" or "title" && c.Text.Trim() == "" || kind == "ach" && proj.Ach.Find(c.Text) == null;
        c.ForeColor = bad ? Color.FromArgb(255, 120, 120) : T.Text;
    }
    static string[] Items(string kind, Proj proj, SObj owner) => kind switch
    {
        "key" => Frg.KeyList, "msg" => Frg.Messages(proj).ToArray(), "obj" => Frg.Names(proj).ToArray(), "kind" => Frg.KindList, "prop" => Frg.Props,
        "filter" => Enum.GetNames(typeof(ColorFilter)), "module" => Frg.ModuleNames(proj, owner).ToArray(), "bool" => new[] { "True", "False" }, "gmode" => new[] { "Normal", "Zero", "Reverse" }, "sound" => Frg.SoundFiles().ToArray(), "asset" => Frg.AssetFiles().ToArray(), "dir" => new[] { "left", "right", "up", "down" }, "abtn" => new[] { "A", "B" }, "ach" => proj.Ach.Items.Select(q => q.Id).ToArray(), "body" => Enum.GetNames(typeof(BodyType)), _ => null
    };
    static Control Edit(string v, string kind, Proj proj, SObj owner)
    {
        var items = Items(kind, proj, owner);
        if (items != null)
        {
            var cb = new ComboBox { Text = v, Width = kind is "kind" or "bool" ? 100 : kind is "key" or "prop" or "body" ? 120 : kind == "asset" ? 190 : 160, Font = T.Ui(10), FlatStyle = FlatStyle.Flat, BackColor = T.Bg, ForeColor = T.Text };
            cb.Items.AddRange(items); return cb;
        }
        return new TextBox { Text = v, Width = kind == "num" ? 64 : kind is "raw" or "title" ? 200 : 170, Font = T.Ui(10), BorderStyle = BorderStyle.FixedSingle, BackColor = T.Bg, ForeColor = T.Text };
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(T.Bg);
        using (var path = T.RR(new RectangleF(1, 1, Width - 3, Height - 3), 14)) { using var b = new SolidBrush(T.Panel2); g.FillPath(b, path); }
        using (var bar = T.RR(new RectangleF(1, 8, 5, Height - 17), 2)) { using var b = new SolidBrush(cat); g.FillPath(b, bar); }
        if (img != null) g.DrawImage(img, 17, 12, 24, 24);
        else if (f != null && Icons.Get("cat_" + f.Cat.ToLower().Replace(" ", "_"), 24) is Bitmap cbm) g.DrawImage(cbm, 17, 12, 24, 24);
        else { using var b = new SolidBrush(Color.FromArgb(60, cat)); g.FillEllipse(b, 15, 11, 26, 26); TextRenderer.DrawText(g, f == null ? "‹›" : Glyph(f.Cat), T.Ui(10, FontStyle.Bold), new Rectangle(15, 11, 26, 26), cat, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); }
    }
}

// ═════════ EXPORT: build settings window ═════════
public class BuildCfg { public string ExeName = "Game", Title = "Game"; public bool Fullscreen = true, Splash = true, IncludeSources; public int Width = 1280, Height = 720; }
public class ExportForm : Form
{
    public BuildCfg Cfg = new(); public string OutDir = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
    TextBox exe, title, outp, w, h; CheckBox full, splash, src;
    static string San(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Trim(); }
    public ExportForm(string name)
    {
        Text = "Build To Exe — export settings"; ClientSize = new Size(520, 480); StartPosition = FormStartPosition.CenterParent; BackColor = T.Bg; ForeColor = T.Text; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = T.Ui(10);
        Label L(string t, int y) => new() { Text = t, Left = 24, Top = y, Width = 470, Height = 22 };
        TextBox TB(string v, int y, int wd) => new() { Text = v, Left = 24, Top = y, Width = wd, BackColor = T.Panel2, ForeColor = T.Text, BorderStyle = BorderStyle.FixedSingle, Font = T.Ui(10.5f) };
        CheckBox CB(string t, bool v, int y) => new() { Text = t, Checked = v, Left = 24, Top = y, Width = 470, Height = 26, ForeColor = T.Text };
        exe = TB(San(name), 48, 360); title = TB(name, 112, 470); outp = TB(OutDir, 176, 370);
        var browse = new RBtn("Browse…") { Left = 404, Top = 172, Width = 90, Height = 32 };
        browse.Click += (s, e) => { using var d = new FolderBrowserDialog { Description = "Where to save the game?" }; if (d.ShowDialog() == DialogResult.OK) outp.Text = d.SelectedPath; };
        full = CB("Run fullscreen", true, 220); w = TB("1280", 286, 90); h = TB("720", 286, 90); h.Left = 134; w.Enabled = h.Enabled = false;
        full.CheckedChanged += (s, e) => w.Enabled = h.Enabled = !full.Checked;
        splash = CB("Show SplashScreen on start", true, 330); src = CB("Include sources (objects/*.json and modules/*.pws) in the game", false, 362);
        var ok = new RBtn("Build", true) { Left = 24, Top = 420, Width = 230, Height = 42 }; var cancel = new RBtn("Cancel") { Left = 264, Top = 420, Width = 230, Height = 42 };
        cancel.Click += (s, e) => DialogResult = DialogResult.Cancel;
        ok.Click += (s, e) =>
        {
            var n = San(exe.Text); if (n == "" || !Directory.Exists(outp.Text)) { MessageBox.Show(Loc.T("Enter an EXE name and choose an existing folder.")); return; }
            int.TryParse(w.Text, out var ww); int.TryParse(h.Text, out var hh);
            Cfg = new BuildCfg { ExeName = n, Title = title.Text.Trim() == "" ? n : title.Text.Trim(), Fullscreen = full.Checked, Splash = splash.Checked, IncludeSources = src.Checked, Width = Math.Max(320, ww), Height = Math.Max(240, hh) };
            OutDir = outp.Text; DialogResult = DialogResult.OK;
        };
        Controls.AddRange(new Control[] { L("EXE file name (without .exe)", 24), exe, L("Game window title", 88), title, L("Output folder (a game folder will be created inside)", 152), outp, browse, full, L("Window size (width × height), if not fullscreen", 256), w, h, splash, src, ok, cancel });
        AcceptButton = ok; Loc.Apply(this);
    }
}

// ═════════ PARTICLES ═════════
// (ParticleSim — the particle simulation — moved to Core\Particles.cs; drawing: ParticleDraw.cs)

// ═════════ SCENE: live, edited right in the mini-window ═════════
public class SceneView : Control
{
    Proj p; bool edit; string dir; public Game G; public SObj Sel; public event Action<SObj> Picked; public event Action Changed, Committed, Quit;
    public Action<string> Log = s => { }; public Action<string, int, string> ModError; public Action<string, int, int> LinkFired;
    public Action<string, int, int> WindowReq; public Action<System.Drawing.Icon> IconReq;   // beta 6: the form that hosts the game (GameWindow / PlayerForm) subscribes
    public bool Away;   // full run is open in another window: this view stays idle (no second render, no lighting cost)
    enum Drg { None, Move, E, S, SE, Rot, Pan } Drg drg; SObj drag; PointF off; Point lastM; bool dirty; float ez = 1, ex = 640, ey = 360;
    System.Windows.Forms.Timer tm = new() { Interval = 33 }; DateTime last = DateTime.Now; Dictionary<string, Image> cache = new(); ParticleSim edSim = new();
    Bitmap lmL, lmG, lmT, lmO; Gfx gfx; bool lmDirty = true, gfxFailed; int gfxFails; float lk = 0.5f, perf = 1f; bool cleanShot, lightStale; DateTime lastBuild = DateTime.MinValue; CamObj camC; (float s, float cx, float cy) vc; int lightSig, frames, fps; byte[] bufL, bufG, bufO, bufT; DateTime fpsT = DateTime.Now; static readonly Font FRun = T.Ui(9, FontStyle.Bold);
    bool consoleOpen; string input = ""; List<string> hist = new(); int hpos;
    public bool ConsoleOpen => consoleOpen;
    public SceneView(Proj p, bool edit, string dir)
    {
        this.p = p; this.edit = edit; this.dir = dir; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque, true); ResizeRedraw = true;   // DirectX draws the whole control, GDI must not touch it
        BackColor = T.Panel;
        tm.Tick += (s, e) =>
        {
            var n = DateTime.Now; float dt = Math.Min(0.05f, (float)(n - last).TotalSeconds); last = n;
            if (G != null) { G.Tick(dt); if (G.RestartReq) { var keepG = G.RestartKeep ? G.Globals : null; var cs = G.SceneName; StopPlay(); Play(cs); if (keepG != null && G != null) G.Globals = keepG; } else if (G.SceneReq != null) { var ns = G.SceneReq; var keepS = G.SceneKeep ? G.Globals : null; StopPlay(); Play(ns); if (keepS != null && G != null) G.Globals = keepS; } else if (G.Quit) { tm.Stop(); Quit?.Invoke(); } Invalidate(); }
            else if (edit && !Away) { edSim.Update(p.Scene, dt); if (lightStale || p.Scene.Any(o => o is ParticleObj)) Invalidate(); }
        };
        if (edit) tm.Start();
    }
    public void Play(string scene = null)
    {
        G = new Game(p, dir, s => Log(s), (o, id, m) => ModError?.Invoke(o, id, m), (o, a, b) => LinkFired?.Invoke(o, a, b), scene); G.Mouse = WorldMouse; G.ToWorldFn = (x, y) => { RefreshView(); return ToWorld(x, y); }; G.AchGiven = ach => toaster.Enqueue(ach); G.WindowReq = (t, w, h) => WindowReq?.Invoke(t, w, h); G.IconApply = path => IconReq?.Invoke(WinCtl.LoadIcon(path)); G.MasterVolume = () => Loc.S.Master / 100f; G.TextWidth = HudMeasure; consoleOpen = p.Console.Enabled && p.Console.VisibleOnStart; G.InputBlocked = consoleOpen;
        last = DateTime.Now; tm.Interval = Math.Max(8, 1000 / Math.Max(15, Loc.S.FpsLimit)); tm.Start(); Focus();
    }
    public void StopPlay() { G?.Dispose(); G = null; consoleOpen = false; if (edit) tm.Interval = 33; else tm.Stop(); Invalidate(); }
    bool Playing => G != null; List<SObj> Objs => G != null ? G.Objs : p.Scene;
    ColorFilter Flt => G != null ? G.Filter : p.Filter; float BloomS => G != null ? G.BloomStrength : (p.Bloom ? p.BloomStrength : 0);
    void RefreshView()
    {
        camC = Objs.OfType<CamObj>().FirstOrDefault(); vc = (Width / 1280f * ez, ex, ey); if ((Playing || cleanShot) && camC != null) vc = (Width / 1280f * Math.Max(0.1f, camC.Zoom), camC.X, camC.Y);
        if (G != null) { G.ScreenW = Width; G.ScreenH = Height; }
        if (Playing && G != null && G.ShakeT > 0 && G.ShakeP > 0)   // cam_shake(power, seconds)
        {
            float amp = G.ShakeP * (G.ShakeT / G.ShakeD) / Math.Max(0.1f, vc.s);
            vc = (vc.s, vc.cx + (float)((Random.Shared.NextDouble() - .5) * 2 * amp), vc.cy + (float)((Random.Shared.NextDouble() - .5) * 2 * amp));
        }
    }
    (float s, float cx, float cy) View() => vc;
    PointF ToScr(float x, float y) { var v = View(); return new((x - v.cx) * v.s + Width / 2f, (y - v.cy) * v.s + Height / 2f); }
    PointF ToWorld(float x, float y) { var v = View(); return new((x - Width / 2f) / v.s + v.cx, (y - Height / 2f) / v.s + v.cy); }
    public PointF WorldMouse() { RefreshView(); var m = PointToClient(Cursor.Position); return ToWorld(m.X, m.Y); }
    Image Tex(SObj o)
    {
        if (string.IsNullOrEmpty(o.Texture)) return null; var path = Path.Combine(dir ?? U.CurDir, o.Texture);
        if (cache.TryGetValue(path, out var im)) { if (im != null || (DateTime.UtcNow - missAt[path]).TotalSeconds < 2) return im; }
        try { using var fs = File.OpenRead(path); im = new Bitmap(Image.FromStream(fs)); } catch { im = null; }
        cache[path] = im; if (im == null) missAt[path] = DateTime.UtcNow; return im;
    }
    readonly Dictionary<string, DateTime> missAt = new(); static TextureBrush chkBrush;
    static TextureBrush Checker()   // placeholder for a missing texture: acid green + black
    {
        if (chkBrush != null) return chkBrush;
        var bm = new Bitmap(16, 16); using (var g = Graphics.FromImage(bm)) { g.Clear(Color.Black); using var b = new SolidBrush(Color.FromArgb(57, 255, 20)); g.FillRectangle(b, 0, 0, 8, 8); g.FillRectangle(b, 8, 8, 8, 8); }
        return chkBrush = new TextureBrush(bm, WrapMode.Tile);
    }
    public Bitmap Snapshot(int w, int h)   // clean frame from the camera (no grid or frames) - for the project cover
    {
        if (Width < 40 || Height < 40 || !IsHandleCreated || !EnsureGfx()) return null; cleanShot = true; RefreshView();
        try
        {
            gfx.Begin(); gfx.UseOffscreen(true); Render(gfx); gfx.UseOffscreen(false);
            if (!gfx.End(false)) { DropGfx(); return null; }
            using var full = gfx.ReadOffscreen(); if (full == null) return null;
            float ar = 16f / 9f; var src = (float)Width / Height > ar ? new RectangleF((Width - Height * ar) / 2, 0, Height * ar, Height) : new RectangleF(0, (Height - Width / ar) / 2, Width, Width / ar);
            var bmp = new Bitmap(w, h); using (var g2 = Graphics.FromImage(bmp)) { g2.InterpolationMode = InterpolationMode.HighQualityBicubic; g2.DrawImage(full, new RectangleF(0, 0, w, h), src, GraphicsUnit.Pixel); } return bmp;
        }
        catch { DropGfx(); return null; }
        finally { cleanShot = false; RefreshView(); }
    }
    // ── geometry of rotated objects ──
    PointF[] Corners(SObj o)
    {
        double a = o.Rotation * Math.PI / 180, ca = Math.Cos(a), sa = Math.Sin(a); float hw = o.W / 2, hh = o.H / 2;
        var l = new[] { (-hw, -hh), (hw, -hh), (hw, hh), (-hw, hh) };
        return l.Select(t => ToScr(o.X + (float)(t.Item1 * ca - t.Item2 * sa), o.Y + (float)(t.Item1 * sa + t.Item2 * ca))).ToArray();
    }
    static bool HitLocal(SObj o, PointF w)
    {
        double a = -o.Rotation * Math.PI / 180; float dx = w.X - o.X, dy = w.Y - o.Y;
        float lx = (float)(dx * Math.Cos(a) - dy * Math.Sin(a)), ly = (float)(dx * Math.Sin(a) + dy * Math.Cos(a)); return Math.Abs(lx) <= o.W / 2 && Math.Abs(ly) <= o.H / 2;
    }
    PointF HandleScr(SObj o, int k)
    {
        float s = View().s, hw = o.W * s / 2, hh = o.H * s / 2; PointF l = k switch { 0 => new(hw, 0), 1 => new(0, hh), 2 => new(hw, hh), _ => new(0, -hh - 26) };
        double a = o.Rotation * Math.PI / 180, ca = Math.Cos(a), sa = Math.Sin(a); var c = ToScr(o.X, o.Y);
        return new((float)(c.X + l.X * ca - l.Y * sa), (float)(c.Y + l.X * sa + l.Y * ca));
    }
    // ── drawing ──
    // ── DirectX device: created on first paint, recreated if the GPU driver resets ──
    bool EnsureGfx()
    {
        if (gfx != null) return true; if (gfxFailed || !IsHandleCreated || Width < 2 || Height < 2) return false;
        try { gfx = new Gfx(Handle, Width, Height); lmDirty = true; return true; }
        catch (Exception ex) { gfxFailed = true; Log("DirectX: " + ex.Message); return false; }
    }
    void DropGfx() { try { gfx?.Dispose(); } catch { } gfx = null; lightSig = 0; lmDirty = true; }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnResize(EventArgs e) { base.OnResize(e); if (gfx != null && Width > 1 && Height > 1) { try { gfx.Resize(Width, Height); } catch { DropGfx(); } } }
    protected override void Dispose(bool disposing) { if (disposing) { tm.Stop(); DropGfx(); } base.Dispose(disposing); }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (!EnsureGfx()) { e.Graphics.Clear(T.Panel); TextRenderer.DrawText(e.Graphics, Loc.T("DirectX 11 is not available on this PC"), T.Ui(11, FontStyle.Bold), ClientRectangle, T.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); return; }
        var g = gfx; bool ok;
        try
        {
            g.Resize(Width, Height); g.Begin();
            if (Away) DrawAway(g);
            else
            {
                RefreshView(); bool post = (Playing || p.PreviewLight) && (Flt != ColorFilter.None || BloomS > 0.01f || (Playing && G != null && (G.BlurAmt > 0.01f || Math.Abs(G.Saturation - 1f) > 0.01f))) && Width > 8 && Height > 8;
                if (post) { g.UseOffscreen(true); Render(g); g.UseOffscreen(false); Post(g); } else Render(g);
                if (Playing && G != null) { DrawFx(g); DrawHud(g); if (G.Android.Enabled && G.Android.ShowControls) { G.Touch.W = Width; G.Touch.H = Height; AndroidOverlay.Draw(g, G.Touch, G.Android.ControlsOpacity); } if (toaster.Active) { toaster.Draw(g, Width, Height); Invalidate(); } }
                if (Playing) { frames++; if ((DateTime.Now - fpsT).TotalSeconds >= 1) { fps = frames; frames = 0; fpsT = DateTime.Now; if (fps < 28 && perf > 0.25f) { perf *= 0.8f; lightSig = 0; } } g.Text(Loc.T("● Running · ") + fps + " fps", Gfx.Px(9), new PointF(10, 6), Color.LimeGreen, true); if (consoleOpen) DrawConsole(g); }
            }
            ok = g.End();
        }
        catch (Exception ex) { ok = false; Log("DirectX: " + ex.Message); }
        if (ok) gfxFails = 0; else { DropGfx(); if (++gfxFails > 4) gfxFailed = true; else Invalidate(); }
    }
    static float HudSz(float sz) => Math.Clamp(sz <= 0 ? 16 : sz, 6, 120);   // size in points, like before; Gfx.Px() makes pixels
    static Color HudCol(string s, Color def)   // "#RRGGBB" or "#AARRGGBB" (with transparency)
    {
        try
        {
            if (s != null && s.StartsWith("#") && s.Length == 9) return Color.FromArgb(Convert.ToInt32(s.Substring(1, 2), 16), Convert.ToInt32(s.Substring(3, 2), 16), Convert.ToInt32(s.Substring(5, 2), 16), Convert.ToInt32(s.Substring(7, 2), 16));
            return ColorTranslator.FromHtml(s);
        }
        catch { return def; }
    }
    readonly Dictionary<string, Image> hudImgs = new(); AchToaster toasterField; AchToaster toaster => toasterField ??= new AchToaster(dir); int lastMx, lastMy; Bitmap vigB, edgeB;
    float HudMeasure(string t, float sz) => Gfx.Measure(t ?? "", Gfx.Px(HudSz(sz)), true).Width;
    Image HudImg(string f)
    {
        if (string.IsNullOrEmpty(f)) return null; if (hudImgs.TryGetValue(f, out var im)) return im; Image r = null;
        foreach (var path in new[] { Path.Combine(dir, "Assets", f), Path.Combine(dir, f), Path.Combine(dir, "Textures", f) }) { try { if (File.Exists(path)) { using var fs = File.OpenRead(path); using var raw = Image.FromStream(fs); r = new Bitmap(raw); break; } } catch { } }
        hudImgs[f] = r; return r;
    }
    RectangleF HudRect(HudItem h, SizeF txt)
    {
        float w = h.W, ht = h.H;
        if (h.Kind == "text") { w = txt.Width; ht = txt.Height; } else { if (w <= 0) w = h.Kind == "bar" ? 160 : 100; if (ht <= 0) ht = h.Kind == "bar" ? 14 : 30; }
        float x = h.X < 0 ? Width + h.X - w : h.X, y = h.Y < 0 ? Height + h.Y - ht : h.Y;
        if (h.Kind == "text" && h.X >= 0) { if (h.Align == "center") x = h.X - w / 2; else if (h.Align == "right") x = h.X - w; }
        return new RectangleF(x, y, w, ht);
    }
    bool HudClick(Point m)   // hud_button(...) sends its message when clicked
    {
        foreach (var h in G.Hud.ToList()) if (h.Visible && h.Kind == "button" && HudRect(h, SizeF.Empty).Contains(m)) { G.SendMessage(h.Msg); return true; }
        return false;
    }
    void DrawHud(Gfx g)
    {
        var gm = G; if (gm == null || (gm.Hud.Count == 0 && !gm.MiniOn)) return;
        foreach (var h in gm.Hud.ToList())
        {
            if (!h.Visible) continue;
            if (h.Kind == "bar")
            {
                var r = HudRect(h, SizeF.Empty); float frac = Math.Clamp(h.Val / Math.Max(0.0001f, h.Max), 0, 1);
                g.Fill(new RectangleF(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), Color.FromArgb(150, 0, 0, 0));
                g.Fill(new RectangleF(r.X, r.Y, r.Width * frac, r.Height), HudCol(h.Col, Color.FromArgb(80, 210, 120)));
            }
            else if (h.Kind == "rect") g.Fill(HudRect(h, SizeF.Empty), HudCol(h.Col, Color.FromArgb(160, 0, 0, 0)));
            else if (h.Kind == "image") { var r = HudRect(h, SizeF.Empty); var im = HudImg(h.File); if (im != null) g.Draw(im, r); }
            else if (h.Kind == "button")
            {
                var r = HudRect(h, SizeF.Empty); bool over = r.Contains(gm.MouseSx, gm.MouseSy); var bc = HudCol(h.Col, Color.FromArgb(220, 52, 52, 68)); if (over) bc = ControlPaint.Light(bc, 0.25f);
                g.Fill(r, bc); g.TextBox(h.Text ?? "", Gfx.Px(HudSz(h.Size)), r, Color.White, true, true);
            }
            else
            {
                float px = Gfx.Px(HudSz(h.Size)); var sz = Gfx.Measure(h.Text ?? "", px, true); var r = HudRect(h, sz);
                g.Text(h.Text ?? "", px, new PointF(r.X + 2, r.Y + 2), Color.FromArgb(170, 0, 0, 0), true);
                g.Text(h.Text ?? "", px, new PointF(r.X, r.Y), HudCol(h.Col, Color.White), true);
            }
        }
        if (gm.MiniOn) DrawMini(g, gm);
    }
    // ── screen effects: vignette, edge glow, blur, saturation ──
    static Bitmap MakeFade(float start, float pow)
    {
        var b = new Bitmap(128, 128, PixelFormat.Format32bppArgb); float mx = 64f * 1.4142f;
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float d = (float)Math.Sqrt((x - 63.5f) * (x - 63.5f) + (y - 63.5f) * (y - 63.5f)) / mx, a = Math.Clamp((d - start) / (1f - start), 0f, 1f); b.SetPixel(x, y, Color.FromArgb((int)(255 * Math.Pow(a, pow)), 0, 0, 0)); }
        return b;
    }
    void DrawFx(Gfx g)
    {
        var full = new RectangleF(0, 0, Width, Height);
        if (G.Vignette > 0.01f) { vigB ??= MakeFade(0.35f, 1.6f); g.Draw(vigB, full, Math.Clamp(G.Vignette, 0, 1)); }
        if (G.EdgeGlow > 0.01f) { edgeB ??= MakeFade(0.62f, 2.2f); g.DrawTinted(edgeB, full, HudCol(G.EdgeCol, Color.Red), Math.Clamp(G.EdgeGlow, 0, 1)); }
    }
    // (BlurPass removed: the blur is a GPU effect now, see Gfx.BlurOver)
    static ColorMatrix MulM(ColorMatrix a, ColorMatrix b) { var r = new ColorMatrix(); for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) { float s = 0; for (int k = 0; k < 5; k++) s += a[i, k] * b[k, j]; r[i, j] = s; } return r; }
    static ColorMatrix SatM(float s)
    {
        const float rw = .3086f, gw = .6094f, bw = .0820f; float sr = (1 - s) * rw, sg = (1 - s) * gw, sb = (1 - s) * bw;
        return new ColorMatrix(new[] { new[] { sr + s, sr, sr, 0f, 0f }, new[] { sg, sg + s, sg, 0f, 0f }, new[] { sb, sb, sb + s, 0f, 0f }, new[] { 0f, 0f, 0f, 1f, 0f }, new[] { 0f, 0f, 0f, 0f, 1f } });
    }
    void DrawMini(Gfx g, Game gm)
    {
        float sz = gm.MiniSize <= 0 ? 150 : gm.MiniSize, x = gm.MiniX < 0 ? Width + gm.MiniX - sz : gm.MiniX, y = gm.MiniY < 0 ? Height + gm.MiniY - sz : gm.MiniY, rng = Math.Max(50, gm.MiniRange);
        var cam = Objs.OfType<CamObj>().FirstOrDefault(); float cx = cam?.X ?? 0, cy = cam?.Y ?? 0, k = sz / (2 * rng); var box = new RectangleF(x, y, sz, sz);
        g.Fill(box, Color.FromArgb(170, 8, 8, 14)); g.PushClip(box);
        foreach (var o in Objs)
        {
            if (o is LightObj || o is CamObj || o is ParticleObj || o is SoundObj || o.Prefab || !o.Visible) continue;
            bool me = o.Tag == "player"; if (!me && (Math.Abs(o.X - cx) > rng * 1.5f || Math.Abs(o.Y - cy) > rng * 1.5f)) continue;
            float px = x + sz / 2 + (o.X - cx) * k, py = y + sz / 2 + (o.Y - cy) * k, w = Math.Max(2.5f, o.W * k), h = Math.Max(2.5f, o.H * k);
            var rc = new RectangleF(px - w / 2, py - h / 2, w, h); var col = me ? Color.White : Color.FromArgb(210, o.Color); if (o.Kind == "Круг") g.FillEllipse(rc, col); else g.Fill(rc, col);
        }
        g.PopClip(); g.Stroke(box, Color.FromArgb(160, 255, 255, 255), 1.5f);
    }
    void DrawAway(Gfx g)
    {
        g.Clear(T.Panel); g.TextBox(Loc.T("Oops, The Game is running in another window"), Gfx.Px(13), new RectangleF(0, 0, Width, Height), T.Dim, true, true);
    }
    void Render(Gfx g)
    {
        var cam = Objs.OfType<CamObj>().FirstOrDefault(); g.Clear(Playing || cleanShot ? (cam?.Background ?? Color.FromArgb(16, 16, 22)) : T.Panel); float s = View().s;
        if (!Playing && !cleanShot)
        {
            var tl = ToWorld(0, 0); var br = ToWorld(Width, Height); var gc = Color.FromArgb(26, 255, 255, 255);
            for (float x = (float)Math.Floor(tl.X / 64) * 64; x < br.X; x += 64) g.Line(ToScr(x, tl.Y), ToScr(x, br.Y), gc, 1);
            for (float y = (float)Math.Floor(tl.Y / 64) * 64; y < br.Y; y += 64) g.Line(ToScr(tl.X, y), ToScr(br.X, y), gc, 1);
            if (cam != null) { float z = Math.Max(0.1f, cam.Zoom); var a = ToScr(cam.X - 640 / z, cam.Y - 360 / z); g.Fill(new RectangleF(a.X, a.Y, 1280 / z * s, 720 / z * s), cam.Background); }
        }
        foreach (var o in Objs) { if (o is LightObj || o is CamObj || o is ParticleObj || o is SoundObj || ((o.Prefab || !o.Visible) && (Playing || cleanShot))) continue; var oc = ToScr(o.X, o.Y); float orad = Math.Max(o.W, o.H) * 0.75f * s; if (oc.X + orad < 0 || oc.Y + orad < 0 || oc.X - orad > Width || oc.Y - orad > Height) continue; DrawBody(g, o, s); }   // objects outside the screen are not drawn
        (Playing ? G.Sim : edSim).Draw(g, ToScr, s, Objs);
        var lights = Objs.OfType<LightObj>().Where(l => !l.Prefab && l.Visible).ToList();
        var fogc = G?.Fog ?? p.Fog; bool fogOn = fogc.Enabled && fogc.Density > 0.01f, litOn = lights.Count > 0 && p.Lighting;
        if ((litOn || fogOn) && (Playing || cleanShot || p.PreviewLight))
            DrawLighting(g, litOn ? lights : new List<LightObj>(), litOn ? Objs.Where(o => o.Kind == "Квадрат" && o.Solid && !o.Prefab).ToList() : new List<SObj>(), litOn ? (G?.Darkness ?? p.Darkness) : 0f, fogOn ? fogc : null);
        if (!Playing && !cleanShot)
        {
            foreach (var o in Objs)
            {
                var c = ToScr(o.X, o.Y);
                if (o is CamObj cm) { if (cm == Sel) { float z = Math.Max(0.1f, cm.Zoom); var a = ToScr(cm.X - 640 / z, cm.Y - 360 / z); g.Stroke(new RectangleF(a.X, a.Y, 1280 / z * s, 720 / z * s), T.Accent, 2, Ln.Dash); g.Text("🎥 " + cm.Name, Gfx.Px(9), new PointF(a.X + 6, a.Y + 4), T.Accent); } }
                else if (o is LightObj l) { if (Icons.Get("light", 28) is Bitmap lbm) g.Draw(lbm, new RectangleF(c.X - 14, c.Y - 14, 28, 28)); else Sun(g, c); if (o == Sel) g.StrokeEllipse(new RectangleF(c.X - l.Radius * s, c.Y - l.Radius * s, 2 * l.Radius * s, 2 * l.Radius * s), Color.FromArgb(120, 255, 215, 0), 1, Ln.Dot); }
                else if (o is ParticleObj) { if (Icons.Get("particles", 24) is Bitmap pbm) g.Draw(pbm, new RectangleF(c.X - 12, c.Y - 12, 24, 24)); else g.Text("✨", Gfx.Px(12), new PointF(c.X - 10, c.Y - 12), Color.White, false, "Segoe UI Emoji"); }
                else if (o is SoundObj so) { if (Icons.Get("sound", 28) is Bitmap sbm) g.Draw(sbm, new RectangleF(c.X - 14, c.Y - 14, 28, 28)); else g.Text("🔊", Gfx.Px(14), new PointF(c.X - 13, c.Y - 14), Color.White, false, "Segoe UI Emoji"); if (o == Sel) g.StrokeEllipse(new RectangleF(c.X - so.Radius * s, c.Y - so.Radius * s, 2 * so.Radius * s, 2 * so.Radius * s), Color.FromArgb(110, 90, 200, 250), 1, Ln.Dot); }
            }
            if (Sel != null && Sel is not LightObj && Sel is not CamObj && Sel is not ParticleObj && Sel is not SoundObj) DrawSel(g, Sel, s);
            if (Sel != null && Objs.Any(x => x.Parent == Sel.Name && x != Sel)) DrawGroup(g, Sel, s);
            g.Text("wheel — zoom · MMB — pan · RMB — create · Shift — rotate by 15°", Gfx.Px(7.5f), new PointF(8, Height - 18), T.Dim);
        }
    }
    void DrawBody(Gfx g, SObj o, float s)
    {
        var c = ToScr(o.X, o.Y); g.Push(c.X, c.Y, o.Rotation);
        var r = new RectangleF(-o.W * s / 2, -o.H * s / 2, o.W * s, o.H * s);
        if (o.Prefab || !o.Visible) g.Stroke(r, T.Dim, 1, Ln.Dash);
        else
        {
            var img = Tex(o);
            if (img != null) g.Draw(img, r);
            else if (!string.IsNullOrEmpty(o.Texture)) g.FillChecker(r, o.Kind == "Круг");
            else if (o.Kind == "Круг") g.FillEllipse(r, o.Color);
            else if (o.Rounding > 0.5f) g.FillRound(r, Math.Min(r.Width, r.Height) * Math.Min(50f, o.Rounding) / 100f, o.Color);
            else g.Fill(r, o.Color);
        }
        g.Pop();
    }
    void DrawSel(Gfx g, SObj o, float s)
    {
        var c = ToScr(o.X, o.Y); g.Push(c.X, c.Y, o.Rotation);
        var r = new RectangleF(-o.W * s / 2, -o.H * s / 2, o.W * s, o.H * s);
        g.StrokeRound(r, 3, T.Accent, 2); float ry = r.Top - 26; g.Line(new PointF(0, r.Top), new PointF(0, ry), T.Accent, 2); g.FillEllipse(new RectangleF(-6, ry - 6, 12, 12), T.Accent);
        foreach (var h in new[] { new PointF(r.Right, 0), new PointF(0, r.Bottom), new PointF(r.Right, r.Bottom) }) g.Fill(new RectangleF(h.X - 5, h.Y - 5, 10, 10), Color.White);
        g.Pop();
        if (o.Body != BodyType.None || o.HitW > 0 || o.HitH > 0)
        {
            var hr = o.HitRect(); var a = ToScr(hr.Left, hr.Top); g.Stroke(new RectangleF(a.X, a.Y, hr.Width * s, hr.Height * s), Color.FromArgb(120, 90, 220, 120), 1.5f, Ln.Dash);
        }
    }
    static void Sun(Gfx g, PointF c)
    {
        var col = Color.FromArgb(255, 214, 90); g.FillEllipse(new RectangleF(c.X - 6, c.Y - 6, 12, 12), col);
        for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; g.Line(new PointF(c.X + (float)Math.Cos(a) * 9, c.Y + (float)Math.Sin(a) * 9), new PointF(c.X + (float)Math.Cos(a) * 14, c.Y + (float)Math.Sin(a) * 14), col, 2); }
    }
    // ── dynamic lighting + fog: light map, cache, one overlay pass ──
    void EnsureLM()
    {
        float budget = p.ShadowQ switch { ShadowQuality.Low => 110000f, ShadowQuality.Medium => 220000f, ShadowQuality.High => 340000f, _ => 650000f };
        lk = Math.Clamp((float)Math.Sqrt(budget / Math.Max(1, Width * Height)) * perf, 0.12f, 1f);
        int w = Math.Max(2, (int)(Width * lk)), h = Math.Max(2, (int)(Height * lk)); if (lmL != null && lmL.Width == w && lmL.Height == h) return;
        gfx?.Forget(lmO); lmL?.Dispose(); lmG?.Dispose(); lmT?.Dispose(); lmO?.Dispose(); lmDirty = true;
        lmL = new Bitmap(w, h, PixelFormat.Format32bppArgb); lmG = new Bitmap(w, h, PixelFormat.Format32bppArgb); lmT = new Bitmap(w, h, PixelFormat.Format32bppArgb); lmO = new Bitmap(w, h, PixelFormat.Format32bppPArgb); lightSig = 0;
    }
    double buildMs; DateTime perfT = DateTime.MinValue;
    void AdaptLight()   // keeps the lightmap cheap: big radius / big window → lower lightmap resolution automatically
    {
        var now = DateTime.UtcNow; if ((now - perfT).TotalMilliseconds < 700) return;
        if (buildMs > 14 && perf > 0.25f) { perf *= 0.8f; perfT = now; lightSig = 0; }
        else if (buildMs < 2.5 && perf < 1f) { perf = Math.Min(1f, perf * 1.1f); perfT = now; lightSig = 0; }
    }
    readonly Dictionary<(int, LightFalloff), Bitmap> sprites = new();
    Bitmap LightSprite(Color col, LightFalloff f)   // radial gradient is drawn once and then only stretched (PathGradientBrush every frame was the lag)
    {
        var key = (col.ToArgb(), f); if (sprites.TryGetValue(key, out var bm)) return bm;
        if (sprites.Count > 64) { foreach (var b in sprites.Values) b.Dispose(); sprites.Clear(); }
        const int S = 256; bm = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        var bnd = f switch
        {
            LightFalloff.Linear => new Blend { Positions = new[] { 0f, 1f }, Factors = new[] { 0f, 1f } },
            LightFalloff.Realistic => new Blend { Positions = new[] { 0f, .25f, .5f, .75f, 1f }, Factors = new[] { 0f, .10f, .33f, .72f, 1f } },
            _ => new Blend { Positions = new[] { 0f, .4f, 1f }, Factors = new[] { 0f, .85f, 1f } }
        };
        using (var g = Graphics.FromImage(bm))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; using var circ = new GraphicsPath(); circ.AddEllipse(0, 0, S, S);
            using var pb = new PathGradientBrush(circ) { CenterPoint = new PointF(S / 2f, S / 2f), CenterColor = Color.FromArgb(255, col), SurroundColors = new[] { Color.FromArgb(0, col) }, Blend = bnd };
            g.FillPath(pb, circ);
        }
        return sprites[key] = bm;
    }
    void DrawLighting(Gfx g, List<LightObj> lights, List<SObj> occ, float darkness, FogCfg fog)
    {
        EnsureLM(); var v = View(); int amb = (int)(Math.Clamp(darkness, 0, 1) * 255);
        PointF fc = new(Width / 2f, Height / 2f); if (fog != null && !string.IsNullOrEmpty(fog.Target)) { var tg = Objs.FirstOrDefault(o => o.Name == fog.Target); if (tg != null) fc = ToScr(tg.X, tg.Y); }
        int sig = HashCode.Combine(Width, Height, v.s, v.cx, v.cy, amb, p.Shadows); sig = HashCode.Combine(sig, lmL.Width, lmL.Height, fc.X, fc.Y);
        if (fog != null) sig = HashCode.Combine(sig, fog.Density, fog.Col, (int)fog.Mode, fog.Visibility, fog.Softness, fog.Scatter, fog.LightClear);
        foreach (var l in lights) sig = HashCode.Combine(sig, l.X, l.Y, l.Radius, l.Intensity, l.Col, l.Shadows, (int)l.Falloff);
        foreach (var o in occ) sig = HashCode.Combine(sig, o.X, o.Y, o.W, o.H, o.Rotation);
        if (sig != lightSig && (lastBuild == DateTime.MinValue || (DateTime.UtcNow - lastBuild).TotalMilliseconds >= Math.Clamp(buildMs * 2, 33, 100))) { lightSig = sig; lastBuild = DateTime.UtcNow; lightStale = false; var sw = System.Diagnostics.Stopwatch.StartNew(); BuildLightmap(lights, occ, amb, v.s, fog, fc); lmDirty = true; sw.Stop(); buildMs = buildMs * 0.7 + sw.Elapsed.TotalMilliseconds * 0.3; AdaptLight(); } else if (sig != lightSig) lightStale = true;   // at most 30 times per second
        g.Draw(lmO, new RectangleF(0, 0, Width, Height), 1f, true, lmDirty); lmDirty = false;   // upload to the GPU only when the lightmap was rebuilt
    }
    void BuildLightmap(List<LightObj> lights, List<SObj> occ, int amb, float s, FogCfg fog, PointF fc)
    {
        var full = new Rectangle(0, 0, lmL.Width, lmL.Height); bool fogOn = fog != null; float fogMul = fogOn ? 1f + fog.Scatter * fog.Density * 1.5f : 1f;
        using (var gl = Graphics.FromImage(lmL)) gl.Clear(Color.Transparent); using (var gg = Graphics.FromImage(lmG)) gg.Clear(Color.Transparent);
        foreach (var l in lights)
        {
            var c = ToScr(l.X, l.Y); float R = Math.Max(4, l.Radius * s); if (c.X + R < 0 || c.Y + R < 0 || c.X - R > Width || c.Y - R > Height) continue;
            var br = Rectangle.Intersect(full, new Rectangle((int)((c.X - R) * lk) - 2, (int)((c.Y - R) * lk) - 2, (int)(2 * R * lk) + 5, (int)(2 * R * lk) + 5)); if (br.Width < 1 || br.Height < 1) continue;
            using (var gt = Graphics.FromImage(lmT))
            {
                gt.SetClip(br); gt.Clear(Color.Transparent); gt.ScaleTransform(lk, lk);
                var spr = LightSprite(l.Color, l.Falloff);
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(new ColorMatrix { Matrix33 = Math.Clamp(l.Intensity, 0, 1) }); ia.SetWrapMode(WrapMode.Clamp);
                    gt.InterpolationMode = InterpolationMode.Bilinear; gt.PixelOffsetMode = PixelOffsetMode.Half;
                    gt.DrawImage(spr, new Rectangle((int)(c.X - R), (int)(c.Y - R), (int)(2 * R), (int)(2 * R)), 0, 0, spr.Width, spr.Height, GraphicsUnit.Pixel, ia);
                }
                if (p.Shadows && l.Shadows)
                {
                    gt.SmoothingMode = 2 * R * lk > 600 ? SmoothingMode.None : SmoothingMode.AntiAlias;   // huge lights: aliased shadow edges are blurred away anyway
                    using var sp = ShadowPath(c, R, occ, l); gt.CompositingMode = CompositingMode.SourceCopy; gt.FillPath(Brushes.Transparent, sp);
                }
            }
            using (var gl = Graphics.FromImage(lmL)) gl.DrawImage(lmT, br, br.X, br.Y, br.Width, br.Height, GraphicsUnit.Pixel);
            using (var ia = new ImageAttributes()) { ia.SetColorMatrix(new ColorMatrix { Matrix33 = Math.Min(1f, 0.28f * Math.Clamp(l.Intensity, 0, 1.5f) * fogMul) }); using var gg = Graphics.FromImage(lmG); gg.DrawImage(lmT, br, br.X, br.Y, br.Width, br.Height, GraphicsUnit.Pixel, ia); }
        }
        var bL = lmL.LockBits(full, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); var bG = lmG.LockBits(full, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); var bO = lmO.LockBits(full, ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        int n = bL.Stride * bL.Height, lw = lmL.Width, lh = lmL.Height; if (bufL == null || bufL.Length != n) { bufL = new byte[n]; bufG = new byte[n]; bufO = new byte[n]; bufT = new byte[n]; }
        Marshal.Copy(bL.Scan0, bufL, 0, n); Marshal.Copy(bG.Scan0, bufG, 0, n);
        float fcx = fc.X * lk, fcy = fc.Y * lk, r0 = 0, r1 = 1; bool radial = fogOn && fog.Mode == FogMode.Radial;
        if (radial) { float vis = Math.Max(10, fog.Visibility) * s * lk; r1 = vis * 1.15f; r0 = vis * (1 - Math.Clamp(fog.Softness, 0, 1) * 0.85f); }
        var fcol = fogOn ? fog.Color : Color.Gray; int fR = fcol.R, fG = fcol.G, fB = fcol.B, fogBase = fogOn ? (int)(Math.Clamp(fog.Density, 0, 1) * 235) : 0; float clear = fogOn ? Math.Clamp(fog.LightClear, 0, 1) : 0;
        for (int i = 0; i < n; i += 4)   // darkness → fog → colored glow, all in one layer
        {
            int lit = bufL[i + 3], ga = bufG[i + 3], ad = amb * (255 - lit) / 255, fa = 0;
            if (fogOn)
            {
                fa = fogBase;
                if (radial) { int px = (i >> 2) % lw, py = (i >> 2) / lw; float dd = (float)Math.Sqrt((px - fcx) * (px - fcx) + (py - fcy) * (py - fcy)); float t = Math.Clamp((dd - r0) / Math.Max(1f, r1 - r0), 0f, 1f); t = t * t * (3 - 2 * t); fa = (int)(fa * t); }
                fa = fa * (255 - (int)(lit * clear)) / 255;
            }
            int cb = 20 * ad / 255, cg = 6 * ad / 255, cr = 6 * ad / 255;
            int b2 = fB * fa / 255 + cb * (255 - fa) / 255, g2 = fG * fa / 255 + cg * (255 - fa) / 255, r2 = fR * fa / 255 + cr * (255 - fa) / 255, a2 = fa + ad * (255 - fa) / 255;
            bufO[i] = (byte)Math.Min(255, bufG[i] * ga / 255 + b2 * (255 - ga) / 255); bufO[i + 1] = (byte)Math.Min(255, bufG[i + 1] * ga / 255 + g2 * (255 - ga) / 255);
            bufO[i + 2] = (byte)Math.Min(255, bufG[i + 2] * ga / 255 + r2 * (255 - ga) / 255); bufO[i + 3] = (byte)Math.Min(255, ga + a2 * (255 - ga) / 255);
        }
        Marshal.Copy(bufO, 0, bO.Scan0, n); lmL.UnlockBits(bL); lmG.UnlockBits(bG); lmO.UnlockBits(bO);
    }
    static PointF Far(PointF a, PointF L, float ext) { float dx = a.X - L.X, dy = a.Y - L.Y, d = Math.Max(0.01f, (float)Math.Sqrt(dx * dx + dy * dy)); return new(a.X + dx / d * ext, a.Y + dy / d * ext); }
    GraphicsPath ShadowPath(PointF L, float R, List<SObj> occ, SObj self)
    {
        var gp = new GraphicsPath(FillMode.Winding); float ext = R * 1.5f + 60, s = View().s;
        foreach (var o in occ)
        {
            if (o == self) continue; var c = ToScr(o.X, o.Y); float dx = c.X - L.X, dy = c.Y - L.Y;
            if (Math.Sqrt(dx * dx + dy * dy) - Math.Max(o.W, o.H) * s > R) continue; if (HitLocal(o, ToWorld(L.X, L.Y))) continue;
            var pts = Corners(o);
            for (int i = 0; i < 4; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % 4]; float nx = b.Y - a.Y, ny = -(b.X - a.X), mx = (a.X + b.X) / 2 - c.X, my = (a.Y + b.Y) / 2 - c.Y;
                if (nx * mx + ny * my < 0) { nx = -nx; ny = -ny; }
                float lx = (a.X + b.X) / 2 - L.X, ly = (a.Y + b.Y) / 2 - L.Y; if (nx * lx + ny * ly <= 0) continue;   // the face looks at the light - it casts no shadow
                var q = new[] { a, b, Far(b, L, ext), Far(a, L, ext) }; float area = 0; for (int k = 0; k < 4; k++) area += q[k].X * q[(k + 1) % 4].Y - q[(k + 1) % 4].X * q[k].Y;
                if (area < 0) Array.Reverse(q); gp.AddPolygon(q);
            }
        }
        return gp;
    }
    // ── post effects: color filter + Bloom ──
    // (EnsureFr removed: the off-screen frame lives in Gfx)
    static ColorMatrix Diag(float r, float g, float b) => new(new[] { new[] { r, 0, 0, 0, 0f }, new[] { 0, g, 0, 0, 0f }, new[] { 0, 0, b, 0, 0f }, new[] { 0, 0, 0, 1, 0f }, new[] { 0, 0, 0, 0, 1f } });
    static ColorMatrix Mat3(float[][] m3) => new(new[] { new[] { m3[0][0], m3[0][1], m3[0][2], 0, 0f }, new[] { m3[1][0], m3[1][1], m3[1][2], 0, 0f }, new[] { m3[2][0], m3[2][1], m3[2][2], 0, 0f }, new[] { 0, 0, 0, 1, 0f }, new[] { 0, 0, 0, 0, 1f } });
    static ColorMatrix FilterM(ColorFilter f)
    {
        switch (f)
        {
            case ColorFilter.Grayscale: return Mat3(new[] { new[] { .3f, .3f, .3f }, new[] { .59f, .59f, .59f }, new[] { .11f, .11f, .11f } });
            case ColorFilter.Sepia: return Mat3(new[] { new[] { .393f, .349f, .272f }, new[] { .769f, .686f, .534f }, new[] { .189f, .168f, .131f } });
            case ColorFilter.Warm: return Diag(1.12f, 1f, .88f);
            case ColorFilter.Cold: return Diag(.88f, 1f, 1.12f);
            case ColorFilter.Night: return Diag(.4f, .55f, .95f);
            case ColorFilter.Vivid: { float sa = 1.6f, r = (1 - sa) * .3086f, gg = (1 - sa) * .6094f, b = (1 - sa) * .082f; return Mat3(new[] { new[] { r + sa, r, r }, new[] { gg, gg + sa, gg }, new[] { b, b, b + sa } }); }
            default: return Diag(1, 1, 1);
        }
    }
    static ColorMatrix Bright(float thr, float str)
    {
        float k = 1 / (1 - thr);
        return new ColorMatrix(new[] { new[] { k, 0, 0, .3f * k * str, 0f }, new[] { 0, k, 0, .59f * k * str, 0f }, new[] { 0, 0, k, .11f * k * str, 0f }, new[] { 0, 0, 0, 0, 0f }, new[] { -thr * k, -thr * k, -thr * k, -thr * k * str, 1f } });
    }
    void Post(Gfx g)   // the scene was drawn off-screen; now it goes to the screen through GPU effects
    {
        g.PresentFiltered(G != null && Playing && Math.Abs(G.Saturation - 1f) > 0.01f ? MulM(FilterM(Flt), SatM(G.Saturation)) : FilterM(Flt));
        float k = Width / 1280f;
        if (G != null && Playing && G.BlurAmt > 0.01f) g.BlurOver((1f + G.BlurAmt * 8f) * k, Math.Clamp(G.BlurAmt * 1.2f, 0f, 1f));
        float bs = BloomS; if (bs <= 0.01f) return;
        g.Bloom(Bright(Math.Clamp(p.BloomThreshold, 0, 0.95f), Math.Clamp(bs, 0, 2)), 4f * k, 14f * k);
    }
    // ── in-game console (Valve-style) ──
    static Keys ParseKey(string s) { s = (s ?? "~").Trim(); if (s == "~" || s == "`" || s == "") return Keys.Oemtilde; return Enum.TryParse<Keys>(s, true, out var k) ? k : Keys.Oemtilde; }
    List<string> Cmds() => p.Console.Commands.Select(c => c.Name).Concat(G?.ExtraCmds.Keys ?? Enumerable.Empty<string>()).Concat(new[] { "help", "clear" }).ToList();
    void RunCmd(string line)
    {
        G.Lines.Add("> " + line); var name = line.Split(' ')[0];
        if (name.Equals("clear", StringComparison.OrdinalIgnoreCase)) { G.Lines.Clear(); return; }
        if (name.Equals("help", StringComparison.OrdinalIgnoreCase)) { G.Lines.Add(Loc.T("Commands: ") + string.Join(", ", Cmds())); return; }
        var ex = G.ExtraCmds.Where(kv => line.Equals(kv.Key, StringComparison.OrdinalIgnoreCase) || line.StartsWith(kv.Key + " ", StringComparison.OrdinalIgnoreCase)).OrderByDescending(kv => kv.Key.Length).FirstOrDefault();   // console_add("Give", "give_item")
        if (ex.Key != null) { var rst = line.Substring(ex.Key.Length).Trim(); G.SendMessage(ex.Value, rst == "" ? null : rst); G.Lines.Add("message “" + ex.Value + "”"); return; }
        var c = p.Console.Commands.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (c == null) { G.Lines.Add(Loc.F("Unknown command \"{0}\". Type help.", name)); return; }
        var rest = line.Length > name.Length ? line.Substring(name.Length).Trim() : ""; G.SendMessage(c.Message, rest == "" ? null : rest); G.Lines.Add("message “" + c.Message + "”");
    }
    void DrawConsole(Gfx g)
    {
        int h = Math.Max(130, Height * 2 / 5); g.Fill(new RectangleF(0, 0, Width, h), Color.FromArgb(215, 8, 8, 12));
        g.Line(new PointF(0, h), new PointF(Width, h), T.Accent, 2);
        float px = Gfx.Px(10); int rows = Math.Max(1, (h - 40) / 16); int y = 6;
        foreach (var l in G.Lines.Skip(Math.Max(0, G.Lines.Count - rows))) { g.Text(l, px, new PointF(8, y), Color.Gainsboro, false, "Consolas"); y += 16; }
        g.Text("]  " + input + (DateTime.Now.Millisecond < 500 ? "▌" : ""), px, new PointF(8, h - 24), T.Accent, false, "Consolas");
    }
    protected override bool IsInputKey(Keys k) => true;
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (G == null) { base.OnKeyDown(e); return; }
        if (p.Console.Enabled && e.KeyCode == ParseKey(p.Console.OpenKey)) { consoleOpen = !consoleOpen; G.InputBlocked = consoleOpen; e.SuppressKeyPress = true; e.Handled = true; Invalidate(); return; }
        if (!consoleOpen) return;
        e.Handled = true; e.SuppressKeyPress = true;
        switch (e.KeyCode)
        {
            case Keys.Enter: if (input.Trim() != "") { RunCmd(input.Trim()); if (p.Console.History) { hist.Add(input.Trim()); hpos = hist.Count; } input = ""; } break;
            case Keys.Back: if (input.Length > 0) input = input[..^1]; break;
            case Keys.Escape: consoleOpen = false; G.InputBlocked = false; break;
            case Keys.Up: if (hist.Count > 0) { hpos = Math.Max(0, hpos - 1); input = hist[hpos]; } break;
            case Keys.Down: if (hist.Count > 0) { hpos = Math.Min(hist.Count, hpos + 1); input = hpos < hist.Count ? hist[hpos] : ""; } break;
            case Keys.Tab: { var m = Cmds().FirstOrDefault(c => input != "" && c.StartsWith(input, StringComparison.OrdinalIgnoreCase)); if (m != null) input = m; break; }
            default: e.Handled = false; e.SuppressKeyPress = false; break;
        }
        Invalidate();
    }
    protected override void OnKeyPress(KeyPressEventArgs e) { if (consoleOpen && G != null && !char.IsControl(e.KeyChar)) { input += e.KeyChar; e.Handled = true; Invalidate(); } }
    // ── mouse: move, scale, rotate; in debug - temporary dragging ──
    SObj Pick(Point pt)
    {
        var w = ToWorld(pt.X, pt.Y); float k = 20 / View().s;
        return Objs.LastOrDefault(o => o is LightObj || o is CamObj || o is ParticleObj || o is SoundObj ? Math.Abs(o.X - w.X) < k && Math.Abs(o.Y - w.Y) < k : HitLocal(o, w));
    }
    SObj RootOf(SObj o) { var q = o; for (int i = 0; i < 24 && q != null && !string.IsNullOrEmpty(q.Parent); i++) { var pn = q.Parent; var up = Objs.FirstOrDefault(y => y.Name == pn); if (up == null || up == q) break; q = up; } return q; }
    List<SObj> Members(SObj r) { var res = new List<SObj> { r }; for (int i = 0; i < res.Count && i < 200; i++) { var cur = res[i]; res.AddRange(Objs.Where(x => x.Parent == cur.Name && x != cur && !res.Contains(x)).ToList()); } return res; }
    void DrawGroup(Gfx g, SObj root, float s)   // a composite object: dashed frame around all parts
    {
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        foreach (var o in Members(root))
        {
            double a = o.Rotation * Math.PI / 180, ca = Math.Abs(Math.Cos(a)), sa = Math.Abs(Math.Sin(a)); float hw = (float)(o.W / 2 * ca + o.H / 2 * sa), hh = (float)(o.W / 2 * sa + o.H / 2 * ca);
            x0 = Math.Min(x0, o.X - hw); y0 = Math.Min(y0, o.Y - hh); x1 = Math.Max(x1, o.X + hw); y1 = Math.Max(y1, o.Y + hh);
            if (o != root) { var c = ToScr(o.X, o.Y); g.Push(c.X, c.Y, o.Rotation); g.Stroke(new RectangleF(-o.W * s / 2, -o.H * s / 2, o.W * s, o.H * s), Color.FromArgb(120, T.Accent), 1.5f, Ln.Dot); g.Pop(); }
        }
        var a0 = ToScr(x0, y0); g.Stroke(new RectangleF(a0.X - 6, a0.Y - 6, (x1 - x0) * s + 12, (y1 - y0) * s + 12), Color.FromArgb(200, T.Accent), 1.5f, Ln.Dash);
    }
    void MoveKids(SObj o, float dx, float dy, int depth = 0) { foreach (var c in Objs.Where(x => x.Parent == o.Name && x != o).ToList()) { c.X += dx; c.Y += dy; if (depth < 8) MoveKids(c, dx, dy, depth + 1); } }
    static float Dst(PointF a, Point b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    void SavePositions()
    {
        if (G == null) return;
        foreach (var o in G.Objs) { var t = p.Scene.FirstOrDefault(x => x.Name == o.Name && x.GetType() == o.GetType()); if (t != null && t is not CamObj) { t.X = o.X; t.Y = o.Y; t.Rotation = o.Rotation; t.W = o.W; t.H = o.H; } }
        Changed?.Invoke(); Committed?.Invoke();
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (Playing && G != null && e.Button == MouseButtons.Left && HudClick(e.Location)) return;   // HUD buttons
        if (Playing && G != null && G.Android.Enabled && e.Button == MouseButtons.Left) G.Touch.Down(0, e.X, e.Y);   // Android test: the mouse is a finger
        if (!edit) return; RefreshView(); Focus(); lastM = e.Location;
        var o = Pick(e.Location); var w = ToWorld(e.X, e.Y);
        if (Playing)
        {
            if (e.Button == MouseButtons.Left && o != null && o is not CamObj) { drg = Drg.Move; drag = o; off = new PointF(w.X - o.X, w.Y - o.Y); o.Vx = o.Vy = 0; }
            else if (e.Button == MouseButtons.Right) { var pm = new LMenu(); pm.Items.Add("Save debug positions to scene", null, (s, a) => SavePositions()); pm.Show(this, e.Location); }
            return;
        }
        if (e.Button == MouseButtons.Middle) { drg = Drg.Pan; return; }
        if (e.Button == MouseButtons.Left)
        {
            if (Sel != null && Sel is not LightObj && Sel is not CamObj && Sel is not ParticleObj && Sel is not SoundObj)
                for (int k = 0; k < 4; k++) if (Dst(HandleScr(Sel, k), e.Location) < 10) { drg = k == 0 ? Drg.E : k == 1 ? Drg.S : k == 2 ? Drg.SE : Drg.Rot; return; }
            var tg = o; if (o != null && o is not CamObj && Sel != o) { var rt = RootOf(o); if (rt != null) tg = rt; }   // a part of a composite object selects the whole object; picked from the list = that part alone
            Sel = tg; Picked?.Invoke(tg); if (tg != null) { drg = Drg.Move; drag = tg; off = new PointF(w.X - tg.X, w.Y - tg.Y); } Invalidate();
        }
        else if (e.Button == MouseButtons.Right)
        {
            var m = new LMenu();
            if (o != null && (o is not CamObj || p.Scene.OfType<CamObj>().Count() > 1)) m.Items.Add("Delete", null, (s, a) => { p.Scene.Remove(o); Sel = null; Picked?.Invoke(null); Changed?.Invoke(); Committed?.Invoke(); Invalidate(); });
            else if (o == null) foreach (var k in new[] { "Свет", "Круг", "Квадрат", "Частицы", "Sound_Point", "Игрок", "Земля" })
                m.Items.Add(Loc.T("Create: ") + U.KindName(k), null, (s, a) => { var n = U.MakeObj(k, w.X, w.Y, p.Scene); p.Scene.Add(n); Sel = n; Picked?.Invoke(n); Changed?.Invoke(); Committed?.Invoke(); Invalidate(); });
            if (m.Items.Count > 0) m.Show(this, e.Location);
        }
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (Playing && G != null && G.Android.Enabled) G.Touch.Move(0, e.X, e.Y);
        if (Playing && G != null) { G.MouseDx += e.X - lastMx; G.MouseDy += e.Y - lastMy; G.MouseSx = e.X; G.MouseSy = e.Y; } lastMx = e.X; lastMy = e.Y;
        if (drg == Drg.None) return; RefreshView();
        if (drg == Drg.Pan) { float s = View().s; ex -= (e.X - lastM.X) / s; ey -= (e.Y - lastM.Y) / s; lastM = e.Location; Invalidate(); return; }
        var w = ToWorld(e.X, e.Y); dirty = true;
        if (drg == Drg.Move && drag != null) { float nx = w.X - off.X, ny = w.Y - off.Y; MoveKids(drag, nx - drag.X, ny - drag.Y); drag.X = nx; drag.Y = ny; if (Playing) drag.Vx = drag.Vy = 0; }
        else if (Sel != null && drg == Drg.Rot)
        {
            float ang = (float)(Math.Atan2(w.Y - Sel.Y, w.X - Sel.X) * 180 / Math.PI) + 90; if ((ModifierKeys & Keys.Shift) != 0) ang = (float)Math.Round(ang / 15) * 15;
            while (ang > 180) ang -= 360; while (ang < -180) ang += 360; Sel.Rotation = ang;
        }
        else if (Sel != null)
        {
            double a = -Sel.Rotation * Math.PI / 180; float dx = w.X - Sel.X, dy = w.Y - Sel.Y;
            float lx = (float)(dx * Math.Cos(a) - dy * Math.Sin(a)), ly = (float)(dx * Math.Sin(a) + dy * Math.Cos(a));
            if (drg == Drg.E || drg == Drg.SE) Sel.W = Math.Max(8, 2 * lx); if (drg == Drg.S || drg == Drg.SE) Sel.H = Math.Max(8, 2 * ly);
        }
        if (!Playing) Changed?.Invoke(); Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e) { if (Playing && G != null && G.Android.Enabled && e.Button == MouseButtons.Left) G.Touch.Up(0, e.X, e.Y); drg = Drg.None; drag = null; if (dirty) { dirty = false; if (!Playing) Committed?.Invoke(); } }
    protected override void OnMouseWheel(MouseEventArgs e) { if (Playing && G != null && G.Android.Enabled && (ModifierKeys & Keys.Control) != 0) { G.Touch.AddPinch(e.Delta > 0 ? 1.1f : 1 / 1.1f); return; } if (Playing && G != null) G.Wheel += e.Delta / 120f; if (!edit || Playing) return; ez = Math.Clamp(ez * (e.Delta > 0 ? 1.1f : 1 / 1.1f), 0.2f, 6f); Invalidate(); }
}

// ═════════ GAME RUNTIME: every object has its own modules + Engine Systems ═════════
// (Game — the game runtime — moved to Core\Game.cs)

// ═════════ GAME WINDOW (started from the editor) ═════════
public class GameWindow : Form
{
    public GameWindow(Proj p, string dir, Action<string> log, Action<string, int, string> modErr, Action<string, int, int> fired = null)
    { if (Icons.App != null) Icon = Icons.App;
        Text = Loc.T("Game — ") + p.Name; ClientSize = new Size(1280, 720); StartPosition = FormStartPosition.CenterScreen; BackColor = Color.Black; KeyPreview = true;
        var sv = new SceneView(p, false, dir) { Dock = DockStyle.Fill, Log = log, ModError = modErr, LinkFired = fired }; Controls.Add(sv);
        sv.Quit += Close; KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape && !sv.ConsoleOpen) Close(); };
        sv.WindowReq = (t, w, h) => WinCtl.ApplyWindow(this, t, w, h); sv.IconReq = ic => WinCtl.ApplyIcon(this, ic);
        if (p.Android?.Enabled == true) { var ts = p.Android.TestSize; Text += " — Android (Beta)"; Shown += (s, e) => WinCtl.ApplyWindow(this, Text, ts.Width, ts.Height); }   // phone-shaped test window
        Shown += (s, e) => sv.Play(); FormClosed += (s, e) => sv.StopPlay();
    }
}

// ═════════ RUNNING A BUILT GAME: black screen → SplashScreen → game ═════════
public class PlayerForm : Form
{
    SceneView sv; Image splash; float t; bool started; System.Windows.Forms.Timer tm = new() { Interval = 16 }; Proj p;
    public PlayerForm(string json)
    { if (Icons.App != null) Icon = Icons.App;
        p = JsonSerializer.Deserialize<Proj>(File.ReadAllText(json), U.Opt); var bc = new BuildCfg(); try { bc = JsonSerializer.Deserialize<BuildCfg>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "build.json")), U.Opt); } catch { }
        Text = string.IsNullOrWhiteSpace(bc.Title) ? p.Name : bc.Title; BackColor = Color.Black; DoubleBuffered = true; KeyPreview = true;
        if (bc.Fullscreen) { FormBorderStyle = FormBorderStyle.None; WindowState = FormWindowState.Maximized; } else { ClientSize = new Size(bc.Width, bc.Height); StartPosition = FormStartPosition.CenterScreen; }
        if (!bc.Splash) t = 4.1f;
        try { splash = Image.FromFile(U.Asset("SplashScreen.png")); } catch { }
        sv = new SceneView(p, false, Path.Combine(AppContext.BaseDirectory, "data")) { Dock = DockStyle.Fill }; sv.Quit += Close; sv.WindowReq = (t, w, h) => WinCtl.ApplyWindow(this, t, w, h); sv.IconReq = ic => WinCtl.ApplyIcon(this, ic); FormClosed += (s, e) => sv.StopPlay();
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape && !sv.ConsoleOpen) Close(); };
        tm.Tick += (s, e) => { t += 0.016f; if (t > 4f && !started) { started = true; Controls.Add(sv); sv.Play(p.StartScene); sv.Focus(); tm.Stop(); } else Invalidate(); };
        tm.Start();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Color.Black); if (started || splash == null) return;
        float a = t < 0.6f ? 0 : t < 1.6f ? t - 0.6f : t < 2.6f ? 1 : t < 3.6f ? 3.6f - t : 0;
        float w = Math.Min(ClientSize.Width * 0.5f, splash.Width), h = w * splash.Height / splash.Width;
        g.DrawImage(splash, (ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
        using var b = new SolidBrush(Color.FromArgb((int)(255 * (1 - Math.Clamp(a, 0, 1))), 0, 0, 0)); g.FillRectangle(b, ClientRectangle);
    }
}
