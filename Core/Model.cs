using System.ComponentModel;
using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
namespace PrimeWave;

// ═════════ Project data model (no UI): saved as project.json; the same classes are used by the editor and by the game runtime ═════════
// UI details that belong to the Windows editor (the texture picker of the Texture property, the translated names of PhysWorld / FogCfg) are attached
// by the editor at start-up (PlatformServices.Init), so this assembly has no dependency on WinForms.
public class Mod
{
    public int Id; public string Name = "Module"; public float X, Y; public string Script = ""; [JsonIgnore] public string Error; public string Params = ""; public bool Corrupt; public string Mark = "";   // Mark: colour label (#RRGGBB)
    [JsonIgnore] public bool Loop => Regex.IsMatch(Script ?? "", @"^\s*def\s+update\b", RegexOptions.Multiline);
}
public class Lnk { public int A, B; public bool Green; }
public class Graph { public List<Mod> Mods = new(); public List<Lnk> Links = new(); }
public enum BodyType { None, Static, Dynamic }
[JsonPolymorphic(TypeDiscriminatorPropertyName = "t")]
[JsonDerivedType(typeof(SObj), "obj")]
[JsonDerivedType(typeof(LightObj), "light")]
[JsonDerivedType(typeof(CamObj), "cam")]
[JsonDerivedType(typeof(ParticleObj), "particles")]
[JsonDerivedType(typeof(SoundObj), "sound")]
public class SObj
{
    [JsonIgnore] public float Impact, CrashT = -10; [JsonIgnore] public bool Asleep; [JsonIgnore] public float Steer, Slip; [JsonIgnore] public Dictionary<string, object> Vars;   // runtime only: how hard the last collision was (px/s), time of the last crash event
    [Category("Object"), DisplayName("Name")] public string Name { get; set; } = "Object";
    [Browsable(false)] public string Kind { get; set; } = "Квадрат";
    [Category("Object"), DisplayName("Tag (group)")] public string Tag { get; set; } = "";
    [Category("Object"), DisplayName("Clone template (hidden in game)")] public bool Prefab { get; set; }
    [Category("Transform")] public float X { get; set; }
    [Category("Transform")] public float Y { get; set; }
    [Category("Transform"), DisplayName("Width")] public float W { get; set; } = 80;
    [Category("Transform"), DisplayName("Height")] public float H { get; set; } = 80;
    [Category("Transform"), DisplayName("Rotation (°)")] public float Rotation { get; set; }
    [Browsable(false)] public float HitW { get; set; }
    [Browsable(false)] public float HitH { get; set; }
    [Browsable(false)] public float HitOX { get; set; }
    [Browsable(false)] public float HitOY { get; set; }
    [Browsable(false)] public bool Trigger { get; set; }
    [Browsable(false)] public float Bounce { get; set; }
    public RectangleF HitRect() { float w = HitW > 0 ? HitW : W, h = HitH > 0 ? HitH : H; return new(X + HitOX - w / 2, Y + HitOY - h / 2, w, h); }
    [Category("Appearance"), DisplayName("Texture")] public string Texture { get; set; } = "";
    [Browsable(false)] public string Col { get; set; } = "#FFFFFF";
    [Category("Appearance"), DisplayName("Color"), JsonIgnore] public Color Color { get => ColorTranslator.FromHtml(Col); set => Col = ColorTranslator.ToHtml(value); }
    [Category("Appearance"), DisplayName("Casts shadow")] public bool Solid { get; set; } = true;
    [Category("Appearance"), DisplayName("Visible")] public bool Visible { get; set; } = true;
    [Category("Appearance"), DisplayName("Corner rounding (%)")] public float Rounding { get; set; } = 0;
    [Category("Physics"), DisplayName("Body")] public BodyType Body { get; set; } = BodyType.None;
    [Category("Physics"), DisplayName("Gravity (multiplier)")] public float Gravity { get; set; } = 1;
    [Browsable(false)] public bool Noclip { get; set; }
    [Browsable(false)] public bool Collisions { get; set; } = true;
    [Browsable(false)] public bool PhysicsOn { get; set; } = true;
    [Browsable(false)] public float Mass { get; set; }
    [Browsable(false)] public float Density { get; set; } = 1;
    [Browsable(false)] public float Friction { get; set; } = 0.4f;
    [Browsable(false)] public float LinearDrag { get; set; }
    [Browsable(false)] public float AngularDrag { get; set; } = 0.05f;
    [Browsable(false)] public bool FixedRotation { get; set; }
    [Category("Object"), DisplayName("Parent (object name)")] public string Parent { get; set; } = "";
    [Category("Sound"), DisplayName("Sound conductivity (%)")] public float SoundCond { get; set; } = 30;
    [Browsable(false)] public Graph G { get; set; } = new();   // modules of THIS object
    [JsonIgnore] public float Vx, Vy, Av; [JsonIgnore] public bool Ground;
}
public class LightObj : SObj
{
    [Category("Light"), DisplayName("Radius")] public float Radius { get; set; } = 320;
    [Category("Light"), DisplayName("Brightness (0–1)")] public float Intensity { get; set; } = 1;
    [Category("Light"), DisplayName("Realistic shadows (rays)")] public bool Shadows { get; set; } = true;
    [Category("Light"), DisplayName("Light falloff (Smooth / Linear / Realistic)")] public LightFalloff Falloff { get; set; } = LightFalloff.Smooth;
}
public class CamObj : SObj
{
    [Category("Camera"), DisplayName("Zoom")] public float Zoom { get; set; } = 1;
    [Category("Camera"), DisplayName("Follow (object name)")] public string Follow { get; set; } = "";
    [Category("Camera"), DisplayName("Smoothness (0–0.95)")] public float Smooth { get; set; } = 0.5f;
    [Browsable(false)] public string BgCol { get; set; } = "#14141C";
    [Category("Camera"), DisplayName("Background color"), JsonIgnore] public Color Background { get => ColorTranslator.FromHtml(BgCol); set => BgCol = ColorTranslator.ToHtml(value); }
}
public enum ColorFilter { None, Grayscale, Sepia, Warm, Cold, Vivid, Night }
public enum ShadowQuality { Low, Medium, High, Ultra }
public enum GravityMode { Normal, ZeroGravity, Reverse, Custom }
public enum PhysQuality { Low, Normal, High, Ultra }
public enum FogMode { Uniform, Radial }
public enum LightFalloff { Smooth, Linear, Realistic }
public class ParticleObj : SObj
{
    [Category("Particles"), DisplayName("Particles per second")] public float Rate { get; set; } = 40;
    [Category("Particles"), DisplayName("Lifetime (s)")] public float Life { get; set; } = 1.2f;
    [Category("Particles"), DisplayName("Speed")] public float Speed { get; set; } = 140;
    [Category("Particles"), DisplayName("Spread (°)")] public float Spread { get; set; } = 60;
    [Category("Particles"), DisplayName("Direction (°, -90 = up)")] public float Angle { get; set; } = -90;
    [Category("Particles"), DisplayName("Size")] public float Size { get; set; } = 9;
    [Category("Particles"), DisplayName("Particle gravity")] public float PGravity { get; set; } = 0;
    [Category("Particles"), DisplayName("Enabled")] public bool Active { get; set; } = true;
    [Browsable(false)] public string EndCol { get; set; } = "#FF3300";
    [Category("Particles"), DisplayName("End color"), JsonIgnore] public Color EndColor { get => ColorTranslator.FromHtml(EndCol); set => EndCol = ColorTranslator.ToHtml(value); }
}
public class SoundObj : SObj   // Sound_Point: invisible in the game, shown as a speaker in the editor
{
    [Category("Sound"), DisplayName("Sound file (from Sounds folder)")]  public string Sound { get; set; } = "";
    [Category("Sound"), DisplayName("Volume (0–1)")] public float Volume { get; set; } = 1;
    [Category("Sound"), DisplayName("Hearing radius (px)")] public float Radius { get; set; } = 900;
    [Category("Sound"), DisplayName("Repeat (loop)")] public bool Loop { get; set; } = true;
    [Category("Sound"), DisplayName("Play on start")] public bool Autoplay { get; set; } = true;
    [Category("Echo"), DisplayName("Echo")] public bool Echo { get; set; }
    [Category("Echo"), DisplayName("Echo delay (s)")] public float EchoDelay { get; set; } = 0.22f;
    [Category("Echo"), DisplayName("Echo decay (0–0.9)")] public float EchoFeedback { get; set; } = 0.35f;
}
// ConsoleCmd / ConsoleCfg: see ConsoleCfg.cs
public class PhysWorld   // Physics World: settings of the scene's built-in physics
{
    [Category("World"), DisplayName("Physics enabled")] public bool Enabled { get; set; } = true;
    [Category("Gravity"), DisplayName("Mode (Normal / ZeroGravity / Reverse / Custom)")] public GravityMode Mode { get; set; } = GravityMode.Normal;
    [Category("Gravity"), DisplayName("Strength (m/s²)")] public float Strength { get; set; } = 14;
    [Category("Gravity"), DisplayName("Direction X (Custom mode)")] public float DirX { get; set; } = 0;
    [Category("Gravity"), DisplayName("Direction Y (Custom mode)")] public float DirY { get; set; } = 1;
    [Category("World"), DisplayName("World scale (pixels per meter)")] public float Scale { get; set; } = 100;
    [Category("Simulation"), DisplayName("Simulation quality")] public PhysQuality Quality { get; set; } = PhysQuality.Normal;
}
public class FogCfg
{
    [Category("Fog"), DisplayName("Enabled")] public bool Enabled { get; set; }
    [Browsable(false)] public string Col { get; set; } = "#9AA5B1";
    [Category("Fog"), DisplayName("Color"), JsonIgnore] public Color Color { get { try { return ColorTranslator.FromHtml(Col); } catch { return Color.Gray; } } set => Col = ColorTranslator.ToHtml(value); }
    [Category("Fog"), DisplayName("Density (0–1)")] public float Density { get; set; } = 0.5f;
    [Category("Fog"), DisplayName("Type (Uniform — everywhere, Radial — around center)")] public FogMode Mode { get; set; } = FogMode.Uniform;
    [Category("Fog"), DisplayName("Visibility radius (Radial)")] public float Visibility { get; set; } = 420;
    [Category("Fog"), DisplayName("Edge softness (0–1)")] public float Softness { get; set; } = 0.6f;
    [Category("Fog"), DisplayName("Center: object name (empty = camera)")] public string Target { get; set; } = "";
    [Category("Light in fog"), DisplayName("Light scattering (0–2)")] public float Scatter { get; set; } = 1;
    [Category("Light in fog"), DisplayName("Light cuts through fog (0–1)")] public float LightClear { get; set; } = 0.6f;
    public override string ToString() => Txt.T(Enabled ? "enabled" : "disabled");
}
public class SceneData { public string Name = ""; public List<SObj> Scene = new(); public Graph Systems = new(); }   // an inactive scene (the open one lives in Proj.Scene / Proj.Systems)
public class Proj
{
    public string Name = "", Template = "2D", AppVersion = ""; public List<SObj> Scene = new(); public Graph Systems = new(); public string SceneName = "Main", StartScene = ""; public List<SceneData> Scenes = new(); public ConsoleCfg Console = new(); public AchCfg Ach = new(); public AndroidCfg Android = new();
    public float Darkness = 0.3f, Gravity = 1400, BloomStrength = 0.6f, BloomThreshold = 0.6f; public bool Lighting = true, Shadows = true, PreviewLight = true, Bloom; public ColorFilter Filter; public ShadowQuality ShadowQ = ShadowQuality.High; public PhysWorld World = new(); public FogCfg Fog = new();
}
