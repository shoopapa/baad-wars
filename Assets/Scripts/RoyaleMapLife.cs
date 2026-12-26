// The battle royale map, alive: one script turns, swings, waves and flaps everything, and lets go of whatever is far away.
// No sheep in here, on purpose: whatever looks like somebody in a battle royale has to be somebody.
using System; using System.Collections.Generic;
using UnityEngine; using UnityEngine.Rendering;

public class RoyaleLife : MonoBehaviour {
    class Mover { public Transform t; public Vector3 at; public float still, hide; public Action<float> act; public Renderer[] looks; public bool seen = true, awake = true; }
    readonly List<Mover> all = new List<Mover>(); Transform cam; float nextLook; Mesh flag, pennant; readonly List<Vector3> fv = new List<Vector3>(), fn = new List<Vector3>(); const int K = 8;
    /// act(time) every frame while the camera is within still metres, nothing after that, and not drawn at all past hide metres
    public void Add(Transform t, Action<float> act, float still, float hide) => all.Add(new Mover { t = t, act = act, still = still, hide = hide });
    public void Ready() { foreach (var m in all) { m.at = m.t.position; m.looks = m.t.GetComponentsInChildren<Renderer>(true); if (m.act == null && m.looks.Length > 0) m.at = m.looks[0].bounds.center; /* chunks all have their pivot in the middle of the map */ m.act?.Invoke(0); } }
    void LateUpdate() {
        float now = Time.time; bool look = now >= nextLook || now < nextLook - 1; if (look) { nextLook = now + .2f; var c = Camera.main; cam = c ? c.transform : null; } if (!cam) return; var eye = cam.position;
        for (int i = 0; i < all.Count; i++) {
            var m = all[i]; if (look) { float d = (m.at - eye).sqrMagnitude; m.awake = d < m.still * m.still; bool s = d < m.hide * m.hide; if (s != m.seen) { m.seen = s; foreach (var r in m.looks) r.enabled = s; } }
            if (m.awake && m.act != null) m.act(now);
        }
        if (flag) { Wave(flag, now, false); Wave(pennant, now, true); }
    }
    // Every flag on the map is the same piece of cloth, so it only has to flutter once
    public Mesh Cloth(bool pointed) {
        if (!flag) { flag = Sheet("Flag"); pennant = Sheet("Pennant"); var b = Batch.Bin(transform); b.Add(flag); b.Add(pennant); Wave(flag, 0, false); Wave(pennant, 0, true); } return pointed ? pennant : flag;
    }
    static Mesh Sheet(string n) {
        var m = new Mesh { name = n }; m.MarkDynamic(); m.SetVertices(new Vector3[(K + 1) * 4]); var t = new List<int>(); int R = (K + 1) * 2;
        for (int i = 0; i < K; i++) { int a = i * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3, R + a, R + a + 2, R + a + 1, R + a + 2, R + a + 3, R + a + 1 }); } m.SetTriangles(t, 0); return m;
    }
    void Wave(Mesh m, float t, bool pointed) {
        fv.Clear(); fn.Clear(); for (int side = 0; side < 2; side++) for (int i = 0; i <= K; i++) {
            float u = i / (float)K, a = u * 6.5f - t * 5.5f, z = Mathf.Sin(a) * .11f * u + Mathf.Sin(a * .53f + 1) * .07f * u, h = pointed ? .5f * (1 - u) + .01f : .5f, dip = -u * u * .12f, tail = !pointed && i == K ? .16f : 0; // flags end in a swallowtail
            var n = new Vector3(-(Mathf.Cos(a) * .7f * u), .15f, 1).normalized * (side == 0 ? 1 : -1); fv.Add(new Vector3(u, -h + dip, z)); fv.Add(new Vector3(u - tail, pointed ? h + dip : h + dip, z)); fn.Add(n); fn.Add(n);
        }
        m.SetVertices(fv); m.SetNormals(fn); m.bounds = new Bounds(new Vector3(.5f, 0, 0), new Vector3(1.2f, 1.6f, .8f));
    }
}

public static partial class RoyaleMap {
    /// Something that moves: its pivot sits at p, and what build makes is placed from there. act gets the time.
    static Transform Mover(Vector3 p, Vector3 e, Action build, Action<Transform, float> act, float still = 90, float hide = 170, bool shadow = true) {
        bool was = ghost; ghost = true; var t = In(p, e, build); ghost = was; t.gameObject.AddComponent<Own>(); Batch.Weld(t); if (!shadow) foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        life.Add(t, act == null ? null : (Action<float>)(x => act(t, x)), still, hide); return t;
    }
    /// A flag on a pole's side, blowing in the same wind as all the others
    static void Flag(Vector3 p, float len, float high, Color c, bool pointed = false, float glow = .08f) {
        var o = Models.Root("Flag", g); o.AddComponent<Own>(); o.transform.localPosition = p; float off = info.chests.Count % 5 * 3 + F(-5, 5), wind = 62 + off; o.transform.rotation = Quaternion.Euler(0, wind, 0); o.transform.localScale = V(len, high, len); o.AddComponent<MeshFilter>().sharedMesh = life.Cloth(pointed); o.AddComponent<MeshRenderer>().sharedMaterial = G.Mat(c, glow); o.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        var t = o.transform; life.Add(t, x => t.rotation = Quaternion.Euler(0, wind + Mathf.Sin(x * .7f + off) * 9, Mathf.Sin(x * 1.3f + off) * 3), 90, 190);
    }
    static void Pole(Vector3 p, float h, Color c, Color cloth, bool pointed = true, float len = 1.8f, float high = .8f) { Drum(p, .14f, h, c); Ball(p + V(0, h, 0), V(.26f, .26f, .26f), Gold); Flag(p + V(0, h - high * .65f, 0), len, high, cloth, pointed); }
    /// Three puffs, over and over
    static void Smoke(Vector3 p, float size = 1, float speed = .16f) {
        if (!mist) mist = G.FadeMat(new Color(.95f, .95f, 1, .5f)); float off = F(0, 1); for (int i = 0; i < 3; i++) { int k = i; var t = Mover(p, default, () => Ball(Vector3.zero, Vector3.one, White), (o, x) => { float u = Mathf.Repeat(x * speed + off + k / 3f, 1); o.localPosition = p + V(u * u * 1.8f, u * 4.2f, u * .6f) * size; o.localScale = Vector3.one * (Mathf.Sin(Mathf.Pow(u, .6f) * Mathf.PI) * 1.1f * size + .01f); }, 100, 130, false); foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mist; }
    }
    static void Flame(Vector3 p, float s) { float off = F(0, 9); Mover(p, default, () => { Drum(V(0, 0, 0), .55f, .95f, Fire, false, 0, 5, default, .45f); Drum(V(.12f, 0, .08f), .32f, .6f, Glow, false, 0, 5, default, .6f); Drum(V(-.17f, 0, -.05f), .3f, .55f, C(1f, .4f, .1f), false, 0, 5, default, .8f); }, (t, x) => { t.localScale = V(1 + .1f * Mathf.Sin(x * 11 + off), 1 + .22f * Mathf.Sin(x * 9 + off) + .1f * Mathf.Sin(x * 23), 1) * s; t.localEulerAngles = V(4 * Mathf.Sin(x * 6 + off), x * 40, 4 * Mathf.Sin(x * 5)); }, 60, 110, false); }
}
