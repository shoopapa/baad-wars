using System.Collections.Generic;
using UnityEngine;

public static class Models {
    static Mesh ballMesh;
    static readonly Color White = new Color(.97f, .96f, .92f), Black = new Color(.08f, .07f, .09f), Grey = new Color(.45f, .47f, .52f),
        Dark = new Color(.2f, .2f, .24f), Wood = new Color(.6f, .38f, .2f), Skin = new Color(.27f, .23f, .25f), Pink = new Color(1f, .5f, .6f),
        Banana = new Color(1f, .88f, .2f), Orange = new Color(1f, .5f, .12f), Teal = new Color(.1f, .8f, .75f);

    /// Shared faceted 6x5 sphere, radius .5
    public static Mesh BallMesh { get {
        if (ballMesh) return ballMesh;
        const int S = 6, R = 5; var v = new List<Vector3>(); var t = new List<int>();
        Vector3 P(int s, int r) { float a = s * Mathf.PI * 2 / S, b = r * Mathf.PI / R; return new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)) * .5f; }
        void Tri(Vector3 a, Vector3 b, Vector3 c) {
            var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-8f) return;
            if (Vector3.Dot(n, a + b + c) < 0) { var q = b; b = c; c = q; }
            int i = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }
        for (int r = 0; r < R; r++) for (int s = 0; s < S; s++) { Tri(P(s, r), P(s + 1, r), P(s, r + 1)); Tri(P(s + 1, r), P(s + 1, r + 1), P(s, r + 1)); }
        ballMesh = new Mesh { name = "LowPolyBall" }; ballMesh.SetVertices(v); ballMesh.SetTriangles(t, 0); ballMesh.RecalculateNormals(); ballMesh.RecalculateBounds();
        return ballMesh;
    } }

    public static GameObject Ball(Transform p, Vector3 pos, Vector3 scale, Color c, bool collider = false, Vector3 euler = default, float emit = 0) {
        var o = G.Prim(PrimitiveType.Sphere, p, pos, scale, c, collider, euler, emit); o.GetComponent<MeshFilter>().sharedMesh = BallMesh; return o;
    }
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static GameObject Cube(Transform p, Vector3 pos, Vector3 s, Color c, Vector3 e = default, bool col = false) => G.Prim(PrimitiveType.Cube, p, pos, s, c, col, e);
    /// Cylinder given diameter and real length. Lies along +Z when alongZ.
    static GameObject Tube(Transform p, Vector3 pos, float dia, float len, Color c, bool alongZ = true, bool col = false) =>
        G.Prim(PrimitiveType.Cylinder, p, pos, V(dia, len * .5f, dia), c, col, alongZ ? V(90, 0, 0) : Vector3.zero);
    static Vector2 V2(float z, float r) => new Vector2(z, r);
    /// Flat-shaded 8-sided solid of revolution along +Z. Each point is (z, radius); both ends are capped.
    static GameObject Lathe(Transform p, Color c, params Vector2[] prof) {
        const int N = 8; var v = new System.Collections.Generic.List<Vector3>(); 
        Vector3 At(Vector2 q, int k) { float a = k * Mathf.PI * 2 / N; return new Vector3(Mathf.Cos(a) * q.y, Mathf.Sin(a) * q.y, q.x); }
        Vector2 first = prof[0], last = prof[prof.Length - 1];
        for (int k = 0; k < N; k++) {
            for (int i = 0; i + 1 < prof.Length; i++) { Vector3 a = At(prof[i], k), b = At(prof[i], k + 1), d = At(prof[i + 1], k), e = At(prof[i + 1], k + 1); v.AddRange(new[] { a, b, e, a, e, d }); }
            v.AddRange(new[] { new Vector3(0, 0, first.x), At(first, k + 1), At(first, k), new Vector3(0, 0, last.x), At(last, k), At(last, k + 1) });
        }
        var tri = new int[v.Count]; for (int i = 0; i < tri.Length; i++) tri[i] = i;
        var m = new Mesh(); m.SetVertices(v); m.triangles = tri; m.RecalculateNormals(); m.RecalculateBounds();
        var o = Root("Lathe", p); o.AddComponent<MeshFilter>().mesh = m; o.AddComponent<MeshRenderer>().sharedMaterial = G.Mat(c); return o;
    }
    // The throwing pearl: a little sphere of cubes in four shades, dark shell with bright glints
    static readonly Color[] PearlCol = { new Color(.02f, .15f, .2f), new Color(.04f, .32f, .4f), new Color(.1f, .55f, .62f), new Color(.6f, .98f, .95f) }; static Mesh[] pearl;
    static Mesh PearlMesh(int shade) {
        if (pearl != null && pearl[0]) return pearl[shade];
        const float U = .03f; var vs = new List<Vector3>[4]; for (int k = 0; k < 4; k++) vs[k] = new List<Vector3>();
        bool In(int x, int y, int z) => new Vector3(x + .5f, y + .5f, z + .5f).magnitude <= 4.05f;
        var glints = new[] { V(-.35f, .62f, -.7f).normalized, V(.9f, .4f, .1f).normalized, V(-.3f, -.45f, .85f).normalized };
        var dirs = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        for (int x = -4; x < 4; x++) for (int y = -4; y < 4; y++) for (int z = -4; z < 4; z++) {
            if (!In(x, y, z)) continue; var c = V(x + .5f, y + .5f, z + .5f); float near = -1; foreach (var g in glints) near = Mathf.Max(near, Vector3.Dot(g, c.normalized));
            int hash = Mathf.Abs(x * 73 + y * 151 + z * 283) % 7, k = near > .955f ? 3 : near > .84f ? 2 : near > .55f ? 1 : hash < 2 ? 1 : 0;
            foreach (var d in dirs) {
                if (In(x + (int)d.x, y + (int)d.y, z + (int)d.z)) continue;
                Vector3 a = Mathf.Abs(d.y) > .5f ? Vector3.right : Vector3.up, b = Vector3.Cross(d, a), m = c + d * .5f; // quad facing d
                Vector3 p0 = (m - a * .5f - b * .5f) * U, p1 = (m + a * .5f - b * .5f) * U, p2 = (m + a * .5f + b * .5f) * U, p3 = (m - a * .5f + b * .5f) * U; vs[k].AddRange(new[] { p0, p1, p2, p0, p2, p3 });
            }
        }
        pearl = new Mesh[4];
        for (int k = 0; k < 4; k++) { var tri = new int[vs[k].Count]; for (int i = 0; i < tri.Length; i++) tri[i] = i; var m = pearl[k] = new Mesh { name = "Pearl" + k }; m.SetVertices(vs[k]); m.triangles = tri; m.RecalculateNormals(); m.RecalculateBounds(); }
        return pearl[shade];
    }
    public static GameObject Root(string n, Transform parent) { var o = new GameObject(n); o.transform.SetParent(parent, false); return o; }

    /// Mismatched googly eyes facing +Z. Returns the two pupils.
    public static Transform[] Eyes(Transform p, Vector3 mid, float gap, float left, float right, float cross = 0) {
        var r = new Transform[2];
        for (int i = 0; i < 2; i++) {
            float s = i == 0 ? left : right, side = i == 0 ? -1 : 1;
            var c = mid + V(side * gap, (s - left) * .3f, 0);
            Ball(p, c, Vector3.one * s, White, false, V(0, 20 * side, 12));
            r[i] = Ball(p, c + V(-side * cross * s, 0, s * .4f), Vector3.one * s * .45f, Black).transform;
        }
        return r;
    }

    public static GameObject Weapon(Item item, Transform parent, int tier = 1) {
        var g = Root("W_" + item, parent); var t = g.transform;
        switch (item) {
            case Item.Bat: { // baseball bats, cocked up so you can see them. Tier 1 wood, 2 nails, 3 metal, 4 gold
                var b = Root("Bat", t).transform; b.localEulerAngles = V(-52, -14, 0);
                Color ash = tier == 3 ? new Color(.72f, .76f, .82f) : tier >= 4 ? new Color(1f, .78f, .15f) : new Color(.87f, .62f, .33f), stripe = tier == 3 ? new Color(.2f, .45f, .95f) : tier >= 4 ? White : new Color(.85f, .2f, .18f);
                float w = tier >= 4 ? 1.25f : 1;
                Lathe(b, tier >= 3 ? ash : Wood, V2(-.13f, .03f), V2(-.12f, .05f), V2(-.09f, .05f), V2(-.08f, .028f)); // knob
                Lathe(b, tier >= 4 ? new Color(.6f, .12f, .15f) : Dark, V2(-.08f, .029f), V2(.2f, .031f));             // grip tape
                Lathe(b, ash, V2(.2f, .025f), V2(.38f, .033f), V2(.6f, .058f * w), V2(.72f, .066f * w));               // taper
                Lathe(b, stripe, V2(.72f, .068f * w), V2(.77f, .069f * w));
                Lathe(b, ash, V2(.77f, .067f * w), V2(1.02f, .068f * w), V2(1.07f, .055f * w), V2(1.09f, .025f));      // barrel
                if (tier == 2) for (int n = 0; n < 11; n++) { float a = n * 137.5f; var nail = Lathe(b, Grey, V2(0, .009f), V2(.075f, .009f), V2(.076f, .02f), V2(.088f, .02f)).transform; nail.localPosition = Quaternion.Euler(0, 0, a) * V(.05f, 0, 0) + V(0, 0, .56f + n * .047f); nail.localRotation = Quaternion.LookRotation(Quaternion.Euler(0, 0, a) * Vector3.right + V(0, 0, (n % 3 - 1) * .3f)); }
                if (tier >= 4) { var face = Root("Face", b).transform; face.SetLocalPositionAndRotation(V(0, .07f, .93f), Quaternion.Euler(-90, 0, 0)); Eyes(face, Vector3.zero, .05f, .085f, .065f); foreach (int k in new[] { -1, 1 }) Lathe(b, White, V2(0, .03f), V2(.1f, .018f), V2(.15f, .004f)).transform.SetLocalPositionAndRotation(V(k * .07f, 0, 1f), Quaternion.Euler(0, k * 65, 0)); }
                break; }
            case Item.Pistol:
                Cube(t, V(0, -.03f, 0), V(.07f, .16f, .08f), Banana, V(18, 0, 0));
                Tube(t, V(0, .06f, .1f), .085f, .2f, Banana).transform.localEulerAngles = V(80, 0, 0);
                Tube(t, V(0, .1f, .26f), .075f, .18f, Banana).transform.localEulerAngles = V(65, 0, 0);
                Ball(t, V(0, .15f, .35f), Vector3.one * .06f, Wood); Ball(t, V(.05f, .08f, .12f), Vector3.one * .05f, Wood); break;
            case Item.Smg:
                Cube(t, V(0, .06f, .12f), V(.11f, .14f, .4f), Pink); Cube(t, V(0, -.06f, 0), V(.07f, .16f, .08f), Dark, V(15, 0, 0));
                Cube(t, V(0, -.13f, .2f), V(.06f, .32f, .08f), Teal, V(-14, 0, 6)); Tube(t, V(0, .07f, .4f), .05f, .2f, Dark);
                Ball(t, V(0, .15f, .02f), Vector3.one * .08f, Banana); break;
            case Item.Shotgun:
                Tube(t, V(-.05f, .07f, .42f), .09f, .6f, Dark); Tube(t, V(.05f, .08f, .4f), .1f, .56f, Grey);
                Cube(t, V(0, .02f, .3f), V(.15f, .09f, .22f), Wood, V(0, 0, 7)); Cube(t, V(0, -.03f, -.1f), V(.09f, .15f, .36f), Wood, V(-14, 0, 0));
                Ball(t, V(-.05f, .07f, .73f), V(.15f, .15f, .06f), Orange); Ball(t, V(.05f, .08f, .7f), V(.15f, .15f, .06f), Orange); break;
            case Item.Rifle:
                Cube(t, V(0, .05f, .16f), V(.1f, .15f, .5f), new Color(.35f, .55f, .3f)); Cube(t, V(0, -.07f, 0), V(.07f, .18f, .08f), Dark, V(18, 0, 0));
                Tube(t, V(0, .07f, .6f), .05f, .42f, Dark); Ball(t, V(0, -.12f, .22f), V(.1f, .3f, .14f), Banana, false, V(-25, 0, 0));
                Cube(t, V(0, .02f, -.2f), V(.08f, .17f, .26f), Wood, V(6, 0, 0)); Cube(t, V(0, .16f, .34f), V(.02f, .09f, .03f), Orange); break;
            case Item.Sniper:
                Cube(t, V(0, .04f, .1f), V(.1f, .13f, .5f), new Color(.45f, .3f, .7f)); Cube(t, V(0, -.07f, 0), V(.07f, .17f, .08f), Dark, V(18, 0, 0));
                Cube(t, V(0, 0, -.25f), V(.08f, .2f, .3f), Wood); Tube(t, V(0, .06f, 1.15f), .045f, 1.7f, Dark);
                Ball(t, V(0, .06f, 2f), Vector3.one * .11f, Orange); Tube(t, V(0, .19f, .12f), .13f, .34f, Dark); Ball(t, V(0, .19f, .3f), V(.13f, .13f, .05f), Teal);
                Cube(t, V(0, .15f, 1.3f), V(.015f, .14f, .16f), Pink); break; // tiny flag, for morale
            case Item.Wool:
                Cube(t, V(0, .05f, .12f), Vector3.one * .24f, White, V(8, 20, 5));
                for (int i = 0; i < 6; i++) Ball(t, V(0, .05f, .12f) + new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }[i] * .11f, Vector3.one * .19f, White);
                if (tier > 1) { var f = Frame(t, tier - 1).transform; f.localPosition = V(0, .05f, .12f); f.localEulerAngles = V(8, 20, 5); f.localScale = Vector3.one * .185f; } break;
            case Item.Frag:
                Ball(t, V(0, .02f, .05f), V(.2f, .25f, .2f), new Color(.3f, .5f, .2f)); Tube(t, V(0, .16f, .05f), .07f, .08f, Grey, false);
                Cube(t, V(.07f, .13f, .05f), V(.03f, .16f, .05f), Grey, V(0, 0, 25)); Eyes(t, V(0, .05f, .14f), .045f, .08f, .06f, .1f); break;
            case Item.Smoke:
                Tube(t, V(0, .03f, .05f), .14f, .26f, Grey, false); Tube(t, V(0, .05f, .05f), .15f, .07f, Pink, false);
                Ball(t, V(0, .2f, .05f), V(.15f, .1f, .13f), White); Ball(t, V(.05f, .26f, .04f), Vector3.one * .09f, White); break;
            case Item.Pearl:
                for (int k = 0; k < 4; k++) { var o = Root("Pearl", t); o.transform.localPosition = V(0, .05f, .08f); o.transform.localEulerAngles = V(0, 20, 8); o.AddComponent<MeshFilter>().sharedMesh = PearlMesh(k); o.AddComponent<MeshRenderer>().sharedMaterial = G.Mat(PearlCol[k], k == 3 ? .55f : .3f); }
                break;
            case Item.SheepBomb: {
                var s = Sheep(t); Object.DestroyImmediate(s.GetComponent<Collider>()); s.transform.localScale = Vector3.one * .38f; s.transform.localPosition = V(0, -.1f, .08f);
                Tube(t, V(0, .28f, .02f), .025f, .14f, Wood, false); Ball(t, V(.01f, .36f, .02f), Vector3.one * .07f, Orange, false, default, 1.5f); break; }
            case Item.Grapple:
                Tube(t, V(0, .04f, .15f), .13f, .36f, Orange); Cube(t, V(0, -.07f, 0), V(.07f, .17f, .08f), Dark, V(15, 0, 0)); Ball(t, V(.09f, .04f, .08f), V(.08f, .2f, .2f), Wood);
                for (int i = 0; i < 3; i++) { var a = Quaternion.Euler(0, 0, i * 120 + 10) * Vector3.up; Cube(t, V(0, .04f, .42f) + a * .07f, V(.03f, .03f, .17f), Grey, Quaternion.LookRotation(a * .8f + Vector3.forward).eulerAngles); }
                break;
        }
        return g;
    }

    static readonly Vector4[] fluff = { // x y z size
        new Vector4(0, .58f, 0, .74f), new Vector4(.16f, .62f, -.26f, .52f), new Vector4(-.17f, .6f, -.24f, .56f), new Vector4(.18f, .64f, .2f, .5f),
        new Vector4(-.18f, .58f, .2f, .52f), new Vector4(.02f, .8f, .02f, .46f), new Vector4(0, .52f, -.36f, .4f) };
    static void SheepHead(Transform t, float s) {
        Ball(t, Vector3.zero, V(.3f, .34f, .4f) * s, Skin, false, V(18, 0, 7)); Ball(t, V(0, .16f, -.05f) * s, V(.3f, .2f, .28f) * s, White);
        Ball(t, V(.21f, .03f, -.06f) * s, V(.24f, .08f, .13f) * s, Skin, false, V(0, 0, -25)); Ball(t, V(-.21f, .06f, -.06f) * s, V(.24f, .08f, .13f) * s, Skin, false, V(0, 0, -12));
        Eyes(t, V(0, .08f, .13f) * s, .085f * s, .17f * s, .13f * s, .22f);
        Cube(t, V(.04f, -.15f, .17f) * s, V(.08f, .14f, .03f) * s, Pink, V(-20, 0, 12));
    }
    public static GameObject Sheep(Transform parent) {
        var g = Root("Sheep", parent); var t = g.transform;
        foreach (var f in fluff) Ball(t, V(f.x, f.y, f.z), V(1, .92f, 1) * f.w, White, false, V(f.x * 200, f.z * 300, 10));
        for (int i = 0; i < 4; i++) Tube(t, V(i % 2 == 0 ? .17f : -.17f, .15f, i < 2 ? .22f : -.24f), .1f, .3f, Skin, false);
        var h = Root("Face", t); h.transform.localPosition = V(0, .72f, .44f); SheepHead(h.transform, 1);
        var b = g.AddComponent<BoxCollider>(); b.center = V(0, .5f, .04f); b.size = V(.7f, 1f, 1.1f); return g;
    }

    public static GameObject Bed(int team, Transform parent) {
        var g = Root("Bed", parent); var t = g.transform; var c = G.TeamColors[team]; g.AddComponent<BedTag>().team = team;
        Cube(t, V(0, .25f, 0), V(1.2f, .22f, 2.4f), Wood, default, true); Cube(t, V(0, .48f, 0), V(1.12f, .28f, 2.25f), White, default, true);
        G.Prim(PrimitiveType.Cube, t, V(0, .56f, -.32f), V(1.24f, .26f, 1.65f), c, true, default, .25f);
        Cube(t, V(0, .6f, .52f), V(1.26f, .22f, .22f), Color.Lerp(c, Color.white, .5f));
        Ball(t, V(.04f, .72f, .85f), V(.9f, .32f, .55f), White, true, V(0, 9, 4));
        Cube(t, V(0, .65f, 1.18f), V(1.3f, 1.3f, .12f), Wood, V(0, 0, 3), true); Cube(t, V(0, .4f, -1.18f), V(1.26f, .8f, .1f), Wood, V(0, 0, -3), true);
        for (int i = 0; i < 4; i++) Ball(t, V(i % 2 == 0 ? .5f : -.5f, .1f, i < 2 ? 1f : -1f), Vector3.one * .24f, Dark);
        Ball(t, V(.6f, 1.36f, 1.18f), Vector3.one * .26f, c, false, default, .5f); Ball(t, V(-.6f, 1.3f, 1.18f), Vector3.one * .2f, c, false, default, .5f);
        return g;
    }

    public static GameObject Shopkeeper(int team, Transform parent) {
        var g = Root("Shopkeeper", parent); var t = g.transform; var c = G.TeamColors[team]; g.AddComponent<ShopTag>().team = team;
        // sheep man, faces +Z over the counter
        for (int i = 0; i < 2; i++) Tube(t, V(i == 0 ? .14f : -.14f, .35f, -.25f), .12f, .7f, Skin, false);
        Ball(t, V(0, 1.15f, -.25f), V(.8f, 1.2f, .7f), White, true); Ball(t, V(.2f, 1.4f, -.3f), Vector3.one * .5f, White); Ball(t, V(-.22f, 1f, -.2f), Vector3.one * .5f, White);
        Tube(t, V(.03f, 1.75f, -.2f), .17f, .5f, Skin, false);
        var h = Root("Face", t); h.transform.localPosition = V(.05f, 2.08f, -.1f); h.transform.localEulerAngles = V(0, 0, 9); SheepHead(h.transform, 1.35f);
        Cube(t, V(0, 1.55f, .1f), V(.13f, .1f, .08f), c); Cube(t, V(.02f, 1.27f, .16f), V(.17f, .5f, .04f), c, V(-6, 0, 5));
        Ball(t, V(.48f, 1.12f, 0), V(.16f, .16f, .6f), Skin, false, V(10, -10, 0)); Ball(t, V(-.48f, 1.2f, 0), V(.16f, .16f, .6f), Skin, false, V(-25, 12, 0));
        // stall
        Cube(t, V(0, .45f, .5f), V(2f, .9f, .5f), Wood, default, true); Cube(t, V(0, .95f, .5f), V(2.2f, .1f, .7f), Color.Lerp(Wood, Color.white, .3f), V(0, 0, 2), true);
        for (int i = 0; i < 2; i++) Tube(t, V(i == 0 ? 1f : -1f, 1.3f, .72f), .09f, 2.6f, Wood, false, true);
        for (int i = 0; i < 6; i++) Cube(t, V(-.95f + i * .38f, 2.62f, .6f), V(.38f, .07f, .9f), i % 2 == 0 ? c : White, V(18, 0, 2));
        Weapon(Item.Pistol, t).transform.localPosition = V(.6f, 1.06f, .5f); Weapon(Item.Wool, t).transform.localPosition = V(-.65f, 1.1f, .4f);
        return g;
    }

    public static GameObject ResPickup(Res r, Transform parent) {
        var g = Root("Res_" + r, parent); var s = Root("Spin", g.transform); s.transform.localPosition = V(0, .3f, 0); s.AddComponent<ResSpin>();
        var t = s.transform; var c = G.ResColors[(int)r];
        if (r == Res.Iron) { Cube(t, Vector3.zero, V(.4f, .14f, .2f), c, V(0, 0, 12)); Cube(t, V(0, .1f, 0), V(.3f, .1f, .15f), c, V(0, 0, 12)); }
        else if (r == Res.Gold) { Tube(t, Vector3.zero, .38f, .08f, c); Ball(t, Vector3.zero, V(.2f, .2f, .16f), Orange); }
        else { G.Prim(PrimitiveType.Cube, t, Vector3.zero, Vector3.one * .27f, c, false, V(45, 0, 35), .5f); Ball(t, V(.12f, .15f, 0), Vector3.one * .1f, White, false, default, 1f); }
        return g;
    }

    static readonly Color[] FrameCol = { new Color(.55f, .33f, .16f), new Color(.72f, .75f, .8f), new Color(.3f, .92f, 1f) }; static Mesh frame; // wood, iron, diamond
    /// Reinforcing edges around upgraded wool, block sized. level 1-3.
    static GameObject Frame(Transform parent, int level) {
        if (!frame) {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube); var cube = tmp.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(tmp); var ci = new List<CombineInstance>(); const float H = G.CELL * .49f, B = .17f;
            for (int ax = 0; ax < 3; ax++) foreach (int u in new[] { -1, 1 }) foreach (int w in new[] { -1, 1 }) {
                Vector3 pos = Vector3.zero, size = Vector3.one * B; size[ax] = H * 2 + B * (ax == 0 ? 1.02f : ax == 1 ? 1.01f : 1f); pos[(ax + 1) % 3] = u * H; pos[(ax + 2) % 3] = w * H; ci.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(pos, Quaternion.identity, size) });
            }
            frame = new Mesh { name = "Frame" }; frame.CombineMeshes(ci.ToArray());
        }
        var o = Root("Frame", parent); o.AddComponent<MeshFilter>().sharedMesh = frame; o.AddComponent<MeshRenderer>().sharedMaterial = G.Mat(FrameCol[Mathf.Clamp(level, 1, 3) - 1], level >= 3 ? .35f : 0); return o;
    }
    /// Show a placed block at its team's Tough Wool level.
    public static void SetBlockLevel(GameObject block, int level) { var old = block.transform.Find("Frame"); if (old) Object.DestroyImmediate(old.gameObject); if (level > 0) Frame(block.transform, level); }
    public static GameObject Block(int team, Transform parent) {
        const float S = G.CELL * .98f; var g = Root("Block", parent); var t = g.transform; var c = Color.Lerp(White, G.TeamColors[team], .45f);
        Cube(t, Vector3.zero, Vector3.one * S, c); var l = Color.Lerp(c, Color.white, .25f);
        Ball(t, V(.25f, .69f, -.2f), V(.7f, .16f, .6f), l); Ball(t, V(-.69f, .2f, .2f), V(.16f, .7f, .6f), l); Ball(t, V(.69f, -.2f, .15f), V(.16f, .6f, .7f), l);
        Ball(t, V(.2f, -.15f, .69f), V(.7f, .6f, .16f), l); Ball(t, V(-.2f, .2f, -.69f), V(.6f, .7f, .16f), l);
        g.AddComponent<BoxCollider>().size = Vector3.one * S; return g;
    }
}

