using System.Text.Json;
namespace PrimeWave;

/// <summary>creating and copying scene objects (used by the editor and by spawn() / clone() in the game)</summary>
public static class ObjOps
{
    public const string PlayerScript = "# Player controls (platformer)\ndef update(dt):\n    if get(\"noclip\"):\n        move_keys(400)\n    else:\n        walk(250)\n        if pressed(\"Space\"):\n            jump(620)\n    if pressed(\"E\"):\n        send(\"hit\")\non \"Noclip\":\n    set(\"noclip\", not get(\"noclip\"))\n";
    public const string BoxScript = "# The box breaks when the player hits nearby (E key)\non \"hit\":\n    if touching(\"player\"):\n        destroy_self()\n";
    // copies an object together with all its parts (children); names get a common numeric suffix
    public static List<SObj> CloneGroup(List<SObj> all, SObj root, float dx, float dy, bool keepPrefab, bool keepParent)
    {
        var members = new List<SObj> { root };
        for (int i = 0; i < members.Count && i < 300; i++) { var cur = members[i]; members.AddRange(all.Where(x => x.Parent == cur.Name && x != cur && !members.Contains(x)).ToList()); }
        int k = 2; while (members.Any(m => all.Any(q => q.Name == m.Name + k))) k++;
        var res = new List<SObj>();
        foreach (var m in members)
        {
            var c = JsonSerializer.Deserialize<SObj>(JsonSerializer.Serialize(m, typeof(SObj), CoreJson.Opt), CoreJson.Opt);
            c.Name = m.Name + k; if (!keepPrefab) c.Prefab = false; c.X += dx; c.Y += dy;
            if (m == root) { if (!keepParent) c.Parent = ""; } else if (!string.IsNullOrEmpty(m.Parent)) c.Parent = m.Parent + k;
            res.Add(c);
        }
        return res;
    }
    public static string NormKind(string k) => k switch { "Square" => "Квадрат", "Circle" => "Круг", "Light" => "Свет", "Particles" => "Частицы", "Player" or "Platformer Player" => "Игрок", "Ground" => "Земля", "Box" => "Ящик", "Sound" => "Звук", "Camera" => "Камера", _ => k };
    public static string KindName(string k) => k switch { "Квадрат" => "Square", "Круг" => "Circle", "Свет" => "Light", "Частицы" => "Particles", "Игрок" => "Platformer Player", "Земля" => "Ground", "Ящик" => "Box", _ => k };
    public static SObj MakeObj(string kind, float x, float y, IEnumerable<SObj> ex)
    {
        kind = NormKind(kind); SObj o;
        switch (kind)
        {
            case "Свет": o = new LightObj { Kind = "Свет", Name = "Light", Col = "#FFE9B0", Solid = false, W = 40, H = 40 }; break;
            case "Круг": o = new SObj { Kind = "Круг", Name = "Circle", Col = "#B55CF6", Solid = false, SoundCond = 60 }; break;
            case "Игрок": o = new SObj { Kind = "Квадрат", Name = "Platformer Player", Col = "#5CA8F6", Body = BodyType.Dynamic, Tag = "player", W = 50, H = 70, FixedRotation = true, SoundCond = 100 }; o.G.Mods.Add(new Mod { Id = 1, Name = "Controls", X = 60, Y = 70, Script = PlayerScript }); break;
            case "Земля": o = new SObj { Kind = "Квадрат", Name = "Ground", Col = "#4A4A5A", Body = BodyType.Static, W = 700, H = 40, SoundCond = 15 }; break;
            case "Ящик": o = new SObj { Kind = "Квадрат", Name = "Box", Col = "#C8A064", Body = BodyType.Dynamic, Tag = "box", W = 60, H = 60, SoundCond = 70 }; o.G.Mods.Add(new Mod { Id = 1, Name = "Breakable", X = 60, Y = 70, Script = BoxScript }); break;
            case "Sound_Point": case "Звук": o = new SoundObj { Kind = "Звук", Name = "Sound_Point", Solid = false, W = 40, H = 40 }; break;
            case "Частицы": o = new ParticleObj { Kind = "Частицы", Name = "Particles", Col = "#FFD060", Solid = false, W = 30, H = 30 }; break;
            default: o = new SObj { Kind = "Квадрат", Name = "Square", Col = "#808080" }; break;
        }
        o.X = x; o.Y = y; string b = o.Name; int i = 1; while (ex.Any(q => q.Name == o.Name)) o.Name = b + (++i); return o;
    }
}
