using System.Drawing;
using System.Text.Json;
namespace PrimeWave;

// ═════════ PWE Achievements — data, storage of earned achievements and the card layout (no UI here: it can be tested alone) ═════════

/// <summary>One achievement of the project. The notification look (card colors, icon on the left, top-right corner, slide animation) is the same for all achievements and is defined in <see cref="AchCard"/>. Id never changes (the name can be edited at any time), so scripts must use the Id.</summary>
public class Ach
{
    public string Id = "", Name = "New achievement", Icon = "PWE.PNG";
    // text of the notification (the demo texts are replaceable); empty title = the achievement Name is shown
    public string Title = "This achievement doesn't give anything. At all.", Desc = "I'm not joking—absolutely nothing.";
    public string Sound = "Achievement.mp3";   // file in Assets, "" = no sound
    public Ach Clone() => JsonSerializer.Deserialize<Ach>(JsonSerializer.Serialize(this, CoreJson.Opt), CoreJson.Opt);
}

public class AchCfg
{
    public List<Ach> Items = new(); public int NextId = 1;
    public Ach Find(string id) => Items.FirstOrDefault(a => a.Id == id);
    /// <summary>creates an empty achievement with a unique id (ids of deleted achievements are not reused)</summary>
    public Ach Add()
    {
        string id; do id = "achievement_" + NextId++; while (Find(id) != null);
        var a = new Ach { Id = id }; Items.Add(a); return a;
    }
}

/// <summary>Achievements the player has earned: id → time. Kept per project in %AppData%\PrimeWave\Saves\&lt;project&gt;.achievements.json</summary>
public static class AchStore
{
    static readonly Dictionary<string, Dictionary<string, string>> cache = new(); static readonly object gate = new();
    public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PrimeWave", "Saves");
    static string PathOf(string proj) => Path.Combine(Dir, string.Concat((string.IsNullOrWhiteSpace(proj) ? "game" : proj).Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch)) + ".achievements.json");
    static Dictionary<string, string> Load(string proj)
    {
        if (cache.TryGetValue(proj ?? "", out var d)) return d;
        d = new();
        try { var f = PathOf(proj); if (File.Exists(f)) d = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(f)) ?? new(); } catch { d = new(); }
        return cache[proj ?? ""] = d;
    }
    static void Write(string proj, Dictionary<string, string> d)
    {
        try { Directory.CreateDirectory(Dir); File.WriteAllText(PathOf(proj), JsonSerializer.Serialize(d, new JsonSerializerOptions { WriteIndented = true })); } catch { }
    }
    /// <summary>a copy: id → ISO time</summary>
    public static Dictionary<string, string> Get(string proj) { lock (gate) return new Dictionary<string, string>(Load(proj)); }
    /// <summary>true when the achievement was given now (false: the player already had it)</summary>
    public static bool Give(string proj, string id) { lock (gate) { var d = Load(proj); if (d.ContainsKey(id)) return false; d[id] = DateTime.Now.ToString("s"); Write(proj, d); return true; } }
    public static bool Remove(string proj, string id) { lock (gate) { var d = Load(proj); if (!d.Remove(id)) return false; Write(proj, d); return true; } }
    public static void Reset(string proj) { lock (gate) { var d = Load(proj); d.Clear(); Write(proj, d); } }
}

/// <summary>Size and text lines of an achievement notification. The same layout is drawn by the editor preview (GDI+) and by the game (Direct2D).</summary>
public static class AchCard
{
    public const float BaseW = 380;
    // One shared look for every notification (kept simple on purpose: per-achievement styling is not part of CE)
    public static readonly Color CardColor = Color.FromArgb(43, 43, 50), BorderColor = Color.FromArgb(155, 92, 246);
    public const float BorderW = 2;
    public const float AnimInMs = 450, HoldMs = 3500, AnimOutMs = 400;   // slide in, stay, slide out (from the top-right corner)
    public class Lay { public float W, H, Pad, TextX, TextW, TextTop, TitlePx, DescPx, TitleLine, DescLine, Gap; public bool HasIcon; public RectangleF Icon; public List<string> TitleL = new(), DescL = new(); }
    public static string ShownTitle(Ach a) => string.IsNullOrWhiteSpace(a.Title) ? a.Name ?? "" : a.Title;

    public static Lay Layout(Ach a, float s, Func<string, float, bool, float> measure)
    {
        var L = new Lay { Pad = 14 * s, TitlePx = 16 * s, DescPx = 13 * s, Gap = 4 * s }; L.TitleLine = L.TitlePx * 1.3f; L.DescLine = L.DescPx * 1.35f; L.W = BaseW * s;
        float ic = 64 * s, between = 12 * s; L.HasIcon = true; float tw = L.W - 2 * L.Pad - ic - between;   // the icon is always on the left
        L.Icon = new RectangleF(L.Pad, 0, ic, ic); float tx = L.Pad + ic + between;
        L.TextX = tx; L.TextW = tw;
        L.TitleL = Wrap(ShownTitle(a), L.TitlePx, tw, true, 2, measure); L.DescL = Wrap(a.Desc ?? "", L.DescPx, tw, false, 3, measure);
        float th = L.TitleL.Count * L.TitleLine + (L.TitleL.Count > 0 && L.DescL.Count > 0 ? L.Gap : 0) + L.DescL.Count * L.DescLine;
        L.H = Math.Max(Math.Max(th, L.HasIcon ? ic : 0) + 2 * L.Pad, 60 * s); L.TextTop = (L.H - th) / 2;
        if (L.HasIcon) L.Icon = new RectangleF(L.Icon.X, (L.H - ic) / 2, ic, ic);
        return L;
    }
    /// <summary>greedy word wrap; the last allowed line ends with "…" if the text does not fit</summary>
    public static List<string> Wrap(string text, float px, float maxW, bool bold, int maxLines, Func<string, float, bool, float> measure)
    {
        var res = new List<string>(); if (string.IsNullOrEmpty(text)) return res;
        foreach (var para in text.Replace("\r", "").Split('\n'))
        {
            var cur = "";
            foreach (var w0 in para.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var w = w0;
                while (measure(w, px, bold) > maxW && w.Length > 1) { int k = w.Length - 1; while (k > 1 && measure(w.Substring(0, k), px, bold) > maxW) k--; if (cur != "") { res.Add(cur); cur = ""; } res.Add(w.Substring(0, k)); w = w.Substring(k); }
                var t = cur == "" ? w : cur + " " + w;
                if (measure(t, px, bold) <= maxW) cur = t; else { res.Add(cur); cur = w; }
            }
            res.Add(cur);
        }
        if (res.Count > maxLines)
        {
            res = res.Take(maxLines).ToList(); var last = res[^1] + "…";
            while (last.Length > 1 && measure(last, px, bold) > maxW) last = last.Substring(0, last.Length - 2) + "…";
            res[^1] = last;
        }
        return res;
    }
}