public class ResSpin : MonoBehaviour {
    float o; void Awake() { o = Random.value * 6; }
    void Update() { transform.localEulerAngles = new Vector3(0, Time.time * 140 + o * 60, 0); transform.localPosition = new Vector3(0, .3f + Mathf.Sin(Time.time * 3 + o) * .07f, 0); }
}

public class Avatar3D : MonoBehaviour {
    public int id;
    int team = -1, heldTier; string shown, skin; Item held; bool hasHeld;
    Vector3 target, last, jig, jigV; float tyaw, tpitch, yaw, pitch, speed, phase;
    Transform vis, wob, head, hand, legL, legR, armL, armR, label; Transform[] pupils; Vector3[] rest; Emoter emoter;
    GameObject weapon, bubble; Material bubbleMat; LineRenderer rope; float nextSee; bool seen;

    public static Avatar3D Create(PlayerInfo p) {
        var o = new GameObject("Avatar_" + p.id); o.transform.position = p.pos;
        var rb = o.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var a = o.AddComponent<Avatar3D>(); a.id = p.id; a.target = a.last = p.pos; a.yaw = a.tyaw = p.yaw;
        var r = new GameObject("Rope"); r.transform.SetParent(o.transform, false); a.rope = r.AddComponent<LineRenderer>();
        a.rope.sharedMaterial = G.Mat(new Color(.75f, .55f, .3f)); a.rope.widthMultiplier = .06f; a.rope.positionCount = 2; a.rope.useWorldSpace = true; a.rope.enabled = false;
        a.Refresh(p); return a;
    }
    // for whoever is spectating this player
    public Vector3 Eye => transform.position + Vector3.up * 1.6f; public Quaternion View => Quaternion.Euler(Mathf.Clamp(pitch, -89.5f, 89.5f), yaw, 0); public float Speed => speed;
    static readonly List<Renderer> rends = new List<Renderer>();
    /// Looking out of their eyes: don't draw the inside of their head. Colliders stay, the host's bots still need to see them.
    public void Hide(bool h) { if (!vis) return; vis.GetComponentsInChildren(true, rends); foreach (var r in rends) if (r.forceRenderingOff != h) r.forceRenderingOff = h; }
    public void SetTarget(Vector3 pos, float y, float p) { target = pos; tyaw = y; tpitch = p; }
    public void SetHeld(Item i) {
        int tier = G.players.TryGetValue(id, out var p) ? G.LookTier(p, i) : 1;
        if (hasHeld && held == i && heldTier == tier && weapon) return;
        held = i; heldTier = tier; hasHeld = true; if (weapon) Destroy(weapon); if (hand) weapon = Models.Weapon(i, hand, tier);
    }
    public void Refresh(PlayerInfo p) {
        if (p.team != team || p.name != shown || p.skin != skin || !vis) Build(p);
        SetHeld(p.held); if (vis.gameObject.activeSelf != p.alive) { vis.gameObject.SetActive(p.alive); if (p.alive) { transform.position = last = target = p.pos; } }
    }

