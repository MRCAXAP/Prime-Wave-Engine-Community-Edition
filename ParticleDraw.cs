using System.Drawing;
namespace PrimeWave;

// the particle simulation is in Core; drawing needs Direct2D and stays in the Windows editor project
public static class ParticleDraw
{
    static int Lerp(int a, int b, float t) => (int)(a + (b - a) * t);
    public static void Draw(this ParticleSim sim, Gfx g, Func<float, float, PointF> sc, float s, List<SObj> objs)
    {
        foreach (var e in objs.OfType<ParticleObj>())
        {
            if (e.Prefab || !sim.d.TryGetValue(e, out var l)) continue; Color c1 = e.Color, c2 = e.EndColor;
            foreach (var q in l)
            {
                float t = q.Age / q.Life; var col = Color.FromArgb(Math.Clamp((int)(230 * (1 - t)), 0, 255), Lerp(c1.R, c2.R, t), Lerp(c1.G, c2.G, t), Lerp(c1.B, c2.B, t));
                float sz = Math.Max(1.5f, q.Size * (1 - t * 0.6f) * s); var pt = sc(q.X, q.Y); g.FillEllipse(new RectangleF(pt.X - sz / 2, pt.Y - sz / 2, sz, sz), col);
            }
        }
    }
}
