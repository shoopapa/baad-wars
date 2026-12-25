// Everything is built from little primitives, which is slow to draw one by one. This welds them and paints the colours on the mesh, so it all shares one material.
// Without the paint shader (see G.Paint) it keeps one piece per colour. Looks the same either way.
// Weld: things that never move again (the map, the barnyard). Kit: a model that exists many times (sheep, wool, guns) and shares one mesh.
// Joint: one moving part of a sheep person. Call them once the model is finished. Colliders always stay as they were.
using System; using System.Collections.Generic;
using UnityEngine; using UnityEngine.Rendering;

public static class Batch {
    class Src { public Vector3[] v, n; public Color[] c; public int[][] t; }
    static readonly Dictionary<Mesh, Src> srcs = new Dictionary<Mesh, Src>(); // the shared shapes, read once
    static readonly HashSet<string> OneOff = new HashSet<string> { "wear", "outfit" }; // meshes made for one model only, no use after welding
    static readonly List<MeshRenderer> found = new List<MeshRenderer>();
    static Src Read(Mesh m) {
        if (srcs.TryGetValue(m, out var s)) return s; s = new Src { v = m.vertices, n = m.normals, c = m.HasVertexAttribute(VertexAttribute.Color) ? m.colors : null, t = new int[m.subMeshCount][] }; for (int i = 0; i < s.t.Length; i++) s.t[i] = m.GetTriangles(i);
        if (Shared(m)) srcs[m] = s; return s;
    }
    static bool Shared(Mesh m) => m == Models.BallMesh || G.IsPrimMesh(m);

