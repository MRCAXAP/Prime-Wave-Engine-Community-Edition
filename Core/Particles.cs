using System.Drawing;
namespace PrimeWave;

public class ParticleSim
{
    public class Pt { public float X, Y, Vx, Vy, Age, Life, Size; }
    internal Dictionary<SObj, List<Pt>> d = new(); Dictionary<SObj, float> acc = new(); Random r = new();
    List<Pt> Get(SObj e) { if (!d.TryGetValue(e, out var l)) d[e] = l = new(); return l; }
    Pt New(ParticleObj e)
    {
        double a = (e.Angle + (r.NextDouble() - .5) * e.Spread) * Math.PI / 180; float sp = e.Speed * (0.6f + (float)r.NextDouble() * 0.8f);
        return new Pt { X = e.X, Y = e.Y, Vx = (float)Math.Cos(a) * sp, Vy = (float)Math.Sin(a) * sp, Life = Math.Max(0.05f, e.Life * (0.7f + (float)r.NextDouble() * 0.6f)), Size = e.Size };
    }
    public void Burst(ParticleObj e, int n) { var l = Get(e); for (int i = 0; i < n && l.Count < 1500; i++) l.Add(New(e)); }
    public void Update(List<SObj> objs, float dt)
    {
        var ems = objs.OfType<ParticleObj>().Where(e => !e.Prefab).ToList();
        foreach (var k in d.Keys.Where(q => !ems.Any(x => x == q)).ToList()) { d.Remove(k); acc.Remove(k); }
        foreach (var e in ems)
        {
            var l = Get(e);
            if (e.Active) { acc.TryGetValue(e, out var a); a += e.Rate * dt; while (a >= 1 && l.Count < 1500) { l.Add(New(e)); a -= 1; } if (a >= 1) a = 0; acc[e] = a; }
            for (int i = l.Count - 1; i >= 0; i--) { var q = l[i]; q.Age += dt; if (q.Age >= q.Life) { l.RemoveAt(i); continue; } q.Vy += e.PGravity * dt; q.X += q.Vx * dt; q.Y += q.Vy * dt; }
        }
    }
}
