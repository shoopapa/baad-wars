// The nine guns, the last four only for the battle royale: our own designs, dark metal with black or wood parts. Looks only: damage, fire rate and recoil are in Core.cs.
// Each one is a body plus the bits that move (slide, pump or bolt, and the magazine). GunRig moves them in time with the shot and reload sounds.
using UnityEngine;

public static partial class Models {
    static readonly Color Gunmetal = new Color(.27f, .28f, .33f), Blued = new Color(.19f, .2f, .24f), Polymer = new Color(.13f, .13f, .155f), Bright = new Color(.62f, .65f, .71f), Hole = new Color(.03f, .03f, .04f), Walnut = new Color(.4f, .22f, .12f), Pale = new Color(.52f, .31f, .17f), Brass = new Color(.9f, .68f, .25f), ShellRed = new Color(.8f, .14f, .12f), Glass = new Color(.25f, .6f, .75f),
        Nickel = new Color(.44f, .46f, .52f), BarnRed = new Color(.62f, .15f, .13f), TagYellow = new Color(1f, .82f, .12f), Horn = new Color(.86f, .78f, .62f);

    static Vector4 P(float z, float y, float h, float w) => new Vector4(z, y, h, w);
    /// A bar that follows a path in the side view. Each point: z, y, half its thickness across the path, half its width. Long edges are cut off by bevel.
    static GameObject Bar(Transform p, Color c, float bevel, params Vector4[] a) {
        int n = a.Length, m = bevel > 0 ? 8 : 4; var ring = new Vector3[n, m]; var mid = new Vector3[n]; Vector2 Dir(int i) => new Vector2(a[i + 1].x - a[i].x, a[i + 1].y - a[i].y).normalized;
        for (int i = 0; i < n; i++) {
            var d = i == 0 ? Dir(0) : i == n - 1 ? Dir(n - 2) : (Dir(i - 1) + Dir(i)).normalized; float miter = i == 0 || i == n - 1 ? 1 : 1 / Mathf.Max(.5f, Vector2.Dot(d, Dir(i))), h = a[i].z * miter, w = a[i].w, b = Mathf.Min(bevel, Mathf.Min(h, w) * .8f); mid[i] = V(0, a[i].y, a[i].x);
            for (int k = 0; k < m; k++) { float u, x; if (m == 4) { u = k < 2 ? h : -h; x = k == 0 || k == 3 ? w : -w; } else { int q = k / 2; bool up = q == 0 || q == 3, right = q < 2, flat = k % 2 == (q % 2 == 0 ? 0 : 1); u = (up ? 1 : -1) * (flat ? h : h - b); x = (right ? 1 : -1) * (flat ? w - b : w); } ring[i, k] = mid[i] + V(x, d.x * u, -d.y * u); }
        }
        var v = new System.Collections.Generic.List<Vector3>(); void Tri(Vector3 x, Vector3 y, Vector3 z, Vector3 from) { if (Vector3.Dot(Vector3.Cross(y - x, z - x), (x + y + z) / 3 - from) < 0) (y, z) = (z, y); v.Add(x); v.Add(y); v.Add(z); }
        for (int i = 0; i + 1 < n; i++) { var o = (mid[i] + mid[i + 1]) / 2; for (int k = 0; k < m; k++) { int j = (k + 1) % m; Tri(ring[i, k], ring[i, j], ring[i + 1, j], o); Tri(ring[i, k], ring[i + 1, j], ring[i + 1, k], o); } }
        for (int k = 0; k < m; k++) { int j = (k + 1) % m; Tri(mid[0], ring[0, k], ring[0, j], mid[1]); Tri(mid[n - 1], ring[n - 1, k], ring[n - 1, j], mid[n - 2]); }
        var tri = new int[v.Count]; for (int i = 0; i < tri.Length; i++) tri[i] = i; var mesh = new Mesh { name = "wear" }; mesh.SetVertices(v); mesh.triangles = tri; mesh.RecalculateNormals(); mesh.RecalculateBounds(); // called wear so whoever welds it clears it up
        var g = Root("Bar", p); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = G.Mat(c); return g;
    }
    static void Pipe(Transform p, Color c, float y, params Vector2[] prof) => Lathe(p, c, prof).transform.localPosition = V(0, y, 0);
    static void Pair(Transform p, float x, float y, float z, Vector3 size, Color c, Vector3 e = default) { foreach (int s in new[] { -1, 1 }) Cube(p, V(s * x, y, z), size, c, V(e.x, e.y * s, e.z * s)); }
    /// Pistol grip with ridges to hold on to, a trigger and its guard. z, y: where the grip meets the gun.
    static void Handle(Transform t, float z, float y, float len, float fat, float guard) {
        Vector2 top = new Vector2(z, y), low = new Vector2(z - len * .3f, y - len); Bar(t, Polymer, .007f, P(top.x, top.y, fat, .017f), P(Mathf.Lerp(top.x, low.x, .3f) - .003f, y - len * .3f, fat * .88f, .017f), P(low.x, low.y, fat, .019f));
        for (int i = 0; i < 6; i++) { var q = Vector2.Lerp(top, low, .24f + i * .125f); Pair(t, .0182f, q.y, q.x - .002f, V(.004f, .0062f, fat * 1.35f), Gunmetal, V(17, 0, 0)); }
        Trigger(t, z + fat, y, guard);
    }
    static void Trigger(Transform t, float a, float y, float guard) {
        float b = a + guard; Bar(t, Blued, 0, P(a - .004f, y - .012f, .004f, .008f), P(a + .004f, y - .036f, .004f, .008f), P(a + guard * .4f, y - .047f, .004f, .008f), P(b - .012f, y - .042f, .004f, .008f), P(b, y + .006f, .004f, .008f));
        Bar(t, Bright, 0, P(a + guard * .46f, y + .006f, .0045f, .0045f), P(a + guard * .36f, y - .014f, .004f, .0045f), P(a + guard * .44f, y - .031f, .0035f, .0045f));
    }
    static void Magazine(Transform t, Color c, float fat, float w, params Vector2[] path) { // follows the curve, with ribs and a floor plate
        var a = new Vector4[path.Length]; for (int i = 0; i < a.Length; i++) a[i] = P(path[i].x, path[i].y, fat, w); Bar(t, c, .004f, a); int n = path.Length; Vector2 e = path[n - 1], d = (e - path[n - 2]).normalized; Bar(t, Polymer, .003f, P(e.x, e.y, fat + .005f, w + .004f), P(e.x + d.x * .014f, e.y + d.y * .014f, fat + .005f, w + .004f));
        for (int i = 1; i < n; i++) { var q = Vector2.Lerp(path[i - 1], path[i], .5f); var o = path[i] - path[i - 1]; Pair(t, w, q.y, q.x, V(.005f, .009f, fat * 1.5f), Color.Lerp(c, Color.black, .35f), V(Mathf.Atan2(o.x, -o.y) * -Mathf.Rad2Deg, 0, 0)); }
    }