    class Pile { public Material mat; public readonly List<(Src s, int sub, Matrix4x4 x, Color c)> parts = new List<(Src, int, Matrix4x4, Color)>(); public int idx; }
    static readonly VertexAttributeDescriptor[] Layout = { new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float16, 4) };
    struct Vert { public Vector3 p, n; public ushort r, g, b, a; } // a: glow
    static readonly List<Pile> order = new List<Pile>(); static readonly Dictionary<Material, Pile> piles = new Dictionary<Material, Pile>(); static Vert[] vb = new Vert[4096]; static int[] ib = new int[4096]; static int[] map = new int[4096];

    static void Collect(MeshRenderer r, Matrix4x4 to) {
        var f = r.GetComponent<MeshFilter>(); var m = f ? f.sharedMesh : null; if (!m) return; var s = Read(m); var x = to * r.transform.localToWorldMatrix; var mats = r.sharedMaterials;
        for (int i = 0; i < s.t.Length && i < mats.Length; i++) {
            var mat = mats[i]; if (!mat) continue; var c = Color.clear; if (G.Paint && G.Tint(mat, out c, out float glow)) { c.a = glow; mat = G.Paint; }
            if (!piles.TryGetValue(mat, out var p)) { piles[mat] = p = new Pile { mat = mat }; order.Add(p); } p.parts.Add((s, i, x, c)); p.idx += s.t[i].Length;
        }
    }
    /// One mesh, one submesh per material, in the order the materials turned up.
    static Mesh Build(string name, bool keep, out Material[] mats) {
        int V = 0, I = 0; mats = new Material[order.Count]; var subs = new SubMeshDescriptor[order.Count];
        for (int k = 0; k < order.Count; k++) {
            var p = order[k]; mats[k] = p.mat; int i0 = I, v0 = V;
            if (I + p.idx > ib.Length) Array.Resize(ref ib, Mathf.NextPowerOfTwo(I + p.idx));
            foreach (var (s, sub, x, tint) in p.parts) {
                var t = s.t[sub]; int nv = s.v.Length; if (map.Length < nv) map = new int[nv]; for (int i = 0; i < nv; i++) map[i] = -1; if (V + nv > vb.Length) Array.Resize(ref vb, Mathf.NextPowerOfTwo(V + nv));
                ushort cr = Mathf.FloatToHalf(tint.r), cg = Mathf.FloatToHalf(tint.g), cb = Mathf.FloatToHalf(tint.b), ca = Mathf.FloatToHalf(tint.a); var q = x.inverse.transpose; bool flip = x.determinant < 0; // squashed shapes need their normals the other way round
                for (int i = 0; i < t.Length; i++) { int o = t[i], at = map[o]; if (at < 0) { map[o] = at = V++; vb[at].p = x.MultiplyPoint3x4(s.v[o]); vb[at].n = q.MultiplyVector(s.n[o]).normalized; if (s.c != null) { var k2 = s.c[o]; vb[at].r = Mathf.FloatToHalf(k2.r); vb[at].g = Mathf.FloatToHalf(k2.g); vb[at].b = Mathf.FloatToHalf(k2.b); vb[at].a = Mathf.FloatToHalf(k2.a); } else { vb[at].r = cr; vb[at].g = cg; vb[at].b = cb; vb[at].a = ca; } } ib[I + (flip ? i / 3 * 3 + 2 - i % 3 : i)] = at; }
                I += t.Length;
            }
            subs[k] = new SubMeshDescriptor(i0, I - i0) { firstVertex = v0, vertexCount = V - v0, bounds = Around(v0, V) };
        }
        var m = new Mesh { name = name }; const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
        m.SetVertexBufferParams(V, Layout); m.SetVertexBufferData(vb, 0, 0, V, 0, Quiet);
        if (V < 65536) { var sh = new ushort[I]; for (int i = 0; i < I; i++) sh[i] = (ushort)ib[i]; m.SetIndexBufferParams(I, IndexFormat.UInt16); m.SetIndexBufferData(sh, 0, 0, I, Quiet); } else { m.SetIndexBufferParams(I, IndexFormat.UInt32); m.SetIndexBufferData(ib, 0, 0, I, Quiet); }
        m.SetSubMeshes(subs, Quiet); m.bounds = Around(0, V); m.UploadMeshData(!keep); order.Clear(); piles.Clear(); if (vb.Length > 65536) { vb = new Vert[4096]; ib = new int[4096]; map = new int[4096]; } return m; // the copy in main memory is only for kits, which can be welded into other things
    }
    static Bounds Around(int a, int b) { if (b <= a) return default; Vector3 lo = vb[a].p, hi = lo; for (int i = a + 1; i < b; i++) { lo = Vector3.Min(lo, vb[i].p); hi = Vector3.Max(hi, vb[i].p); } var c = new Bounds(); c.SetMinMax(lo, hi); return c; }

    /// Take away what was drawn there before, and the objects that were only there to be drawn.
    static void Strip(List<MeshRenderer> l, Transform keep) {
        foreach (var r in l) { var f = r.GetComponent<MeshFilter>(); var m = f.sharedMesh; var o = r.transform; UnityEngine.Object.DestroyImmediate(r); UnityEngine.Object.DestroyImmediate(f); if (m && OneOff.Contains(m.name)) UnityEngine.Object.DestroyImmediate(m); Prune(o, keep); }
        l.Clear();
    }
    static readonly List<Component> comps = new List<Component>();
    static void Prune(Transform o, Transform keep) { while (o && o != keep && o.childCount == 0) { o.GetComponents(comps); if (comps.Count > 1) return; var up = o.parent; UnityEngine.Object.DestroyImmediate(o.gameObject); o = up; } }
    static bool Moves(Transform t, Transform root) { for (; t && t != root; t = t.parent) if (t.TryGetComponent<Own>(out _)) return true; return false; }
    static MeshRenderer Put(Transform parent, string name, Mesh m, Material[] mats) { var o = Models.Root(name, parent); o.layer = parent.gameObject.layer; o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; return r; }

    /// Weld all that's under root and never moves again. Anything with an Own marker above it is left alone.
    public static void Weld(Transform root) {
        root.GetComponentsInChildren(false, found); found.RemoveAll(r => !r.enabled || !r.TryGetComponent<MeshFilter>(out _) || Moves(r.transform, root)); if (found.Count == 0) return;
        foreach (var r in found) Collect(r, root.worldToLocalMatrix); var m = Build("Weld", false, out var mats); Strip(found, root); Put(root, "Welded", m, mats); Bin(root).Add(m);
    }
    public static List<Mesh> Bin(Transform t) { if (!t.TryGetComponent<MeshBin>(out var b)) b = t.gameObject.AddComponent<MeshBin>(); return b.meshes ??= new List<Mesh>(); }

    static readonly Dictionary<string, (Mesh m, Material[] mats)> kits = new Dictionary<string, (Mesh, Material[])>();
    /// The finished look of a model that was made before, or false if it has to be built this once.
    public static bool Raw; // build from loose parts, for photos that are framed by them
    public static bool Have(string key, Transform t) { if (Raw || !kits.TryGetValue(key, out var k) || !k.m) return false; Put(t, "Look", k.m, k.mats); return true; }
    public static void Kit(string key, Transform t) {
        if (Raw) return; t.GetComponentsInChildren(true, found); foreach (var r in found) Collect(r, t.worldToLocalMatrix); var m = Build(key, true, out var mats); Strip(found, t); kits[key] = (m, mats); Put(t, "Look", m, mats);
    }

    /// One mesh for a pivot and what hangs on it, apart from the pivots in not, which move by themselves.
    public static void Joint(Transform t, Transform owner, params Transform[] not) {
        t.GetComponentsInChildren(true, found); found.RemoveAll(r => { for (var o = r.transform; o && o != t; o = o.parent) if (Array.IndexOf(not, o) >= 0) return true; return false; }); if (found.Count == 0) return;
        foreach (var r in found) Collect(r, t.worldToLocalMatrix); var m = Build("Joint", false, out var mats); Strip(found, t); Put(t, "Look", m, mats); Bin(owner).Add(m);
    }

    static readonly Dictionary<(Mesh, Material), Mesh> singles = new Dictionary<(Mesh, Material), Mesh>();
    /// A lone part that moves by itself (a pupil): same look, but it can be drawn together with all the others like it.
    public static void Single(Transform t) {
        if (!G.Paint) return; var r = t.GetComponent<MeshRenderer>(); var f = t.GetComponent<MeshFilter>(); if (!r || !f || !G.Tint(r.sharedMaterial, out _, out _)) return; var k = (f.sharedMesh, r.sharedMaterial);
        if (!singles.TryGetValue(k, out var m) || !m) { Collect(r, t.worldToLocalMatrix); singles[k] = m = Build("Single", false, out _); } f.sharedMesh = m; r.sharedMaterial = G.Paint;
    }
}
/// Moves, or goes away, by itself: never welded into the scenery.
public class Own : MonoBehaviour { }
