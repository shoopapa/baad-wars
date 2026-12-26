using System.Collections.Generic;
using UnityEngine;

public static partial class Models { // the guns are in Guns.cs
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
    static GameObject Lathe(Transform p, Color c, params Vector2[] prof) => Lathe(p, c, 0, prof);
    static GameObject Lathe(Transform p, Color c, float emit, params Vector2[] prof) => LatheN(p, c, emit, 8, prof);
    static GameObject LatheN(Transform p, Color c, float emit, int N, params Vector2[] prof) {
        var v = new System.Collections.Generic.List<Vector3>(); 
        Vector3 At(Vector2 q, int k) { float a = k * Mathf.PI * 2 / N; return new Vector3(Mathf.Cos(a) * q.y, Mathf.Sin(a) * q.y, q.x); }
        Vector2 first = prof[0], last = prof[prof.Length - 1];
        for (int k = 0; k < N; k++) {
            for (int i = 0; i + 1 < prof.Length; i++) { Vector3 a = At(prof[i], k), b = At(prof[i], k + 1), d = At(prof[i + 1], k), e = At(prof[i + 1], k + 1); v.AddRange(new[] { a, b, e, a, e, d }); }
            v.AddRange(new[] { new Vector3(0, 0, first.x), At(first, k + 1), At(first, k), new Vector3(0, 0, last.x), At(last, k), At(last, k + 1) });
        }
        return Facets(p, "Lathe", c, emit, v);
    }
    /// Loose triangles, flat-shaded. both: seen from either side.
    static GameObject Facets(Transform p, string name, Color c, float emit, List<Vector3> v, bool both = false) {
        if (both) for (int i = 0, n = v.Count; i < n; i += 3) { v.Add(v[i]); v.Add(v[i + 2]); v.Add(v[i + 1]); }
        var tri = new int[v.Count]; for (int i = 0; i < tri.Length; i++) tri[i] = i;
        var m = new Mesh { name = "wear" }; m.SetVertices(v); m.triangles = tri; m.RecalculateNormals(); m.RecalculateBounds(); // called wear so whoever welds it clears it up
        var o = Root(name, p); o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterial = G.Mat(c, emit); return o;
    }
    /// A flat shape cut out of a board. The outline lies in the XY plane, clockwise seen from behind (-Z), and must be visible all round from its middle.
    static GameObject Plate(Transform p, Color c, float thick, float emit, params Vector2[] o) {
        var v = new List<Vector3>(); int n = o.Length; var mid = Vector2.zero; foreach (var q in o) mid += q / n; float h = thick / 2; Vector3 At(Vector2 q, float z) => new Vector3(q.x, q.y, z);
        for (int i = 0; i < n; i++) { Vector2 a = o[i], b = o[(i + 1) % n]; v.AddRange(new[] { At(mid, -h), At(a, -h), At(b, -h), At(mid, h), At(b, h), At(a, h), At(a, h), At(b, h), At(b, -h), At(a, h), At(b, -h), At(a, -h) }); }
        return Facets(p, "Plate", c, emit, v);
    }
    static Vector2[] StarShape(float r, float inner, int points = 5) { var o = new Vector2[points * 2]; for (int i = 0; i < o.Length; i++) { float a = i * Mathf.PI / points, q = i % 2 == 0 ? r : r * inner; o[i] = new Vector2(Mathf.Sin(a) * q, Mathf.Cos(a) * q); } return o; }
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
        if (item >= Item.Bandage) return RoyaleModels.InHand(item, parent); var g = Root("W_" + item, parent); if (G.Gun(item) != null) return Gun(item, g, "W_" + item); var t = g.transform; string kit = "W_" + item + (item == Item.Bat || item == Item.Wool ? tier : 1); if (Batch.Have(kit, t)) return g;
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
        Batch.Kit(kit, t); return g;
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
        var b = g.AddComponent<BoxCollider>(); b.center = V(0, .5f, .04f); b.size = V(.7f, 1f, 1.1f); if (Batch.Have("Sheep", t)) return g;
        foreach (var f in fluff) Ball(t, V(f.x, f.y, f.z), V(1, .92f, 1) * f.w, White, false, V(f.x * 200, f.z * 300, 10));
        for (int i = 0; i < 4; i++) Tube(t, V(i % 2 == 0 ? .17f : -.17f, .15f, i < 2 ? .22f : -.24f), .1f, .3f, Skin, false);
        var h = Root("Face", t); h.transform.localPosition = V(0, .72f, .44f); SheepHead(h.transform, 1);
        Batch.Kit("Sheep", t); return g;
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