    static GameObject Gun(Item item, GameObject g, string kit) {
        var r = g.AddComponent<GunRig>(); r.item = item; Transform body = Root("Frame", g.transform).transform, slide = r.slide = Root("Slide", g.transform).transform, mag = r.mag = Root("Mag", g.transform).transform;
        bool a = Batch.Have(kit, body), b = Batch.Have(kit + " slide", slide), c = Batch.Have(kit + " mag", mag); // made before: nothing to build
        switch (item) {
            case Item.Pistol: r.muzzle = V(0, .052f, .19f); r.port = V(.018f, .062f, .05f); r.back = .048f; r.magOut = V(0, -.2f, -.06f); if (!a) PistolBody(body); if (!b) PistolSlide(slide); if (!c) Bar(mag, Blued, .003f, P(-.006f, -.02f, .017f, .012f), P(-.04f, -.128f, .017f, .012f), P(-.043f, -.137f, .029f, .02f), P(-.0465f, -.149f, .029f, .02f)); break;
            case Item.Smg: r.muzzle = V(0, .058f, .4f); r.port = V(.024f, .066f, .1f); r.back = .05f; r.magOut = V(0, -.26f, .06f); if (!a) SmgBody(body); if (!b) { Lathe(slide, Bright, V2(0, .008f), V2(.03f, .008f)).transform.SetLocalPositionAndRotation(V(-.012f, .098f, .215f), Quaternion.Euler(0, -90, 0)); Cube(slide, V(.022f, .066f, .1f), V(.006f, .018f, .05f), Bright); } if (!c) Magazine(mag, Gunmetal, .02f, .013f, new Vector2(.128f, .03f), new Vector2(.131f, -.045f), new Vector2(.143f, -.095f), new Vector2(.164f, -.143f), new Vector2(.193f, -.187f)); break;
            case Item.Shotgun: r.muzzle = V(0, .082f, .83f); r.port = V(.024f, .078f, .16f); r.back = .12f; r.magOut = V(0, -.17f, -.07f); if (!a) ShotgunBody(body); if (!b) Pump(slide); if (!c) Shell(mag, true); mag.localPosition = V(0, .03f, .12f); mag.gameObject.SetActive(false); break; // no magazine: shells go in one by one
            case Item.Rifle: r.muzzle = V(0, .07f, .71f); r.port = V(.024f, .078f, .1f); r.back = .055f; r.magOut = V(0, -.27f, .06f); if (!a) RifleBody(body); if (!b) { Cube(slide, V(.0235f, .076f, .1f), V(.006f, .02f, .062f), Bright); Bar(slide, Blued, 0, P(.075f, .084f, .007f, .004f), P(.095f, .084f, .007f, .004f)).transform.localPosition = V(-.027f, 0, 0); Lathe(slide, Bright, V2(0, .006f), V2(.022f, .009f)).transform.SetLocalPositionAndRotation(V(-.026f, .084f, .085f), Quaternion.Euler(0, -90, 0)); } if (!c) Magazine(mag, Gunmetal, .029f, .014f, new Vector2(.128f, .02f), new Vector2(.132f, -.05f), new Vector2(.146f, -.1f), new Vector2(.169f, -.148f), new Vector2(.2f, -.19f)); break;
            case Item.Sniper: r.muzzle = V(0, .075f, 1.14f); r.port = V(.02f, .09f, .1f); r.back = .11f; r.magOut = V(0, -.22f, 0); r.pivot = V(0, .075f, 0); if (!a) SniperBody(body); if (!b) Bolt(slide); if (!c) { Bar(mag, Gunmetal, .004f, P(.13f, .02f, .038f, .015f), P(.132f, -.05f, .038f, .015f)); Bar(mag, Polymer, .003f, P(.132f, -.05f, .042f, .018f), P(.1325f, -.062f, .042f, .018f)); } break;
            case Item.Cannon: r.muzzle = V(0, .087f, .375f); r.port = V(-.06f, .05f, .02f); r.pivot = V(0, .07f, -.038f); mag.localPosition = V(0, .06f, 0); if (!a) CannonBody(body); if (!b) Hammer(slide); if (!c) { Cylinder(mag); Batch.Kit(kit + " mag", mag); c = true; } Bit(r, mag, kit + " rounds", Rounds); break; // the "magazine" is the cylinder, the "slide" the hammer
            case Item.Ewezi: r.muzzle = V(0, .056f, .215f); r.port = V(.024f, .066f, .06f); r.back = .06f; r.magOut = V(0, -.3f, -.02f); if (!a) EweziBody(body); if (!b) { Cube(slide, V(.0225f, .066f, .06f), V(.005f, .019f, .056f), Bright); Lathe(slide, Bright, V2(.098f, .007f), V2(.112f, .007f), V2(.113f, .0125f), V2(.123f, .0125f)).transform.SetLocalPositionAndRotation(V(0, 0, .085f), Quaternion.Euler(-90, 0, 0)); } if (!c) Magazine(mag, Gunmetal, .019f, .0125f, new Vector2(.002f, .0f), new Vector2(0, -.12f), new Vector2(-.002f, -.175f), new Vector2(-.004f, -.235f)); break;
            case Item.Ram: r.muzzle = V(0, .068f, .83f); r.port = V(.027f, .078f, .09f); r.back = .065f; r.magOut = V(0, -.27f, .04f); if (!a) RamBody(body); if (!b) { Cube(slide, V(.0252f, .078f, .09f), V(.006f, .024f, .072f), Bright); Lathe(slide, Bright, V2(0, .0075f), V2(.018f, .0075f), V2(.0185f, .011f), V2(.036f, .0115f)).transform.SetLocalPositionAndRotation(V(.024f, .078f, .118f), Quaternion.Euler(0, 90, 0)); } if (!c) Magazine(mag, Gunmetal, .035f, .0165f, new Vector2(.148f, .02f), new Vector2(.15f, -.05f), new Vector2(.154f, -.1f), new Vector2(.16f, -.15f)); break;
            case Item.Shears: r.muzzle = V(0, .072f, .93f); r.port = V(.022f, .08f, .09f); r.back = .06f; r.magOut = V(0, -.22f, .04f); if (!a) ShearsBody(body); if (!b) { Cube(slide, V(.0212f, .078f, .09f), V(.005f, .018f, .06f), Bright); Lathe(slide, Bright, V2(0, .0055f), V2(.03f, .0055f), V2(.031f, .009f), V2(.04f, .009f)).transform.SetLocalPositionAndRotation(V(-.018f, .083f, .12f), Quaternion.Euler(0, -90, 0)); } if (!c) Magazine(mag, Gunmetal, .028f, .0135f, new Vector2(.136f, .02f), new Vector2(.138f, -.04f), new Vector2(.143f, -.088f)); for (int i = 0; i < 2; i++) Bit(r, g.transform, kit + " blade", Blade).SetLocalPositionAndRotation(V(0, .072f, .765f), Quaternion.Euler(0, 0, i * 180)); break;
        }
        if (!a) Batch.Kit(kit, body); if (!b) Batch.Kit(kit + " slide", slide); if (!c) Batch.Kit(kit + " mag", mag); r.Begin(); return g;
    }

