using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
namespace PrimeWave;

// ───── Prime Wave Script: a simple Python-like language ─────
public class Stm { public string K, N; public List<string> T = new(), A = new(); public List<Stm> B = new(), E = new(); public int Ln; public List<List<string>> Dflt, Dsc; public List<string> X; }

/// <summary>Script error with line number and call trace. Hard = cannot be caught by try/except (step limit, recursion limit).</summary>
public class PwsEx : Exception
{
    public string Base; public int Line; public string Func; public List<string> Frames = new(); public int FrameDepth = -1, More; public bool Hard;
    public PwsEx(string msg) : base(msg) { Base = msg; }
    public string Where => Base + (Line > 0 ? " (" + Txt.T("line ") + Line + (Func != null ? Txt.T(", in ") + Func + "()" : "") + ")" : "");
    public override string Message => Where + (Frames.Count > 0 ? "\n  " + string.Join("\n  ", Frames) : "") + (More > 0 ? "\n  ... " + Txt.T("and ") + More + Txt.T(" more calls") : "");
}
public class PwsStop : PwsEx { public PwsStop(string m) : base(m) { Hard = true; } }
public class Lam { public List<string> P; public List<string> Body; public Dictionary<string, object> Cap; }
public class FnRef { public string N; }

public class PWS
{
    public Dictionary<string, object> G = new(); public Func<string, object[], object> Host;
    /// <summary>non-fatal messages (division by zero, iterating None, ...). The engine routes them to the log.</summary>
    public Action<string> Warn;
    /// <summary>strict_math(True): division / modulo by zero throws instead of returning 0</summary>
    public bool StrictMath;
    /// <summary>problems found right after Load (unknown function names with a hint). Not fatal.</summary>
    public List<string> Lint = new();
    /// <summary>names of all engine functions; filled by the engine (HostNames.All). null = no lint, no hints.</summary>
    public static HashSet<string> KnownHost;
    public const int MaxSteps = 300000, MaxDepth = 200;

    Dictionary<string, Stm> F = new(); Dictionary<string, List<Stm>> H = new(); List<Stm> prog = new(); List<(int ind, List<string> t, int ln)> L; int pos, steps, curLn, fnDepth; object ret;
    readonly Stack<string> fnNames = new(); readonly HashSet<string> warned = new();
    static readonly Random Rnd = new();
    public bool Has(string f) => F.ContainsKey(f);

    // ── constants: the engine uses strings for modes; these names save typos ──
    public static readonly Dictionary<string, object> Consts = new()
    {
        ["PI"] = Math.PI, ["TAU"] = Math.PI * 2, ["INF"] = double.PositiveInfinity,
        ["BODY_NONE"] = "None", ["BODY_STATIC"] = "Static", ["BODY_DYNAMIC"] = "Dynamic",
        ["KIND_SQUARE"] = "Square", ["KIND_CIRCLE"] = "Circle", ["KIND_LIGHT"] = "Light",
        ["GRAVITY_NORMAL"] = "Normal", ["GRAVITY_ZERO"] = "Zero", ["GRAVITY_REVERSE"] = "Reverse", ["GRAVITY_CUSTOM"] = "Custom",
        ["FILTER_NONE"] = "None", ["FILTER_GRAYSCALE"] = "Grayscale", ["FILTER_SEPIA"] = "Sepia", ["FILTER_WARM"] = "Warm", ["FILTER_COLD"] = "Cold", ["FILTER_VIVID"] = "Vivid", ["FILTER_NIGHT"] = "Night",
    };
    /// <summary>named arguments for engine functions: name → (parameter, default; null = required)</summary>
    public static readonly Dictionary<string, (string name, object def)[]> HostParams = new()
    {
        ["window"] = new (string, object)[] { ("title", null), ("width", null), ("height", null) },
        ["drive"] = new (string, object)[] { ("gas", null), ("steer", null), ("max_speed", 520.0), ("accel", 900.0), ("turn", 150.0), ("grip", 8.0), ("handbrake", 0.0) },
    };
    static readonly HashSet<string> Kw = new() { "if", "elif", "else", "while", "for", "in", "not", "and", "or", "def", "return", "lambda", "try", "except", "global", "on", "break", "continue", "pass", "True", "False", "None" };
    static readonly HashSet<string> Hdr = new() { "if", "elif", "else", "while", "for", "def", "try", "except" };

    public PWS() { foreach (var kv in Consts) G[kv.Key] = kv.Value; }

    // ───── tokenizer ─────
    static readonly Regex Rx = new(@"\G\s*(?:(\d+\.?\d*(?:[eE][-+]?\d+)?)|(f?""(?:[^""\\]|\\.)*""|f?'(?:[^'\\]|\\.)*')|([A-Za-z_]\w*(?:\.[A-Za-z_]\w*)*)|(\*\*=|//=|<<|>>|==|!=|<=|>=|\*\*|//|\+=|-=|\*=|/=|%=|[-+*/%<>=(),:\[\]{}&|^~]))");
    static readonly ConcurrentDictionary<string, List<string>> tokCache = new();
    static List<string> Tok(string s)
    {
        var l = new List<string>(); int p = 0;
        while (p < s.Length)
        {
            var m = Rx.Match(s, p);
            if (!m.Success) { if (s.Substring(p).Trim() == "") break; throw new Exception(Txt.T("Unexpected character: ") + s.Substring(p).Trim()); }
            l.Add(m.Value.Trim()); p = m.Index + m.Length;
        }
        return l;
    }
    static List<string> TokCached(string s) { if (tokCache.TryGetValue(s, out var l)) return l; l = Tok(s); if (tokCache.Count < 2000) tokCache[s] = l; return l; }
    static bool Opn(string x) => x is "(" or "[" or "{";
    static bool Cls(string x) => x is ")" or "]" or "}";
    static int FindTop(List<string> t, string kw, int from = 0) { int d = 0; for (int k = from; k < t.Count; k++) { if (Opn(t[k])) d++; else if (Cls(t[k])) d--; else if (d == 0 && t[k] == kw) return k; } return -1; }
    static int Close(List<string> t, int open) { int d = 0; for (int k = open; k < t.Count; k++) { if (Opn(t[k])) d++; else if (Cls(t[k]) && --d == 0) return k; } return t.Count; }
    /// <summary>split by a separator at bracket depth 0 (lambda parameter lists keep their commas). Empty parts are dropped.</summary>
    static List<List<string>> SplitTop(List<string> t, string sep)
    {
        var res = new List<List<string>>(); int d = 0, st = 0; bool lam = false;
        for (int k = 0; k <= t.Count; k++)
        {
            if (k < t.Count) { var x = t[k]; if (Opn(x)) d++; else if (Cls(x)) d--; else if (d == 0 && x == "lambda") lam = true; else if (d == 0 && x == ":" && lam) lam = false; }
            if (k == t.Count || (d == 0 && t[k] == sep && !lam)) { if (k > st) res.Add(t.GetRange(st, k - st)); st = k + 1; }
        }
        return res;
    }
    static readonly Regex IdRx = new(@"^[A-Za-z_]\w*$");
    static bool IsId(string s)
    {
        if (s.Length == 0 || !(char.IsLetter(s[0]) || s[0] == '_')) return false;
        for (int k = 1; k < s.Length; k++) if (!(char.IsLetterOrDigit(s[k]) || s[k] == '_')) return false;
        return !Kw.Contains(s);
    }
    static readonly HashSet<string> AsgOps = new() { "=", "+=", "-=", "*=", "/=", "%=", "**=", "//=" };
    static int FindAsg(List<string> t) { int d = 0; for (int k = 0; k < t.Count; k++) { if (Opn(t[k])) d++; else if (Cls(t[k])) d--; else if (d == 0 && AsgOps.Contains(t[k])) return k; } return -1; }

