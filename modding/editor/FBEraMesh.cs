using System.Collections.Generic;
using UnityEngine;

// Tiny mesh builder for flat-shaded, vertex-coloured props. Every shape is convex-ish, so triangles are simply turned
// to face away from the shape's own middle. Colour alpha 0 = glows (see EraToon.shader).
public class FBMesh
{
    readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
    readonly List<Color> c = new List<Color>();
    readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
    public Matrix4x4 m = Matrix4x4.identity;
    Color col = Color.white;
    Vector3 inside;

    public int Count { get { return v.Count; } }

    public FBMesh Col(float r, float g, float b, bool glow = false) { col = new Color(r, g, b, glow ? 0f : 1f); return this; }
    public FBMesh Col(Color k, bool glow = false) { return Col(k.r, k.g, k.b, glow); }

    public FBMesh Push(Vector3 pos, float yaw = 0f, float scale = 1f) { return Push(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale); }
    public FBMesh Push(Vector3 pos, Quaternion rot, Vector3 scale) { stack.Push(m); m = m * Matrix4x4.TRS(pos, rot, scale); return this; }
    public FBMesh Pop() { m = stack.Pop(); return this; }

    void Tri(Vector3 a, Vector3 b, Vector3 d)
    {
        a = m.MultiplyPoint3x4(a); b = m.MultiplyPoint3x4(b); d = m.MultiplyPoint3x4(d);
        var nn = Vector3.Cross(b - a, d - a);
        if (nn.sqrMagnitude < 1e-12f) return;
        if (Vector3.Dot(nn, (a + b + d) / 3f - m.MultiplyPoint3x4(inside)) < 0f) { var t = b; b = d; d = t; nn = -nn; }
        nn.Normalize();
        v.Add(a); v.Add(b); v.Add(d);
        n.Add(nn); n.Add(nn); n.Add(nn);
        c.Add(col); c.Add(col); c.Add(col);
    }

