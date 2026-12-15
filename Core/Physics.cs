using System.Numerics;
namespace PrimeWave;

// ═════════ Built-in 2D physics: boxes and circles, impulses, friction, bounciness, rotation ═════════
// Sequential impulses + positional correction, "sweep and prune" broad phase - stays stable with many bodies.
public class HitEv { public SObj A, B; public float X, Y, Nx, Ny, Speed; }   // one collision: where, which way (from A to B), how hard
public class PhysicsSolver
{
    public readonly List<HitEv> Hits = new();
    class Bd
    {
        public SObj O; public Vector2 P, V, Off; public float Ang, W, InvM, InvI, Hw, Hh, R, Rad, C, S, G, Fr, Re; public bool Circle, NoCol, Fixed;
    }
    class Ct { public Bd A, B; public Vector2 N, Pos, R1, R2; public float Sep, MassN, MassT, Bias, Bounce, Pn, Pt, Fr; }
    readonly List<Bd> bodies = new(); readonly List<Ct> pool = new(); int nct;
    readonly Vector2[] pos = new Vector2[2], inc = new Vector2[2], c1 = new Vector2[2], c2 = new Vector2[2]; readonly float[] sep = new float[2];
    static readonly Comparison<Bd> byX = (a, b) => (a.P.X - a.Rad).CompareTo(b.P.X - b.Rad);