    // text of one source line without the # comment (a # inside a string stays)
    static string StripComment(string s)
    {
        char q = '\0';
        for (int k = 0; k < s.Length; k++)
        {
            char c = s[k];
            if (q != '\0') { if (c == '\\') k++; else if (c == q) q = '\0'; }
            else if (c == '"' || c == '\'') q = c;
            else if (c == '#') return s.Substring(0, k);
        }
        return s;
    }
    static int Depth(string s)
    {
        int d = 0; char q = '\0';
        for (int k = 0; k < s.Length; k++)
        {
            char c = s[k];
            if (q != '\0') { if (c == '\\') k++; else if (c == q) q = '\0'; }
            else if (c == '"' || c == '\'') q = c;
            else if (c is '(' or '[' or '{') d++; else if (c is ')' or ']' or '}') d--;
        }
        return d;
    }

    public bool HasHandler(string m) => H.ContainsKey(m) || F.ContainsKey("on_msg");

    // ───── loading / parsing ─────
    public void Load(string code)
    {
        F.Clear(); H.Clear(); L = new(); pos = 0; warned.Clear(); Lint = new();
        var lines = code.Replace("\r", "").Split('\n');
        for (int n = 0; n < lines.Length; n++)
        {
            var s = StripComment(lines[n]); if (s.Trim() == "") continue;
            int startLn = n + 1;
            // a list, dictionary or call can continue on the next lines
            int dep = Depth(s);
            while (dep > 0 && n + 1 < lines.Length) { n++; s += " " + StripComment(lines[n]).Trim(); dep = Depth(s); }
            int ind = 0; foreach (var c in s) { if (c == ' ') ind++; else if (c == '\t') ind += 4; else break; }
            List<string> tk;
            try { tk = Tok(s); } catch (Exception ex) { throw new PwsEx(ex.Message) { Line = startLn }; }
            int ci = tk.Count > 1 && (tk[0] is "if" or "elif" or "else" or "while" or "for" or "def" or "on" or "try" or "except") ? FindTop(tk, ":") : -1;
            if (ci >= 0 && ci < tk.Count - 1) { L.Add((ind, tk.GetRange(0, ci + 1), startLn)); L.Add((ind + 4, tk.GetRange(ci + 1, tk.Count - ci - 1), startLn)); } else L.Add((ind, tk, startLn));
        }
        prog = L.Count == 0 ? new() : Blk(L[0].ind);
        if (pos < L.Count) throw new PwsEx(Txt.T("Indentation error")) { Line = L[pos].ln };
        DoLint();
    }
    PwsEx Syn(string msg, int ln) => new PwsEx(msg) { Line = ln };
    List<Stm> Blk(int ind)
    {
        var r = new List<Stm>();
        while (pos < L.Count && L[pos].ind == ind)
        {
            var (_, t, ln) = L[pos++]; string k = t[0]; bool hdr = t[^1] == ":";
            if (Hdr.Contains(k) && !hdr) throw Syn(Txt.T("Expected ':' at the end of the line"), ln);
            if (k == "if" && hdr) r.Add(If(t, ind, ln));
            else if ((k == "elif" || k == "else" || k == "except") && hdr) throw Syn("'" + k + "' " + Txt.T("without a matching") + (k == "except" ? " try" : " if"), ln);
            else if (k == "while" && hdr) r.Add(new Stm { K = "while", Ln = ln, T = t.GetRange(1, t.Count - 2), B = Sub(ind) });
            else if (k == "for" && hdr)
            {
                int ix = t.IndexOf("in"); if (ix < 2 || ix > t.Count - 3) throw Syn(Txt.T("Wrong 'for': use  for x in list:"), ln);
                var names = t.GetRange(1, ix - 1).Where(x => x != ",").ToList(); if (names.Count == 0 || names.Any(x => !IsId(x))) throw Syn(Txt.T("Wrong 'for': use  for x in list:"), ln);
                r.Add(new Stm { K = "for", Ln = ln, A = names, T = t.GetRange(ix + 1, t.Count - ix - 2), B = Sub(ind) });
            }
            else if (k == "def" && hdr && t.Count >= 5 && t[2] == "(")
            {
                int cl = Close(t, 2); var ps = new List<string>(); var df = new List<List<string>>();
                foreach (var seg in SplitTop(t.GetRange(3, Math.Max(0, cl - 3)), ",")) { ps.Add(seg[0]); df.Add(seg.Count > 2 && seg[1] == "=" ? seg.GetRange(2, seg.Count - 2) : null); }
                F[t[1]] = new Stm { K = "def", N = t[1], Ln = ln, A = ps, Dflt = df, B = Sub(ind) };
            }
            else if (k == "def") throw Syn(Txt.T("Wrong 'def': use  def name(a, b):"), ln);
            else if (k == "try" && hdr)
            {
                var s = new Stm { K = "try", Ln = ln, B = Sub(ind) };
                if (pos < L.Count && L[pos].ind == ind && L[pos].t[0] == "except")
                {
                    var n = L[pos++].t; if (n[^1] != ":") throw Syn(Txt.T("Expected ':' at the end of the line"), L[pos - 1].ln);
                    if (n.Count == 3 && IsId(n[1])) s.N = n[1]; else if (n.Count != 2) throw Syn(Txt.T("Wrong 'except': use  except:  or  except err:"), L[pos - 1].ln);
                    s.E = Sub(ind);
                }
                else throw Syn(Txt.T("'try' needs an 'except'"), ln);
                r.Add(s);
            }
            else if (k == "return") { var s = new Stm { K = "return", Ln = ln, T = t.GetRange(1, t.Count - 1) }; r.Add(s); }
            else if (k == "on" && hdr && t.Count == 3 && (t[1][0] == '"' || t[1][0] == '\'')) { var nm = Unesc(t[1].Substring(1, t[1].Length - 2)); var body = Sub(ind); if (!H.TryGetValue(nm, out var hl)) H[nm] = hl = new(); hl.AddRange(body); }
            else if (k == "break" || k == "pass" || k == "continue") r.Add(new Stm { K = k, Ln = ln });
            else if (k == "global") r.Add(new Stm { K = "global", Ln = ln, A = t.Skip(1).Where(x => x != ",").ToList() });
            else
            {
                int p = FindAsg(t);
                if (p > 0 && p < t.Count - 1)
                {
                    var lhs = t.GetRange(0, p); var rhs = t.GetRange(p + 1, t.Count - p - 1); string op = t[p];
                    if (lhs.Count == 1 && !Kw.Contains(lhs[0]) && !char.IsDigit(lhs[0][0]) && lhs[0][0] != '"' && lhs[0][0] != '\'') r.Add(new Stm { K = "set", Ln = ln, N = lhs[0], A = { op }, T = rhs });
                    else if (lhs.Count > 2 && FindTop(lhs, ",") > 0 && op == "=" && SplitTop(lhs, ",").All(x => x.Count == 1 && IsId(x[0]))) r.Add(new Stm { K = "massign", Ln = ln, A = SplitTop(lhs, ",").Select(x => x[0]).ToList(), T = rhs });
                    else if (lhs.Count >= 4 && lhs[^1] == "]" && IsId(lhs[0].Split('.')[0]))
                    {
                        int d = 0, open = -1; for (int q = lhs.Count - 1; q >= 0; q--) { if (Cls(lhs[q])) d++; else if (Opn(lhs[q]) && --d == 0) { open = q; break; } }
                        if (open < 1) throw Syn(Txt.T("Wrong assignment"), ln);
                        r.Add(new Stm { K = "setidx", Ln = ln, X = lhs.GetRange(0, open), N = null, A = { op }, Dsc = new() { lhs.GetRange(open + 1, lhs.Count - open - 2) }, T = rhs });
                    }
                    else throw Syn(Txt.T("Wrong assignment"), ln);
                }
                else r.Add(new Stm { K = "expr", Ln = ln, T = t });
            }
        }
        return r;
    }
    List<Stm> Sub(int ind) { if (pos >= L.Count || L[pos].ind <= ind) return new(); return Blk(L[pos].ind); }   // an empty body is allowed
    Stm If(List<string> t, int ind, int ln)
    {
        var s = new Stm { K = "if", Ln = ln, T = t.GetRange(1, t.Count - 2) }; s.B = Sub(ind);
        if (pos < L.Count && L[pos].ind == ind)
        {
            var (_, n, nl) = L[pos];
            if (n[0] == "elif") { if (n[^1] != ":") throw Syn(Txt.T("Expected ':' at the end of the line"), nl); pos++; s.E = new() { If(n, ind, nl) }; }
            else if (n[0] == "else") { if (n[^1] != ":") throw Syn(Txt.T("Expected ':' at the end of the line"), nl); pos++; s.E = Sub(ind); }
        }
        return s;
    }

