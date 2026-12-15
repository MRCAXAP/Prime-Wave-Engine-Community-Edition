using PrimeWave;
static class Bench
{
    public static void Go()
    {
        var p = new PWS(); p.Host = (n, a) => null;
        p.Load("def f(x):\n    return x * 2 + 1\ni = 0\ns = 0\nwhile i < 60000:\n    i += 1\n    s += f(i) % 7\n");
        var sw = System.Diagnostics.Stopwatch.StartNew(); p.RunMain(); sw.Stop();
        Console.WriteLine($"bench: 60k iterations with a call in {sw.ElapsedMilliseconds} ms, s={p.G["s"]}");
    }
}
