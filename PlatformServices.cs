using System.ComponentModel;
using System.Drawing.Design;
using System.Runtime.InteropServices;
namespace PrimeWave;

/// <summary>Windows side of the platform-independent Core: translation, keyboard, sound and the property-grid editors that the Core model cannot reference.</summary>
public static class PlatformServices
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    static readonly Dictionary<string, Keys?> keyCache = new();
    /// <summary>is the key held now (name = a System.Windows.Forms.Keys name, any case)</summary>
    public static bool IsKeyDown(string n)
    {
        if (!keyCache.TryGetValue(n, out var kk)) { kk = Enum.TryParse<Keys>(n, true, out var pk) ? pk : null; keyCache[n] = kk; }
        return kk != null && (GetAsyncKeyState((int)kk.Value) & 0x8000) != 0;
    }
    static bool done;
    public static void Init()
    {
        if (done) return; done = true;
        Txt.Translate = Loc.T; Game.KeyProbe = IsKeyDown; Game.AudioFactory = () => new AudioEngine { Master = Loc.S.Master / 100f };
        // translated names of nested settings (they were attributes of the classes before the model moved to Core)
        TypeDescriptor.AddAttributes(typeof(PhysWorld), new TypeConverterAttribute(typeof(LExpand)));
        TypeDescriptor.AddAttributes(typeof(FogCfg), new TypeConverterAttribute(typeof(LExpand)));
        TypeDescriptor.AddProvider(new EditorBindingsProvider(), typeof(SObj));   // texture picker, list of sound files
    }
}

public class SoundNameConv : StringConverter   // list of files from the Sounds folder
{
    public override bool GetStandardValuesSupported(ITypeDescriptorContext c) => true;
    public override bool GetStandardValuesExclusive(ITypeDescriptorContext c) => false;
    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext c) => new(Frg.SoundFiles().ToArray());
}

/// <summary>adds the property-grid editors that need WinForms to properties of the Core model: SObj.Texture gets the picker, SoundObj.Sound the list of files</summary>
public class EditorBindingsProvider : TypeDescriptionProvider
{
    public EditorBindingsProvider() : base(TypeDescriptor.GetProvider(typeof(object))) { }
    public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object instance) => new Desc(base.GetTypeDescriptor(objectType, instance), objectType);
    class Desc : CustomTypeDescriptor
    {
        readonly Type t; public Desc(ICustomTypeDescriptor parent, Type t) : base(parent) { this.t = t; }
        public override PropertyDescriptorCollection GetProperties() => Fix(base.GetProperties());
        public override PropertyDescriptorCollection GetProperties(Attribute[] attributes) => Fix(base.GetProperties(attributes));
        PropertyDescriptorCollection Fix(PropertyDescriptorCollection c)
        {
            var list = new List<PropertyDescriptor>();
            foreach (PropertyDescriptor pd in c)
            {
                if (pd.Name == "Texture" && typeof(SObj).IsAssignableFrom(t)) list.Add(TypeDescriptor.CreateProperty(t, pd, new EditorAttribute(typeof(TexEd), typeof(UITypeEditor))));
                else if (pd.Name == "Sound" && typeof(SoundObj).IsAssignableFrom(t)) list.Add(TypeDescriptor.CreateProperty(t, pd, new TypeConverterAttribute(typeof(SoundNameConv))));
                else list.Add(pd);
            }
            return new PropertyDescriptorCollection(list.ToArray(), true);
        }
    }
}