    /// Team colours to wear on top of an outfit: a chunky neckerchief with a tail front and back, and a band on each arm.
    public static void Scarf(Transform body, Transform armL, Transform armR, Color c) {
        var n = Root("Scarf", body).transform; n.localPosition = V(0, 1.16f, 0); n.localScale = V(1, 1, .92f); var ring = Lathe(n, c, .25f, V2(-.075f, .34f), V2(-.045f, .43f), V2(.035f, .42f), V2(.07f, .31f)).transform; ring.localEulerAngles = V(-90, 0, 0);
        foreach (int s in new[] { -1, 1 }) G.Prim(PrimitiveType.Cube, body, V(s * .13f, 1.0f, s * .41f), V(.17f, .36f, .05f), c, false, V(s * -10, 0, s * 9), .25f);
        foreach (var a in new[] { armL, armR }) Lathe(a, c, .25f, V2(-.05f, .115f), V2(-.04f, .13f), V2(.04f, .13f), V2(.05f, .115f)).transform.SetLocalPositionAndRotation(V(0, -.2f, 0), Quaternion.Euler(-90, 0, 0));
    }
    static readonly string[] ShopWord = { "111 101 111 111", "100 101 101 101", "111 111 101 111", "001 101 101 100", "111 101 111 100" };
    /// A SHOP board over the stall, readable from both sides. Little cubes, welded with the rest of the map (text would show through walls).
    static void ShopSign(Transform stall) {
        var g = Root("Sign", stall).transform; g.localPosition = V(0, 3.22f, .6f); Cube(g, Vector3.zero, V(1.9f, .74f, .1f), Dark); foreach (int s in new[] { -1, 1 }) Cube(g, V(s * .8f, -.45f, 0), V(.08f, .4f, .08f), Wood);
        foreach (int s in new[] { -1, 1 }) for (int y = 0; y < 5; y++) for (int x = 0; x < 15; x++) if (ShopWord[y][x] == '1') G.Prim(PrimitiveType.Cube, g, V((7 - x) * .108f * s, (2 - y) * .108f, .06f * s), V(.109f, .109f, .04f), Banana, false, default, .3f);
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
        ShopSign(t); Weapon(Item.Pistol, t).transform.SetLocalPositionAndRotation(V(.6f, 1.18f, .52f), Quaternion.Euler(0, 78, 0)); Cube(t, V(.7f, 1.06f, .54f), V(.1f, .15f, .08f), Wood); Weapon(Item.Wool, t).transform.localPosition = V(-.65f, 1.1f, .4f);
        return g;
    }

