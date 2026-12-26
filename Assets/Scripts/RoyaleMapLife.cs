// The battle royale map, alive: one script turns, swings, waves and flaps everything, and lets go of whatever is far away.
// The locals are sheep like the players, but in natural wool and medieval rags. Looks only: you can't bump into them, and they won't take sides.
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

    // ---------- the locals ----------
    static readonly Color Cream = C(.95f, .91f, .82f), Ash = C(.72f, .7f, .73f), Bran = C(.66f, .5f, .38f), Coal = C(.34f, .3f, .34f);
    static Transform idle; class Cast { public Transform wob, head, armL, armR, legL, legR; public float seed; }
    static void Aim(Transform arm, float x, float y, float z) => arm.localRotation = Quaternion.FromToRotation(Vector3.down, V(x, y, z)); // which way a hoof points, seen from the sheep
    /// look: "Hat=Viking,Top=Bathrobe:3" from the wardrobe. dress adds what the wardrobe doesn't have. moves: which parts act really moves: l and r arms, h head. The body always can. The rest is frozen as act(0.3) leaves it, and drawn in one go
    static Transform Local(Vector3 p, float yaw, Color wool, string look, Action<Cast> dress, Action<Cast, float> act, string moves = "") {
        var up = g; bool was = ghost; ghost = true; var o = Models.Root("Local", g).transform; o.gameObject.AddComponent<Own>(); o.localPosition = p; o.localEulerAngles = V(0, yaw, 0); Transform Pivot(Transform a, string n, Vector3 at) { var t = Models.Root(n, a).transform; t.localPosition = at; return t; }
        var c = new Cast { wob = Pivot(o, "Body", default), seed = F(0, 20) }; var w = c.wob; Color d = Color.Lerp(wool, Color.black, .5f), pale = Color.Lerp(wool, Color.white, .5f), face = Color.Lerp(wool, C(.3f, .24f, .26f), .25f);
        c.head = Pivot(w, "Head", V(0, 1.46f, 0)); c.armL = Pivot(w, "AL", V(-.36f, 1.02f, 0)); c.armR = Pivot(w, "AR", V(.36f, 1.02f, 0)); c.legL = Pivot(w, "L", V(-.17f, .35f, 0)); c.legR = Pivot(w, "R", V(.17f, .35f, 0));
        Models.Ball(w, V(0, .8f, 0), V(.8f, 1.15f, .72f), wool); Models.Ball(w, V(0, .7f, .12f), V(.58f, .75f, .55f), pale); foreach (var l in new[] { c.legL, c.legR }) { g = l; Drum(V(0, -.28f, 0), .15f, .3f, d, false, 1, 6); Models.Ball(l, V(0, -.28f, .07f), V(.23f, .14f, .38f), d); } foreach (var l in new[] { c.armL, c.armR }) { Models.Ball(l, V(0, -.24f, 0), V(.17f, .6f, .17f), wool); Models.Ball(l, V(0, -.52f, 0), Vector3.one * .2f, d); }
        Models.Ball(c.head, Vector3.zero, V(.7f, .68f, .66f), face, false, V(0, 0, 6)); Models.Ball(c.head, V(0, .25f, -.08f), V(.55f, .34f, .5f), pale); foreach (int s in new[] { -1, 1 }) Models.Ball(c.head, V(s * .4f, .04f, -.04f), V(.34f, .13f, .2f), d, false, V(0, 0, -s * 22)); Models.Eyes(c.head, V(0, .07f, .24f), .16f, .34f, .25f); G.Prim(PrimitiveType.Cube, c.head, V(.03f, -.16f, .29f), V(.18f, .05f, .06f), Color.black, false, V(0, 0, 10));
        if (look != null) { var hat = Pivot(c.head, "Hat", V(.05f, .3f, -.02f)); hat.localEulerAngles = V(-6, 0, -14); foreach (var bit in look.Split(',')) { var a = bit.Split('=', ':'); int slot = (int)(Slot)Enum.Parse(typeof(Slot), a[0]); var k = new Dress { wob = w, head = c.head, hat = hat, armL = c.armL, armR = c.armR, legL = c.legL, legR = c.legR, col = a.Length > 2 ? int.Parse(a[2]) : 0 }; var item = Array.Find(Skin.Wear[slot], x => x.name == a[1]); if (item == null) Debug.LogError("TEST FAIL no such garment " + a[1]); else item.build(k); } }
        g = w; dress?.Invoke(c); act?.Invoke(c, .3f); var free = new List<Transform>(); if (moves.Contains("l")) free.Add(c.armL); if (moves.Contains("r")) free.Add(c.armR); if (moves.Contains("h")) free.Add(c.head);
        foreach (var t in free) Batch.Joint(t, o); Batch.Joint(w, o, free.ToArray()); foreach (var t in free) foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        if (!idle) { idle = Models.Root("Idle", root).transform; } Transform Or(Transform t) => t ? t : idle; c.head = Or(c.head); c.armL = Or(c.armL); c.armR = Or(c.armR); c.legL = Or(c.legL); c.legR = Or(c.legR); // frozen parts are gone now. Whatever still wants to move one moves this instead
        g = up; ghost = was; var cast = c; life.Add(o, act == null ? null : (Action<float>)(x => act(cast, x + cast.seed)), 60, 70); return o;
    }
    static void Held(Transform by, Action build) { var up = g; g = by; build(); g = up; }
    static void Robe(Cast c, Color a, Color b, bool hood = false) { Held(c.wob, () => { Drum(V(0, .1f, 0), 1.08f, 1.08f, a, false, .72f, 9); Drum(V(0, .52f, 0), .99f, .09f, b, false, .97f, 9); if (hood) Ball(V(0, 1.2f, -.12f), V(.8f, .32f, .74f), a); }); foreach (var l in new[] { c.armL, c.armR }) Held(l, () => Drum(V(0, -.44f, 0), .3f, .46f, a, false, .7f, 6)); if (hood) Held(c.head, () => { Ball(V(0, .1f, -.12f), V(.86f, .84f, .74f), a); }); }
    static void Tabard(Cast c, Color a, Color b) => Held(c.wob, () => { foreach (int s in new[] { -1, 1 }) { Bit(V(0, .34f, s * .4f), V(.56f, .82f, .06f), a, V(-s * 4, 0, 0)); Bit(V(s * .14f, .34f, .44f), V(.28f, .4f, .03f), s < 0 ? b : a); Bit(V(-s * .14f, .74f, .44f), V(.28f, .4f, .03f), s < 0 ? b : a); } Drum(V(0, .56f, 0), .92f, .1f, WoodD, false, 1, 8); });
    static void Kettle(Cast c, Color a) => Held(c.head, () => { Drum(V(0, .14f, -.02f), .98f, .06f, a, false, .9f, 9, V(-5, 0, 4)); Drum(V(0, .18f, -.02f), .72f, .3f, a, false, .45f, 9, V(-5, 0, 4)); });
    static void Straw(Cast c) => Held(c.head, () => { Drum(V(0, .2f, -.02f), 1.15f, .06f, Hay, false, .8f, 9, V(-6, 0, 5)); Drum(V(.01f, .24f, -.03f), .6f, .26f, Hay, false, .75f, 9, V(-6, 0, 5)); Drum(V(.01f, .25f, -.03f), .63f, .07f, Red, false, 1, 9, V(-6, 0, 5)); });
    static void Spear(Cast c, bool right = true) => Held(right ? c.armR : c.armL, () => { Log(V(0, -.52f, -.95f), V(0, -.52f, 1.3f), .06f, Wood); Log(V(0, -.52f, 1.3f), V(0, -.52f, 1.65f), .15f, Steel, false, 0); });
    static readonly Action<Cast, float> Breathe = (c, t) => { c.wob.localScale = V(1, 1 + .018f * Mathf.Sin(t * 2.2f), 1); };
}
