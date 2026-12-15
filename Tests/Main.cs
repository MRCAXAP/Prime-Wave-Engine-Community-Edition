using PrimeWave;
using System.Text;
static class Tst
{
    static int pass, fail;
    static string Run(string code, Action<PWS> setup = null)
    {
        var sb = new StringBuilder(); var p = new PWS();
        p.Host = (n, a) => { if (n == "print") { sb.AppendLine(string.Join(" ", a.Select(PWS.Str))); return null; } if (n == "drive") { sb.AppendLine("drive:" + string.Join(",", a.Select(PWS.Str))); return null; } throw new Exception("Unknown function: " + n); };
        p.Warn = m => sb.AppendLine("WARN " + m);
        setup?.Invoke(p);
        try { p.Load(code); p.RunMain(); } catch (Exception e) { sb.AppendLine("ERR " + e.Message.Replace("\n  ", " | ")); }
        return sb.ToString().TrimEnd().Replace("\n  ", "\n").Replace("\n", "\n");
    }
    static void T(string name, string code, string expect, Action<PWS> setup = null)
    {
        var got = Run(code, setup);
        if (got == expect.TrimEnd()) pass++; else { fail++; Console.WriteLine($"FAIL {name}\n  expect: {expect.Replace("\n", "⏎")}\n  got:    {got.Replace("\n", "⏎")}"); }
    }
    static void Main()
    {
        // ── literals ──
        T("list literal", "a = [1, 2, 3]\nprint(a, len(a))", "[1, 2, 3] 3");
        T("empty list/dict", "a = []\nd = {}\nprint(len(a), len(d))", "0 0");
        T("dict literal", "d = {\"a\": 1, \"b\": 2}\nprint(d[\"a\"] + d[\"b\"])", "3");
        T("nested", "m = [[1,2],[3,4]]\nprint(m[1][0], m[0][1])", "3 2");
        T("multiline literal", "a = [\n  1,\n  2,\n  3\n]\nprint(len(a))", "3");
        T("multiline dict", "d = {\n \"x\": 1,\n \"y\": [1, 2]\n}\nprint(d[\"y\"][1])", "2");
        T("tuple-ish", "t = (1, 2)\nprint(t[1])", "2");
        T("paren expr", "print((1 + 2) * 3)", "9");
        // ── indexing / slices ──
        T("neg index", "a = [1,2,3]\nprint(a[-1], a[-3])", "3 1");
        T("slice", "a = [0,1,2,3,4,5]\nprint(a[1:3], a[:2], a[4:], a[-2:], a[::2], a[::-1])", "[1, 2] [0, 1] [4, 5] [4, 5] [0, 2, 4] [5, 4, 3, 2, 1, 0]");
        T("string slice/index", "s = \"hello\"\nprint(s[0], s[1:4], s[-1], s[:2])", "h ell o he");
        T("index assign", "a = [1,2,3]\na[1] = 20\na[0] += 5\nprint(a)", "[6, 20, 3]");
        T("dict assign", "d = {}\nd[\"k\"] = 1\nd[\"k\"] += 4\nd[\"z\"] = [1]\nd[\"z\"][0] = 9\nprint(d[\"k\"], d[\"z\"])", "5 [9]");
        T("2d assign", "g = [[0,0],[0,0]]\ng[1][0] = 7\nprint(g)", "[[0, 0], [7, 0]]");
        T("index oob", "a = [1]\nprint(a[5])", "ERR Index out of range: 5 (list length 1) (line 2)");
        T("key missing", "d = {}\nprint(d[\"q\"])", "ERR Key not found: q (use dget(d, key, default) for a safe read) (line 2)");
        T("index None", "x = None\nprint(x[0])", "ERR Cannot use [] on None (line 2)");
        T("index with expr", "a = [10,20,30]\ni = 1\nprint(a[i + 1], a[len(a) - 1])", "30 30");
        // ── in ──
        T("in list", "print(2 in [1,2,3], 5 in [1,2,3], 5 not in [1,2,3])", "True False True");
        T("in dict/str", "d = {\"a\": 1}\nprint(\"a\" in d, \"b\" in d, \"ell\" in \"hello\")", "True False True");
        T("not in with and", "a = [1]\nif 2 not in a and 1 in a:\n    print(\"ok\")", "ok");
        T("for in still works", "for x in [1,2]:\n    print(x)", "1\n2");
        T("for dict keys", "d = {\"a\": 1, \"b\": 2}\nfor k in d:\n    print(k, d[k])", "a 1\nb 2");
        T("for unpack", "for i, v in enumerate([\"a\", \"b\"]):\n    print(i, v)", "0 a\n1 b");
        T("for items", "d = {\"a\": 1}\nfor k, v in items(d):\n    print(k, v)", "a 1");
        T("for string", "for c in \"ab\":\n    print(c)", "a\nb");
        T("for none warn", "for x in None:\n    print(x)\nprint(\"after\")", "WARN for: the value is None, the loop is skipped (line 1)\nafter");
        T("for number err", "for x in 5:\n    pass", "ERR for: needs a list, dictionary or string, not number (line 1)");
        T("modify while iterating", "a = [1,2,3]\nfor x in a:\n    append(a, x)\nprint(len(a))", "6");
        // ── f-strings ──
        T("fstring", "hp = 5\nprint(f\"HP: {hp}/{hp * 2}\")", "HP: 5/10");
        T("fstring fmt", "x = 3.14159\nprint(f\"{x:.2f} {7:03d} {x:.0f}\")", "3.14 007 3");
        T("fstring single quotes", "n = \"Bob\"\nprint(f'hi {n}!')", "hi Bob!");
        T("fstring braces", "print(f\"{{x}} {1+1}\")", "{x} 2");
        T("fstring index+call", "a = [1,2]\nprint(f\"{a[1]} {len(a)} {max(1, 5)}\")", "2 2 5");
        T("fstring nested quotes", "d = {\"k\": 4}\nprint(f\"v={d['k']}\")", "v=4");
        T("fstring escape", "print(f\"a\\tb\")", "a\tb");
        T("fstring bool/none", "print(f\"{True} {None}\")", "True None");
        T("fstring width", "print(f\"[{5:4d}]\")", "[   5]");
        T("fstring error", "print(f\"{nope}\")", "ERR Unknown name: nope (line 1)");
        T("var named f works", "f = 5\nprint(f + 1)", "6");
        T("ident starting with f", "foo = 2\nprint(foo)", "2");
        // ── numbers / operators ──
        T("floor div", "print(7 // 2, -7 // 2, 7.5 // 2)", "3 -4 3");
        T("assign ops", "x = 17\nx //= 5\nprint(x)\nx = 17\nx %= 5\nprint(x)\nx = 3\nx **= 2\nprint(x)", "3\n2\n9");
        T("pow", "print(2 ** 3 ** 2, -2 ** 2)", "512 -4");
        T("bit ops", "print(6 & 3, 6 | 3, 6 ^ 3, 1 << 4, 256 >> 2, ~0)", "2 7 5 16 64 -1");
        T("bit funcs", "print(band(12, 10), bor(12, 10), bxor(12, 10), shl(1, 3), shr(16, 2), bnot(5))", "8 14 6 8 4 -6");
        T("scientific", "print(1e3, 2.5e-1)", "1000 0.25");
        T("div zero warn", "print(1 / 0)\nprint(1 / 0)", "WARN Division by zero: the result is 0 (strict_math(True) turns this into an error) (line 1)\n0\nWARN Division by zero: the result is 0 (strict_math(True) turns this into an error) (line 2)\n0");
        T("div zero warn once per line", "for i in range(3):\n    x = 1 / 0\nprint(x)", "WARN Division by zero: the result is 0 (strict_math(True) turns this into an error) (line 2)\n0");
        T("div zero strict", "strict_math(True)\nprint(1 / 0)", "ERR Division by zero (line 2)");
        T("old arithmetic", "print(10 / 4, 7 % 3, 2 * 3 + 1, (1 + 2) * 3)", "2.5 1 7 9");
        T("str compare", "print(\"a\" < \"b\", \"b\" < \"a\", \"abc\" <= \"abc\", \"b\" > \"a\")", "True False True True");
        T("str eq", "print(\"a\" == \"a\", \"a\" != \"b\")", "True True");
        T("list eq", "print([1,2] == [1,2], [1,2] == [1,3])", "True False");
        T("list concat/repeat", "print([1] + [2], [0] * 3, \"ab\" * 2)", "[1, 2] [0, 0, 0] abab");
        T("string concat num", "print(\"a\" + 1 + \"b\")", "a1b");
        T("ternary", "x = 5\nprint(\"big\" if x > 3 else \"small\")", "big");
        T("unary plus", "print(+3, -(-3))", "3 3");
        // ── multi assign / return ──
        T("swap", "a = 1\nb = 2\na, b = b, a\nprint(a, b)", "2 1");
        T("multi return", "def f():\n    return 1, 2\nx, y = f()\nprint(x, y)", "1 2");
        T("unpack list", "a, b = [5, 6]\nprint(a, b)", "5 6");
        T("unpack mismatch", "a, b = [1, 2, 3]\n", "ERR Cannot unpack: expected 2 values, got 3 (line 1)");
        // ── functions ──
        T("default args", "def f(a, b = 10):\n    return a + b\nprint(f(1), f(1, 2))", "11 3");
        T("named args", "def f(a, b = 10, c = 100):\n    return a + b + c\nprint(f(1, c = 5), f(b = 2, a = 1))", "16 103");
        T("default expr uses earlier", "def f(a, b = a * 2):\n    return b\nprint(f(4))", "8");
        T("named unknown", "def f(a):\n    return a\nf(z = 1)", "ERR Unknown named argument: z in f(a) (line 3)");
        T("named twice", "def f(a):\n    return a\nf(1, a = 2)", "ERR Argument given twice: a (line 3)");
        T("host named (drive)", "drive(1, 0, grip = 3)", "drive:1,0,520,900,150,3");
        T("host named all", "drive(gas = 1, steer = -1)", "drive:1,-1");
        T("host named missing", "drive(steer = 1)", "ERR Missing argument: gas in drive() (line 1)");
        T("host named bad", "drive(1, 1, boost = 3)", "ERR Unknown named argument: boost in drive(gas, steer, max_speed, accel, turn, grip, handbrake) (line 1)");
        T("builtin named unsupported", "print(max(1, 2, x = 1))", "ERR Named arguments are not supported by max() (line 1)");
        T("recursion", "def fib(n):\n    if n < 2:\n        return n\n    return fib(n - 1) + fib(n - 2)\nprint(fib(15))", "610");
        T("recursion limit", "def f(n):\n    return f(n + 1)\nf(0)", "ERR Recursion is too deep (line 2, in f()) | called from line 2, in f() | called from line 2, in f() | called from line 2, in f() | called from line 2, in f() | called from line 2, in f() | called from line 2, in f() | ... and 194 more calls");
        T("global auto", "n = 0\ndef inc():\n    n += 1\ninc()\ninc()\nprint(n)", "2");
        T("one-liner def", "def sq(x): return x * x\nprint(sq(4))", "16");
        // ── lambda / functional ──
        T("lambda", "f = lambda x: x * 2\nprint(f(4))", "8");
        T("lambda 2 args", "add = lambda a, b: a + b\nprint(add(1, 2))", "3");
        T("map/filter", "print(map(lambda x: x * x, [1,2,3]), filter(lambda x: x > 1, [1,2,3]))", "[1, 4, 9] [2, 3]");
        T("lambda multi param in call", "print(map(lambda a, b: a, [1]))", "[1]");
        T("sorted key", "print(sorted([\"bb\", \"a\", \"ccc\"], lambda s: len(s)), sorted([3,1,2], reverse = True))", "[a, bb, ccc] [3, 2, 1]");
        T("sort in place key", "a = [3,1,2]\nsort(a, key = lambda x: -x)\nprint(a)", "[3, 2, 1]");
        T("sort strings", "a = [\"b\", \"c\", \"a\"]\nsort(a)\nprint(a)", "[a, b, c]");
        T("sort by field", "p = [[\"x\", 3], [\"y\", 1]]\nsort(p, lambda r: r[1])\nprint(p[0][0])", "y");
        T("function as value", "def dbl(x):\n    return x * 2\nprint(map(dbl, [1, 2]))", "[2, 4]");
        T("function in list", "def a():\n    return 1\nfs = [a, lambda: 2]\nprint(fs[0](), fs[1]())", "1 2");
        T("closure", "def make(n):\n    return lambda x: x + n\nadd5 = make(5)\nprint(add5(1))", "6");
        T("lambda ternary", "f = lambda x: \"pos\" if x > 0 else \"neg\"\nprint(f(1), f(-1))", "pos neg");
        T("sum/any/all", "print(sum([1,2,3]), any([0, 1]), all([1, 0]), sum([]))", "6 True False 0");
        T("zip/enumerate", "print(zip([1,2], [\"a\", \"b\"]), enumerate([\"x\"], 1))", "[[1, a], [2, b]] [[1, x]]");
        T("dict helpers", "d = {\"a\": 1, \"b\": 2}\nprint(keys(d), values(d), items(d))", "[a, b] [1, 2] [[a, 1], [b, 2]]");
        T("type", "print(type(1), type(\"s\"), type([]), type({}), type(None), type(True), type(lambda: 1))", "number string list dict None bool function");
        // ── try / except ──
        T("try except", "try:\n    print(1 / 0 + [1][5])\nexcept err:\n    print(\"caught\", err)", "WARN Division by zero: the result is 0 (strict_math(True) turns this into an error) (line 2)\ncaught Index out of range: 5 (list length 1) (line 2)");
        T("try no error", "try:\n    print(\"a\")\nexcept:\n    print(\"b\")\nprint(\"c\")", "a\nc");
        T("raise", "try:\n    raise(\"boom\")\nexcept e:\n    print(e)", "boom (line 2)");
        T("raise uncaught", "raise(\"boom\")", "ERR boom (line 1)");
        T("assert", "try:\n    assert(1 == 2, \"math\")\nexcept e:\n    print(e)", "math (line 2)");
        T("try in function", "def f():\n    try:\n        return [1][3]\n    except:\n        return -1\nprint(f())", "-1");
        T("try in loop continue", "for i in range(3):\n    try:\n        if i == 1:\n            raise(\"x\")\n        print(i)\n    except:\n        continue", "0\n2");
        T("except unknown name", "try:\n    print(nothing)\nexcept e:\n    print(e)", "Unknown name: nothing (line 2)");
        T("loop limit not catchable", "try:\n    while True:\n        pass\nexcept:\n    print(\"caught\")", "ERR Infinite loop? (line 2)");
        T("try without except", "try:\n    pass\nprint(1)", "ERR 'try' needs an 'except' (line 1)");
        T("except err var scope", "try:\n    raise(\"a\")\nexcept e:\n    pass\nprint(e)", "a (line 2)");
        // ── errors with place and trace ──
        T("error line", "x = 1\ny = 2\nprint(zzz)", "ERR Unknown name: zzz (line 3)");
        T("error trace", "def inner():\n    return nope\ndef outer():\n    return inner()\nouter()", "ERR Unknown name: nope (line 2, in inner()) | called from line 4, in outer() | called from line 5");
        T("did you mean var", "health = 5\nprint(helth)", "ERR Unknown name: helth. Did you mean: health? (line 2)");
        T("syntax no colon", "if 1 == 1\n    print(1)", "ERR Expected ':' at the end of the line (line 1)");
        T("syntax stray else", "else:\n    pass", "ERR 'else' without a matching if (line 1)");
        T("syntax bad char", "x = 1\ny = 2 $ 3", "ERR Unexpected character: $ 3 (line 2)");
        T("bad indent", "if 1:\n        a = 1\n    b = 2", "ERR Indentation error (line 3)");
        T("bad for", "for in x:\n    pass", "ERR Wrong 'for': use  for x in list: (line 1)");
        T("bad assign", "1 = 2", "ERR Wrong assignment (line 1)");
        T("bad lambda", "f = lambda x", "ERR lambda needs ':'  (lambda x: x * 2) (line 1)");
        T("host error line", "foo(1)", "ERR Unknown function: foo (line 1)");
        T("not callable", "x = 5\nx(1)", "ERR Unknown function: x (line 2)");
        T("trailing garbage", "print(1 2)", "ERR Unexpected: 2 (line 1)");
        T("wrong arg type", "append(5, 1)", "ERR This function needs a list (line 1)");
        T("too many args warn", "def f(a):\n    return a\nf(1, 2)", "WARN Too many arguments for f(): 2 > 1 (line 3)");
        // ── old behaviour that must stay ──
        T("while/continue/break", "i = 0\ns = 0\nwhile i < 10:\n    i += 1\n    if i % 2 == 0:\n        continue\n    if i > 7:\n        break\n    s += i\nprint(s)", "16");
        T("if elif else", "x = 2\nif x == 1:\n    print(\"a\")\nelif x == 2:\n    print(\"b\")\nelse:\n    print(\"c\")", "b");
        T("one-liner if", "x = 1\nif x == 1: print(\"yes\")", "yes");
        T("comment in string", "print(\"a # b\") # real comment", "a # b");
        T("on handler", "on \"hit\":\n    print(\"ouch\")", "", p => { });
        T("range forms", "print(range(3), range(1, 4), range(0, 10, 5), range(3, 0, -1))", "[0, 1, 2] [1, 2, 3] [0, 5] [3, 2, 1]");
        T("dict funcs old", "d = dict()\ndset(d, \"a\", 1)\nprint(dget(d, \"a\"), dget(d, \"z\", 9), dhas(d, \"a\"), dkeys(d))", "1 9 True [a]");
        T("list funcs old", "a = list(1, 2)\nappend(a, 3)\ninsert(a, 0, 0)\nprint(a)\nprint(pop(a), remove(a, 1), get_at(a, 5, \"d\"), index_of(a, 2), a)", "[0, 1, 2, 3]\n3 True d 1 [0, 2]");
        T("string funcs old", "print(upper(\"ab\"), substr(\"hello\", 1, 3), split(\"a,b\", \",\"), join([\"x\", \"y\"], \"-\"), replace(\"aa\", \"a\", \"b\"), find(\"abc\", \"c\"))", "AB ell [a, b] x-y bb 2");
        T("list copy", "a = [1]\nb = copy(a)\nappend(b, 2)\nprint(len(a), len(b))", "1 2");
        T("round/int", "print(round(2.5), round(1.2345, 2), int(-2.7), floor(2.9), ceil(2.1))", "2 1.23 -2 2 3");
        T("min max list", "print(min(3, 1, 2), max([4, 9, 2]))", "1 9");
        T("num()", "print(num(\"12\") + 1, num(\"x\", 7))", "13 7");
        T("true false none", "print(True and not False, None == None, 0 == None)", "True True True");
        T("constants", "print(PI > 3.14, BODY_DYNAMIC, FILTER_SEPIA, GRAVITY_ZERO)", "True Dynamic Sepia Zero");
        T("fmt/pad", "print(fmt(3.14159, 2), pad(\"7\", 3, \"0\"), pad(\"ab\", 4, \" \", True) + \"|\")", "3.14 007 ab  |");
        T("count/slice fn", "print(count([1,2,1], 1), count(\"aXbX\", \"X\"), slice([1,2,3,4], 1, 3))", "2 2 [2, 3]");
        T("ord chr", "print(ord(\"A\"), chr(66))", "65 B");
        T("extend", "a = [1]\nextend(a, [2, 3])\nprint(a)", "[1, 2, 3]");
        T("loop limit", "while True:\n    pass", "ERR Infinite loop? (line 2)");
        T("empty script", "", "");
        T("only comments", "# nothing\n   # more", "");
        T("tab indent", "if True:\n\tprint(1)", "1");
        T("nested if in for in def", "def f(l):\n    s = 0\n    for x in l:\n        if x > 1:\n            s += x\n    return s\nprint(f([1,2,3]))", "5");
        T("dict in f arg", "def g(d):\n    return d[\"a\"]\nprint(g({\"a\": 7}))", "7");
        T("list of dicts", "p = [{\"n\": 1}, {\"n\": 2}]\ns = 0\nfor q in p:\n    s += q[\"n\"]\nprint(s)", "3");
        T("string key in expr with colon", "d = {\"a:b\": 1}\nprint(d[\"a:b\"])", "1");
        T("slice colon in if header", "s = \"abcd\"\nif s[1:3] == \"bc\":\n    print(\"ok\")", "ok");
        T("dict in if header", "d = {\"a\": 1}\nif d[\"a\"] == 1: print(\"ok\")", "ok");
        T("number method on dotted", "print(1.5 + 1)", "2.5");

        T("window named", "window(\"Game\", width = 800, height = 600)", "ERR Unknown function: window (line 1)");
        T("window params bad", "window(\"Game\", height = 600)", "ERR Missing argument: width in window() (line 1)");
        // engine functions with the same name as a language function keep working
        T("count(tag) goes to the engine", "print(count(\"enemy\"), count([1, 2, 1], 1), count(\"aXbX\", \"X\"))", "7 2 2", p => { var old = p.Host; p.Host = (n, a) => n == "count" ? (object)7.0 : old(n, a); });
        T("filter(name) goes to the engine", "filter(\"Sepia\")\nprint(filter(lambda x: x > 1, [1, 2, 3]))", "host filter Sepia\n[2, 3]", p => { var old = p.Host; p.Host = (n, a) => { if (n == "filter") { old("print", new object[] { "host filter " + a[0] }); return null; } return old(n, a); }; });
        // ── handlers / invoke / lint ──
        {
            var p = new PWS(); var sb = new StringBuilder(); p.Host = (n, a) => { if (n == "print") { sb.Append(string.Join(" ", a.Select(PWS.Str)) + ";"); return null; } throw new Exception("Unknown function: " + n); };
            p.Load("def on_msg(m):\n    print(\"got\", m)\non \"hit\":\n    print(\"hit!\")\ndef add(a, b = 1):\n    return a + b\n");
            p.Handle("hit"); p.Handle("other"); var r = p.Invoke("add", 2.0);
            if (sb.ToString() == "hit!;got hit;got other;" && PWS.D(r) == 3 && p.HasHandler("hit") && p.Has("add")) pass++; else { fail++; Console.WriteLine("FAIL handlers: " + sb + " r=" + r); }
        }
        {
            PWS.KnownHost = new HashSet<string> { "print", "move", "spawn", "destroy" };
            var p = new PWS(); p.Load("def helper():\n    pass\nhelper()\nmov(1, 2)\nprint(1)\nspwan(\"x\")\nlength(3)\nf = lambda x: x\nf(1)\n");
            var lint = string.Join(" | ", p.Lint);
            if (lint == "Unknown function: mov (line 4). Did you mean: move? | Unknown function: spwan (line 6). Did you mean: spawn? | Unknown function: length (line 7)") pass++; else { fail++; Console.WriteLine("FAIL lint: " + lint); }
            PWS.KnownHost = null;
        }
        Bench.Go(); AchTests.Run(); pass += AchTests.Pass; fail += AchTests.Fail; RenderTests.Run(); pass += RenderTests.Pass; fail += RenderTests.Fail; AndroidTests.Run(); pass += AndroidTests.Pass; fail += AndroidTests.Fail; CodeTests.Run(); pass += CodeTests.Pass; fail += CodeTests.Fail; GameTests.Run_(); pass += GameTests.Pass; fail += GameTests.Fail; Console.WriteLine($"\n{pass} passed, {fail} failed");
        Environment.Exit(fail == 0 ? 0 : 1);
    }
}