    // ---------- money: a steel bar, a gold coin with a star, a cut diamond. One shared mesh each, with a dark edge so they stand out on any ground ----------
    static readonly Color Edge = new Color(.07f, .08f, .16f); static readonly Mesh[] money = new Mesh[3]; static readonly Material[][] moneyMat = new Material[3][];
    /// Flat-shaded mesh from triangle lists, one submesh each. The last submesh is the first ones again, a bit bigger and inside out: that's the dark edge.
    static Mesh Edged(string name, float grow, params List<Vector3>[] parts) {
        var v = new List<Vector3>(); var m = new Mesh { name = name, subMeshCount = parts.Length + 1 }; var subs = new List<int[]>(); var rim = new List<Vector3>();
        var push = new Dictionary<Vector3Int, Vector3>(); Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 1000);
        void Put(List<Vector3> q) { var t = new int[q.Count]; for (int i = 0; i < t.Length; i++) t[i] = v.Count + i; v.AddRange(q); subs.Add(t); }
        foreach (var q in parts) {
            for (int i = 0; i < q.Count; i += 3) { if (Vector3.Dot(Vector3.Cross(q[i + 1] - q[i], q[i + 2] - q[i]), q[i] + q[i + 1] + q[i + 2]) < 0) (q[i + 1], q[i + 2]) = (q[i + 2], q[i + 1]); var n = Vector3.Cross(q[i + 1] - q[i], q[i + 2] - q[i]).normalized; for (int k = 0; k < 3; k++) { push.TryGetValue(Key(q[i + k]), out var o); push[Key(q[i + k])] = o + n; } }
            Put(q);
        }
        foreach (var q in parts) for (int i = 0; i < q.Count; i += 3) foreach (int k in new[] { 0, 2, 1 }) rim.Add(q[i + k] + push[Key(q[i + k])].normalized * grow);
        Put(rim); m.SetVertices(v); for (int i = 0; i < subs.Count; i++) m.SetTriangles(subs[i], i); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    static void Quad(List<Vector3> l, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { l.Add(a); l.Add(b); l.Add(c); l.Add(a); l.Add(c); l.Add(d); }
    static Mesh MoneyMesh(Res r) {
        List<Vector3> L() => new List<Vector3>(); Vector3 At(int k, int n, float rad, float y) { float a = k * Mathf.PI * 2 / n; return V(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad); }
        if (r == Res.Diamond) { // flat top, wide shoulders, long point
            List<Vector3> pale = L(), mid = L(), deep = L(); const int N = 8;
            for (int k = 0; k < N; k++) {
                Vector3 t0 = At(k, N, .2f, .24f), t1 = At(k + 1, N, .2f, .24f), g0 = At(k, N, .36f, .08f), g1 = At(k + 1, N, .36f, .08f), tip = V(0, -.36f, 0);
                pale.AddRange(new[] { V(0, .24f, 0), t0, t1 }); Quad(k % 2 == 0 ? pale : mid, t0, g0, g1, t1); (k % 4 == 0 ? pale : k % 2 == 0 ? mid : deep).AddRange(new[] { g0, tip, g1 });
            }
            return Edged("Diamond", .035f, pale, mid, deep);
        }
        if (r == Res.Gold) { // stands on its edge, faces +-Z
            List<Vector3> face = L(), rim = L(), star = L(); const int N = 12; Vector3 C(int k, float rad, float z) { var p = At(k, N, rad, 0); return V(p.x, p.z, z); }
            foreach (int s in new[] { -1, 1 }) {
                for (int k = 0; k < N; k++) { face.AddRange(new[] { V(0, 0, s * .045f), C(k, .25f, s * .045f), C(k + 1, .25f, s * .045f) }); Quad(rim, C(k, .25f, s * .045f), C(k + 1, .25f, s * .045f), C(k + 1, .31f, s * .065f), C(k, .31f, s * .065f)); }
                for (int k = 0; k < 10; k++) { Vector3 P(int i) { float a = (i * 36 + 90) * Mathf.Deg2Rad, q = i % 2 == 0 ? .19f : .085f; return V(Mathf.Cos(a) * q, Mathf.Sin(a) * q, s * .045f); } star.AddRange(new[] { V(0, 0, s * .085f), P(k), P(k + 1) }); }
            }
            for (int k = 0; k < N; k++) Quad(rim, C(k, .31f, -.065f), C(k + 1, .31f, -.065f), C(k + 1, .31f, .065f), C(k, .31f, .065f));
            return Edged("Coin", .035f, face, rim, star);
        }
        List<Vector3> top = L(), side = L(), end = L(); Vector3 B(int x, int z, float y) => V(x * (y > 0 ? .25f : .33f), y, z * (y > 0 ? .1f : .17f)); const float H = .1f; // an ingot
        Quad(top, B(-1, -1, H), B(-1, 1, H), B(1, 1, H), B(1, -1, H)); Quad(side, B(-1, -1, -H), B(1, -1, -H), B(1, 1, -H), B(-1, 1, -H)); foreach (int s in new[] { -1, 1 }) { Quad(side, B(-1, s, -H), B(1, s, -H), B(1, s, H), B(-1, s, H)); Quad(end, B(s, -1, -H), B(s, 1, -H), B(s, 1, H), B(s, -1, H)); }
        return Edged("Ingot", .035f, top, side, end);
    }
    /// Just the model, around its own middle. Also photographed for the HUD and the shop.
    public static GameObject Money(Res r, Transform parent) {
        int i = (int)r; if (!money[i]) money[i] = MoneyMesh(r);
        if (moneyMat[i] == null || !moneyMat[i][0]) moneyMat[i] = r == Res.Diamond ? new[] { G.Mat(new Color(.82f, 1f, 1f), .3f), G.Mat(new Color(.3f, .92f, 1f), .3f), G.Mat(new Color(.08f, .62f, .95f), .3f), G.Mat(Edge) }
            : r == Res.Gold ? new[] { G.Mat(new Color(1f, .82f, .2f), .2f), G.Mat(new Color(1f, .62f, .08f), .15f), G.Mat(new Color(.85f, .42f, .05f), .1f), G.Mat(Edge) } : new[] { G.Mat(new Color(.95f, .96f, 1f), .1f), G.Mat(new Color(.68f, .71f, .79f)), G.Mat(new Color(.5f, .53f, .62f)), G.Mat(Edge) };
        var o = Root("Money", parent); o.AddComponent<MeshFilter>().sharedMesh = money[i]; o.AddComponent<MeshRenderer>().sharedMaterials = moneyMat[i]; return o;
    }
    public static GameObject ResPickup(Res r, Transform parent) {
        var g = Root("Res_" + r, parent); var s = Root("Spin", g.transform); s.transform.localPosition = V(0, .3f, 0); s.AddComponent<ResSpin>();
        if (!Batch.Have("Res_" + r, s.transform)) { Money(r, s.transform).transform.localEulerAngles = r == Res.Iron ? V(0, 0, 14) : V(12, 0, 0); Batch.Kit("Res_" + r, s.transform); } return g;
    }
    /// The big diamond that hangs over a diamond spot, so you can see from another island what's there. Way over everybody's head, nothing to bump into.
    public static void Beacon(Transform parent, Vector3 at) { var g = Root("Beacon", parent); g.AddComponent<Own>(); g.transform.position = at + Vector3.up * 8; g.transform.localScale = Vector3.one * 4; if (!Batch.Have("Beacon", g.transform)) { Money(Res.Diamond, g.transform); Batch.Kit("Beacon", g.transform); } foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.AddComponent<Beacon>(); }
    /// Where the nth thing in a pile sits: five round the bottom, three on those, one on top.
    public static Vector3 PileSpot(int j) { if (j >= 8) return V(0, .8f, 0); bool low = j < 5; float a = low ? j * 72 : j * 120 + 36, r = low ? .42f : .22f; a *= Mathf.Deg2Rad; return V(Mathf.Cos(a) * r, low ? .05f : .43f, Mathf.Sin(a) * r); }
    /// Rocks round a generator that show what comes out of it: crystals, or iron and gold. Looks only, nothing to bump into.
    public static void Ore(Transform parent, Vector3 at, float r, bool diamond) {
        var g = Root("Ore", parent); g.transform.localPosition = at; var t = g.transform; Color rock = new Color(.36f, .34f, .42f), dark = new Color(.25f, .24f, .31f); int n = diamond ? 5 : 6;
        for (int i = 0; i < n; i++) {
            float a = i * 360f / n + (diamond ? 18 : 30), s = .8f + i * 7 % 5 * .12f; var o = Quaternion.Euler(0, a, 0) * Vector3.forward * r; Ball(t, o, V(.62f, .42f, .52f) * s, i % 2 == 0 ? rock : dark, false, V(0, a * 1.7f, 0));
            if (diamond) for (int k = 0; k < 3; k++) { float h = (k == 0 ? .95f : .55f) * s, w = k == 0 ? .11f : .075f; var c = Lathe(t, k == 0 ? new Color(.3f, .92f, 1f) : k == 1 ? new Color(.82f, 1f, 1f) : new Color(.08f, .62f, .95f), .3f, V2(0, w * .8f), V2(h * .72f, w), V2(h, 0)).transform; c.localPosition = o + Quaternion.Euler(0, a + k * 120, 0) * V(k == 0 ? 0 : .13f, .08f, 0); c.localRotation = Quaternion.Euler(0, a + k * 130, 0) * Quaternion.Euler(-90 + (k == 0 ? 8 : 26), 0, 0); }
            else for (int k = 0; k < 4; k++) { bool gold = i % 2 == 0; Ball(t, o + Quaternion.Euler(0, a + k * 90, 0) * V(.17f, .12f, .05f) * s + V(0, k % 2 * .07f, 0), Vector3.one * .16f * s, gold ? new Color(1f, .75f, .12f) : new Color(.86f, .88f, .95f), false, V(k * 40, k * 70, 0), gold ? .25f : .1f); }
        }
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
        const float S = G.CELL * .98f; var g = Root("Block", parent); var t = g.transform; var c = Color.Lerp(White, G.TeamColors[team], .45f); g.AddComponent<BoxCollider>().size = Vector3.one * S; if (Batch.Have("Block" + team, t)) return g;
        Cube(t, Vector3.zero, Vector3.one * S, c); var l = Color.Lerp(c, Color.white, .25f);
        Ball(t, V(.25f, .69f, -.2f), V(.7f, .16f, .6f), l); Ball(t, V(-.69f, .2f, .2f), V(.16f, .7f, .6f), l); Ball(t, V(.69f, -.2f, .15f), V(.16f, .6f, .7f), l);
        Ball(t, V(.2f, -.15f, .69f), V(.7f, .6f, .16f), l); Ball(t, V(-.2f, .2f, -.69f), V(.6f, .7f, .16f), l);
        Batch.Kit("Block" + team, t); return g;
    }
}

public class ResSpin : MonoBehaviour {
    float o; void Awake() { o = Random.value * 6; }
    void Update() { transform.localEulerAngles = new Vector3(0, Time.time * 140 + o * 60, 0); transform.localPosition = new Vector3(0, .3f + Mathf.Sin(Time.time * 3 + o) * .07f, 0); }
}

public class Pile : MonoBehaviour { public Res res; public int n; public string text; public void Set(Res r, int k) { res = r; if (n == k && text != null) return; n = k; text = k.ToString(); } } // money waiting at a generator: the real amount, however many are drawn
public class Beacon : MonoBehaviour { // all of them turn together, slowly
    float y; void Awake() { y = transform.position.y; }
    void Update() { float t = Time.time; transform.localEulerAngles = new Vector3(0, t * 28, 0); var p = transform.position; p.y = y + Mathf.Sin(t * .9f) * .3f; transform.position = p; }
}

public partial class Avatar3D : MonoBehaviour {
    public int id;
    int team = -1, heldTier, hat; string shown, skin; Item held; bool hasHeld;
    Vector3 target, last, jig, jigV; float tyaw, tpitch, yaw, pitch, speed, phase;
    Transform vis, wob, head, hand, legL, legR, armL, armR, label; Transform[] pupils; Vector3[] rest; Emoter emoter; Doll doll; CapsuleCollider cap; float duck; Bounds headBox, bodyBox; bool measured; // duck: 0 standing, 1 crouched
    GameObject weapon, bubble; GunRig rig; Material bubbleMat; LineRenderer rope; float nextSee; bool seen;