    static void PistolBody(Transform t) {
        Bar(t, Polymer, .005f, P(-.052f, .017f, .014f, .016f), P(.16f, .017f, .014f, .016f)); Handle(t, -.005f, .01f, .135f, .026f, .066f); Bar(t, Polymer, .003f, P(-.045f, .012f, .006f, .012f), P(-.068f, .02f, .005f, .012f)); // beavertail
        Pipe(t, Bright, .052f, V2(.06f, .0115f), V2(.176f, .0115f), V2(.178f, .008f)); Pipe(t, Hole, .052f, V2(.1775f, .0068f), V2(.1795f, .0068f)); Cube(t, V(.0135f, .052f, .05f), V(.01f, .02f, .046f), Bright);
        foreach (float z in new[] { .108f, .126f, .144f }) Cube(t, V(0, .001f, z), V(.026f, .006f, .009f), Blued); Cube(t, V(-.0175f, .02f, .03f), V(.006f, .008f, .03f), Gunmetal);
    }
    static void PistolSlide(Transform t) {
        Bar(t, Gunmetal, .007f, P(-.062f, .053f, .021f, .019f), P(.164f, .053f, .021f, .019f), P(.172f, .053f, .017f, .016f)); for (int i = 0; i < 5; i++) Pair(t, .0192f, .053f, -.052f + i * .0095f, V(.003f, .031f, .004f), Hole, V(-10, 0, 0)); for (int i = 0; i < 3; i++) Pair(t, .0192f, .053f, .125f + i * .0095f, V(.003f, .031f, .004f), Hole, V(-10, 0, 0));
        Cube(t, V(.0165f, .06f, .05f), V(.007f, .02f, .048f), Bright); Pair(t, .0085f, .079f, -.046f, V(.008f, .012f, .012f), Hole); Cube(t, V(0, .079f, .155f), V(.006f, .013f, .014f), Hole); Cube(t, V(0, .081f, .1475f), V(.0045f, .006f, .003f), White); // sights
        Pair(t, .0085f, .08f, -.0528f, V(.0035f, .004f, .003f), White);
    }
    static void SmgBody(Transform t) {
        Bar(t, Gunmetal, .009f, P(-.085f, .058f, .03f, .021f), P(.215f, .058f, .03f, .021f)); Bar(t, Polymer, .006f, P(-.07f, .022f, .014f, .017f), P(.09f, .022f, .014f, .017f)); Bar(t, Blued, .004f, P(.093f, .016f, .02f, .018f), P(.162f, .016f, .02f, .018f)); Handle(t, -.02f, .012f, .125f, .025f, .062f);
        Bar(t, Polymer, .011f, P(.215f, .05f, .032f, .025f), P(.33f, .053f, .027f, .023f)); for (int i = 0; i < 4; i++) Pair(t, .0235f, .047f, .237f + i * .024f, V(.005f, .026f, .009f), Hole); Pipe(t, Blued, .098f, V2(.02f, .013f), V2(.3f, .013f), V2(.31f, .009f)); Cube(t, V(-.0125f, .098f, .205f), V(.006f, .007f, .07f), Hole);
        Pipe(t, Blued, .058f, V2(.32f, .011f), V2(.365f, .011f), V2(.366f, .016f), V2(.394f, .016f)); Pipe(t, Hole, .058f, V2(.3935f, .009f), V2(.3955f, .009f));
        Lathe(t, Blued, V2(-.007f, .016f), V2(.007f, .016f)).transform.localPosition = V(0, .125f, .29f); Pipe(t, Hole, .125f, V2(.2825f, .0115f), V2(.2975f, .0115f)); Cube(t, V(0, .124f, .29f), V(.003f, .02f, .003f), White); Bar(t, Blued, 0, P(-.045f, .088f, .014f, .009f), P(-.045f, .112f, .012f, .009f)); Pair(t, .007f, .117f, -.045f, V(.005f, .012f, .018f), Blued); // hooded front sight, rear notch
        Bar(t, Blued, .003f, P(-.082f, .058f, .024f, .015f), P(-.1f, .058f, .024f, .015f)); Tube(t, V(.017f, .058f, -.093f), .02f, .058f, Bright, false); // hinge of the folding stock
        foreach (int s in new[] { -1, 1 }) { Bar(t, Blued, 0, P(-.1f, .073f, .0055f, .004f), P(-.285f, .066f, .0055f, .004f)).transform.localPosition = V(s * .012f, 0, 0); Bar(t, Blued, 0, P(-.1f, .043f, .0055f, .004f), P(-.285f, -.02f, .0055f, .004f)).transform.localPosition = V(s * .012f, 0, 0); } Bar(t, Polymer, .005f, P(-.284f, .087f, .008f, .017f), P(-.29f, .03f, .008f, .018f), P(-.283f, -.038f, .008f, .017f));
    }
    static void ShotgunBody(Transform t) {
        Bar(t, Gunmetal, .008f, P(.005f, .058f, .03f, .021f), P(.05f, .062f, .038f, .023f), P(.245f, .066f, .037f, .023f)); Cube(t, V(.0205f, .078f, .16f), V(.007f, .022f, .07f), Bright); Cube(t, V(0, .0285f, .13f), V(.028f, .006f, .09f), Hole);
        Pipe(t, Blued, .082f, V2(.24f, .0185f), V2(.3f, .0165f), V2(.82f, .0155f), V2(.822f, .0125f)); Pipe(t, Hole, .082f, V2(.8215f, .0105f), V2(.8235f, .0105f)); Pipe(t, Blued, .044f, V2(.24f, .0145f), V2(.68f, .0145f), V2(.681f, .018f), V2(.708f, .018f), V2(.715f, .012f)); Bar(t, Gunmetal, .004f, P(.655f, .063f, .037f, .012f), P(.675f, .063f, .037f, .012f)); Ball(t, V(0, .102f, .805f), Vector3.one * .014f, Brass);
        Bar(t, Walnut, .012f, P(.012f, .054f, .025f, .0185f), P(-.05f, .03f, .024f, .0185f), P(-.105f, .012f, .031f, .02f), P(-.2f, .0f, .044f, .0215f), P(-.33f, -.012f, .058f, .0215f)); Bar(t, Polymer, .01f, P(-.329f, -.012f, .058f, .0215f), P(-.35f, -.013f, .057f, .021f));
        Bar(t, Blued, 0, P(.012f, .028f, .004f, .008f), P(.02f, .0f, .004f, .008f), P(.045f, -.01f, .004f, .008f), P(.075f, -.005f, .004f, .008f), P(.09f, .03f, .004f, .008f)); Bar(t, Bright, 0, P(.055f, .03f, .0045f, .0045f), P(.047f, .012f, .004f, .0045f), P(.052f, .0f, .0035f, .0045f));
        for (int i = 0; i < 4; i++) { var s = Root("Spare", t).transform; Shell(s, false); s.SetLocalPositionAndRotation(V(-.033f, .058f, .08f + i * .031f), Quaternion.Euler(-90, 0, 0)); } Bar(t, Polymer, 0, P(.062f, .06f, .011f, .005f), P(.192f, .063f, .011f, .005f)).transform.localPosition = V(-.026f, 0, 0); // spares on the side
    }
    static void Pump(Transform t) { Bar(t, Pale, .013f, P(.405f, .044f, .025f, .025f), P(.42f, .044f, .03f, .029f), P(.565f, .044f, .03f, .029f), P(.58f, .044f, .025f, .025f)); for (int i = 0; i < 6; i++) Bar(t, Walnut, .013f, P(.434f + i * .0225f, .044f, .0318f, .0308f), P(.443f + i * .0225f, .044f, .0318f, .0308f)); foreach (int s in new[] { -1, 1 }) Cube(t, V(s * .017f, .05f, .33f), V(.004f, .01f, .17f), Bright); }
    /// Red plastic, brass bottom. Lies along +Z, brass at the back.
    static void Shell(Transform t, bool big) { float k = big ? 1.25f : 1; Lathe(t, Brass, V2(-.03f * k, .0125f * k), V2(-.027f * k, .0125f * k), V2(-.0265f * k, .011f * k), V2(-.012f * k, .011f * k)); Lathe(t, ShellRed, V2(-.012f * k, .0108f * k), V2(.028f * k, .0108f * k), V2(.031f * k, .008f * k)); }
    static void RifleBody(Transform t) {
        Bar(t, Gunmetal, .008f, P(-.09f, .072f, .029f, .022f), P(.215f, .072f, .029f, .022f)); Bar(t, Blued, .006f, P(-.075f, .032f, .017f, .018f), P(.085f, .032f, .017f, .018f)); Bar(t, Blued, .005f, P(.088f, .02f, .03f, .02f), P(.172f, .02f, .03f, .02f)); Handle(t, -.02f, .02f, .13f, .026f, .066f);
        Bar(t, Polymer, .013f, P(.215f, .07f, .031f, .027f), P(.47f, .07f, .029f, .025f)); for (int i = 0; i < 5; i++) { Pair(t, .0258f, .078f, .248f + i * .046f, V(.005f, .012f, .03f), Hole); Pair(t, .0258f, .056f, .248f + i * .046f, V(.005f, .009f, .03f), Hole); }
        Bar(t, Blued, 0, P(-.085f, .1035f, .004f, .01f), P(.465f, .1035f, .004f, .01f)); for (int i = 0; i < 19; i++) Cube(t, V(0, .1105f, -.075f + i * .0295f), V(.022f, .008f, .015f), Blued); // rail
        Pipe(t, Blued, .07f, V2(.46f, .012f), V2(.628f, .011f)); Pipe(t, Gunmetal, .07f, V2(.505f, .019f), V2(.535f, .019f)); Pipe(t, Gunmetal, .07f, V2(.622f, .014f), V2(.628f, .0185f), V2(.7f, .0185f), V2(.705f, .015f)); foreach (float z in new[] { .643f, .66f, .677f }) Cube(t, V(0, .07f, z), V(.0385f, .013f, .0075f), Hole); Pipe(t, Hole, .07f, V2(.7045f, .0095f), V2(.7065f, .0095f)); // muzzle brake
        Bar(t, Blued, 0, P(.43f, .112f, .012f, .008f), P(.43f, .142f, .006f, .004f)); Pair(t, .0115f, .13f, .43f, V(.004f, .034f, .014f), Blued); Bar(t, Blued, 0, P(-.055f, .112f, .013f, .012f), P(-.055f, .127f, .011f, .012f)); Pair(t, .0085f, .133f, -.055f, V(.007f, .014f, .012f), Blued); // iron sights
        Pipe(t, Blued, .066f, V2(-.24f, .0155f), V2(-.088f, .0155f)); Bar(t, Polymer, .009f, P(-.15f, .062f, .025f, .019f), P(-.2f, .053f, .036f, .0195f), P(-.345f, .032f, .062f, .02f)); Bar(t, Hole, .009f, P(-.344f, .032f, .062f, .02f), P(-.36f, .031f, .06f, .0195f)); Pair(t, .0192f, .042f, -.262f, V(.004f, .034f, .07f), Blued, V(6, 0, 0)); // stock
        Cube(t, V(0, .094f, -.088f), V(.05f, .01f, .018f), Blued);
    }
    static void SniperBody(Transform t) {
        Bar(t, Walnut, .012f, P(.53f, .034f, .016f, .019f), P(.5f, .034f, .023f, .022f), P(.22f, .032f, .029f, .024f), P(.03f, .03f, .031f, .024f), P(-.05f, .03f, .026f, .021f), P(-.12f, .035f, .03f, .021f), P(-.2f, .024f, .05f, .022f), P(-.37f, .008f, .066f, .022f)); Bar(t, Polymer, .01f, P(-.369f, .008f, .066f, .022f), P(-.392f, .007f, .064f, .021f)); Bar(t, Pale, .01f, P(-.165f, .078f, .012f, .018f), P(-.31f, .076f, .014f, .018f)); // cheek rest
        Bar(t, Walnut, .009f, P(-.03f, .02f, .028f, .019f), P(-.058f, -.05f, .025f, .019f), P(-.078f, -.108f, .029f, .02f)); for (int i = 0; i < 5; i++) Pair(t, .0195f, -.03f - i * .015f, -.05f - i * .0058f, V(.004f, .0062f, .034f), new Color(.27f, .14f, .07f), V(17, 0, 0));
        Bar(t, Blued, 0, P(-.002f, .004f, .004f, .008f), P(.006f, -.022f, .004f, .008f), P(.03f, -.031f, .004f, .008f), P(.06f, -.027f, .004f, .008f), P(.072f, .006f, .004f, .008f)); Bar(t, Bright, 0, P(.036f, .006f, .0045f, .0045f), P(.028f, -.01f, .004f, .0045f), P(.034f, -.022f, .0035f, .0045f));
        Pipe(t, Gunmetal, .075f, V2(-.06f, .019f), V2(-.055f, .023f), V2(.235f, .023f), V2(.25f, .018f)); Cube(t, V(.012f, .088f, .1f), V(.024f, .02f, .085f), Hole); Pipe(t, Blued, .075f, V2(.24f, .0185f), V2(.42f, .0155f), V2(1.045f, .013f), V2(1.046f, .02f), V2(1.125f, .02f), V2(1.13f, .016f)); foreach (float z in new[] { 1.067f, 1.086f, 1.105f }) Cube(t, V(0, .075f, z), V(.0415f, .014f, .008f), Hole); Pipe(t, Hole, .075f, V2(1.1295f, .0095f), V2(1.132f, .0095f));
        const float S = .158f; Pipe(t, Polymer, S, V2(-.1f, .024f), V2(-.096f, .027f), V2(-.05f, .026f), V2(-.02f, .0175f), V2(.16f, .0175f), V2(.2f, .031f), V2(.285f, .033f), V2(.289f, .03f)); Lathe(t, Glass, .45f, V2(-.0985f, .021f), V2(-.1015f, .021f)).transform.localPosition = V(0, S, 0); Lathe(t, Glass, .45f, V2(.288f, .0275f), V2(.2905f, .0275f)).transform.localPosition = V(0, S, 0); // scope
        foreach (float z in new[] { .0f, .135f }) { Pipe(t, Blued, S, V2(z - .011f, .0215f), V2(z + .011f, .0215f)); Bar(t, Blued, 0, P(z, .092f, .011f, .012f), P(z, .142f, .011f, .01f)); } Tube(t, V(0, S + .025f, .066f), .024f, .022f, Gunmetal, false); Tube(t, V(.026f, S, .066f), .022f, .02f, Gunmetal).transform.localEulerAngles = V(0, 0, 90); Pipe(t, Gunmetal, S, V2(.045f, .0195f), V2(.087f, .0195f));
        Cube(t, V(0, .012f, .465f), V(.034f, .02f, .03f), Blued); foreach (int s in new[] { -1, 1 }) { var l = Root("Leg", t).transform; l.SetLocalPositionAndRotation(V(s * .014f, .008f, .465f), Quaternion.LookRotation(V(s * .3f, -.82f, .42f))); Lathe(l, Blued, V2(0, .0075f), V2(.12f, .0075f), V2(.121f, .0055f), V2(.215f, .0055f)); Lathe(l, Hole, V2(.205f, .0095f), V2(.232f, .0095f)); } // bipod
    }
    static void Bolt(Transform t) { // around its own axis, so it can turn
        Lathe(t, Bright, V2(-.082f, .0125f), V2(-.076f, .0155f), V2(-.02f, .0155f), V2(-.019f, .0135f), V2(.15f, .0135f)); Lathe(t, Bright, V2(0, .006f), V2(.052f, .0055f)).transform.SetLocalPositionAndRotation(V(.01f, 0, -.05f), Quaternion.LookRotation(V(.86f, -.42f, -.25f))); Ball(t, V(.061f, -.026f, -.064f), Vector3.one * .029f, Hole);
    }