    void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e) { Tri(a, b, d); Tri(a, d, e); }

    // Box by its centre and size; top can be narrower than the bottom (taper 1 = straight).
    public FBMesh Box(Vector3 o, Vector3 s, float taper = 1f)
    {
        inside = o;
        s *= 0.5f;
        Vector3 b0 = o + new Vector3(-s.x, -s.y, -s.z), b1 = o + new Vector3(s.x, -s.y, -s.z), b2 = o + new Vector3(s.x, -s.y, s.z), b3 = o + new Vector3(-s.x, -s.y, s.z);
        float tx = s.x * taper, tz = s.z * taper;
        Vector3 t0 = o + new Vector3(-tx, s.y, -tz), t1 = o + new Vector3(tx, s.y, -tz), t2 = o + new Vector3(tx, s.y, tz), t3 = o + new Vector3(-tx, s.y, tz);
        Quad(b0, b1, t1, t0); Quad(b1, b2, t2, t1); Quad(b2, b3, t3, t2); Quad(b3, b0, t0, t3); Quad(t0, t1, t2, t3); Quad(b0, b1, b2, b3);
        return this;
    }
    public FBMesh Box(float x, float y, float z, float sx, float sy, float sz, float taper = 1f) { return Box(new Vector3(x, y, z), new Vector3(sx, sy, sz), taper); }

    // Upright cylinder/cone standing on `o`.
    public FBMesh Cyl(Vector3 o, float r0, float r1, float h, int k = 10)
    {
        inside = o + Vector3.up * h * 0.5f;
        for (int i = 0; i < k; i++)
        {
            float a = Mathf.PI * 2f * i / k, b = Mathf.PI * 2f * (i + 1) / k;
            Vector3 da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)), up = Vector3.up * h;
            Quad(o + da * r0, o + db * r0, o + db * r1 + up, o + da * r1 + up);
            Tri(o, o + da * r0, o + db * r0);
            if (r1 > 0.001f) Tri(o + up, o + da * r1 + up, o + db * r1 + up);
        }
        return this;
    }
    public FBMesh Cyl(float x, float y, float z, float r0, float r1, float h, int k = 10) { return Cyl(new Vector3(x, y, z), r0, r1, h, k); }

    // Straight rod between two points.
    public FBMesh Rod(Vector3 a, Vector3 b, float r0, float r1 = -1f, int k = 7)
    {
        Push(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one);
        Cyl(Vector3.zero, r0, r1 < 0f ? r0 : r1, (b - a).magnitude, k);
        return Pop();
    }

    // A curved horn/tusk/tail through the given points, getting thinner.
    public FBMesh Horn(float r0, float r1, params Vector3[] p)
    {
        for (int i = 0; i + 1 < p.Length; i++)
            Rod(p[i], p[i + 1], Mathf.Lerp(r0, r1, i / (float)(p.Length - 1)), Mathf.Lerp(r0, r1, (i + 1) / (float)(p.Length - 1)));
        return this;
    }

    public FBMesh Ball(Vector3 o, Vector3 r, int k = 8, float lump = 0f, int seed = 1)
    {
        inside = o;
        int rows = Mathf.Max(3, k * 2 / 3);
        System.Func<int, int, Vector3> at = (i, j) =>
        {
            float a = Mathf.PI * 2f * (i % k) / k, b = Mathf.PI * j / rows;
            var d = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
            if (lump > 0f && j > 0 && j < rows) d *= 1f + lump * (Mathf.PerlinNoise((i % k) * 1.7f + seed * 3.1f, j * 1.3f + seed) - 0.5f) * 2f;
            return o + Vector3.Scale(d, r);
        };
        for (int j = 0; j < rows; j++) for (int i = 0; i < k; i++) Quad(at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1));
        return this;
    }
    public FBMesh Ball(float x, float y, float z, float r, int k = 8, float lump = 0f, int seed = 1) { return Ball(new Vector3(x, y, z), Vector3.one * r, k, lump, seed); }

    // Ring lying flat (around y). `arc` in degrees from +x.
    public FBMesh Torus(Vector3 o, float R, float r, int k = 18, int s = 6, float arc = 360f)
    {
        for (int i = 0; i < k; i++)
        {
            float a = arc * Mathf.Deg2Rad * i / k, b = arc * Mathf.Deg2Rad * (i + 1) / k;
            Vector3 da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
            inside = o + (da + db) * 0.5f * R;
            for (int j = 0; j < s; j++)
            {
                float p = Mathf.PI * 2f * j / s, q = Mathf.PI * 2f * (j + 1) / s;
                System.Func<Vector3, float, Vector3> at = (d, t) => o + d * (R + Mathf.Cos(t) * r) + Vector3.up * Mathf.Sin(t) * r;
                Quad(at(da, p), at(db, p), at(db, q), at(da, q));
            }
        }
        return this;
    }

    // Flat shape in the XY plane pushed out along z. Points around the edge; the shape must be visible from its middle.
    public FBMesh Plate(float depth, params Vector2[] p)
    {
        var mid = Vector2.zero;
        foreach (var q in p) mid += q;
        mid /= p.Length;
        Vector3 f = new Vector3(0, 0, depth * 0.5f), o = mid;
        for (int i = 0; i < p.Length; i++)
        {
            Vector3 a = p[i], b = p[(i + 1) % p.Length];
            inside = (Vector3)mid;
            Tri(o + f, a + f, b + f); Tri(o - f, a - f, b - f); Quad(a - f, b - f, b + f, a + f);
        }
        return this;
    }

    public FBMesh Star(Vector3 o, float r, float depth, int points = 5)
    {
        var p = new Vector2[points * 2];
        for (int i = 0; i < p.Length; i++)
        {
            float a = Mathf.PI * (i / (float)points + 0.5f), q = i % 2 == 0 ? r : r * 0.45f;
            p[i] = new Vector2(Mathf.Cos(a) * q, Mathf.Sin(a) * q);
        }
        Push(o); Plate(depth, p);
        return Pop();
    }

    public Mesh Make(string name)
    {
        var mesh = new Mesh { name = name };
        if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        var t = new int[v.Count];
        for (int i = 0; i < t.Length; i++) t[i] = i;
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetTriangles(t, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
