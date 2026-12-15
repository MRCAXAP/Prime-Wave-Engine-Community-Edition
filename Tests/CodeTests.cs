using PrimeWave;
static class CodeTests
{
    public static int Pass, Fail;
    static void Check(string n, bool ok, string info = "") { if (ok) Pass++; else { Fail++; Console.WriteLine("FAIL code: " + n + " " + info); } }
    static string Kinds(string line, ISet<string> fns = null) => string.Join(" ", CodeSyntax.Tokenize(line, fns).Select(s => s.Kind + ":" + line.Substring(s.Start, s.Length)));
    public static void Run()
    {
        Check("def", Kinds("def update(dt):").StartsWith("Keyword:def FuncDef:update"), Kinds("def update(dt):"));
        Check("if / number / operator", Kinds("if x == 5:") == "Keyword:if Operator:== Number:5 Operator::", Kinds("if x == 5:"));
        Check("comment", Kinds("x = 1  # hello \"no\"") == "Operator:= Number:1 Comment:# hello \"no\"", Kinds("x = 1  # hello \"no\""));
        Check("hash inside a string", Kinds("s = \"a # b\"") == "Operator:= String:\"a # b\"", Kinds("s = \"a # b\""));
        Check("f-string and single quotes", Kinds("print(f\"HP {hp}\", 'x')").Contains("String:f\"HP {hp}\"") && Kinds("print(f\"HP {hp}\", 'x')").Contains("String:'x'"));
        Check("escaped quote", Kinds("s = \"a\\\"b\" + 1") == "Operator:= String:\"a\\\"b\" Operator:+ Number:1", Kinds("s = \"a\\\"b\" + 1"));
        Check("unclosed string runs to the end", Kinds("s = \"abc").EndsWith("String:\"abc"));
        Check("builtin and engine functions", Kinds("x = len(a) + key(\"Left\")").Contains("Builtin:len") && Kinds("x = len(a) + key(\"Left\")").Contains("Builtin:key"));
        Check("name without a call is plain", !Kinds("len = 3").Contains("Builtin"));
        var fns = CodeSyntax.DefinedFunctions(new[] { "def shoot(a):", "  def inner():", "x = 1" }); Check("defined functions", fns.SetEquals(new[] { "shoot", "inner" }));
        Check("user function call", Kinds("shoot(3)", fns) == "UserFn:shoot Operator::?".Replace(" Operator::?", "") + " Number:3" || Kinds("shoot(3)", fns).StartsWith("UserFn:shoot"), Kinds("shoot(3)", fns));
        Check("user function without set stays plain", !Kinds("shoot(3)").Contains("UserFn"));
        Check("constants", Kinds("x = PI + BODY_DYNAMIC").Contains("Constant:PI") && Kinds("x = PI + BODY_DYNAMIC").Contains("Constant:BODY_DYNAMIC"));
        Check("True/None are keywords", Kinds("x = True or None") == "Operator:= Keyword:True Keyword:or Keyword:None", Kinds("x = True or None"));
        Check("numbers", Kinds("x = 1.5 + .5 + 1e3 + 2E-2") == "Operator:= Number:1.5 Operator:+ Number:.5 Operator:+ Number:1e3 Operator:+ Number:2E-2", Kinds("x = 1.5 + .5 + 1e3 + 2E-2"));
        Check("dotted name is plain", Kinds("a.len(1)") == "Number:1" || !Kinds("a.len(1)").Contains("Builtin"), Kinds("a.len(1)"));
        Check("lambda / on / try", Kinds("on \"hit\":").StartsWith("Keyword:on String:\"hit\"") && Kinds("try:").StartsWith("Keyword:try") && Kinds("f = lambda x: x").Contains("Keyword:lambda"));
        Check("empty and blank lines", CodeSyntax.Tokenize("").Count == 0 && CodeSyntax.Tokenize("    \t ").Count == 0);
        Check("spans in order and inside the line", CodeSyntax.Tokenize("def f(a): return a[0] + 'x'  # c").Zip(CodeSyntax.Tokenize("def f(a): return a[0] + 'x'  # c").Skip(1), (p, q) => p.Start + p.Length <= q.Start).All(b => b));
        Check("error line", CodeSyntax.ErrorLine("Unknown name: x (line 12, in f())") == 12 && CodeSyntax.ErrorLine("Index out of range (line 3)") == 3 && CodeSyntax.ErrorLine("boom") == 0 && CodeSyntax.ErrorLine(null) == 0);
        // every function the engine can call is highlighted (the list is generated from Program.cs)
        Check("host names include the ones that were missing before", new[] { "mouse_y", "time", "screen_h", "hit_x", "velocity_y", "mouse_wheel", "touch_count", "stick_x", "tap", "swipe", "button", "is_android", "give_achievement", "window" }.All(n => HostNames.All.Contains(n)));
        var dup = HostNames.All.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList(); Check("no duplicate host names", dup.Count == 0, string.Join(",", dup));
        // the list must contain every case of Game.Host (only when the tests run inside the engine folder)
        string dir = AppContext.BaseDirectory; string prog = null; for (int i = 0; i < 8 && dir != null; i++) { var f = Path.Combine(dir, "Core", "Game.cs"); if (File.Exists(f) && File.Exists(Path.Combine(dir, "PrimeWaveEngine.csproj"))) { prog = f; break; } dir = Path.GetDirectoryName(dir); }
        if (prog == null) { Console.WriteLine("(note) Core/Game.cs not found next to the tests: the host-name coverage test was skipped"); return; }
        var lines = File.ReadAllLines(prog); int start = Array.FindIndex(lines, l => l.Contains("object Host(Inst i, string n, object[] a)")); int end = Array.FindIndex(lines, start, l => l.Contains("Unknown function: \") + n"));
        var cases = new List<string>(); foreach (var l in lines.Skip(start).Take(end - start)) if (l.StartsWith("            case \"")) foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(l, "case \"([A-Za-z_]\\w*)\":")) cases.Add(m.Groups[1].Value);
        var missing = cases.Where(c => !HostNames.All.Contains(c)).Distinct().ToList(); Check("HostNames.cs lists every function of Game.Host (run Tools/GenHostNames.py if this fails)", missing.Count == 0, string.Join(",", missing));
        Check("Game.Host has no duplicate case labels", cases.GroupBy(x => x).All(g => g.Count() == 1), string.Join(",", cases.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key)));
    }
}