    // ---------- the four from the battle royale ----------
    /// One more moving part, for guns that need more than a slide and a magazine.
    static Transform Bit(GunRig r, Transform on, string kit, System.Action<Transform> make) { var b = Root("Bit", on).transform; if (!Batch.Have(kit, b)) { make(b); Batch.Kit(kit, b); } r.bits.Add(b); return b; }

    static void CannonBody(Transform t) { // a seven-shot revolver for people with big hooves
        Bar(t, Nickel, .005f, P(-.03f, .113f, .0105f, .014f), P(.13f, .113f, .0105f, .014f)); Bar(t, Nickel, .007f, P(-.034f, .052f, .03f, .017f), P(-.02f, .066f, .047f, .021f), P(.013f, .062f, .053f, .022f)); Bar(t, Nickel, .004f, P(.0f, .01f, .009f, .014f), P(.13f, .01f, .009f, .014f)); Bar(t, Nickel, .007f, P(.121f, .062f, .06f, .02f), P(.152f, .066f, .055f, .021f)); // the frame, with a window for the cylinder
        Pipe(t, Nickel, .087f, V2(.145f, .0255f), V2(.348f, .0255f), V2(.349f, .029f), V2(.37f, .029f), V2(.375f, .024f)); Pipe(t, Hole, .087f, V2(.3745f, .0165f), V2(.3765f, .0165f)); Bar(t, Nickel, .006f, P(.148f, .049f, .02f, .014f), P(.325f, .049f, .02f, .014f), P(.345f, .056f, .012f, .012f)); Pipe(t, Bright, .046f, V2(.15f, .0075f), V2(.322f, .0075f), V2(.334f, .005f)); // barrel, and the weight under it
        Bar(t, Blued, .002f, P(-.028f, .1245f, .004f, .008f), P(.365f, .1245f, .004f, .008f)); for (int i = 0; i < 5; i++) Cube(t, V(0, .116f, .178f + i * .036f), V(.0165f, .009f, .021f), Hole); Bar(t, Hole, 0, P(.325f, .13f, .004f, .004f), P(.35f, .138f, .012f, .004f), P(.362f, .138f, .012f, .004f)); Cube(t, V(0, .143f, .3485f), V(.0055f, .01f, .006f), Orange); Pair(t, .0075f, .133f, -.02f, V(.006f, .014f, .014f), Hole); // rib and sights
        Bar(t, Walnut, .01f, P(-.024f, .032f, .025f, .019f), P(-.04f, -.018f, .023f, .0195f), P(-.06f, -.07f, .026f, .021f), P(-.079f, -.12f, .032f, .023f)); Bar(t, Brass, .008f, P(-.0785f, -.119f, .0325f, .0235f), P(-.083f, -.132f, .03f, .021f)); foreach (int s in new[] { -1, 1 }) { Lathe(t, Brass, V2(0, .0105f), V2(.004f, .008f)).transform.SetLocalPositionAndRotation(V(s * .0185f, .004f, -.03f), Quaternion.Euler(0, s * 90, 0)); for (int i = 0; i < 5; i++) Cube(t, V(s * .0208f, -.03f - i * .016f, -.046f - i * .0062f), V(.004f, .0055f, .034f), new Color(.27f, .14f, .07f), V(20, 0, 0)); }
        Trigger(t, .008f, .008f, .078f); Cube(t, V(-.0225f, .078f, .0f), V(.005f, .014f, .02f), Bright); // thumb latch
    }
    static void Hammer(Transform t) { Bar(t, Blued, .002f, P(0, -.012f, .011f, .0065f), P(-.008f, .018f, .009f, .0065f), P(-.012f, .036f, .0065f, .0065f), P(-.034f, .045f, .0045f, .008f)); for (int i = 0; i < 3; i++) Cube(t, V(0, .0475f - i * .0015f, -.031f + i * .006f), V(.017f, .003f, .003f), Hole); }
    static void Cylinder(Transform t) {
        LatheN(t, Bright, 0, 14, V2(.02f, .039f), V2(.024f, .042f), V2(.108f, .042f), V2(.116f, .036f)); Lathe(t, Blued, V2(.012f, .009f), V2(.12f, .009f));
        for (int i = 0; i < 7; i++) { var q = Quaternion.Euler(0, 0, i * 360 / 7f); Lathe(t, Hole, V2(.1125f, .0095f), V2(.1165f, .0095f)).transform.localPosition = q * V(0, .027f, 0); Lathe(t, Nickel, V2(.05f, .004f), V2(.055f, .0095f), V2(.112f, .0095f)).transform.localPosition = q * Quaternion.Euler(0, 0, 180 / 7f) * V(0, .0375f, 0); }
    }
    static void Rounds(Transform t) { for (int i = 0; i < 7; i++) { var o = Quaternion.Euler(0, 0, i * 360 / 7f) * V(0, .027f, 0); Lathe(t, Brass, V2(.0155f, .0115f), V2(.0185f, .0115f), V2(.0186f, .009f), V2(.075f, .009f)).transform.localPosition = o; Lathe(t, Pale, V2(.075f, .0088f), V2(.09f, .006f), V2(.095f, .002f)).transform.localPosition = o; Lathe(t, Hole, V2(.0148f, .004f), V2(.0156f, .004f)).transform.localPosition = o; } }

