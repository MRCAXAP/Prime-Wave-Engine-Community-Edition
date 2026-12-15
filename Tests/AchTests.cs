using PrimeWave;
using System.Drawing;
using System.Text.Json;
static class AchTests
{
    public static int Pass, Fail;
    static void Check(string name, bool ok, string info = "") { if (ok) Pass++; else { Fail++; Console.WriteLine("FAIL ach: " + name + " " + info); } }
    static float M(string t, float px, bool b) => t.Length * px * (b ? 0.58f : 0.52f);
    public static void Run()
    {
        var cfg = new AchCfg(); var a1 = cfg.Add(); var a2 = cfg.Add();
        Check("ids unique", a1.Id == "achievement_1" && a2.Id == "achievement_2");
        cfg.Items.Remove(a2); var a3 = cfg.Add(); Check("ids not reused", a3.Id == "achievement_3", a3.Id);
        a1.Name = "Renamed"; Check("name does not change id", a1.Id == "achievement_1" && cfg.Find("achievement_1") == a1);
        // defaults from the spec
        Check("defaults", a1.Icon == "PWE.PNG" && a1.Sound == "Achievement.mp3" && a1.Title == "This achievement doesn't give anything. At all." && a1.Desc == "I'm not joking—absolutely nothing.");
        // settings are saved per achievement and loaded back
        a1.Sound = "x.mp3"; a1.Title = "T"; a1.Desc = "D";
        var json = JsonSerializer.Serialize(cfg, CoreJson.Opt); var back = JsonSerializer.Deserialize<AchCfg>(json, CoreJson.Opt);
        var b1 = back.Find("achievement_1");
        Check("roundtrip", b1.Sound == "x.mp3" && b1.Title == "T" && b1.Desc == "D" && back.NextId == cfg.NextId && back.Items.Count == 2);
        Check("old project (no field) loads", JsonSerializer.Deserialize<AchCfg>("{}", CoreJson.Opt).Items.Count == 0);
        var cl = a1.Clone(); cl.Title = "other"; Check("clone is independent", a1.Title == "T" && cl.Id == a1.Id);
        // earned achievements
        AchStore.Dir = Path.Combine(Path.GetTempPath(), "pwe_ach_test_" + Guid.NewGuid().ToString("N")); const string P = "My:Game";
        Check("give first time", AchStore.Give(P, "achievement_1")); Check("give twice", !AchStore.Give(P, "achievement_1"));
        Check("saved on disk", Directory.GetFiles(AchStore.Dir, "*.achievements.json").Length == 1 && File.ReadAllText(Directory.GetFiles(AchStore.Dir)[0]).Contains("achievement_1"));
        Check("get", AchStore.Get(P).ContainsKey("achievement_1") && AchStore.Get(P)["achievement_1"].Length >= 10);
        Check("other project separate", AchStore.Get("Other").Count == 0);
        Check("remove", AchStore.Remove(P, "achievement_1") && !AchStore.Remove(P, "achievement_1") && AchStore.Get(P).Count == 0);
        AchStore.Give(P, "a"); AchStore.Give(P, "b"); AchStore.Reset(P); Check("reset", AchStore.Get(P).Count == 0);
        try { Directory.Delete(AchStore.Dir, true); } catch { }
        // layout
        var a = new Ach();
        var L = AchCard.Layout(a, 1f, M); Check("icon left", L.HasIcon && L.Icon.X < L.TextX && L.Icon.Width == 64 && L.TextX > L.Icon.Right - 1 && L.W == 380, $"{L.Icon} {L.TextX}");
        a.Title = "Very long title " + string.Join(" ", Enumerable.Repeat("word", 40)); a.Desc = string.Join(" ", Enumerable.Repeat("description", 60));
        L = AchCard.Layout(a, 1f, M); Check("title max 2 lines, desc max 3", L.TitleL.Count == 2 && L.DescL.Count == 3 && L.TitleL[1].EndsWith("…") && L.DescL[2].EndsWith("…"));
        Check("lines fit width", L.TitleL.Concat(L.DescL).All(t => M(t, t == null ? 0 : (L.TitleL.Contains(t) ? L.TitlePx : L.DescPx), L.TitleL.Contains(t)) <= L.TextW + 0.01f));
        a.Title = ""; a.Name = "Fallback name"; a.Desc = ""; L = AchCard.Layout(a, 1f, M); Check("empty title shows name, no description", L.TitleL.Count == 1 && L.TitleL[0] == "Fallback name" && L.DescL.Count == 0);
        var s2 = AchCard.Layout(a, 2f, M); var s1 = AchCard.Layout(a, 1f, M); Check("scale", Math.Abs(s2.W - 2 * s1.W) < 0.01f && s2.H > s1.H);
        var lw = AchCard.Wrap("a" + new string('b', 200), 16, 100, false, 5, M); Check("long word is broken", lw.Count >= 2 && lw.All(t => M(t, 16, false) <= 100.01f));
        Check("wrap newline", AchCard.Wrap("one\ntwo", 16, 500, false, 5, M).SequenceEqual(new[] { "one", "two" }));
    }
}