    // ───── static check: calls to names that are not defined anywhere ─────
    public static readonly string[] Builtins = (
        "range abs sqrt sin cos min max round int str len distance angle_to lerp clamp sign floor ceil atan2 pow tan atan asin acos log exp rad deg rand_int " +
        "substr startswith endswith contains find split join upper lower trim replace num list append insert pop remove get_at set_at index_of sort reverse clear copy " +
        "dict dset dget dhas ddel dkeys random " +
        "map filter sorted sum any all enumerate zip values items type bool float is_int fmt pad ord chr slice extend count raise assert strict_math band bor bxor bnot shl shr idiv keys").Split(' ');
    static readonly HashSet<string> BuiltinSet = new(Builtins);
    void DoLint()
    {
        if (KnownHost == null) return;
        var vars = new HashSet<string>(); foreach (var (_, tk, _) in L) for (int k = 0; k < tk.Count; k++) if (IsId(tk[k]) && !(k + 1 < tk.Count && tk[k + 1] == "(")) vars.Add(tk[k]);
        var seen = new HashSet<string>();
        foreach (var (_, tk, ln) in L)
            for (int k = 0; k + 1 < tk.Count; k++)
                if (tk[k + 1] == "(" && IsId(tk[k]) && !(k > 0 && tk[k - 1] == "def") && !F.ContainsKey(tk[k]) && !BuiltinSet.Contains(tk[k]) && !KnownHost.Contains(tk[k]) && !vars.Contains(tk[k]) && seen.Add(tk[k] + ":" + ln))
                {
                    var sg = Suggest(tk[k], KnownHost.Concat(Builtins).Concat(F.Keys));
                    Lint.Add(Txt.T("Unknown function: ") + tk[k] + " (" + Txt.T("line ") + ln + ")" + (sg != null ? ". " + Txt.T("Did you mean: ") + sg + "?" : ""));
                }
    }
    public static string Suggest(string n, IEnumerable<string> cand)
    {
        string best = null; int bd = n.Length <= 3 ? 1 : n.Length <= 6 ? 2 : 3;
        foreach (var c in cand) { if (c.Length == 0 || Math.Abs(c.Length - n.Length) > bd) continue; int d = Lev(n.ToLowerInvariant(), c.ToLowerInvariant()); if (d <= bd && (best == null || d < bd)) { best = c; bd = d; } }
        return best;
    }
    static int Lev(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i; for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++) for (int j = 1; j <= b.Length; j++) d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[a.Length, b.Length];
    }

    // ───── running ─────
    public void RunMain() { steps = 0; fnDepth = 0; fnNames.Clear(); Run(prog, G); }
    public object Invoke(string f, params object[] a) { steps = 0; fnDepth = 0; fnNames.Clear(); return Call(f, a, null); }
    // receive a message: "on name:" blocks and the on_msg(name) function
    public void Handle(string msg)
    {
        steps = 0; fnDepth = 0; fnNames.Clear(); if (H.TryGetValue(msg, out var b)) Run(b, G);
        if (F.ContainsKey("on_msg")) Call("on_msg", new object[] { msg }, null);
    }
    void WarnOnce(string m) { var full = m + " (" + Txt.T("line ") + curLn + ")"; if (Warn != null && warned.Add(full)) Warn(full); }
    PwsEx Locate(Exception ex, Stm s)
    {
        var px = ex as PwsEx ?? new PwsEx(ex switch { IndexOutOfRangeException => Txt.T("Not enough arguments for the function"), InvalidCastException => Txt.T("Wrong type of an argument"), NullReferenceException => Txt.T("Missing value (None)"), _ => ex.Message });
        if (px.Line == 0) { px.Line = s.Ln; px.Func = fnNames.Count > 0 ? fnNames.Peek() : null; px.FrameDepth = fnDepth; }
        else if (px.FrameDepth != fnDepth) { if (px.Frames.Count >= 6) px.More++; else px.Frames.Add(Txt.T("called from line ") + s.Ln + (fnNames.Count > 0 ? Txt.T(", in ") + fnNames.Peek() + "()" : "")); px.FrameDepth = fnDepth; }
        return px;
    }
    int Run(List<Stm> b, Dictionary<string, object> e)
    {
        foreach (var s in b)
        {
            curLn = s.Ln;
            try
            {
                if (++steps > MaxSteps) throw new PwsStop(Txt.T("Infinite loop?"));
                switch (s.K)
                {
                    case "set": { var v = Ev(s.T, e); if (s.A[0] != "=") v = Bin(s.A[0][..^1], Get(s.N, e), v); Set(s.N, e, v); break; }
                    case "massign":
                    {
                        var vals = Args(s.T, e); if (vals.Length == 1 && s.A.Count > 1 && vals[0] is List<object> ul) vals = ul.ToArray();
                        if (vals.Length != s.A.Count) throw new Exception(Txt.T("Cannot unpack: expected ") + s.A.Count + Txt.T(" values, got ") + vals.Length);
                        for (int k = 0; k < vals.Length; k++) Set(s.A[k], e, vals[k]); break;
                    }
                    case "setidx":
                    {
                        var target = Ev(s.X, e); var key = Ev(s.Dsc[0], e); var v = Ev(s.T, e);
                        if (s.A[0] != "=") v = Bin(s.A[0][..^1], IndexGet(target, key), v);
                        IndexSet(target, key, v); break;
                    }
                    case "expr": Ev(s.T, e); break;
                    case "if": { int r = Tr(Ev(s.T, e)) ? Run(s.B, e) : Run(s.E, e); if (r != 0) return r; break; }
                    case "while": while (Tr(Ev(s.T, e))) { if (++steps > MaxSteps) throw new PwsStop(Txt.T("Infinite loop?")); int r = Run(s.B, e); if (r == 1) break; if (r == 2) return 2; } break;
                    case "for":
                    {
                        var it = Ev(s.T, e); object[] seq;
                        if (it is List<object> l) seq = l.ToArray();
                        else if (it is Dictionary<string, object> dd) seq = dd.Keys.Cast<object>().ToArray();
                        else if (it is string str) seq = str.Select(c => (object)c.ToString()).ToArray();
                        else if (it == null) { WarnOnce(Txt.T("for: the value is None, the loop is skipped")); seq = Array.Empty<object>(); }
                        else throw new Exception(Txt.T("for: needs a list, dictionary or string, not ") + TypeName(it));
                        foreach (var x in seq)
                        {
                            if (s.A.Count == 1) Set(s.A[0], e, x);
                            else { if (x is not List<object> pr || pr.Count != s.A.Count) throw new Exception(Txt.T("Cannot unpack: expected ") + s.A.Count + Txt.T(" values in each item")); for (int k = 0; k < pr.Count; k++) Set(s.A[k], e, pr[k]); }
                            int r = Run(s.B, e); if (r == 1) break; if (r == 2) return 2;
                        }
                        break;
                    }
                    case "try":
                    {
                        int r;
                        try { r = Run(s.B, e); }
                        catch (PwsEx px) when (!px.Hard) { if (s.N != null) Set(s.N, e, px.Where); r = Run(s.E, e); }
                        if (r != 0) return r; break;
                    }
                    case "return": { var sp = SplitTop(s.T, ","); ret = s.T.Count == 0 ? null : sp.Count > 1 ? sp.Select(x => Ev(x, e)).ToList() : Ev(s.T, e); return 2; }
                    case "break": return 1;
                    case "continue": return 3;
                    case "global": foreach (var n in s.A) e["\0g" + n] = true; break;
                }
            }
            catch (Exception ex) { throw Locate(ex, s); }
        }
        return 0;
    }
    object Get(string n, Dictionary<string, object> e)
    {
        if (e.TryGetValue(n, out var v) || G.TryGetValue(n, out v)) return v;
        if (F.ContainsKey(n)) return new FnRef { N = n };
        var sg = Suggest(n, e.Keys.Where(k => k.Length > 0 && k[0] != '\0').Concat(G.Keys).Concat(F.Keys));
        throw new Exception(Txt.T("Unknown name: ") + n + (sg != null ? ". " + Txt.T("Did you mean: ") + sg + "?" : ""));
    }
    // assigning a name that already exists in the module changes the module variable (global is not required)
    void Set(string n, Dictionary<string, object> e, object v) { if (e == G || e.ContainsKey("\0g" + n) || (!e.ContainsKey(n) && G.ContainsKey(n))) G[n] = v; else e[n] = v; }

    // ───── values ─────
    public static double D(object o) => o is double d ? d : o is bool b ? (b ? 1 : 0) : o == null ? 0 : double.TryParse(o.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var r) ? r : 0;
    public static bool Tr(object o) => o is List<object> ll ? ll.Count > 0 : o is Dictionary<string, object> dc ? dc.Count > 0 : o is bool b ? b : o is double d ? d != 0 : o is string s ? s != "" : o != null;
    public static string Str(object o) => o is List<object> sl ? "[" + string.Join(", ", sl.Select(Str)) + "]" : o is Dictionary<string, object> sd ? "{" + string.Join(", ", sd.Select(kv => kv.Key + ": " + Str(kv.Value))) + "}" : o is double d ? d.ToString("0.###", CultureInfo.InvariantCulture) : o == null ? "None" : o is bool bb ? (bb ? "True" : "False") : o is Lam or FnRef ? "<function>" : o.ToString();
    static string TypeName(object o) => o switch { null => "None", double => "number", bool => "bool", string => "string", List<object> => "list", Dictionary<string, object> => "dict", Lam or FnRef => "function", _ => "object" };
    static bool Eq(object a, object b)
    {
        if (a is List<object> la && b is List<object> lb) { if (la.Count != lb.Count) return false; for (int k = 0; k < la.Count; k++) if (!Eq(la[k], lb[k])) return false; return true; }
        if (a is Dictionary<string, object> da && b is Dictionary<string, object> db) return da.Count == db.Count && da.All(kv => db.TryGetValue(kv.Key, out var o) && Eq(kv.Value, o));
        return a is double || b is double ? D(a) == D(b) : Equals(a, b);
    }
    static int CmpV(object x, object y) => x is string && y is string ? Math.Sign(string.CompareOrdinal((string)x, (string)y)) : x is string || y is string ? string.CompareOrdinal(Str(x), Str(y)) : D(x).CompareTo(D(y));
    object DivZero() { if (StrictMath) throw new Exception(Txt.T("Division by zero")); WarnOnce(Txt.T("Division by zero: the result is 0 (strict_math(True) turns this into an error)")); return 0.0; }
    object Bin(string op, object a, object b)
    {
        if (op == "+")
        {
            if (a is List<object> la && b is List<object> lb) { var r = new List<object>(la); r.AddRange(lb); return r; }
            if (a is string || b is string) return Str(a) + Str(b);
        }
        if (op == "*" && a is List<object> l2) { var r = new List<object>(); for (int k = 0, n = Math.Clamp((int)D(b), 0, 100000); k < n; k++) r.AddRange(l2); return r; }
        if (op == "*" && a is string s2 && b is double) return string.Concat(Enumerable.Repeat(s2, Math.Clamp((int)D(b), 0, 100000)));
        double x = D(a), y = D(b);
        switch (op)
        {
            case "+": return x + y; case "-": return x - y; case "*": return x * y;
            case "/": return y == 0 ? DivZero() : x / y;
            case "%": return y == 0 ? DivZero() : x % y;
            case "//": return y == 0 ? DivZero() : Math.Floor(x / y);
            case "**": return Math.Pow(x, y);
        }
        return null;
    }
    static string Unesc(string s)
    {
        if (s.IndexOf('\\') < 0) return s;
        var sb = new StringBuilder();
        for (int k = 0; k < s.Length; k++)
        {
            if (s[k] == '\\' && k + 1 < s.Length) { char c = s[++k]; sb.Append(c switch { 'n' => '\n', 't' => '\t', 'r' => '\r', '0' => '\0', '\\' => '\\', '"' => '"', '\'' => '\'', _ => '\0' }); if (c is not ('n' or 't' or 'r' or '0' or '\\' or '"' or '\'')) { sb.Length--; sb.Append('\\').Append(c); } }
            else sb.Append(s[k]);
        }
        return sb.ToString();
    }

    // ───── f-strings:  f"HP: {hp}/{max_hp}  {x:.1f}  {score:05d}" ─────
    static readonly Regex SpecRx = new(@"^(0?)(\d*)(?:\.(\d+))?([fds]?)$");
    object FStr(string raw, Dictionary<string, object> e)
    {
        var sb = new StringBuilder(); int p = 0;
        while (p < raw.Length)
        {
            char c = raw[p];
            if (c == '{')
            {
                if (p + 1 < raw.Length && raw[p + 1] == '{') { sb.Append('{'); p += 2; continue; }
                int q = p + 1, d = 1; char qt = '\0';
                for (; q < raw.Length; q++) { char x = raw[q]; if (qt != '\0') { if (x == qt) qt = '\0'; } else if (x == '"' || x == '\'') qt = x; else if (x is '{' or '[' or '(') d++; else if (x is '}' or ']' or ')') { if (--d == 0) break; } }
                if (q >= raw.Length) throw new Exception(Txt.T("f-string: missing }"));
                sb.Append(FmtField(raw.Substring(p + 1, q - p - 1), e)); p = q + 1;
            }
            else if (c == '}') { if (p + 1 < raw.Length && raw[p + 1] == '}') { sb.Append('}'); p += 2; } else throw new Exception(Txt.T("f-string: single } (use }})")); }
            else if (c == '\\' && p + 1 < raw.Length) { sb.Append(Unesc(raw.Substring(p, 2))); p += 2; }
            else { sb.Append(c); p++; }
        }
        return sb.ToString();
    }
    string FmtField(string f, Dictionary<string, object> e)
    {
        string expr = f, spec = ""; int d = 0, colon = -1; char qt = '\0';
        for (int k = 0; k < f.Length; k++) { char x = f[k]; if (qt != '\0') { if (x == qt) qt = '\0'; } else if (x == '"' || x == '\'') qt = x; else if (x is '(' or '[' or '{') d++; else if (x is ')' or ']' or '}') d--; else if (x == ':' && d == 0) colon = k; }
        Match m = null;
        if (colon > 0) { var sp = f.Substring(colon + 1).Trim(); m = SpecRx.Match(sp); if (m.Success && sp != "") { expr = f.Substring(0, colon); spec = sp; } else m = null; }
        var v = Ev(TokCached(expr.Trim()), e);
        if (m == null) return Str(v);
        bool zero = m.Groups[1].Value == "0"; int width = m.Groups[2].Value == "" ? 0 : int.Parse(m.Groups[2].Value); string ty = m.Groups[4].Value; string s;
        if (ty == "d") s = ((long)Math.Round(D(v), MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);
        else if (ty == "f" || m.Groups[3].Success) s = D(v).ToString("F" + (m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 6), CultureInfo.InvariantCulture);
        else s = Str(v);
        bool num = v is double || ty is "f" or "d";
        return s.Length >= width ? s : num ? (zero ? (s.StartsWith("-") ? "-" + s.Substring(1).PadLeft(width - 1, '0') : s.PadLeft(width, '0')) : s.PadLeft(width)) : s.PadRight(width);
    }

    // ───── indexing and slices ─────
    static int Norm(double raw, int n) { int i = (int)raw; return i < 0 ? i + n : i; }
    object IndexGet(object v, object key)
    {
        switch (v)
        {
            case List<object> l: { int i = Norm(D(key), l.Count); if (i < 0 || i >= l.Count) throw new Exception(Txt.T("Index out of range: ") + Str(key) + Txt.T(" (list length ") + l.Count + ")"); return l[i]; }
            case string s: { int i = Norm(D(key), s.Length); if (i < 0 || i >= s.Length) throw new Exception(Txt.T("Index out of range: ") + Str(key) + Txt.T(" (string length ") + s.Length + ")"); return s[i].ToString(); }
            case Dictionary<string, object> d: return d.TryGetValue(Str(key), out var r) ? r : throw new Exception(Txt.T("Key not found: ") + Str(key) + Txt.T(" (use dget(d, key, default) for a safe read)"));
            case null: throw new Exception(Txt.T("Cannot use [] on None"));
        }
        throw new Exception(Txt.T("Cannot use [] on ") + TypeName(v));
    }
    void IndexSet(object v, object key, object val)
    {
        switch (v)
        {
            case List<object> l: { int i = Norm(D(key), l.Count); if (i < 0 || i >= l.Count) throw new Exception(Txt.T("Index out of range: ") + Str(key) + Txt.T(" (list length ") + l.Count + ")"); l[i] = val; return; }
            case Dictionary<string, object> d: d[Str(key)] = val; return;
            case null: throw new Exception(Txt.T("Cannot use [] on None"));
        }
        throw new Exception(Txt.T("Cannot assign by [] on ") + TypeName(v));
    }
    object Slice(object v, List<string> inner, Dictionary<string, object> e)
    {
        var parts = new List<List<string>> { new() }; int d = 0;
        foreach (var tk in inner) { if (Opn(tk)) d++; else if (Cls(tk)) d--; if (d == 0 && tk == ":") parts.Add(new()); else parts[^1].Add(tk); }
        if (parts.Count > 3) throw new Exception(Txt.T("Wrong slice"));
        int len = v is List<object> l0 ? l0.Count : v is string s0 ? s0.Length : throw new Exception(Txt.T("Cannot slice ") + TypeName(v));
        object P(int k) => k < parts.Count && parts[k].Count > 0 ? Ev(parts[k], e) : null;
        double step = parts.Count == 3 && parts[2].Count > 0 ? D(Ev(parts[2], e)) : 1; if (step == 0) throw new Exception(Txt.T("Slice step cannot be 0"));
        var a = P(0); var b = P(1); int st, en;
        if (step > 0) { st = a == null ? 0 : Math.Clamp(Norm(D(a), len), 0, len); en = b == null ? len : Math.Clamp(Norm(D(b), len), 0, len); }
        else { st = a == null ? len - 1 : Math.Clamp(Norm(D(a), len), -1, len - 1); en = b == null ? -1 : Math.Clamp(Norm(D(b), len), -1, len - 1); }
        var idx = new List<int>(); for (int k = st; step > 0 ? k < en : k > en; k += (int)step) idx.Add(k);
        if (v is string s) return new string(idx.Select(k => s[k]).ToArray());
        return idx.Select(k => ((List<object>)v)[k]).ToList();
    }

    // ───── expressions ─────
    object Ev(List<string> t, Dictionary<string, object> e)
    {
        int fi = FindTop(t, "if");
        if (fi > 0 && (FindTop(t, "lambda") is var lm && (lm < 0 || lm > fi))) { int el = FindTop(t, "else", fi); if (el > fi) return Tr(Ev(t.GetRange(fi + 1, el - fi - 1), e)) ? Ev(t.GetRange(0, fi), e) : Ev(t.GetRange(el + 1, t.Count - el - 1), e); }
        int i = 0; var v = Or(t, ref i, e);
        if (i < t.Count) throw new Exception(Txt.T("Unexpected: ") + t[i]);
        return v;
    }
    object[] Args(List<string> t, Dictionary<string, object> e) => SplitTop(t, ",").Select(sg => Ev(sg, e)).ToArray();
    (object[], Dictionary<string, object>) ArgsKw(List<string> t, Dictionary<string, object> e)
    {
        var pos = new List<object>(); Dictionary<string, object> kw = null;
        foreach (var sg in SplitTop(t, ","))
        {
            if (sg.Count > 2 && IsId(sg[0]) && sg[1] == "=") { kw ??= new(); if (kw.ContainsKey(sg[0])) throw new Exception(Txt.T("Named argument given twice: ") + sg[0]); kw[sg[0]] = Ev(sg.GetRange(2, sg.Count - 2), e); }
            else { if (kw != null) throw new Exception(Txt.T("A positional argument cannot follow a named one")); pos.Add(Ev(sg, e)); }
        }
        return (pos.ToArray(), kw);
    }
    static bool At(List<string> t, int i, string s) => i < t.Count && t[i] == s;
    object Or(List<string> t, ref int i, Dictionary<string, object> e) { var v = And(t, ref i, e); while (At(t, i, "or")) { i++; var r = And(t, ref i, e); v = Tr(v) || Tr(r); } return v; }
    object And(List<string> t, ref int i, Dictionary<string, object> e) { var v = Not(t, ref i, e); while (At(t, i, "and")) { i++; var r = Not(t, ref i, e); v = Tr(v) && Tr(r); } return v; }
    object Not(List<string> t, ref int i, Dictionary<string, object> e) { if (At(t, i, "not")) { i++; return !Tr(Not(t, ref i, e)); } return Cmp(t, ref i, e); }
    object Cmp(List<string> t, ref int i, Dictionary<string, object> e)
    {
        var v = BOr(t, ref i, e);
        while (i < t.Count)
        {
            string op = t[i]; bool neg = false;
            if (op == "not" && At(t, i + 1, "in")) { neg = true; op = "in"; i++; }
            if (op is not ("==" or "!=" or "<" or ">" or "<=" or ">=" or "in")) break;
            i++; var r = BOr(t, ref i, e);
            bool res = op switch { "==" => Eq(v, r), "!=" => !Eq(v, r), "<" => CmpV(v, r) < 0, ">" => CmpV(v, r) > 0, "<=" => CmpV(v, r) <= 0, ">=" => CmpV(v, r) >= 0, _ => In(v, r) };
            v = neg ? !res : res;
        }
        return v;
    }
    static bool In(object x, object c) => c switch { List<object> l => l.Any(y => Eq(x, y)), Dictionary<string, object> d => d.ContainsKey(Str(x)), string s => s.Contains(Str(x), StringComparison.Ordinal), null => throw new Exception(Txt.T("'in' needs a list, dictionary or string, not None")), _ => throw new Exception(Txt.T("'in' needs a list, dictionary or string, not ") + TypeName(c)) };
    object BOr(List<string> t, ref int i, Dictionary<string, object> e) { var v = BXor(t, ref i, e); while (At(t, i, "|")) { i++; var r = BXor(t, ref i, e); v = (double)((long)D(v) | (long)D(r)); } return v; }
    object BXor(List<string> t, ref int i, Dictionary<string, object> e) { var v = BAnd(t, ref i, e); while (At(t, i, "^")) { i++; var r = BAnd(t, ref i, e); v = (double)((long)D(v) ^ (long)D(r)); } return v; }
    object BAnd(List<string> t, ref int i, Dictionary<string, object> e) { var v = Shf(t, ref i, e); while (At(t, i, "&")) { i++; var r = Shf(t, ref i, e); v = (double)((long)D(v) & (long)D(r)); } return v; }
    object Shf(List<string> t, ref int i, Dictionary<string, object> e)
    {
        var v = Add(t, ref i, e);
        while (i < t.Count && t[i] is "<<" or ">>") { var op = t[i++]; var r = Add(t, ref i, e); int n = Math.Clamp((int)D(r), 0, 62); v = op == "<<" ? (double)((long)D(v) << n) : (double)((long)D(v) >> n); }
        return v;
    }
    object Add(List<string> t, ref int i, Dictionary<string, object> e) { var v = Mul(t, ref i, e); while (i < t.Count && t[i] is "+" or "-") { var op = t[i++]; v = Bin(op, v, Mul(t, ref i, e)); } return v; }
    object Mul(List<string> t, ref int i, Dictionary<string, object> e) { var v = Un(t, ref i, e); while (i < t.Count && t[i] is "*" or "/" or "%" or "//") { var op = t[i++]; v = Bin(op, v, Un(t, ref i, e)); } return v; }
    object Un(List<string> t, ref int i, Dictionary<string, object> e)
    {
        if (At(t, i, "-")) { i++; return -D(Un(t, ref i, e)); }
        if (At(t, i, "+")) { i++; return D(Un(t, ref i, e)); }
        if (At(t, i, "~")) { i++; return (double)(~(long)D(Un(t, ref i, e))); }
        var v = Atom(t, ref i, e); if (At(t, i, "**")) { i++; v = Math.Pow(D(v), D(Un(t, ref i, e))); } return v;
    }
    object Atom(List<string> t, ref int i, Dictionary<string, object> e)
    {
        if (i >= t.Count) throw new Exception(Txt.T("Incomplete expression"));
        var s = t[i++]; object v;
        if (char.IsDigit(s[0])) v = double.Parse(s, CultureInfo.InvariantCulture);
        else if (s[0] == 'f' && s.Length > 2 && (s[1] == '"' || s[1] == '\'')) v = FStr(s.Substring(2, s.Length - 3), e);
        else if (s[0] == '"' || s[0] == '\'') v = Unesc(s.Substring(1, s.Length - 2));
        else if (s == "(") { int j = Close(t, i - 1); var inner = t.GetRange(i, Math.Max(0, j - i)); var sp = SplitTop(inner, ","); v = sp.Count > 1 || (inner.Count > 0 && inner[^1] == ",") ? sp.Select(x => Ev(x, e)).ToList() : Ev(inner, e); i = j + 1; }
        else if (s == "[") { int j = Close(t, i - 1); v = Args(t.GetRange(i, Math.Max(0, j - i)), e).ToList(); i = j + 1; }
        else if (s == "{")
        {
            int j = Close(t, i - 1); var d = new Dictionary<string, object>();
            foreach (var pr in SplitTop(t.GetRange(i, Math.Max(0, j - i)), ",")) { int c = FindTop(pr, ":"); if (c <= 0 || c == pr.Count - 1) throw new Exception(Txt.T("Dictionary item must look like  key: value")); d[Str(Ev(pr.GetRange(0, c), e))] = Ev(pr.GetRange(c + 1, pr.Count - c - 1), e); }
            v = d; i = j + 1;
        }
        else if (s == "True") v = true; else if (s == "False") v = false; else if (s == "None") v = null;
        else if (s == "lambda")
        {
            int c = FindTop(t, ":", i); if (c < 0) throw new Exception(Txt.T("lambda needs ':'  (lambda x: x * 2)"));
            var ps = t.GetRange(i, c - i).Where(x => x != ",").ToList(); int d = 0, k = c + 1;
            for (; k < t.Count; k++) { if (Opn(t[k])) d++; else if (Cls(t[k])) { if (d == 0) break; d--; } else if (d == 0 && t[k] == ",") break; }
            v = new Lam { P = ps, Body = t.GetRange(c + 1, k - c - 1), Cap = new Dictionary<string, object>(e.Where(kv => kv.Key.Length > 0 && kv.Key[0] != '\0')) }; i = k;
        }
        else if (At(t, i, "(") && IsId(s))
        {
            int j = Close(t, i); var (a, kw) = ArgsKw(t.GetRange(i + 1, Math.Max(0, j - i - 1)), e); i = j + 1;
            v = (e.TryGetValue(s, out var fv) || G.TryGetValue(s, out fv)) && (fv is Lam or FnRef) ? CallValue(fv, a, kw) : Call(s, a, kw);
        }
        else if (Kw.Contains(s)) throw new Exception(Txt.T("Unexpected: ") + s);
        else v = Get(s, e);
        // postfix: x[i], x[a:b], f(args) for stored functions
        while (true)
        {
            if (At(t, i, "[")) { int j = Close(t, i); var inner = t.GetRange(i + 1, Math.Max(0, j - i - 1)); i = j + 1; v = FindTop(inner, ":") >= 0 ? Slice(v, inner, e) : IndexGet(v, Ev(inner, e)); }
            else if (At(t, i, "(") && v is Lam or FnRef) { int j = Close(t, i); var (a, kw) = ArgsKw(t.GetRange(i + 1, Math.Max(0, j - i - 1)), e); i = j + 1; v = CallValue(v, a, kw); }
            else break;
        }
        return v;
    }
    static List<object> Li(object o) => o as List<object> ?? throw new Exception(Txt.T("This function needs a list"));
    static Dictionary<string, object> Di(object o) => o as Dictionary<string, object> ?? throw new Exception(Txt.T("This function needs a dictionary"));

    object CallValue(object f, object[] a, Dictionary<string, object> kw)
    {
        if (f is FnRef fr) return Call(fr.N, a, kw);
        if (f is not Lam l) throw new Exception(Txt.T("This value is not a function: ") + Str(f));
        var env = new Dictionary<string, object>(l.Cap); for (int k = 0; k < l.P.Count; k++) env[l.P[k]] = k < a.Length ? a[k] : null;
        if (kw != null) foreach (var (key, val) in kw) { if (!l.P.Contains(key)) throw new Exception(Txt.T("Unknown named argument: ") + key); env[key] = val; }
        if (fnDepth >= MaxDepth) throw new PwsStop(Txt.T("Recursion is too deep"));
        fnDepth++; fnNames.Push("lambda");
        try { return Ev(l.Body, env); } finally { fnDepth--; fnNames.Pop(); }
    }
    object CallUser(Stm f, object[] a, Dictionary<string, object> kw)
    {
        var env = new Dictionary<string, object>(); var given = new bool[f.A.Count];
        if (a.Length > f.A.Count) WarnOnce(Txt.T("Too many arguments for ") + f.N + "(): " + a.Length + " > " + f.A.Count);
        for (int k = 0; k < f.A.Count; k++) { env[f.A[k]] = k < a.Length ? a[k] : null; given[k] = k < a.Length; }
        if (kw != null) foreach (var (key, val) in kw)
        {
            int ix = f.A.IndexOf(key); if (ix < 0) throw new Exception(Txt.T("Unknown named argument: ") + key + Txt.T(" in ") + f.N + "(" + string.Join(", ", f.A) + ")");
            if (given[ix]) throw new Exception(Txt.T("Argument given twice: ") + key); env[key] = val; given[ix] = true;
        }
        if (fnDepth >= MaxDepth) throw new PwsStop(Txt.T("Recursion is too deep"));
        fnDepth++; fnNames.Push(f.N);
        try
        {
            for (int k = 0; k < f.A.Count; k++) if (!given[k] && f.Dflt[k] != null) env[f.A[k]] = Ev(f.Dflt[k], env);
            ret = null; Run(f.B, env); var r = ret; ret = null; return r;
        }
        finally { fnDepth--; fnNames.Pop(); }
    }
    object[] BindHost(string n, (string name, object def)[] ps, object[] a, Dictionary<string, object> kw)
    {
        int max = a.Length; foreach (var key in kw.Keys) { int ix = Array.FindIndex(ps, p => p.name == key); if (ix < 0) throw new Exception(Txt.T("Unknown named argument: ") + key + Txt.T(" in ") + n + "(" + string.Join(", ", ps.Select(p => p.name)) + ")"); if (ix < a.Length) throw new Exception(Txt.T("Argument given twice: ") + key); max = Math.Max(max, ix + 1); }
        var res = new object[max]; for (int k = 0; k < max; k++) { if (k < a.Length) res[k] = a[k]; else if (kw.TryGetValue(ps[k].name, out var v)) res[k] = v; else if (ps[k].def != null) res[k] = ps[k].def; else throw new Exception(Txt.T("Missing argument: ") + ps[k].name + Txt.T(" in ") + n + "()"); }
        return res;
    }
    object Fn(object[] a, int k, Dictionary<string, object> kw, string name) => kw != null && kw.TryGetValue(name, out var v) ? v : k < a.Length ? a[k] : null;
    List<object> SortedCopy(List<object> src, object key, bool rev)
    {
        var keyed = src.Select(x => (x, k: key == null ? x : CallValue(key, new[] { x }, null))).ToList();
        var cmp = Comparer<object>.Create((p, q) => CmpV(p, q));
        return (rev ? keyed.OrderByDescending(p => p.k, cmp) : keyed.OrderBy(p => p.k, cmp)).Select(p => p.x).ToList();
    }

    object Call(string n, object[] a, Dictionary<string, object> kw)
    {
        if (F.TryGetValue(n, out var f)) return CallUser(f, a, kw);
        if (kw != null && kw.Count > 0)
        {
            if (HostParams.TryGetValue(n, out var ps)) { a = BindHost(n, ps, a, kw); kw = null; }
            else if (n is not ("sort" or "sorted")) throw new Exception(Txt.T("Named arguments are not supported by ") + n + "()");
        }
        switch (n)
        {
            case "range": { var l = new List<object>(); double s = a.Length > 1 ? D(a[0]) : 0, en = a.Length > 2 ? D(a[1]) : D(a[^1]), stp = a.Length > 2 ? D(a[2]) : 1; if (stp == 0) throw new Exception(Txt.T("range: step cannot be 0")); int guard = 0; for (double x = s; stp > 0 ? x < en : x > en; x += stp) { l.Add(Math.Truncate(x)); if (++guard > 1000000) throw new Exception(Txt.T("range: too many items")); } return l; }
            case "abs": return Math.Abs(D(a[0])); case "sqrt": return Math.Sqrt(D(a[0])); case "sin": return Math.Sin(D(a[0])); case "cos": return Math.Cos(D(a[0]));
            case "min": return a.Length == 1 && a[0] is List<object> mnl ? (mnl.Count == 0 ? 0.0 : mnl.Min(D)) : a.Min(D); case "max": return a.Length == 1 && a[0] is List<object> mxl ? (mxl.Count == 0 ? 0.0 : mxl.Max(D)) : a.Max(D);
            case "round": return a.Length > 1 ? Math.Round(D(a[0]), (int)D(a[1]), MidpointRounding.AwayFromZero) : Math.Round(D(a[0]));
            case "int": return Math.Truncate(D(a[0])); case "str": return Str(a[0]); case "len": return a[0] is List<object> q ? q.Count : a[0] is Dictionary<string, object> dq ? dq.Count : (a[0]?.ToString().Length ?? 0);
            case "distance": if (a.Length == 1) return Host(n, a); return Math.Sqrt((D(a[2]) - D(a[0])) * (D(a[2]) - D(a[0])) + (D(a[3]) - D(a[1])) * (D(a[3]) - D(a[1])));
            case "angle_to": if (a.Length == 1) return Host(n, a); return Math.Atan2(D(a[3]) - D(a[1]), D(a[2]) - D(a[0])) * 180 / Math.PI;
            case "lerp": return D(a[0]) + (D(a[1]) - D(a[0])) * D(a[2]);
            case "clamp": return Math.Max(D(a[1]), Math.Min(D(a[2]), D(a[0])));
            case "sign": return (double)Math.Sign(D(a[0])); case "floor": return Math.Floor(D(a[0])); case "ceil": return Math.Ceiling(D(a[0]));
            case "atan2": return Math.Atan2(D(a[0]), D(a[1]));
            case "pow": return Math.Pow(D(a[0]), D(a[1])); case "tan": return Math.Tan(D(a[0])); case "atan": return Math.Atan(D(a[0])); case "asin": return Math.Asin(D(a[0])); case "acos": return Math.Acos(D(a[0]));
            case "log": return Math.Log(D(a[0])); case "exp": return Math.Exp(D(a[0])); case "rad": return D(a[0]) * Math.PI / 180; case "deg": return D(a[0]) * 180 / Math.PI;
            case "rand_int": return (double)Rnd.Next((int)D(a[0]), (int)D(a[1]) + 1);
            // ── integers and bits (numbers are doubles, exact up to 2^53) ──
            case "idiv": { double y = D(a[1]); return y == 0 ? DivZero() : Math.Floor(D(a[0]) / y); }
            case "band": return (double)((long)D(a[0]) & (long)D(a[1])); case "bor": return (double)((long)D(a[0]) | (long)D(a[1])); case "bxor": return (double)((long)D(a[0]) ^ (long)D(a[1]));
            case "bnot": return (double)(~(long)D(a[0])); case "shl": return (double)((long)D(a[0]) << Math.Clamp((int)D(a[1]), 0, 62)); case "shr": return (double)((long)D(a[0]) >> Math.Clamp((int)D(a[1]), 0, 62));
            case "is_int": return D(a[0]) == Math.Floor(D(a[0]));
            case "float": return D(a[0]); case "bool": return Tr(a[0]);
            case "type": return TypeName(a[0]);
            // ── errors ──
            case "raise": throw new Exception(a.Length > 0 ? Str(a[0]) : Txt.T("Error"));
            case "assert": if (!Tr(a[0])) throw new Exception(a.Length > 1 ? Str(a[1]) : Txt.T("Assertion failed")); return null;
            case "strict_math": StrictMath = a.Length == 0 || Tr(a[0]); return null;
            // ── strings ──
            case "substr": { var ss = Str(a[0]); int st = (int)D(a[1]); if (st < 0) st = Math.Max(0, ss.Length + st); if (st > ss.Length) return ""; int ln = a.Length > 2 ? (int)D(a[2]) : ss.Length - st; return ss.Substring(st, Math.Clamp(ln, 0, ss.Length - st)); }
            case "startswith": return Str(a[0]).StartsWith(Str(a[1]), StringComparison.Ordinal); case "endswith": return Str(a[0]).EndsWith(Str(a[1]), StringComparison.Ordinal);
            case "contains": return a[0] is List<object> cl ? cl.Any(x => Eq(x, a[1])) : a[0] is Dictionary<string, object> cd ? cd.ContainsKey(Str(a[1])) : Str(a[0]).Contains(Str(a[1]), StringComparison.Ordinal);
            case "find": return (double)Str(a[0]).IndexOf(Str(a[1]), StringComparison.Ordinal);
            case "split": return Str(a[0]).Split(a.Length > 1 ? Str(a[1]) : " ", StringSplitOptions.None).Select(x => (object)x).ToList();
            case "join": return string.Join(a.Length > 1 ? Str(a[1]) : "", Li(a[0]).Select(Str));
            case "upper": return Str(a[0]).ToUpperInvariant(); case "lower": return Str(a[0]).ToLowerInvariant(); case "trim": return Str(a[0]).Trim();
            case "replace": return Str(a[0]).Replace(Str(a[1]), Str(a[2]));
            case "num": return double.TryParse(Str(a[0]), NumberStyles.Float, CultureInfo.InvariantCulture, out var nv) ? nv : (a.Length > 1 ? a[1] : 0.0);
            case "fmt": return D(a[0]).ToString("F" + Math.Clamp(a.Length > 1 ? (int)D(a[1]) : 2, 0, 15), CultureInfo.InvariantCulture);
            case "pad": { var ps2 = Str(a[0]); int w = (int)D(a[1]); string fill = a.Length > 2 ? Str(a[2]) : " "; if (fill.Length == 0) fill = " "; return a.Length > 3 && Tr(a[3]) ? ps2.PadRight(w, fill[0]) : ps2.PadLeft(w, fill[0]); }
            case "ord": { var os = Str(a[0]); return os.Length == 0 ? 0.0 : (double)os[0]; }
            case "chr": return ((char)(int)D(a[0])).ToString();
            // ── lists ──
            case "list": return a.Length == 1 && a[0] is List<object> lc ? new List<object>(lc) : a.Length == 1 && a[0] is string ls ? ls.Select(c => (object)c.ToString()).ToList() : a.Length == 1 && a[0] is Dictionary<string, object> ld ? ld.Keys.Cast<object>().ToList() : a.ToList();
            case "append": Li(a[0]).Add(a[1]); return null;
            case "extend": Li(a[0]).AddRange(Li(a[1]).ToList()); return null;
            case "insert": { var l2 = Li(a[0]); l2.Insert(Math.Clamp((int)D(a[1]), 0, l2.Count), a[2]); return null; }
            case "pop": { var l3 = Li(a[0]); if (l3.Count == 0) return null; int ix = a.Length > 1 ? (int)D(a[1]) : l3.Count - 1; if (ix < 0) ix += l3.Count; if (ix < 0 || ix >= l3.Count) return null; var pv = l3[ix]; l3.RemoveAt(ix); return pv; }
            case "remove": { var l4 = Li(a[0]); int ix2 = l4.FindIndex(x => Eq(x, a[1])); if (ix2 >= 0) l4.RemoveAt(ix2); return ix2 >= 0; }
            case "get_at": { var l5 = Li(a[0]); int ix3 = (int)D(a[1]); if (ix3 < 0) ix3 += l5.Count; return ix3 >= 0 && ix3 < l5.Count ? l5[ix3] : (a.Length > 2 ? a[2] : null); }
            case "set_at": { var l6 = Li(a[0]); int ix4 = (int)D(a[1]); if (ix4 < 0) ix4 += l6.Count; if (ix4 >= 0 && ix4 < l6.Count) l6[ix4] = a[2]; return null; }
            case "index_of": return (double)Li(a[0]).FindIndex(x => Eq(x, a[1]));
            case "count": if (a.Length < 2) return Host(n, a); return (double)(a[0] is string cs ? (Str(a[1]).Length == 0 ? 0 : Regex.Matches(cs, Regex.Escape(Str(a[1]))).Count) : Li(a[0]).Count(x => Eq(x, a[1])));
            case "slice": return Slice(a[0], new List<string> { "__a0", ":", "__a1" }, new Dictionary<string, object> { ["__a0"] = a.Length > 1 ? a[1] : 0.0, ["__a1"] = a.Length > 2 ? a[2] : (double)(a[0] is string sx ? sx.Length : Li(a[0]).Count) });
            case "sort": { var l8 = Li(a[0]); var sr = SortedCopy(l8, Fn(a, 1, kw, "key"), Tr(Fn(a, 2, kw, "reverse"))); l8.Clear(); l8.AddRange(sr); return null; }
            case "sorted": return SortedCopy(Li(a[0]), Fn(a, 1, kw, "key"), Tr(Fn(a, 2, kw, "reverse")));
            case "reverse": Li(a[0]).Reverse(); return null;
            case "clear": { if (a[0] is List<object> l7) l7.Clear(); else Di(a[0]).Clear(); return null; }
            case "copy": return a[0] is List<object> l9 ? new List<object>(l9) : a[0] is Dictionary<string, object> d9 ? new Dictionary<string, object>(d9) : a[0];
            case "map": return Li(a[1]).Select(x => CallValue(a[0], new[] { x }, null)).ToList();
            case "filter": if (a.Length < 2) return Host(n, a); return Li(a[1]).Where(x => Tr(CallValue(a[0], new[] { x }, null))).ToList();
            case "sum": { var sl = Li(a[0]); double sm = a.Length > 1 ? D(a[1]) : 0; foreach (var x in sl) sm += D(x); return sm; }
            case "any": return Li(a[0]).Any(Tr); case "all": return Li(a[0]).All(Tr);
            case "enumerate": { var el = Li(a[0]); double st0 = a.Length > 1 ? D(a[1]) : 0; return el.Select((x, k) => (object)new List<object> { st0 + k, x }).ToList(); }
            case "zip": { var za = Li(a[0]); var zb = Li(a[1]); return za.Zip(zb, (x, y) => (object)new List<object> { x, y }).ToList(); }
            // ── dictionaries ──
            case "dict": return new Dictionary<string, object>();
            case "dset": Di(a[0])[Str(a[1])] = a[2]; return null;
            case "dget": return Di(a[0]).TryGetValue(Str(a[1]), out var dgv) ? dgv : (a.Length > 2 ? a[2] : null);
            case "dhas": return Di(a[0]).ContainsKey(Str(a[1])); case "ddel": return Di(a[0]).Remove(Str(a[1]));
            case "dkeys": case "keys": return Di(a[0]).Keys.Select(k => (object)k).ToList();
            case "values": return Di(a[0]).Values.ToList();
            case "items": return Di(a[0]).Select(kv => (object)new List<object> { kv.Key, kv.Value }).ToList();
            case "random": return a.Length >= 2 ? D(a[0]) + Rnd.NextDouble() * (D(a[1]) - D(a[0])) : Rnd.NextDouble();
        }
        return Host(n, a);
    }
}