    static void EweziBody(Transform t) { // a shoebox that spits
        Bar(t, Gunmetal, .006f, P(-.115f, .056f, .031f, .021f), P(.15f, .056f, .031f, .021f)); Bar(t, Blued, .005f, P(-.117f, .088f, .008f, .0165f), P(.145f, .088f, .008f, .0165f)); Bar(t, Hole, 0, P(-.01f, .0945f, .0025f, .005f), P(.1f, .0945f, .0025f, .005f)); Bar(t, Polymer, .006f, P(-.112f, .056f, .034f, .0225f), P(-.124f, .056f, .034f, .0225f));
        for (int i = 0; i < 3; i++) Pair(t, .0215f, .047f, -.088f + i * .032f, V(.004f, .04f, .012f), Blued); Pair(t, .0215f, .044f, .118f, V(.004f, .034f, .034f), Blued); // pressed ribs, so the tin stays straight
        Bar(t, Polymer, .007f, P(.002f, .03f, .034f, .02f), P(-.002f, -.09f, .031f, .02f), P(-.003f, -.128f, .034f, .0215f)); for (int i = 0; i < 6; i++) Pair(t, .0205f, -.008f - i * .017f, 0, V(.004f, .0065f, .044f), Gunmetal); Cube(t, V(0, -.03f, -.035f), V(.016f, .075f, .008f), Bright, V(-3, 0, 0)); Trigger(t, .032f, .024f, .07f);
        Bar(t, Polymer, .008f, P(.09f, .02f, .017f, .021f), P(.15f, .02f, .017f, .021f)); Pipe(t, Blued, .056f, V2(.148f, .0215f), V2(.168f, .0215f), V2(.169f, .0125f), V2(.212f, .0125f), V2(.215f, .0105f)); for (int i = 0; i < 4; i++) Cube(t, Quaternion.Euler(0, 0, 45 + i * 90) * V(0, .0205f, 0) + V(0, .056f, .158f), V(.008f, .008f, .021f), Gunmetal, V(0, 0, 45 + i * 90)); Pipe(t, Hole, .056f, V2(.2145f, .0075f), V2(.2165f, .0075f));
        Pair(t, .011f, .106f, .128f, V(.004f, .024f, .016f), Blued); Cube(t, V(0, .104f, .128f), V(.004f, .018f, .004f), White); Pair(t, .011f, .106f, -.098f, V(.004f, .024f, .018f), Blued); Cube(t, V(0, .099f, -.098f), V(.022f, .01f, .012f), Blued); // ears over both sights
        Tube(t, V(-.018f, .032f, -.129f), .026f, .006f, Bright, false).transform.localEulerAngles = V(0, 0, 90); var tag = Root("Tag", t).transform; tag.SetLocalPositionAndRotation(V(-.024f, .0f, -.132f), Quaternion.Euler(0, 82, 8)); Plate(tag, TagYellow, .005f, .15f, new Vector2(-.009f, .03f), new Vector2(.009f, .03f), new Vector2(.021f, .008f), new Vector2(.021f, -.034f), new Vector2(-.021f, -.034f), new Vector2(-.021f, .008f)); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Cube(tag, V(0, -.008f - i * .013f, s * .003f), V(.026f, .005f, .002f), Hole); // somebody's ear tag
    }