    public static Avatar3D Create(PlayerInfo p) {
        var o = new GameObject("Avatar_" + p.id); o.transform.position = p.pos;
        var rb = o.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var a = o.AddComponent<Avatar3D>(); a.id = p.id; a.target = a.last = p.pos; a.yaw = a.tyaw = p.yaw;
        var r = new GameObject("Rope"); r.transform.SetParent(o.transform, false); a.rope = r.AddComponent<LineRenderer>();
        a.rope.sharedMaterial = G.Mat(new Color(.75f, .55f, .3f)); a.rope.widthMultiplier = .06f; a.rope.positionCount = 2; a.rope.useWorldSpace = true; a.rope.enabled = false;
        a.Refresh(p); return a;
    }
    // for whoever is spectating this player
    public Vector3 Eye => transform.position + Vector3.up * Mathf.Lerp(PlayerCtl.EYE, PlayerCtl.LOW_EYE, Mathf.Max(down, Mathf.SmoothStep(0, 1, duck))); public Quaternion View => Quaternion.Euler(Mathf.Clamp(pitch, -89.5f, 89.5f), yaw, 0); public float Speed => speed;
    static readonly List<Renderer> rends = new List<Renderer>();
    /// Looking out of their eyes: don't draw the inside of their head. Colliders stay, the host's bots still need to see them.
    public void Hide(bool h) { if (!vis) return; vis.GetComponentsInChildren(true, rends); foreach (var r in rends) if (r.forceRenderingOff != h) r.forceRenderingOff = h; }
    public void SetTarget(Vector3 pos, float y, float p) { target = pos; tyaw = y; tpitch = p; }
    public void SetHeld(Item i) {
        int tier = G.players.TryGetValue(id, out var p) ? G.LookTier(p, i) : 1;
        if (hasHeld && held == i && heldTier == tier && weapon) return;
        held = i; heldTier = tier; hasHeld = true; if (weapon) Destroy(weapon); if (hand) { weapon = Models.Weapon(i, hand, tier); rig = weapon.GetComponent<GunRig>(); if (rig) weapon.transform.localScale *= 1.3f; else if (i >= Item.Bandage) weapon.transform.localPosition = new Vector3(0, -RoyaleModels.Tall(i) / 2, 0); } // a bit big, like everything else about them, so you can tell from a distance what they've got
    }
    /// They fired: flash, slide, pump, empty case. Returns where the shot should seem to come from.
    public Vector3 Shot(Item i, Vector3 from) { if (!rig || rig.item != i || !vis || !vis.gameObject.activeSelf || !hand.gameObject.activeSelf) return from; rig.Fire(1.5f); return rig.Muzzle; }
    /// Their own body falls over where it stood.
    public void Fall(Vector3 vel) => Ragdoll.Drop(doll, vel);
    public void Refresh(PlayerInfo p) {
        if (p.team != team || p.name != shown || p.skin != skin || p.hat != hat && p.alive || !vis) Build(p); // the dead keep their hats on
        SetHeld(p.held); if (vis.gameObject.activeSelf != p.alive) { vis.gameObject.SetActive(p.alive); if (p.alive) { Upright(); transform.position = last = target = p.pos; p.net.Clear(); Crouch(duck = 0, 0, 0); } }
    }