    public static (float X, float Y) GravDirXY(PhysWorld w) { var d = GravDir(w); return (d.X, d.Y); }
    static Vector2 GravDir(PhysWorld w)
    {
        switch (w.Mode)
        {
            case GravityMode.Reverse: return new Vector2(0, -1);
            case GravityMode.Custom: { var d = new Vector2(w.DirX, w.DirY); return d.LengthSquared() < 1e-6f ? new Vector2(0, 1) : Vector2.Normalize(d); }
            default: return new Vector2(0, 1);
        }
    }
    static Vector2 GravVec(PhysWorld w) => w.Mode == GravityMode.ZeroGravity ? Vector2.Zero : GravDir(w) * w.Strength * w.Scale;
    static Vector2 Rot(Vector2 v, float c, float s) => new(c * v.X - s * v.Y, s * v.X + c * v.Y);
    static Vector2 RotT(Vector2 v, float c, float s) => new(c * v.X + s * v.Y, -s * v.X + c * v.Y);
    static Vector2 Cross(float w, Vector2 r) => new(-w * r.Y, w * r.X);
    static float Cross2(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
    static Vector2 Abs(Vector2 v) => new(Math.Abs(v.X), Math.Abs(v.Y));
    static float Norm(float deg) { while (deg > 180) deg -= 360; while (deg < -180) deg += 360; return deg; }

    public void Step(List<SObj> objs, PhysWorld w, float dt)
    {
        if (!w.Enabled || dt <= 0) return;
        bodies.Clear(); Hits.Clear();
        foreach (var o in objs) { if (o.Prefab || o.Asleep || !o.PhysicsOn || o.Body == BodyType.None || o.Noclip || o.Trigger || !string.IsNullOrEmpty(o.Parent)) continue; bodies.Add(Make(o, w)); }
        if (bodies.Count == 0) return;
        foreach (var b in bodies) b.O.Impact = 0;
        int iters, subs;
        switch (w.Quality) { case PhysQuality.Low: iters = 4; subs = 1; break; case PhysQuality.High: iters = 10; subs = 2; break; case PhysQuality.Ultra: iters = 14; subs = 3; break; default: iters = 8; subs = 1; break; }
        if (bodies.Count > 200) { iters = Math.Min(iters, 5); subs = 1; }
        float h = dt / subs; var g = GravVec(w); var gd = GravDir(w);
        foreach (var b in bodies) if (b.InvM > 0) b.O.Ground = false;
        for (int s = 0; s < subs; s++)
        {
            foreach (var b in bodies) if (b.InvM > 0) { b.V += g * b.G * h; b.V /= 1f + Math.Max(0, b.O.LinearDrag) * h; if (!b.Fixed) b.W /= 1f + Math.Max(0, b.O.AngularDrag) * h; }
            Collect(h, gd);
            for (int k = 0; k < iters; k++) for (int i = 0; i < nct; i++) Apply(pool[i]);
            foreach (var b in bodies) if (b.InvM > 0) { b.P += b.V * h; if (!b.Fixed) b.Ang += b.W * h; b.C = (float)Math.Cos(b.Ang); b.S = (float)Math.Sin(b.Ang); }
        }
        foreach (var b in bodies)
        {
            if (b.InvM <= 0) continue; var o = b.O; var off = Rot(b.Off, b.C, b.S);
            o.X = b.P.X - off.X; o.Y = b.P.Y - off.Y; o.Vx = b.V.X; o.Vy = b.V.Y; o.Av = b.W; if (!b.Fixed) o.Rotation = Norm(b.Ang * 180f / (float)Math.PI);
        }
    }
    static Bd Make(SObj o, PhysWorld w)
    {
        float hw = (o.HitW > 0 ? o.HitW : o.W) / 2, hh = (o.HitH > 0 ? o.HitH : o.H) / 2;
        var b = new Bd { O = o, Hw = hw, Hh = hh, Circle = o.Kind == "Круг", NoCol = !o.Collisions, Fixed = o.FixedRotation, Fr = Math.Max(0, o.Friction), Re = Math.Clamp(o.Bounce, 0, 1), G = o.Gravity };
        b.Ang = o.Rotation * (float)Math.PI / 180f; b.C = (float)Math.Cos(b.Ang); b.S = (float)Math.Sin(b.Ang);
        b.Off = new Vector2(o.HitOX, o.HitOY); b.P = new Vector2(o.X, o.Y) + Rot(b.Off, b.C, b.S);
        b.R = Math.Max(1, Math.Min(hw, hh)); b.Rad = b.Circle ? b.R : (float)Math.Sqrt(hw * hw + hh * hh);
        if (o.Body == BodyType.Dynamic)
        {
            float area = b.Circle ? (float)Math.PI * b.R * b.R : 4 * hw * hh; float sc = Math.Max(1f, w.Scale);
            float m = o.Mass > 0 ? o.Mass : Math.Max(0.01f, area / (sc * sc) * Math.Max(0.01f, o.Density));
            float I = b.Circle ? m * b.R * b.R / 2 : m * (4 * hw * hw + 4 * hh * hh) / 12;
            b.InvM = 1 / m; b.InvI = b.Fixed ? 0 : 1 / I; b.V = new Vector2(o.Vx, o.Vy); b.W = b.Fixed ? 0 : o.Av;
        }
        return b;
    }
    void Collect(float h, Vector2 gd)
    {
        nct = 0; bodies.Sort(byX);
        for (int i = 0; i < bodies.Count; i++)
        {
            var a = bodies[i];
            for (int j = i + 1; j < bodies.Count; j++)
            {
                var b = bodies[j]; if (b.P.X - b.Rad > a.P.X + a.Rad) break;
                if ((a.InvM == 0 && b.InvM == 0) || a.NoCol || b.NoCol) continue;
                if (Math.Abs(a.P.Y - b.P.Y) > a.Rad + b.Rad) continue;
                Pair(a, b, h, gd);
            }
        }
    }
    void Pair(Bd a, Bd b, float h, Vector2 gd)
    {
        int n; Vector2 nrm;
        if (a.Circle && b.Circle) n = CircleCircle(a, b, out nrm);
        else if (a.Circle) n = CircleBox(a, b, out nrm);
        else if (b.Circle) { n = CircleBox(b, a, out nrm); nrm = -nrm; }
        else n = BoxBox(a, b, out nrm);
        for (int i = 0; i < n; i++) Add(a, b, nrm, pos[i], sep[i], h, gd);
    }
    void Add(Bd a, Bd b, Vector2 n, Vector2 p, float sp, float h, Vector2 gd)
    {
        if (nct == pool.Count) pool.Add(new Ct()); var c = pool[nct++];
        c.A = a; c.B = b; c.N = n; c.Pos = p; c.Sep = sp; c.Pn = 0; c.Pt = 0; c.Fr = (float)Math.Sqrt(a.Fr * b.Fr); c.R1 = p - a.P; c.R2 = p - b.P;
        float rn1 = Vector2.Dot(c.R1, n), rn2 = Vector2.Dot(c.R2, n);
        float kN = a.InvM + b.InvM + a.InvI * (c.R1.LengthSquared() - rn1 * rn1) + b.InvI * (c.R2.LengthSquared() - rn2 * rn2); c.MassN = kN > 0 ? 1 / kN : 0;
        var t = new Vector2(n.Y, -n.X); float rt1 = Vector2.Dot(c.R1, t), rt2 = Vector2.Dot(c.R2, t);
        float kT = a.InvM + b.InvM + a.InvI * (c.R1.LengthSquared() - rt1 * rt1) + b.InvI * (c.R2.LengthSquared() - rt2 * rt2); c.MassT = kT > 0 ? 1 / kT : 0;
        var dv = b.V + Cross(b.W, c.R2) - a.V - Cross(a.W, c.R1); float vn = Vector2.Dot(dv, n);
        float closing = -vn; if (closing > a.O.Impact) a.O.Impact = closing; if (closing > b.O.Impact) b.O.Impact = closing;   // how hard the bodies hit each other (px/s)
        if (closing > 40f) Hits.Add(new HitEv { A = a.O, B = b.O, X = p.X, Y = p.Y, Nx = n.X, Ny = n.Y, Speed = closing });
        c.Bounce = vn < -80f ? -Math.Max(a.Re, b.Re) * vn : 0;                       // bounciness: only on a noticeable impact
        c.Bias = Math.Min(400f, -0.2f / h * Math.Min(0, sp + 0.5f));                  // push out of penetration (with a 0.5 px margin)
        if (Vector2.Dot(n, gd) > 0.6f) a.O.Ground = true; if (Vector2.Dot(-n, gd) > 0.6f) b.O.Ground = true;
    }
    static void Apply(Ct c)
    {
        var a = c.A; var b = c.B; var n = c.N;
        var dv = b.V + Cross(b.W, c.R2) - a.V - Cross(a.W, c.R1); float vn = Vector2.Dot(dv, n);
        float dPn = c.MassN * (-vn + Math.Max(c.Bias, c.Bounce)); float p0 = c.Pn; c.Pn = Math.Max(p0 + dPn, 0); dPn = c.Pn - p0;
        var P = dPn * n; a.V -= a.InvM * P; a.W -= a.InvI * Cross2(c.R1, P); b.V += b.InvM * P; b.W += b.InvI * Cross2(c.R2, P);
        dv = b.V + Cross(b.W, c.R2) - a.V - Cross(a.W, c.R1); var t = new Vector2(n.Y, -n.X); float vt = Vector2.Dot(dv, t);
        float dPt = c.MassT * -vt; float maxPt = c.Fr * c.Pn; float t0 = c.Pt; c.Pt = Math.Clamp(t0 + dPt, -maxPt, maxPt); dPt = c.Pt - t0;
        P = dPt * t; a.V -= a.InvM * P; a.W -= a.InvI * Cross2(c.R1, P); b.V += b.InvM * P; b.W += b.InvI * Cross2(c.R2, P);
    }
    // ── collisions ──
    int CircleCircle(Bd a, Bd b, out Vector2 n)
    {
        var d = b.P - a.P; float dist = d.Length(), rs = a.R + b.R; n = new Vector2(0, 1); if (dist >= rs) return 0;
        if (dist > 1e-5f) n = d / dist; sep[0] = dist - rs; pos[0] = a.P + n * (a.R + sep[0] * 0.5f); return 1;
    }
    int CircleBox(Bd c, Bd bx, out Vector2 n)   // the normal points from the circle to the rectangle
    {
        var loc = RotT(c.P - bx.P, bx.C, bx.S); var cl = new Vector2(Math.Clamp(loc.X, -bx.Hw, bx.Hw), Math.Clamp(loc.Y, -bx.Hh, bx.Hh));
        var dl = loc - cl; float d2 = dl.LengthSquared(); n = default; if (d2 > c.R * c.R) return 0;
        Vector2 nl, cp;
        if (d2 > 1e-8f) { float dist = (float)Math.Sqrt(d2); nl = dl / dist; sep[0] = dist - c.R; cp = cl; }
        else
        {
            float px = bx.Hw - Math.Abs(loc.X), py = bx.Hh - Math.Abs(loc.Y);
            if (px < py) { nl = new Vector2(loc.X >= 0 ? 1 : -1, 0); sep[0] = -(px + c.R); cp = new Vector2(nl.X * bx.Hw, loc.Y); }
            else { nl = new Vector2(0, loc.Y >= 0 ? 1 : -1); sep[0] = -(py + c.R); cp = new Vector2(loc.X, nl.Y * bx.Hh); }
        }
        n = -Rot(nl, bx.C, bx.S); pos[0] = bx.P + Rot(cp, bx.C, bx.S); return 1;
    }
    static void Incident(Vector2[] c, Vector2 h, Vector2 pos, float cs, float sn, Vector2 normal)
    {
        var n = -RotT(normal, cs, sn); var na = Abs(n);
        if (na.X > na.Y) { if (n.X >= 0) { c[0] = new Vector2(h.X, -h.Y); c[1] = new Vector2(h.X, h.Y); } else { c[0] = new Vector2(-h.X, h.Y); c[1] = new Vector2(-h.X, -h.Y); } }
        else { if (n.Y >= 0) { c[0] = new Vector2(h.X, h.Y); c[1] = new Vector2(-h.X, h.Y); } else { c[0] = new Vector2(-h.X, -h.Y); c[1] = new Vector2(h.X, -h.Y); } }
        c[0] = pos + Rot(c[0], cs, sn); c[1] = pos + Rot(c[1], cs, sn);
    }
    static int Clip(Vector2[] vo, Vector2[] vi, Vector2 normal, float offset)
    {
        int n = 0; float d0 = Vector2.Dot(normal, vi[0]) - offset, d1 = Vector2.Dot(normal, vi[1]) - offset;
        if (d0 <= 0) vo[n++] = vi[0]; if (d1 <= 0) vo[n++] = vi[1];
        if (d0 * d1 < 0) { float it = d0 / (d0 - d1); vo[n++] = vi[0] + it * (vi[1] - vi[0]); }
        return n;
    }
    int BoxBox(Bd A, Bd B, out Vector2 normal)   // separating axes (SAT) + face clipping -> up to two contact points
    {
        normal = default; var hA = new Vector2(A.Hw, A.Hh); var hB = new Vector2(B.Hw, B.Hh); float cA = A.C, sA = A.S, cB = B.C, sB = B.S;
        var dp = B.P - A.P; var dA = RotT(dp, cA, sA); var dB = RotT(dp, cB, sB);
        float dc = cB * cA + sB * sA, ds = sB * cA - cB * sA, ac = Math.Abs(dc), asn = Math.Abs(ds);
        var faceA = new Vector2(Math.Abs(dA.X) - hA.X - (ac * hB.X + asn * hB.Y), Math.Abs(dA.Y) - hA.Y - (asn * hB.X + ac * hB.Y)); if (faceA.X > 0 || faceA.Y > 0) return 0;
        var faceB = new Vector2(Math.Abs(dB.X) - (ac * hA.X + asn * hA.Y) - hB.X, Math.Abs(dB.Y) - (asn * hA.X + ac * hA.Y) - hB.Y); if (faceB.X > 0 || faceB.Y > 0) return 0;
        int axis = 0; float separation = faceA.X; Vector2 nrm = dA.X > 0 ? new Vector2(cA, sA) : new Vector2(-cA, -sA); const float rel = 0.95f, abs_ = 0.01f;
        if (faceA.Y > rel * separation + abs_ * hA.Y) { axis = 1; separation = faceA.Y; nrm = dA.Y > 0 ? new Vector2(-sA, cA) : new Vector2(sA, -cA); }
        if (faceB.X > rel * separation + abs_ * hB.X) { axis = 2; separation = faceB.X; nrm = dB.X > 0 ? new Vector2(cB, sB) : new Vector2(-cB, -sB); }
        if (faceB.Y > rel * separation + abs_ * hB.Y) { axis = 3; separation = faceB.Y; nrm = dB.Y > 0 ? new Vector2(-sB, cB) : new Vector2(sB, -cB); }
        Vector2 frontN, sideN; float front, side, negSide, posSide;
        switch (axis)
        {
            case 0: frontN = nrm; front = Vector2.Dot(A.P, frontN) + hA.X; sideN = new Vector2(-sA, cA); side = Vector2.Dot(A.P, sideN); negSide = -side + hA.Y; posSide = side + hA.Y; Incident(inc, hB, B.P, cB, sB, frontN); break;
            case 1: frontN = nrm; front = Vector2.Dot(A.P, frontN) + hA.Y; sideN = new Vector2(cA, sA); side = Vector2.Dot(A.P, sideN); negSide = -side + hA.X; posSide = side + hA.X; Incident(inc, hB, B.P, cB, sB, frontN); break;
            case 2: frontN = -nrm; front = Vector2.Dot(B.P, frontN) + hB.X; sideN = new Vector2(-sB, cB); side = Vector2.Dot(B.P, sideN); negSide = -side + hB.Y; posSide = side + hB.Y; Incident(inc, hA, A.P, cA, sA, frontN); break;
            default: frontN = -nrm; front = Vector2.Dot(B.P, frontN) + hB.Y; sideN = new Vector2(cB, sB); side = Vector2.Dot(B.P, sideN); negSide = -side + hB.X; posSide = side + hB.X; Incident(inc, hA, A.P, cA, sA, frontN); break;
        }
        if (Clip(c1, inc, -sideN, negSide) < 2) return 0; if (Clip(c2, c1, sideN, posSide) < 2) return 0;
        int n = 0;
        for (int i = 0; i < 2; i++) { float sp = Vector2.Dot(frontN, c2[i]) - front; if (sp <= 0) { sep[n] = sp; pos[n] = c2[i] - sp * frontN; n++; } }
        normal = nrm; return n;
    }
}