    static void RamBody(Transform t) { // half rifle, half battering ram: a log with iron bands
        Bar(t, Gunmetal, .008f, P(-.105f, .07f, .034f, .024f), P(.2f, .07f, .034f, .024f)); Bar(t, Blued, .006f, P(-.09f, .028f, .018f, .02f), P(.1f, .028f, .018f, .02f)); Bar(t, Blued, .005f, P(.1f, .014f, .036f, .0225f), P(.196f, .014f, .036f, .0225f)); Bar(t, Blued, .004f, P(-.1f, .105f, .006f, .013f), P(.19f, .105f, .006f, .013f)); for (int i = 0; i < 4; i++) Pair(t, .0245f, .07f, -.078f + i * .017f, V(.003f, .038f, .006f), Hole, V(-12, 0, 0));
        Pipe(t, Walnut, .068f, V2(.198f, .033f), V2(.208f, .039f), V2(.5f, .039f), V2(.51f, .033f)); for (int i = 0; i < 3; i++) { float z = .226f + i * .128f; Pipe(t, Blued, .068f, V2(z - .013f, .0425f), V2(z + .013f, .0425f)); foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Ball(t, V(s * .0395f, .068f + k * .013f, z), Vector3.one * .0105f, Brass); } for (int i = 0; i < 2; i++) Pair(t, .037f, .068f, .29f + i * .128f, V(.004f, .005f, .07f), Pale); // grain
        Pipe(t, Blued, .068f, V2(.5f, .0165f), V2(.745f, .0145f)); Pipe(t, Gunmetal, .068f, V2(.735f, .017f), V2(.742f, .0225f), V2(.822f, .0225f), V2(.828f, .018f)); foreach (float z in new[] { .76f, .781f, .802f }) Cube(t, V(0, .068f, z), V(.0465f, .015f, .009f), Hole); Pipe(t, Hole, .068f, V2(.8275f, .0115f), V2(.8295f, .0115f));
        var h = Root("Ram", t).transform; h.localPosition = V(0, .07f, .565f); h.localScale = Vector3.one * 1.3f; RamHead(h);
        Bar(t, Blued, 0, P(.7f, .09f, .012f, .008f), P(.7f, .128f, .006f, .004f)); Pair(t, .0115f, .116f, .7f, V(.004f, .032f, .014f), Blued); Bar(t, Blued, 0, P(-.07f, .112f, .014f, .012f), P(-.07f, .124f, .012f, .012f)); Pair(t, .0085f, .131f, -.07f, V(.007f, .015f, .013f), Blued);
        Bar(t, Walnut, .012f, P(-.1f, .064f, .032f, .021f), P(-.155f, .048f, .029f, .021f), P(-.225f, .03f, .047f, .023f), P(-.355f, .012f, .068f, .024f)); Bar(t, Brass, .01f, P(-.353f, .012f, .069f, .0245f), P(-.37f, .011f, .067f, .023f)); Pair(t, .0235f, .022f, -.29f, V(.004f, .022f, .06f), Brass, V(5, 0, 0));
        Bar(t, Walnut, .009f, P(-.03f, .02f, .029f, .02f), P(-.058f, -.05f, .026f, .02f), P(-.08f, -.115f, .03f, .021f)); for (int i = 0; i < 5; i++) Pair(t, .0205f, -.03f - i * .016f, -.05f - i * .006f, V(.004f, .0065f, .035f), new Color(.27f, .14f, .07f), V(17, 0, 0)); Trigger(t, .0f, .014f, .072f);
    }
    /// The little ram the gun is named after, carved out of a chair leg. Faces +Z, the barrel comes out of its mouth.
    static void RamHead(Transform t) {
        Bar(t, Pale, .012f, P(-.045f, .0f, .034f, .028f), P(-.005f, .006f, .038f, .031f), P(.035f, -.004f, .029f, .025f), P(.066f, -.01f, .021f, .02f), P(.074f, -.011f, .017f, .016f)); Ball(t, V(0, .04f, -.012f), V(.05f, .03f, .052f), White); Pair(t, .0085f, .005f, .0725f, V(.006f, .006f, .006f), Hole);
        foreach (int s in new[] { -1, 1 }) {
            Ball(t, V(s * .0235f, .02f, .028f), Vector3.one * .023f, White); Ball(t, V(s * .029f, .02f, .0365f), Vector3.one * .012f, Black); Cube(t, V(s * .023f, .0335f, .031f), V(.022f, .005f, .02f), Walnut, V(12, 0, s * -20)); // cross about something
            var a = new Vector4[11]; for (int i = 0; i < a.Length; i++) { float k = i / 10f, q = (75 + k * 390) * Mathf.Deg2Rad, r = Mathf.Lerp(.05f, .021f, k); a[i] = P(-.022f + Mathf.Cos(q) * r, .004f + Mathf.Sin(q) * r, Mathf.Lerp(.0135f, .0035f, k), Mathf.Lerp(.0125f, .005f, k)); } var h = Bar(t, Horn, .004f, a).transform; h.SetLocalPositionAndRotation(V(s * .036f, 0, 0), Quaternion.Euler(0, s * -9, s * -7));
            for (int i = 1; i < 6; i++) { var c = a[i]; Cube(h, V(0, c.y, c.x), V(c.w * 2.12f, c.z * 2.12f, .004f), Pale, V(Mathf.Atan2(c.y - .004f, c.x + .022f) * -Mathf.Rad2Deg - 90, 0, 0)); }
        }
    }