    static Transform Pivot(Transform p, string n, Vector3 pos) { var o = Models.Root(n, p); o.transform.localPosition = pos; return o.transform; }
    void Build(PlayerInfo p) {
        if (vis) { vis.gameObject.SetActive(false); Destroy(vis.gameObject); } if (bubbleMat) Destroy(bubbleMat);
        team = p.team; shown = p.name; skin = p.skin; hat = p.hat; weapon = null; hasHeld = false; stars = glider = null; string wear = Skin.Clean(p.skin); if (hat > 0) wear = Skin.With(Skin.With(wear, (int)Slot.Hat, 0, 0), (int)Slot.Hair, 0, 0); // a bucket over a top hat over a beehive won't fit
        var c = G.TeamColors[Mathf.Clamp(team, 0, G.MAX_TEAMS - 1)]; 
        vis = Pivot(transform, "Vis", Vector3.zero);
        cap = Pivot(vis, "Body", new Vector3(0, .62f, 0)).gameObject.AddComponent<CapsuleCollider>(); cap.radius = .33f; cap.height = 1.24f;
        measured = false; doll = Doll.Make(vis, c, id, wear, true); Models.Hat(doll.head, hat); wob = doll.wob; head = doll.head; legL = doll.legL; legR = doll.legR; armL = doll.armL; armR = doll.armR; pupils = doll.pupils; rest = doll.rest; emoter?.End(); emoter = new Emoter(doll);
        head.gameObject.AddComponent<SphereCollider>().radius = .33f / head.localScale.x; // same size target whatever the head
        hand = Pivot(vis, "Hand", new Vector3(.4f, 1f, .42f));
        bubble = Models.Ball(vis, new Vector3(0, .95f, 0), Vector3.one * 2.5f, c); bubbleMat = G.FadeMat(new Color(.6f, .95f, 1, .25f)); bubble.GetComponent<Renderer>().sharedMaterial = bubbleMat; bubble.SetActive(false);
        label = Pivot(vis, "Name", new Vector3(0, 2.25f, 0)); var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // team colour on a dark copy of itself, so it reads against sky and grass
        for (int i = 0; i < 2; i++) { var o = Pivot(label, i == 0 ? "Shade" : "Text", i == 0 ? new Vector3(.018f, -.018f, 0) : Vector3.zero).gameObject; var tm = o.AddComponent<TextMesh>(); var mr = tm.GetComponent<MeshRenderer>(); mr.sharedMaterial = font.material; mr.sortingOrder = i; tm.font = font; tm.text = shown; tm.color = i == 0 ? new Color(.05f, .04f, .1f, .95f) : Color.Lerp(c, Color.white, .3f); tm.fontSize = 48; tm.fontStyle = FontStyle.Bold; tm.characterSize = .055f; tm.anchor = TextAnchor.LowerCenter; tm.alignment = TextAlignment.Center; }
    }
    void Update() {
        if (!G.players.TryGetValue(id, out var p)) return;
        Refresh(p); float dt = Mathf.Max(Time.deltaTime, 1e-4f), k;
        rope.enabled = p.alive && p.grappling; if (!p.alive) { emoter.End(); return; }
        bool low = p.crouch; if (p.net.Any) { p.net.Get(out target, out tyaw, out tpitch, out low); k = 1 - Mathf.Exp(-60 * dt); } else k = 1 - Mathf.Exp(-18 * dt); // from another machine: already smooth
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
        low &= p.emote < 0 && !p.knocked && !p.gliding; if (low || duck > 0) { duck = Mathf.MoveTowards(duck, low ? 1 : 0, dt / .15f); Crouch(Mathf.SmoothStep(0, 1, duck), s, w); }
        // googly spring
        var push = transform.InverseTransformDirection(vel); push.z = 0; float sd = Mathf.Min(dt, .03f);
        jigV += (-jig * 220 - jigV * 5 - push * .25f + new Vector3(s * w, Mathf.Cos(phase * 2) * w, 0) * 5) * sd; jig = Vector3.ClampMagnitude(jig + jigV * sd, .06f);
        for (int i = 0; i < 2; i++) pupils[i].localPosition = rest[i] + new Vector3(jig.x, jig.y - .02f, 0) * (i == 0 ? 1 : .7f);
        if (bubble.activeSelf != p.Invuln) bubble.SetActive(p.Invuln);
        if (p.Invuln) { bubbleMat.color = new Color(.6f, .95f, 1, .22f + .1f * Mathf.Sin(Time.time * 14)); bubble.transform.localEulerAngles = new Vector3(0, Time.time * 90, Time.time * 50); bubble.transform.localScale = Vector3.one * ((2.4f + .08f * Mathf.Sin(Time.time * 9)) * (1 - .4f * duck)); }
        if (rig) rig.Tick(-1, false, vel); if (p.grappling) { rope.SetPosition(0, hand.position); rope.SetPosition(1, p.hook); }
        bool act = emoter.Tick(p.emote, p.emoteAt) || p.knocked || p.gliding; if (hand.gameObject.activeSelf == act) hand.gameObject.SetActive(!act); Royale(p);
        var cam = Camera.main; if (!cam) return;
        if (Time.time > nextSee) { // enemies' names do not show through walls
            nextSee = Time.time + .15f; var me = G.Me; float dist = Vector3.Distance(cam.transform.position, head.position);
            seen = (me != null && me.team == team) || (dist < 35 && !(Physics.Linecast(cam.transform.position, head.position, out var hit) && hit.collider.GetComponentInParent<Avatar3D>() != this));
            if (label.gameObject.activeSelf != seen) label.gameObject.SetActive(seen);
        }
        if (seen) { label.rotation = cam.transform.rotation; label.localScale = Vector3.one * Mathf.Clamp(Vector3.Distance(cam.transform.position, label.position) * cam.fieldOfView / 640, .3f, 4); } // about the same size on screen near and far
    }
    /// Squashed flat like a loaf, feet out like a frog, chin on its chest. k: 0 standing, 1 all the way down. The hitboxes come along, and everything stays under the roof of a one-block gap, hats included.
    void Crouch(float k, float s, float w) {
        const float ROOF = 1.4f; if (!measured) { measured = true; headBox = Box(head); bodyBox = Box(wob); }
        float squash = Mathf.Min(.56f, (ROOF - .05f) / Mathf.Max(.1f, bodyBox.max.y)), hip = Mathf.Sin(phase * .9f) * w; wob.localScale = Vector3.Lerp(Vector3.one, new Vector3(1.18f, squash, 1.18f), k);
        if (k > 0) {
            wob.localPosition = Vector3.Lerp(wob.localPosition, new Vector3(hip * .06f, Mathf.Abs(s) * .03f * w - .05f, -.04f), k); wob.localEulerAngles = Vector3.Lerp(new Vector3(w * 6, 0, s * 9 * w), new Vector3(4, hip * 16, s * 7 * w), k);
            legL.localEulerAngles = Vector3.Lerp(new Vector3(s * 55 * w, 0, 0), new Vector3(-38 + s * 40 * w, -38, -34), k); legR.localEulerAngles = Vector3.Lerp(new Vector3(-s * 55 * w, 0, 0), new Vector3(-38 - s * 40 * w, 38, 34), k);
        }
        float pit = Mathf.Clamp(pitch, -60, 60) * .8f * (1 - .45f * k), roll = Mathf.Sin(phase * .5f) * 5; head.localEulerAngles = new Vector3(pit, 0, roll); head.localPosition = new Vector3(0, Mathf.Lerp(doll.headY, PlayerCtl.LOW_HEAD + Mathf.Abs(s) * .03f * w, k), 0);
        float full = head.localScale.x, side = Mathf.Max(headBox.max.z, -headBox.min.z) * Mathf.Abs(Mathf.Sin(pit * Mathf.Deg2Rad)) + headBox.extents.x * .09f, fits = (ROOF - PlayerCtl.LOW_HEAD) / full - side; // tall hats get pressed down
        float press = Mathf.Lerp(1, Mathf.Clamp(fits / Mathf.Max(.1f, headBox.max.y), .25f, 1), k); head.localScale = new Vector3(full, full * press, full); head.localPosition += Vector3.down * ((1 - press) * .2f); // a flat head sinks, so no gap shows at the neck
        cap.height = Mathf.Lerp(1.24f, .74f, k); cap.transform.localPosition = new Vector3(0, cap.height / 2, 0); hand.localPosition = Vector3.Lerp(new Vector3(.4f, 1f, .42f), new Vector3(.42f, .52f, .4f), k);
        bubble.transform.localPosition = new Vector3(0, Mathf.Lerp(.95f, .6f, k), 0); label.localPosition = new Vector3(0, Mathf.Lerp(2.25f, 1.6f, k), 0);
    }
    /// How big the drawn part on a pivot is, in the pivot's own space.
    static Bounds Box(Transform t) { var b = new Bounds(); foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) if (f.transform.parent == t && f.sharedMesh) { var x = f.sharedMesh.bounds; var z = f.transform.localScale; b.Encapsulate(new Bounds(f.transform.localPosition + Vector3.Scale(x.center, z), Vector3.Scale(x.size, z))); } return b; }
    void OnDestroy() { if (bubbleMat) Destroy(bubbleMat); }
}
