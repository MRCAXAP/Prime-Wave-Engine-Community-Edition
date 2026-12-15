using System.Text.RegularExpressions;
namespace PrimeWave;

// ═════════ Prime Wave Script: syntax highlighting (no UI here — the editor control CodeEditor.cs only paints what this returns) ═════════
public enum Tk { Plain, Keyword, Builtin, UserFn, FuncDef, Number, String, Comment, Operator, Constant }
public readonly record struct Span(int Start, int Length, Tk Kind);

public static class CodeSyntax
{
    static readonly HashSet<string> Keywords = new() { "if", "elif", "else", "while", "for", "in", "not", "and", "or", "def", "return", "lambda", "try", "except", "global", "on", "break", "continue", "pass", "True", "False", "None" };
    static HashSet<string> builtins;
    /// <summary>functions of the language and of the engine (what the engine can call); built on first use</summary>
    static HashSet<string> Builtins => builtins ??= new HashSet<string>(PWS.Builtins.Concat(HostNames.All));
    static readonly Regex DefRx = new(@"^\s*def\s+([A-Za-z_]\w*)", RegexOptions.Compiled);
    const string Ops = "+-*/%<>=!&|^~:,()[]{}";

    /// <summary>names of the functions written in this script (their calls get their own colour)</summary>
    public static HashSet<string> DefinedFunctions(IEnumerable<string> lines)
    { var s = new HashSet<string>(); foreach (var l in lines) { var m = DefRx.Match(l); if (m.Success) s.Add(m.Groups[1].Value); } return s; }

    /// <summary>colour spans of one line; everything not listed is plain text. Strings never continue on the next line (as in the language).</summary>
    public static List<Span> Tokenize(string line, ISet<string> userFns = null)
    {
        var res = new List<Span>(); int i = 0, n = line.Length; bool afterDef = false;
        while (i < n)
        {
            char c = line[i];
            if (c == ' ' || c == '\t') { i++; continue; }
            if (c == '#') { res.Add(new Span(i, n - i, Tk.Comment)); break; }
            // string, also f"..." / f'...'
            if (c == '"' || c == '\'' || ((c == 'f' || c == 'F') && i + 1 < n && (line[i + 1] == '"' || line[i + 1] == '\'')))
            {
                int st = i; if (c == 'f' || c == 'F') i++; char q = line[i]; i++;
                while (i < n && line[i] != q) { if (line[i] == '\\' && i + 1 < n) i++; i++; }
                if (i < n) i++;   // closing quote (a missing one: the string runs to the end of the line, which shows the mistake)
                res.Add(new Span(st, i - st, Tk.String)); afterDef = false; continue;
            }
            if (char.IsDigit(c) || (c == '.' && i + 1 < n && char.IsDigit(line[i + 1])))
            {
                int st = i; while (i < n && (char.IsDigit(line[i]) || line[i] == '.')) i++;
                if (i < n && (line[i] == 'e' || line[i] == 'E') && i + 1 < n && (char.IsDigit(line[i + 1]) || ((line[i + 1] == '-' || line[i + 1] == '+') && i + 2 < n && char.IsDigit(line[i + 2])))) { i += 2; while (i < n && char.IsDigit(line[i])) i++; }
                res.Add(new Span(st, i - st, Tk.Number)); continue;
            }
            if (char.IsLetter(c) || c == '_')
            {
                int st = i; while (i < n && (char.IsLetterOrDigit(line[i]) || line[i] == '_')) i++;
                int end = i; while (i < n && line[i] == '.' && i + 1 < n && (char.IsLetter(line[i + 1]) || line[i + 1] == '_')) { i++; while (i < n && (char.IsLetterOrDigit(line[i]) || line[i] == '_')) i++; }
                string w = line.Substring(st, end - st); bool dotted = i > end; int k = i; while (k < n && line[k] == ' ') k++; bool call = k < n && line[k] == '(';
                Tk kind = Tk.Plain;
                if (dotted) kind = Tk.Plain;
                else if (afterDef) kind = Tk.FuncDef;
                else if (Keywords.Contains(w)) kind = Tk.Keyword;
                else if (call && userFns != null && userFns.Contains(w)) kind = Tk.UserFn;
                else if (call && Builtins.Contains(w)) kind = Tk.Builtin;
                else if (PWS.Consts.ContainsKey(w)) kind = Tk.Constant;
                afterDef = !dotted && w == "def";
                if (kind != Tk.Plain) res.Add(new Span(st, i - st, kind));
                continue;
            }
            if (Ops.IndexOf(c) >= 0) { int st = i; while (i < n && Ops.IndexOf(line[i]) >= 0 && line[i] != '(' && line[i] != ')' && line[i] != '[' && line[i] != ']' && line[i] != '{' && line[i] != '}' || (i == st)) i++; res.Add(new Span(st, i - st, Tk.Operator)); continue; }
            i++;   // anything else stays plain
        }
        return res;
    }

    static readonly Regex LineRx = new(@"\(line (\d+)", RegexOptions.Compiled);
    /// <summary>"Unknown name: x (line 12, in f())" → 12; 0 when the message has no line</summary>
    public static int ErrorLine(string message) { if (string.IsNullOrEmpty(message)) return 0; var m = LineRx.Match(message); return m.Success && int.TryParse(m.Groups[1].Value, out var v) ? v : 0; }
}