    static void ShearsBody(Transform t) { // a marksman's rifle on one end, sheep shears on the other. Nobody asked for either
        Bar(t, Gunmetal, .008f, P(-.085f, .07f, .028f, .02f), P(.205f, .07f, .028f, .02f)); Bar(t, Blued, .006f, P(-.07f, .032f, .016f, .017f), P(.09f, .032f, .016f, .017f)); Bar(t, Blued, .005f, P(.093f, .02f, .029f, .0185f), P(.178f, .02f, .029f, .0185f)); Handle(t, -.02f, .02f, .13f, .026f, .066f);
        Bar(t, BarnRed, .012f, P(.205f, .066f, .029f, .024f), P(.26f, .066f, .028f, .023f), P(.45f, .068f, .022f, .02f)); for (int i = 0; i < 4; i++) Pair(t, .0215f - i * .0006f, .07f, .245f + i * .05f, V(.006f, .013f, .034f), Hole); Bar(t, Bright, .003f, P(.448f, .069f, .023f, .021f), P(.462f, .069f, .022f, .02f));
        Pipe(t, Blued, .072f, V2(.455f, .0135f), V2(.74f, .0115f), V2(.925f, .0105f)); foreach (float z in new[] { .52f, .57f, .62f, .67f }) Pipe(t, Gunmetal, .072f, V2(z, .0145f), V2(z + .012f, .0145f)); Pipe(t, Hole, .072f, V2(.9245f, .0065f), V2(.9265f, .0065f)); Pipe(t, Gunmetal, .072f, V2(.735f, .018f), V2(.742f, .021f), V2(.787f, .021f), V2(.794f, .016f)); // barrel, and the collar the blades turn in
        Pair(t, .0165f, .072f, .765f, V(.018f, .017f, .017f), Brass, V(45, 0, 0));
        Bar(t, Bright, .003f, P(-.07f, .082f, .0085f, .01f), P(-.18f, .092f, .008f, .01f), P(-.27f, .086f, .008f, .01f), P(-.335f, .058f, .008f, .01f), P(-.352f, .008f, .008f, .01f), P(-.325f, -.038f, .008f, .01f), P(-.27f, -.05f, .008f, .01f), P(-.2f, -.018f, .008f, .01f), P(-.13f, .028f, .008f, .01f), P(-.07f, .042f, .0085f, .01f)); // the stock is the spring end of a pair of shears
        Bar(t, BarnRed, .008f, P(-.14f, .101f, .013f, .017f), P(-.25f, .1f, .013f, .017f)); Bar(t, Polymer, .007f, P(-.352f, .068f, .012f, .018f), P(-.3685f, .01f, .012f, .019f), P(-.345f, -.045f, .012f, .018f));
        Bar(t, Blued, 0, P(-.075f, .101f, .004f, .01f), P(.2f, .101f, .004f, .01f)); for (int i = 0; i < 9; i++) Cube(t, V(0, .1075f, -.062f + i * .0295f), V(.022f, .007f, .015f), Blued);
        const float S = .157f; Pipe(t, Polymer, S, V2(-.075f, .021f), V2(-.071f, .0245f), V2(-.03f, .0235f), V2(-.008f, .0165f), V2(.115f, .0165f), V2(.14f, .0275f), V2(.235f, .0295f), V2(.239f, .0265f)); Lathe(t, Glass, .45f, V2(-.0735f, .0185f), V2(-.0765f, .0185f)).transform.localPosition = V(0, S, 0); Lathe(t, Glass, .45f, V2(.238f, .0245f), V2(.2405f, .0245f)).transform.localPosition = V(0, S, 0); // a shorter, fatter scope than the sniper's
        Pipe(t, BarnRed, S, V2(.205f, .0305f), V2(.219f, .0305f)); foreach (float z in new[] { .006f, .1f }) { Pipe(t, Blued, S, V2(z - .01f, .0205f), V2(z + .01f, .0205f)); Bar(t, Blued, 0, P(z, .108f, .011f, .012f), P(z, .143f, .011f, .01f)); } Tube(t, V(0, S + .022f, .053f), .022f, .02f, Gunmetal, false); Tube(t, V(.022f, S, .053f), .02f, .018f, Gunmetal).transform.localEulerAngles = V(0, 0, 90);
    }
    /// The upper blade, ground sharp. The lower one is the same thing upside down.
    static void Blade(Transform t) { Bar(t, Bright, .003f, P(-.008f, .02f, .011f, .0055f), P(.03f, .031f, .012f, .0055f), P(.12f, .046f, .0145f, .0045f), P(.21f, .04f, .008f, .003f), P(.25f, .031f, .001f, .002f)); Bar(t, White, 0, P(.04f, .0215f, .002f, .0035f), P(.12f, .0315f, .002f, .003f), P(.235f, .032f, .0012f, .0018f)); }

    /// The flash at the muzzle: a pointy star, brightest in the middle. Points along +Z.
    public static GameObject MuzzleFlash(Transform parent) {
        var g = Root("Flash", parent); if (Batch.Have("Flash", g.transform)) return g; var t = g.transform; Color hot = new Color(1f, .97f, .75f), warm = new Color(1f, .74f, .2f);
        Lathe(t, warm, 1, V2(-.01f, .012f), V2(.04f, .042f), V2(.19f, .001f)); Lathe(t, hot, 1, V2(.0f, .02f), V2(.05f, .05f), V2(.12f, .001f)); for (int i = 0; i < 5; i++) { float a = i * 72; Lathe(t, warm, 1, V2(0, .02f), V2(.03f, .018f), V2(i % 2 == 0 ? .13f : .1f, .001f)).transform.SetLocalPositionAndRotation(V(0, 0, .025f), Quaternion.Euler(0, 0, a) * Quaternion.Euler(-68, 0, 0)); }
        Batch.Kit("Flash", t); return g;
    }
    /// An empty case. kind 0 brass, 1 long brass, 2 a red shotgun shell.
    public static GameObject Casing(int kind, Transform parent) {
        var g = Root("Casing", parent); string k = "Casing" + kind; if (Batch.Have(k, g.transform)) return g;
        if (kind == 2) Shell(g.transform, false); else { float l = kind == 1 ? .03f : .014f, r = kind == 1 ? .0065f : .0058f; Lathe(g.transform, Brass, V2(-l, r), V2(l * .55f, r), V2(l, kind == 1 ? r * .65f : r)); } Batch.Kit(k, g.transform); return g;
    }
}

/// Moves the parts of a gun. Whoever holds it calls Fire for each shot and Tick every frame.
public class GunRig : MonoBehaviour {
    public readonly System.Collections.Generic.List<Transform> bits = new System.Collections.Generic.List<Transform>(); // the hand cannon's rounds, the shears' two blades
    public Item item; public Transform slide, mag; public Vector3 muzzle, port, magOut, pivot; public float back;
    Vector3 mag0; float shotAt = -9, doneAt = -9; bool shell, dumped, reloading, wasEmpty, still; GameObject flash; int shotFrame = -1;
    public Vector3 Muzzle => transform.TransformPoint(muzzle);
    public void Begin() { mag0 = mag.localPosition; slide.localPosition = pivot; foreach (var t in new[] { slide, mag }) foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; foreach (var t in bits) foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } // small parts, the frame's shadow is enough