    static Transform Pivot(Transform p, string n, Vector3 pos) { var o = Models.Root(n, p); o.transform.localPosition = pos; return o.transform; }
    void Build(PlayerInfo p) {
        if (vis) { vis.gameObject.SetActive(false); Destroy(vis.gameObject); } if (bubbleMat) Destroy(bubbleMat);
        team = p.team; shown = p.name; skin = p.skin; weapon = null; hasHeld = false;
        var c = G.TeamColors[Mathf.Clamp(team, 0, 3)]; var pale = Color.Lerp(c, Color.white, .55f);
        vis = Pivot(transform, "Vis", Vector3.zero);
        var cap = Pivot(vis, "Body", new Vector3(0, .62f, 0)).gameObject.AddComponent<CapsuleCollider>(); cap.radius = .33f; cap.height = 1.24f;
        var doll = Doll.Make(vis, c, id, p.skin); wob = doll.wob; head = doll.head; legL = doll.legL; legR = doll.legR; armL = doll.armL; armR = doll.armR; pupils = doll.pupils; rest = doll.rest; emoter?.End(); emoter = new Emoter(doll);
        head.gameObject.AddComponent<SphereCollider>().radius = .33f / head.localScale.x; // same size target whatever the head
        hand = Pivot(vis, "Hand", new Vector3(.4f, 1f, .42f));
        bubble = Models.Ball(vis, new Vector3(0, .95f, 0), Vector3.one * 2.5f, c); bubbleMat = G.FadeMat(new Color(.6f, .95f, 1, .25f)); bubble.GetComponent<Renderer>().sharedMaterial = bubbleMat; bubble.SetActive(false);
        label = Pivot(vis, "Name", new Vector3(0, 2.3f, 0)); var tm = label.gameObject.AddComponent<TextMesh>(); var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font; tm.GetComponent<MeshRenderer>().sharedMaterial = font.material; tm.text = shown; tm.color = pale; tm.fontSize = 48; tm.characterSize = .055f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
    }
    void Update() {
        if (!G.players.TryGetValue(id, out var p)) return;
        Refresh(p); float dt = Mathf.Max(Time.deltaTime, 1e-4f), k = 1 - Mathf.Exp(-18 * dt);
        rope.enabled = p.alive && p.grappling; if (!p.alive) { emoter.End(); return; }
        transform.position = (target - transform.position).sqrMagnitude > 64 ? target : Vector3.Lerp(transform.position, target, k);
        yaw = Mathf.LerpAngle(yaw, tyaw, k); pitch = Mathf.LerpAngle(pitch, tpitch, k); transform.rotation = Quaternion.Euler(0, yaw, 0);
        var vel = Vector3.ClampMagnitude((transform.position - last) / dt, 40); last = transform.position;
        speed = Mathf.Lerp(speed, new Vector2(vel.x, vel.z).magnitude, 1 - Mathf.Exp(-10 * dt)); phase += dt * (2 + speed * 1.8f);
        float w = Mathf.Clamp01(speed / 6), s = Mathf.Sin(phase), air = Mathf.Clamp(vel.y * 4, -50, 50);
        legL.localEulerAngles = new Vector3(s * 55 * w, 0, 0); legR.localEulerAngles = new Vector3(-s * 55 * w, 0, 0);
        wob.localEulerAngles = new Vector3(w * 6, 0, s * 9 * w); wob.localPosition = new Vector3(0, Mathf.Abs(s) * .06f * w, 0);
        armL.localEulerAngles = new Vector3(-s * 50 * w, 0, -22 - Mathf.Abs(air) * 1.6f + Mathf.Sin(phase * 1.7f) * 8);
        armR.localEulerAngles = new Vector3(-75 + pitch * .6f, -8, 0);
        head.localEulerAngles = new Vector3(Mathf.Clamp(pitch, -60, 60) * .8f, 0, Mathf.Sin(phase * .5f) * 5); hand.localEulerAngles = new Vector3(pitch, 0, 0);
        // googly spring
        var push = transform.InverseTransformDirection(vel); push.z = 0; float sd = Mathf.Min(dt, .03f);
        jigV += (-jig * 220 - jigV * 5 - push * .25f + new Vector3(s * w, Mathf.Cos(phase * 2) * w, 0) * 5) * sd; jig = Vector3.ClampMagnitude(jig + jigV * sd, .06f);
        for (int i = 0; i < 2; i++) pupils[i].localPosition = rest[i] + new Vector3(jig.x, jig.y - .02f, 0) * (i == 0 ? 1 : .7f);
        if (bubble.activeSelf != p.Invuln) bubble.SetActive(p.Invuln);
        if (p.Invuln) { bubbleMat.color = new Color(.6f, .95f, 1, .22f + .1f * Mathf.Sin(Time.time * 14)); bubble.transform.localEulerAngles = new Vector3(0, Time.time * 90, Time.time * 50); bubble.transform.localScale = Vector3.one * (2.4f + .08f * Mathf.Sin(Time.time * 9)); }
        if (p.grappling) { rope.SetPosition(0, hand.position); rope.SetPosition(1, p.hook); }
        bool act = emoter.Tick(p.emote, p.emoteAt); if (hand.gameObject.activeSelf == act) hand.gameObject.SetActive(!act);
        var cam = Camera.main; if (!cam) return;
        if (Time.time > nextSee) { // enemies' names do not show through walls
            nextSee = Time.time + .15f; var me = G.Me; float dist = Vector3.Distance(cam.transform.position, head.position);
            seen = (me != null && me.team == team) || (dist < 35 && !(Physics.Linecast(cam.transform.position, head.position, out var hit) && hit.collider.GetComponentInParent<Avatar3D>() != this));
            if (label.gameObject.activeSelf != seen) label.gameObject.SetActive(seen);
        }
        if (seen) label.rotation = cam.transform.rotation;
    }
    void OnDestroy() { if (bubbleMat) Destroy(bubbleMat); }
}
