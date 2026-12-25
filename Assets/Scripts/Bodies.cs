// Body shapes. The classic sheep (and whatever it wears) is built first, then bent to the shape, so all clothes fit every body.
// Hitboxes are the same for everyone. To add one: add a line at the end of Shape.All.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public class Shape {
    public string name; public float[] w, d; // width and depth at the heights in Ys, 1 = classic
    public float belly = 1, tall = 1, leg = 1, legT = 1, armX = 1, armT = 1, armL = 1, head = 1;
    static readonly float[] Ys = { .2f, .45f, .62f, .8f, 1f, 1.2f, 1.35f };
    static float[] F(params float[] v) => v; static float[] All7(float v) => Enumerable.Repeat(v, 7).ToArray();
    public static readonly Shape[] All = {
        new Shape { name = "Classic" },
        new Shape { name = "Hourglass", w = F(1.1f, 1.24f, 1.14f, .6f, 1.02f, 1.12f, 1), d = F(1.02f, 1.08f, 1, .66f, .92f, .95f, 1), leg = 1.12f, legT = .92f, tall = .96f, armT = .85f },
        new Shape { name = "Pear", w = F(1.35f, 1.5f, 1.38f, 1.02f, .74f, .7f, .82f), d = F(1.25f, 1.35f, 1.25f, 1, .78f, .75f, .85f), leg = .85f, legT = 1.25f, tall = 1.03f, armX = .82f, armT = .85f },
        new Shape { name = "Nacho", w = F(.62f, .62f, .68f, .92f, 1.42f, 1.6f, 1.3f), d = F(.72f, .74f, .78f, .9f, 1.12f, 1.15f, 1), leg = .85f, legT = .72f, tall = 1.05f, armX = 1.5f, armT = 1.7f, armL = 1.06f, head = .84f },
        new Shape { name = "Beach Ball", w = F(1.55f, 1.6f, 1.62f, 1.64f, 1.56f, 1.5f, 1.3f), d = F(1.5f, 1.6f, 1.64f, 1.66f, 1.58f, 1.5f, 1.3f), leg = .58f, legT = 1.2f, tall = 1.08f, armX = 1.62f, armL = .72f, armT = 1.15f, head = .92f },
        new Shape { name = "Noodle", w = All7(.52f), d = All7(.6f), leg = 1.35f, legT = .6f, tall = 1.03f, armX = .56f, armT = .6f, armL = 1.35f, head = .88f },
        new Shape { name = "Dad Bod", w = F(1.05f, 1.18f, 1.24f, 1.18f, 1.02f, .95f, 1), d = F(1, 1.1f, 1.1f, 1.05f, 1, 1, 1), belly = 1.5f, leg = .86f, legT = .82f, tall = 1.03f, armX = 1.05f, armT = .95f },
        new Shape { name = "Bobblehead", w = All7(.7f), d = All7(.74f), leg = .74f, legT = .85f, tall = .86f, armX = .74f, armT = .8f, armL = .74f, head = 1.55f },
        new Shape { name = "Legs For Days", w = F(.86f, .9f, .84f, .74f, .84f, .9f, .9f), d = F(.85f, .88f, .84f, .78f, .84f, .88f, .9f), leg = 2f, legT = .82f, tall = .72f, armX = .86f, armT = .8f, armL = 1.15f, head = .92f },
        new Shape { name = "Fridge", w = F(2.1f, 1.62f, 1.36f, 1.34f, 1.36f, 1.7f, 2.3f), d = F(1.7f, 1.35f, 1.12f, 1.1f, 1.12f, 1.4f, 1.8f), leg = .72f, legT = 1.35f, tall = 1.06f, armX = 1.4f, armT = 1.4f, head = .86f },
    };
    static float At(float[] a, float y) { if (a == null) return 1; if (y <= Ys[0]) return a[0]; for (int i = 0; i < 6; i++) if (y <= Ys[i + 1]) return Mathf.Lerp(a[i], a[i + 1], Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Ys[i], Ys[i + 1], y))); return Mathf.Lerp(a[6], 1, Mathf.InverseLerp(1.35f, 1.7f, y)); } // balloons and such float free
    /// New height of something that was at y. The hips sit on top of the legs.
    public float Y(float y) => Mathf.Max(.02f, .35f * leg + (y - .35f) * tall);
    Vector3 Bend(Vector3 p) { float z = p.z * At(d, p.y); if (p.z > 0) z *= 1 + (belly - 1) * Mathf.Clamp01(1 - Mathf.Abs(p.y - .66f) / .42f); return new Vector3(p.x * At(w, p.y), Y(p.y), z); }

    /// Bends the merged meshes on r. Long edges are cut by height first (always at their middle, so neighbours still meet), or a waist would have nothing to bend.
    public void Warp(Transform r) {
        var bin = r.GetComponent<MeshBin>(); if (!bin) return; const float STEP = .1f;
        foreach (var m in bin.meshes) {
            var v = m.vertices; var t = m.triangles; var o = new List<Vector3>(v.Length * 2); var todo = new Stack<(Vector3, Vector3, Vector3)>();
            for (int i = 0; i < t.Length; i += 3) {
                todo.Push((v[t[i]], v[t[i + 1]], v[t[i + 2]]));
                while (todo.Count > 0) {
                    var (a, b, c) = todo.Pop(); float ab = Mathf.Abs(a.y - b.y), bc = Mathf.Abs(b.y - c.y), ca = Mathf.Abs(c.y - a.y);
                    if (Mathf.Max(ab, Mathf.Max(bc, ca)) <= STEP) { o.Add(Bend(a)); o.Add(Bend(b)); o.Add(Bend(c)); }
                    else if (ab >= bc && ab >= ca) { var x = (a + b) / 2; todo.Push((a, x, c)); todo.Push((x, b, c)); }
                    else if (bc >= ca) { var x = (b + c) / 2; todo.Push((a, b, x)); todo.Push((a, x, c)); }
                    else { var x = (c + a) / 2; todo.Push((a, b, x)); todo.Push((x, b, c)); }
                }
            }
            var tri = new int[o.Count]; for (int i = 0; i < tri.Length; i++) tri[i] = i; m.Clear(); if (o.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(o); m.triangles = tri; m.RecalculateNormals(); m.RecalculateBounds();
        }
    }
}