    public void Fire(float big = 1) { // pellets of one shot arrive together
        if (shotFrame == Time.frameCount) return; shotFrame = Time.frameCount; shotAt = Time.time; shell = true; still = false; if (!flash) { flash = Models.MuzzleFlash(transform); foreach (var t in flash.GetComponentsInChildren<Transform>()) t.gameObject.layer = gameObject.layer; foreach (var r in flash.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        flash.transform.localPosition = muzzle; flash.transform.localEulerAngles = new Vector3(0, 0, Random.value * 360); flash.transform.localScale = Vector3.one * (item == Item.Shotgun || item == Item.Sniper ? 1.7f : item == Item.Cannon || item == Item.Ram || item == Item.Shears ? 1.4f : item == Item.Rifle ? 1.15f : item == Item.Ewezi ? .75f : .85f) * big * Random.Range(.85f, 1.15f); flash.SetActive(true);
    }
    /// 0 to 1 between a and b, stays there till c, back to 0 at d.
    static float Pulse(float t, float a, float b, float c, float d) => t <= a || t >= d ? 0 : t < b ? (t - a) / (b - a) : t <= c ? 1 : 1 - Mathf.SmoothStep(0, 1, (t - c) / (d - c));

    /// reload: 0 to 1 while reloading, otherwise -1. empty: nothing left to shoot. vel: how fast the holder moves, for the flying cases.
    public void Tick(float reload, bool empty, Vector3 vel, bool cases = true) {
        float now = Time.time, t = now - shotAt; bool rest = reload < 0 && !reloading && !empty && t > 1.2f && now - doneAt > .2f; if (rest && still) return; still = rest; if (flash && flash.activeSelf && t > .045f) flash.SetActive(false);
        // the times match the sounds in AudioSynth.cs: pump back at .37 and forward at .49, bolt open at .62 and closed at .78
        float k = 0, turn = 0, out_ = 0, R = reload >= 0 ? G.Gun(item).reload : 0;
        switch (item) {
            case Item.Pistol: k = Pulse(t, 0, .025f, .04f, .11f); break;
            case Item.Smg: k = Pulse(t, 0, .014f, .02f, .055f); break;
            case Item.Rifle: k = Pulse(t, 0, .018f, .028f, .08f); break;
            case Item.Shotgun: k = Pulse(t, .27f, .37f, .4f, .49f); out_ = .36f; break;
            case Item.Sniper: k = Pulse(t, .55f, .62f, .67f, .78f); turn = Pulse(t, .48f, .55f, .78f, .85f); out_ = .61f; break;
            case Item.Cannon: k = Pulse(t, 0, .012f, .12f, .28f); turn = t < .28f ? Mathf.SmoothStep(0, 1, (t - .12f) / .16f) : 0; shell = false; break; // the hammer drops, and brings the next round round on its way back up. Its brass stays in till you reload
            case Item.Ewezi: k = Pulse(t, 0, .012f, .016f, .044f); break;
            case Item.Ram: k = Pulse(t, 0, .024f, .036f, .11f); break;
            case Item.Shears: k = Pulse(t, 0, .02f, .034f, .1f); break;
        }
        if (shell && t >= out_) { shell = false; if (cases) Casings.Throw(item == Item.Shotgun ? 2 : item == Item.Pistol || item == Item.Smg || item == Item.Ewezi ? 0 : 1, transform.TransformPoint(port), transform.rotation, vel); }

        // reload: the old magazine leaves at once, the new one clicks in exactly at the end, and the slide runs home with the clack just after
        if (item == Item.Cannon) { Revolver(reload, R, k, turn, vel, cases); return; } bool locks = item == Item.Pistol || item == Item.Ram || item == Item.Shears; // stays open when it's empty
        if (reload >= 0) {
            if (!reloading) { reloading = true; wasEmpty = empty; } float s = reload * R, open = Mathf.Clamp01((s - .05f) / .13f);
            if (item == Item.Shotgun) { const int N = 5; float u = Mathf.InverseLerp(.1f, .97f, reload) * N, f = u % 1; bool on = u > 0 && u < N; if (mag.gameObject.activeSelf != on) mag.gameObject.SetActive(on); mag.localPosition = mag0 + Vector3.Lerp(magOut, new Vector3(0, .012f, .05f), Mathf.SmoothStep(0, 1, f / .75f)); mag.localEulerAngles = new Vector3(Mathf.Lerp(-50, 0, f / .6f), 0, 0); k = Mathf.Max(k, open); }
            else { float gone = Mathf.Clamp01(s / .24f), come = Mathf.InverseLerp(.6f, 1, reload); bool on = gone < 1 || come > 0; if (mag.gameObject.activeSelf != on) mag.gameObject.SetActive(on); float away = come > 0 ? Mathf.Pow(1 - come, 1.6f) : gone * gone; mag.localPosition = mag0 + magOut * away; mag.localEulerAngles = new Vector3(come > 0 ? away * 14 : gone * -10, 0, 0); if (item == Item.Sniper || locks && wasEmpty) k = Mathf.Max(k, open); if (item == Item.Sniper) turn = Mathf.Max(turn, Mathf.Clamp01(s / .06f)); }
        } else {
            if (reloading) { reloading = false; doneAt = now; mag.localPosition = mag0; mag.localEulerAngles = Vector3.zero; bool on = item != Item.Shotgun; if (mag.gameObject.activeSelf != on) mag.gameObject.SetActive(on); }
            float d = now - doneAt; if (d < .12f) { bool open = item == Item.Shotgun || item == Item.Sniper || locks && wasEmpty; k = Mathf.Max(k, open ? 1 - Mathf.Clamp01(d / .085f) : Pulse(d, 0, .04f, .05f, .085f)); if (item == Item.Sniper) turn = Mathf.Max(turn, 1 - Mathf.Clamp01((d - .06f) / .06f)); }
            else if (empty && locks && t > .02f) k = 1; // out: the slide stays back
        }
        slide.localPosition = pivot + new Vector3(0, 0, -back * k); if (item == Item.Sniper) slide.localEulerAngles = new Vector3(0, 0, 62 * turn);
        if (item == Item.Shears) { float snip = Pulse(t, .01f, .05f, .07f, .24f); for (int i = 0; i < 2; i++) bits[i].localRotation = Quaternion.Euler(0, 0, i * 180) * Quaternion.Euler(11 * snip, 0, 0); } // snip
    }
    /// The hand cannon: cylinder out to the side, brass on the floor, seven new ones in at once, and back with a spin.
    void Revolver(float reload, float R, float k, float turn, Vector3 vel, bool cases) {
        float open = 0, spin = turn * 360 / 7; bool full = true;
        if (reload >= 0) {
            if (!reloading) { reloading = true; dumped = false; } float s = reload * R; open = Mathf.SmoothStep(0, 1, s / .18f) * (1 - Mathf.SmoothStep(0, 1, (s - R + .16f) / .14f)); k = 0;
            if (!dumped && s > .3f) { dumped = true; if (cases) for (int i = 0; i < 7; i++) Casings.Throw(1, mag.TransformPoint(Quaternion.Euler(0, 0, i * 51) * new Vector3(0, .027f, .01f)), transform.rotation * Quaternion.Euler(0, 180, 0), vel); }
            float come = Mathf.InverseLerp(.42f, .78f, reload); full = s < .3f || come > 0; bits[0].localPosition = new Vector3(0, .05f * (1 - come) * (dumped ? 1 : 0), dumped ? -.2f * Mathf.Pow(1 - come, 1.5f) : -.012f * Mathf.InverseLerp(.18f, .3f, s)); spin = 720 * Mathf.SmoothStep(0, 1, (s - R * .8f) / (R * .2f));
        } else if (reloading) { reloading = false; doneAt = Time.time; bits[0].localPosition = Vector3.zero; }
        if (bits[0].gameObject.activeSelf != full) bits[0].gameObject.SetActive(full);
        mag.localPosition = mag0 + new Vector3(-.068f, -.03f, 0) * open; mag.localEulerAngles = new Vector3(0, 0, spin); slide.localEulerAngles = new Vector3(38 * k, 0, 0);
    }
}

/// Empty cases flying out of guns. A fixed number of them, used over and over.
public class Casings : MonoBehaviour {
    const int MAX = 30; const float LIFE = .9f; static Casings I; struct Bit { public Transform t; public Vector3 vel, spin; public float end; }
    readonly Bit[][] bits = { new Bit[MAX], new Bit[MAX], new Bit[MAX / 3] }; readonly int[] next = new int[3]; int flying;
    public static void Throw(int kind, Vector3 at, Quaternion gun, Vector3 vel) {
        var cam = Camera.main; if (!cam || (cam.transform.position - at).sqrMagnitude > 400) return; if (!I) I = new GameObject("Casings").AddComponent<Casings>(); // too small to see further off
        var l = I.bits[kind]; int n = I.next[kind]; I.next[kind] = (n + 1) % l.Length; ref var b = ref l[n]; if (!b.t) { b.t = Models.Casing(kind, I.transform).transform; foreach (var r in b.t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        b.t.SetPositionAndRotation(at, gun); b.t.localScale = Vector3.one; b.vel = vel + gun * new Vector3(Random.Range(1.3f, 2f), Random.Range(1.5f, 2.3f), Random.Range(-.7f, .1f)); b.spin = new Vector3(Random.Range(-900, 900), Random.Range(300, 1200), 0); b.end = Time.time + LIFE; if (!b.t.gameObject.activeSelf) b.t.gameObject.SetActive(true); I.enabled = true;
    }
    void Update() {
        float now = Time.time, dt = Time.deltaTime; bool any = false;
        foreach (var l in bits) for (int i = 0; i < l.Length; i++) { ref var b = ref l[i]; if (!b.t || !b.t.gameObject.activeSelf) continue; if (now > b.end) { b.t.gameObject.SetActive(false); continue; } any = true; b.vel.y -= 13 * dt; b.t.position += b.vel * dt; b.t.Rotate(b.spin * dt); float left = b.end - now; if (left < .2f) b.t.localScale = Vector3.one * (left / .2f); }
        if (!any) enabled = false;
    }
}
