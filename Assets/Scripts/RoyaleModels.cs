// Things only the battle royale has: chests, supply drops, gliders, hats, and what you heal yourself with. The four guns are in Guns.cs.
// Every model is built once and shared (Batch.Kit). What moves by itself (a lid, a parachute) switches itself off when it's done.
using System.Collections.Generic;
using UnityEngine;

public static class RoyaleModels {
    static Mesh haze; static readonly Dictionary<Color, Material> hazes = new Dictionary<Color, Material>();
    /// Coloured mist on the ground, thick in the middle and gone at the edge
    public static Transform Haze(Transform parent, Color c, float size) {
        if (!haze) {
            const int N = 24, R = 7; var v = new List<Vector3>(); var col = new List<Color>(); var tri = new List<int>(); foreach (var (y, r, a) in new[] { (.03f, 1f, .7f), (.1f, .88f, .24f), (.17f, .74f, .2f), (.25f, .58f, .15f) }) { // a few sheets over each other look like mist from the side too
                int b = v.Count; for (int k = 0; k <= R; k++) for (int i = 0; i < N; i++) { float u = k / (float)R, q = i * 6.2832f / N; v.Add(new Vector3(Mathf.Cos(q) * u * r, y, Mathf.Sin(q) * u * r)); col.Add(new Color(1, 1, 1, a * Mathf.Pow(1 - u * u, 2))); }
                for (int k = 0; k < R; k++) for (int i = 0; i < N; i++) { int j = (i + 1) % N, o = b + k * N; tri.AddRange(new[] { o + i, o + j, o + N + i, o + j, o + N + j, o + N + i }); } }
            haze = new Mesh { name = "Haze" }; haze.SetVertices(v); haze.SetColors(col); haze.SetTriangles(tri, 0); haze.RecalculateBounds();
        }
        if (!hazes.TryGetValue(c, out var m) || !m) hazes[c] = m = new Material(Shader.Find("Sprites/Default")) { color = c }; // the one shader every copy of the game has that can fade within one shape
        var g = Models.Root("Haze", parent); g.AddComponent<Own>(); g.transform.localScale = new Vector3(size, 1, size); g.AddComponent<MeshFilter>().sharedMesh = haze; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; return g.transform;
    }
    /// A closed chest, origin on the ground, front to +Z. It glows a bit, so you'll find it
    public static GameObject Chest(Transform parent) => Models.Chest(parent);
    /// The same chest, open and empty from now on. Just built: then it was open already, and nothing moves
    public static void Open(GameObject chest) { if (chest && chest.TryGetComponent<ChestLid>(out var l)) l.Open(); }
    /// A supply drop, origin at the bottom. falling: with its parachute
    public static GameObject Crate(Transform parent) => Models.Crate(parent);
    public static void Falling(GameObject crate, bool falling) { if (crate && crate.TryGetComponent<Parachute>(out var p)) p.Set(falling); }
    /// What you glide in on, origin at the sheep's feet
    public static GameObject Glider(Transform parent, Color team) => Models.Glider(parent, team);
    /// Where the glider's handles are, from the sheep's feet
    public static Vector3 Handle(int side) => new Vector3(side * .6f, 1.62f, .16f);
    /// A thing to heal with, or a hat, lying about. Origin in the middle of the thing's base
    public static GameObject Thing(Item i, Transform parent) => Models.Thing(i, parent);
    /// How tall a thing is, to hold it by the middle
    public static float Tall(Item i) => i == Item.Bandage ? .3f : i == Item.Mini ? .34f : i == Item.Big ? .5f : i == Item.Bucket ? .36f : .5f;
    /// Models.Weapon comes here for things. In front of your own eyes they're smaller and held by the middle, so they don't hide the view
    public static GameObject InHand(Item i, Transform parent) {
        if (!parent || !parent.GetComponentInParent<Camera>()) return Thing(i, parent);
        var g = Models.Root("W_" + i, parent); float s = i == Item.Big ? .5f : i >= Item.Bucket ? .55f : .62f; var t = Thing(i, g.transform).transform; t.localScale = Vector3.one * s; t.localPosition = new Vector3(-.03f, .03f - Tall(i) * s / 2, .06f); t.localEulerAngles = new Vector3(0, i == Item.Big ? 200 : i >= Item.Bucket ? 150 : 190, 0); return g;
    }
    /// Puts hat 1 (bucket) or 2 (knight's helm) on a head pivot, a Doll's for instance
    public static void Hat(Transform head, int hat) => Models.Hat(head, hat);
}

public static partial class Models {
    static readonly Color Plank = new Color(.56f, .34f, .17f), PlankDark = new Color(.42f, .24f, .12f), Iron = new Color(.3f, .31f, .37f), Tin = new Color(.68f, .72f, .78f), TinDark = new Color(.47f, .5f, .57f), Gilt = new Color(1f, .76f, .16f), GiltDark = new Color(.8f, .48f, .08f), Cream = new Color(.98f, .94f, .84f), Cross = new Color(.92f, .13f, .15f), MiniBlue = new Color(.06f, .44f, 1f), Potion = new Color(.1f, .2f, .92f), PotionLight = new Color(.55f, .8f, 1f), Cork = new Color(.78f, .56f, .33f);
    static Vector2 XY(float x, float y) => new Vector2(x, y);
    /// A lathe that stands up: points are (height, radius).
    static GameObject Pot(Transform p, Color c, float emit, int n, params Vector2[] prof) { var o = LatheN(p, c, emit, n, prof); o.transform.localEulerAngles = V(-90, 0, 0); return o; }
    static GameObject RedCross(Transform p, float r, float thick, float emit = .15f) { float w = r * .36f; return Plate(p, Cross, thick, emit, XY(-w, r), XY(w, r), XY(w, w), XY(r, w), XY(r, -w), XY(w, -w), XY(w, -r), XY(-w, -r), XY(-w, -w), XY(-r, -w), XY(-r, w), XY(-w, w)); }

    // ---------- things ----------
    public static GameObject Thing(Item i, Transform parent) {
        var g = Root(i.ToString(), parent); var t = g.transform; string kit = "T_" + i; if (Batch.Have(kit, t)) return g;
        switch (i) {
            case Item.Bandage: { // a roll of wool lying on its side, with a loose end
                var r = Root("Roll", t).transform; r.localPosition = V(0, .15f, 0); LatheN(r, Cream, 0, 12, V2(-.105f, .13f), V2(-.095f, .148f), V2(.095f, .148f), V2(.105f, .13f)); LatheN(r, Cross, .1f, 12, V2(-.03f, .1515f), V2(.03f, .1515f));
                foreach (int s in new[] { -1, 1 }) { LatheN(r, Color.Lerp(Cream, Wood, .3f), 0, 12, V2(.1f, .122f), V2(.1075f, .122f)).transform.localEulerAngles = V(0, s < 0 ? 180 : 0, 0); LatheN(r, White, 0, 12, V2(.1f, .113f), V2(.11f, .113f)).transform.localEulerAngles = V(0, s < 0 ? 180 : 0, 0); RedCross(r, .088f, .012f).transform.localPosition = V(0, 0, s * .111f); }
                Cube(t, V(.15f, .012f, 0), V(.2f, .016f, .19f), Cream, V(0, 0, 3)); Cube(t, V(.262f, .022f, .01f), V(.07f, .016f, .185f), Cream, V(0, 0, 22)); Cube(t, V(.17f, .0135f, 0), V(.16f, .017f, .06f), Cross, V(0, 0, 3)); for (int k = 0; k < 4; k++) Ball(t, V(.297f, .036f, -.07f + k * .048f), Vector3.one * .045f, White); break; }
            case Item.Mini: // one gulp
                Pot(t, MiniBlue, .2f, 10, V2(0, .07f), V2(.03f, .115f), V2(.09f, .142f), V2(.15f, .125f), V2(.195f, .07f)); Pot(t, PotionLight, .2f, 10, V2(.19f, .06f), V2(.21f, .042f), V2(.255f, .042f)); Pot(t, White, .2f, 10, V2(.246f, .058f), V2(.268f, .058f)); Pot(t, Cork, 0, 8, V2(.265f, .036f), V2(.31f, .044f), V2(.325f, .04f));
                Ball(t, V(-.062f, .13f, .105f), V(.045f, .075f, .03f), White, false, V(0, -30, -20), .5f); Ball(t, V(-.02f, .075f, .125f), V(.03f, .03f, .02f), White, false, default, .5f); Ball(t, V(.05f, .12f, -.12f), V(.05f, .07f, .03f), PotionLight, false, V(0, 200, 20), .5f); break;
            case Item.Big: // a week's worth
                Pot(t, Potion, .22f, 12, V2(0, .13f), V2(.03f, .165f), V2(.1f, .19f), V2(.2f, .19f), V2(.28f, .15f), V2(.325f, .075f)); Pot(t, PotionLight, .2f, 10, V2(.32f, .07f), V2(.345f, .055f), V2(.41f, .055f)); Pot(t, White, .2f, 10, V2(.395f, .074f), V2(.425f, .074f)); Pot(t, Cork, 0, 8, V2(.42f, .048f), V2(.48f, .06f), V2(.498f, .054f));
                { var h = Bar(t, PotionLight, .006f, P(-.05f, .385f, .016f, .018f), P(-.13f, .4f, .016f, .018f), P(-.2f, .36f, .016f, .018f), P(-.215f, .29f, .016f, .018f), P(-.16f, .235f, .016f, .018f)).transform; h.localEulerAngles = V(0, 90, 0); }
                foreach (int s in new[] { -1, 1 }) { var l = Root("Label", t).transform; l.SetLocalPositionAndRotation(V(0, .15f, s * .185f), Quaternion.Euler(0, s > 0 ? 0 : 180, 0)); Plate(l, Cream, .02f, .1f, XY(-.085f, .075f), XY(.085f, .075f), XY(.095f, 0), XY(.085f, -.075f), XY(-.085f, -.075f), XY(-.095f, 0)); Plate(l, Potion, .032f, .3f, XY(0, .065f), XY(.028f, .012f), XY(.04f, -.022f), XY(.024f, -.05f), XY(0, -.058f), XY(-.024f, -.05f), XY(-.04f, -.022f), XY(-.028f, .012f)); }
                Ball(t, V(-.115f, .24f, .115f), V(.05f, .09f, .03f), White, false, V(-20, -45, -20), .5f); break;
            case Item.Bucket: Pail(t, false); break;
            case Item.Helm: { var h = Root("Helm", t).transform; h.localPosition = V(0, .222f, 0); h.localScale = Vector3.one * .72f; Helmet(h); break; }
        }
        Batch.Kit(kit, t); return g;
    }
    /// A tin bucket that has been in the wars. On a head it's the other way up, a size bigger, and the handle is a chin strap.
    static void Pail(Transform t, bool worn) {
        float k = worn ? 1.44f : 1; var b = Root("Pail", t).transform; b.localScale = Vector3.one * k; const float H = .34f; float R(float y) => Mathf.Lerp(.19f, .27f, y / H);
        var prof = new Vector2[8]; for (int i = 0; i < 8; i++) { float y = i * H / 7; prof[i] = V2(y, R(y)); } var tin = Pot(b, Tin, .04f, 16, prof); Dent(tin, V(.165f, -.16f, .17f), .22f, .075f); // the lathe lies down: its z is our height
        foreach (float y in new[] { .055f, .285f }) if (y > .2f || worn) Pot(b, TinDark, 0, 16, V2(y - .011f, R(y) + .006f), V2(y + .011f, R(y) + .008f));
        Pot(b, Tin, .04f, 16, V2(H - .018f, R(H) + .008f), V2(H - .012f, R(H) + .018f), V2(H + .008f, R(H) + .018f)); Pot(b, new Color(.2f, .21f, .26f), 0, 16, V2(H, R(H) - .012f), V2(H + .0095f, R(H) - .012f)); // rim, and dark inside
        foreach (int s in new[] { -1, 1 }) { Ball(b, V(s * .275f, H - .045f, 0), V(.045f, .07f, .07f), TinDark); }
        var arc = new Vector4[9]; for (int i = 0; i < 9; i++) { float a = i * Mathf.PI / 8; float x = Mathf.Cos(a), y = Mathf.Max(0, Mathf.Sin(a)); if (worn) { x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), .5f); y = Mathf.Pow(y, .6f); } arc[i] = P(x * (worn ? .268f : .285f), y * (worn ? .37f : .3f), .007f, .007f); } var h = Bar(b, Iron, 0, arc).transform; h.SetLocalPositionAndRotation(V(0, H - .045f, 0), Quaternion.Euler(worn ? 6 : 62, 0, 0) * Quaternion.Euler(0, 90, 0)); if (!worn) { var grip = LatheN(h, Wood, 0, 8, V2(-.06f, .017f), V2(-.05f, .021f), V2(.05f, .021f), V2(.06f, .017f)).transform; grip.localPosition = V(0, .3f, 0); }
        if (worn) { b.localRotation = Quaternion.Euler(180, 0, 0); b.localPosition = V(0, H * k, 0); }
    }
    /// Push part of a lathe in, or a dent the size of whoever fell on it. In the lathe's own space.
    static void Dent(GameObject o, Vector3 at, float size, float deep) {
        var m = o.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var axis = V(0, 0, at.z); for (int i = 0; i < v.Length; i++) { float d = (v[i] - at).magnitude; if (d < size) v[i] += (axis - at).normalized * deep * Mathf.SmoothStep(0, 1, 1 - d / size) * 1.4f; } m.vertices = v; m.RecalculateNormals(); m.RecalculateBounds();
    }
    /// A bent sheet of metal standing round the Y axis, from angle a0 to a1 (0 is the front). Each point is (height, radius).
    static GameObject Sheet(Transform p, Color c, float a0, float a1, int n, params Vector2[] prof) => Sheet(p, c, a0, a1, n, 0, prof);
    static float Beak(float a, float k) => 1 + k * Mathf.Pow(Mathf.Max(0, Mathf.Cos(a)), 4); // how far a visor sticks out at the nose
    static GameObject Sheet(Transform p, Color c, float a0, float a1, int n, float beak, params Vector2[] prof) {
        var v = new List<Vector3>(); Vector3 At(int k, Vector2 q) { float a = Mathf.Lerp(a0, a1, k / (float)n) * Mathf.Deg2Rad; float r = q.y * Beak(a, beak); return V(Mathf.Sin(a) * r, q.x, Mathf.Cos(a) * r); }
        for (int k = 0; k < n; k++) for (int i = 0; i + 1 < prof.Length; i++) { Vector3 a = At(k, prof[i]), b = At(k + 1, prof[i]), d = At(k, prof[i + 1]), e = At(k + 1, prof[i + 1]); v.AddRange(new[] { a, b, e, a, e, d }); }
        return Facets(p, "Sheet", c, .04f, v, true);
    }
    /// A knight's helm with the visor up, because sheep like to see where they're going. The head goes in at 0,0,0.
    static void Helmet(Transform t) {
        Pot(t, Tin, .04f, 14, V2(.16f, .425f), V2(.27f, .405f), V2(.38f, .335f), V2(.46f, .22f), V2(.5f, .08f)); Pot(t, new Color(.2f, .21f, .26f), 0, 14, V2(.152f, .41f), V2(.162f, .41f));
        Sheet(t, Tin, 52, 308, 14, V2(-.3f, .4f), V2(-.24f, .385f), V2(.17f, .425f)); Sheet(t, TinDark, 52, 308, 14, V2(-.31f, .43f), V2(-.27f, .4f)); foreach (int s in new[] { -1, 1 }) { Bar(t, Gilt, 0, P(-.3f, .0f, .02f, .014f), P(.17f, .0f, .02f, .014f)).transform.SetLocalPositionAndRotation(Quaternion.Euler(0, s * 52, 0) * V(0, 0, .408f), Quaternion.Euler(0, s * 52, 0) * Quaternion.Euler(-90, 0, 0)); }
        Pot(t, Gilt, .12f, 14, V2(.135f, .432f), V2(.145f, .442f), V2(.185f, .442f), V2(.195f, .43f));
        var ridge = new Vector4[7]; for (int i = 0; i < 7; i++) { float a = Mathf.Lerp(12, 168, i / 6f) * Mathf.Deg2Rad; ridge[i] = P(Mathf.Cos(a) * .425f, .17f + Mathf.Sin(a) * .335f, .02f, .022f); } Bar(t, Gilt, .006f, ridge); // the crest
        const float NOSE = .26f; var visor = Root("Visor", t).transform; visor.SetLocalPositionAndRotation(V(0, .16f, .02f), Quaternion.Euler(-40, 0, 0)); Sheet(visor, TinDark, -80, 80, 12, NOSE, V2(-.1f, .44f), V2(-.03f, .47f), V2(.1f, .47f), V2(.19f, .425f)); Sheet(visor, Gilt, -80, 80, 12, NOSE, V2(.17f, .447f), V2(.2f, .432f)); Sheet(visor, Gilt, -80, 80, 12, NOSE, V2(-.115f, .445f), V2(-.085f, .457f));
        void Slit(float a0, float a1, float y0, float y1) => Sheet(visor, Hole, a0, a1, 4, NOSE, V2(y0, .4775f), V2(y1, .4775f)); foreach (int s in new[] { -1, 1 }) { Slit(s * 34 - 24, s * 34 + 24, .045f, .075f); for (int i = 0; i < 3; i++) Slit(s * (12 + i * 14) - 3, s * (12 + i * 14) + 3, -.025f, .015f); }
        foreach (int s in new[] { -1, 1 }) LatheN(t, Gilt, .12f, 10, V2(0, .06f), V2(.03f, .06f), V2(.045f, .035f)).transform.SetLocalPositionAndRotation(V(s * .425f, .16f, .02f), Quaternion.Euler(0, s * 90, 0));
        var plume = new Color(.9f, .16f, .2f); for (int i = 0; i < 9; i++) { float k = i / 8f, a = Mathf.Lerp(72, 190, k) * Mathf.Deg2Rad, r = .44f + .1f * Mathf.Sin(k * Mathf.PI); Ball(t, V((i % 2 - .5f) * .03f, .14f + Mathf.Sin(a) * r, Mathf.Cos(a) * (r + .06f) - .03f), V(.13f - .05f * k, .22f - .07f * k, .19f), i % 2 == 0 ? plume : Color.Lerp(plume, Color.black, .16f), false, V(-Mathf.Lerp(72, 190, k) + 90, 0, 0), .08f); }
    }
    /// Puts a hat on a head pivot, as one more piece of that head: it bends, ducks and falls over along with it.
    public static void Hat(Transform head, int hat) {
        if (hat < 1 || hat > 2) return; string kit = "Hat" + hat; if (Batch.Have(kit, head)) return; var tmp = Root("Hat", null).transform; // made apart, or welding it would eat the head
        var t = Root("On", tmp).transform; if (hat == 1) { t.SetLocalPositionAndRotation(V(.01f, .17f, -.045f), Quaternion.Euler(-9, 20, 7)); Pail(t, true); } else { t.SetLocalPositionAndRotation(V(0, .05f, -.03f), Quaternion.Euler(-4, 0, 0)); t.localScale = Vector3.one * .97f; Helmet(t); }
        Batch.Kit(kit, tmp); Object.DestroyImmediate(tmp.gameObject); Batch.Have(kit, head);
    }

    // ---------- chest ----------
    static Material halo;
    public static GameObject Chest(Transform parent) {
        var g = Root("Chest", parent); var t = g.transform; g.AddComponent<Own>(); var box = g.AddComponent<BoxCollider>(); box.center = V(0, .36f, 0); box.size = V(1.1f, .72f, .72f); const float W = .55f, D = .35f, H = .42f;
        var b = Root("Box", t).transform; if (!Batch.Have("ChestBox", b)) {
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) Cube(b, V(0, .075f + i * .13f, s * (D - .03f)), V(W * 2 - .03f, .122f, .05f), i % 2 == 0 ? Plank : PlankDark); Cube(b, V(s * (W - .035f), H / 2, 0), V(.05f, H - .02f, D * 2 - .06f), PlankDark); } Cube(b, V(0, .03f, 0), V(W * 2 - .06f, .04f, D * 2 - .06f), new Color(.2f, .11f, .06f));
            foreach (float x in new[] { -.5f, -.2f, .2f, .5f }) { foreach (int s in new[] { -1, 1 }) { Cube(b, V(x, H / 2, s * (D + .002f)), V(.085f, H, .03f), Iron); foreach (float y in new[] { .06f, .34f }) Ball(b, V(x, y, s * (D + .018f)), Vector3.one * .04f, Tin); } Cube(b, V(x, .012f, 0), V(.085f, .024f, D * 2 + .03f), Iron); }
            foreach (int s in new[] { -1, 1 }) { Cube(b, V(0, H - .018f, s * (D + .004f)), V(W * 2 + .02f, .035f, .034f), GiltDark); Cube(b, V(s * (W + .002f), H - .018f, 0), V(.03f, .035f, D * 2), GiltDark); Cube(b, V(s * (W + .012f), .24f, 0), V(.03f, .03f, .26f), Iron); foreach (int k in new[] { -1, 1 }) Cube(b, V(s * (W + .002f), .27f, k * .115f), V(.03f, .08f, .03f), Iron); Cube(b, V(s * (W - .005f), .03f, 0), V(.03f, .06f, D * 2), Iron); } // gold lip, handles at the ends
            Batch.Kit("ChestBox", b); }
        var lid = Root("Lid", t).transform; lid.localPosition = V(0, H, -D); if (!Batch.Have("ChestLid", lid)) {
            const int N = 6; Vector2 At(int i, float r) { float a = Mathf.PI * i / N; return XY(-Mathf.Cos(a) * r * D, Mathf.Sin(a) * r * .29f); } // half a barrel
            for (int i = 0; i < N; i++) foreach (float x in new[] { 0f, -.5f, -.2f, .2f, .5f }) { bool wood = x == 0; float r = wood ? 1 : 1.05f; Vector2 p = At(i, r), q = At(i + 1, r), mid = (p + q) / 2; Cube(lid, V(x, mid.y + .02f, mid.x + D), V(wood ? W * 2 - .03f : .085f, .045f, (q - p).magnitude + (wood ? .004f : .02f)), wood ? i % 2 == 0 ? Plank : PlankDark : Iron, V(-Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg, 0, 0)); }
            var end = new Vector2[N + 1]; for (int i = 0; i <= N; i++) { var q = At(N - i, .97f); end[N - i] = XY(q.x, q.y + .015f); } foreach (int s in new[] { -1, 1 }) Plate(lid, PlankDark, .05f, 0, end).transform.SetLocalPositionAndRotation(V(s * (W - .035f), 0, D), Quaternion.Euler(0, -90, 0));
            foreach (int s in new[] { -1, 1 }) { Cube(lid, V(0, .02f, D + s * (D + .004f)), V(W * 2 + .02f, .04f, .036f), GiltDark); Cube(lid, V(s * (W + .002f), .02f, D), V(.03f, .04f, D * 2), GiltDark); }
            Lock(lid.transform, 0, 1); Batch.Kit("ChestLid", lid); }
        var glow = Root("Glow", t).transform; if (!Batch.Have("ChestGlow", glow)) { // laid over the dull parts, and gone once it's open
            foreach (int s in new[] { -1, 1 }) { Cube(glow, V(0, H + .001f, s * (D + .006f)), V(W * 2 + .04f, .066f, .046f), Gilt).GetComponent<MeshRenderer>().sharedMaterial = G.Mat(Gilt, .55f); Cube(glow, V(s * (W + .005f), H + .001f, 0), V(.04f, .066f, D * 2 + .05f), Gilt).GetComponent<MeshRenderer>().sharedMaterial = G.Mat(Gilt, .55f); }
            var l = Root("L", glow).transform; l.localPosition = V(0, H, -D); Lock(l, .6f, 1.22f);
            if (!halo) halo = G.FadeMat(new Color(1f, .96f, .5f, .3f)); void Hazy(GameObject o) => o.GetComponent<MeshRenderer>().sharedMaterial = halo;
            for (int i = 0; i < 9; i++) { float a = (i - 4) * 17, h = i % 2 == 0 ? 1.02f : .8f; for (int k = 0; k < 2; k++) { var q = Root("Ray", glow).transform; q.SetLocalPositionAndRotation(V(0, .1f, 0), Quaternion.Euler(0, k * 90 + 20, 0) * Quaternion.Euler(0, 0, -a)); Vector3 r0 = V(-.02f, 0, 0), r1 = V(.02f, 0, 0), r2 = V(.1f, h, 0), r3 = V(-.1f, h, 0); Hazy(Facets(q, "Ray", Gilt, 0, new List<Vector3> { r0, r3, r2, r0, r2, r1 }, true)); } } // and a bit of a halo
            foreach (int s in new[] { -1, 1 }) { var arc = new Vector4[7]; for (int i = 0; i < 7; i++) { float a = Mathf.PI * i / 6; arc[i] = P(-Mathf.Cos(a) * D * 1.09f, H + .02f + Mathf.Sin(a) * .325f, .022f, .024f); } var r = Bar(glow, Gilt, 0, arc); r.transform.localPosition = V(s * (W - .008f), 0, 0); r.GetComponent<MeshRenderer>().sharedMaterial = G.Mat(Gilt, .55f); }
            Batch.Kit("ChestGlow", glow); }
        RoyaleModels.Haze(glow, new Color(1, .85f, .3f), 1.5f); // light on the grass
        foreach (var r in glow.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var c = g.AddComponent<ChestLid>(); c.lid = lid; c.glow = glow.gameObject; c.enabled = false; return g;
    }
    static void Lock(Transform lid, float emit, float k) { // seen from the lid's hinge. A sheep's nose: two studs and a keyhole
        var l = Root("Lock", lid).transform; l.localPosition = V(0, -.03f, .725f); l.localRotation = Quaternion.Euler(0, 180, 0); l.localScale = Vector3.one * k; Plate(l, Gilt, .055f, emit, XY(-.095f, .085f), XY(.095f, .085f), XY(.105f, -.02f), XY(.06f, -.1f), XY(0, -.125f), XY(-.06f, -.1f), XY(-.105f, -.02f)); Ball(l, V(0, .01f, -.028f), V(.05f, .05f, .02f), Hole); Cube(l, V(0, -.035f, -.029f), V(.024f, .065f, .014f), Hole); foreach (int s in new[] { -1, 1 }) Ball(l, V(s * .068f, .055f, -.028f), Vector3.one * .028f, Cream, false, default, emit);
    }

    // ---------- supply drop ----------
    public static GameObject Crate(Transform parent) {
        var g = Root("Crate", parent); var t = g.transform; g.AddComponent<Own>(); var col = g.AddComponent<BoxCollider>(); const float S = 1.6f, H = S / 2; col.center = V(0, H, 0); col.size = Vector3.one * S;
        var b = Root("Box", t).transform; if (!Batch.Have("Crate", b)) {
            G.Prim(PrimitiveType.Cube, b, V(0, H, 0), Vector3.one * (S - .12f), Gilt, false, default, .18f); Color rim = new Color(.86f, .5f, .07f);
            for (int ax = 0; ax < 3; ax++) foreach (int u in new[] { -1, 1 }) foreach (int w in new[] { -1, 1 }) { Vector3 p = Vector3.zero, z = Vector3.one * .19f; z[ax] = S - .01f * ax; p[(ax + 1) % 3] = u * (H - .095f); p[(ax + 2) % 3] = w * (H - .095f); G.Prim(PrimitiveType.Cube, b, p + V(0, H, 0), z, rim, false, default, .1f); }
            for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2) Cube(b, V(x * (H - .1f), H + y * (H - .1f), z * (H - .1f)), Vector3.one * .235f, Iron); // iron corners
            for (int i = 0; i < 4; i++) { var f = Root("Side", b).transform; f.SetLocalPositionAndRotation(V(0, H, 0) + Quaternion.Euler(0, i * 90, 0) * V(0, 0, H - .055f), Quaternion.Euler(0, i * 90, 0)); foreach (int s in new[] { -1, 1 }) Cube(f, V(0, 0, 0), V(.13f, 1.8f, .05f), rim, V(0, 0, s * 45)); LatheN(f, Cream, .15f, 14, V2(0, .43f), V2(.05f, .43f), V2(.06f, .41f)); LatheN(f, new Color(.86f, .18f, .2f), .1f, 14, V2(.05f, .36f), V2(.066f, .36f)); // a crown on a seal: courtesy of whoever is king
                Plate(f, Gilt, .03f, .45f, XY(-.235f, .17f), XY(-.11f, .02f), XY(0, .22f), XY(.11f, .02f), XY(.235f, .17f), XY(.2f, -.14f), XY(-.2f, -.14f)).transform.localPosition = V(0, 0, .075f); for (int k = -1; k <= 1; k++) Ball(f, V(k * .235f, k == 0 ? .235f : .185f, .08f), Vector3.one * .07f, Cream, false, default, .3f); Cube(f, V(0, -.105f, .09f), V(.4f, .05f, .02f), Cream); }
            foreach (int s in new[] { -1, 1 }) Cube(b, V(s * .36f, H, 0), V(.13f, S + .03f, S + .03f), new Color(.72f, .16f, .18f)); Cube(b, V(0, S + .02f, 0), V(.5f, .06f, .5f), Iron); for (int i = 0; i < 4; i++) Lathe(b, Tin, V2(0, .035f), V2(.09f, .035f)).transform.SetLocalPositionAndRotation(V(i % 2 == 0 ? .19f : -.19f, S + .04f, i < 2 ? .19f : -.19f), Quaternion.Euler(-90, 0, 0));
            Batch.Kit("Crate", b); }
        var c = g.AddComponent<Parachute>(); c.enabled = false; return g;
    }
    /// Striped like a deckchair. Origin where the ropes meet the crate, which is also what it folds round.
    public static Transform Chute(Transform crate) {
        var t = Root("Chute", crate).transform; t.localPosition = V(0, 1.68f, 0); if (Batch.Have("Chute", t)) return t; const int N = 12; Color red = new Color(.92f, .2f, .22f); float[] rad = { 0, 1.15f, 2.1f, 2.75f, 2.95f }, high = { 4.9f, 4.72f, 4.1f, 3.15f, 2.55f };
        Vector3 At(float k, int i) { float a = k * Mathf.PI * 2 / N; return V(Mathf.Sin(a) * rad[i], high[i], Mathf.Cos(a) * rad[i]); }
        for (int k = 0; k < N; k++) { var v = new List<Vector3>(); Vector3 Mid(int i) { var m = At(k + .5f, i); return m * 1.0f + V(m.x, 0, m.z) * .07f + V(0, i == 4 ? .3f : .08f, 0); } // each strip bulges, and the hem goes up between the ropes
            for (int i = 0; i < 4; i++) { Vector3 a = At(k, i), b = Mid(i), c = At(k + 1, i), d = At(k, i + 1), e = Mid(i + 1), f = At(k + 1, i + 1); v.AddRange(new[] { a, d, e, a, e, b, b, e, f, b, f, c }); } Facets(t, "Strip", k % 2 == 0 ? red : Cream, .12f, v, true); }
        Ball(t, V(0, 4.95f, 0), V(.5f, .3f, .5f), Gilt, false, default, .2f);
        for (int k = 0; k < N; k++) { var to = At(k, 4); var from = V(Mathf.Sign(to.x + .01f) * .19f, .0f, Mathf.Sign(to.z + .01f) * .19f); var o = Cube(t, (from + to) / 2, V(.035f, .035f, (to - from).magnitude), Cream).transform; o.localRotation = Quaternion.LookRotation(to - from); }
        Batch.Kit("Chute", t); return t;
    }

    // ---------- glider ----------
    /// A hang glider knitted from whatever was left over. Nose to +Z.
    public static GameObject Glider(Transform parent, Color team) {
        var g = Root("Glider", parent); var t = g.transform; string kit = "Glider" + ColorUtility.ToHtmlStringRGB(team); if (Batch.Have(kit, t)) return g; const int U = 8, W = 3; var dark = Color.Lerp(team, Color.black, .3f); var pale = Color.Lerp(team, Color.white, .55f); var cols = new[] { team, pale, team, dark, Cream, team, dark, pale };
        Vector3 At(float u, float w) { float a = Mathf.Abs(u), front = .95f - 1.35f * a, tail = -.75f - .3f * a + .5f * a * a; return V(u * 1.95f, 2.72f + .16f * Mathf.Cos(u * Mathf.PI * .5f) - .1f * a * a + .13f * Mathf.Sin(w * Mathf.PI), Mathf.Lerp(front, tail, w)); }
        for (int i = 0; i < U; i++) for (int j = 0; j < W; j++) { // patches, each a little stuffed
            float u0 = i * 2f / U - 1, u1 = (i + 1) * 2f / U - 1, w0 = j / (float)W, w1 = (j + 1f) / W; Vector3 a = At(u0, w0), b = At(u1, w0), c = At(u1, w1), d = At(u0, w1), mid = (a + b + c + d) / 4, up = mid + V(0, .09f, 0), low = mid - V(0, .05f, 0);
            Facets(t, "Patch", cols[(i * 3 + j * 5 + (i * j) % 3) % cols.Length], .12f, new List<Vector3> { up, a, b, up, b, c, up, c, d, up, d, a, low, b, a, low, c, b, low, d, c, low, a, d });
        }
        void Rod(Vector3 a, Vector3 b, float r, Color c) { var o = Lathe(t, c, V2(0, r), V2((b - a).magnitude, r)).transform; o.localPosition = a; o.localRotation = Quaternion.LookRotation(b - a); }
        foreach (int s in new[] { -1, 1 }) { Rod(At(0, 0), At(s, 0), .035f, Wood); for (int i = 1; i <= 4; i++) Rod(At(s * i / 4f, 0), At(s * i / 4f, 1), .014f, Cream); for (int i = 0; i < 7; i++) Ball(t, At(s * (i + .5f) / 7f, 0) + V(0, .03f, .02f), Vector3.one * (.2f - i * .012f), White, false, V(i * 40, i * 70, 0)); } // fluff along the front, for the look of it
        Rod(At(0, 0), At(0, 1) + V(0, 0, -.12f), .032f, Wood); Rod(At(0, .5f) - V(.75f, .12f, 0), At(0, .5f) + V(.75f, -.12f, 0), .026f, Wood); Ball(t, At(0, 0) + V(0, .03f, .05f), Vector3.one * .26f, White);
        foreach (int s in new[] { -1, 1 }) { var h = RoyaleModels.Handle(s); foreach (float z in new[] { .3f, -.3f }) Rod(h + V(0, .1f, 0), At(s * .36f, z > 0 ? .15f : .8f), .011f, Cream); Rod(h + V(-.1f, .1f, 0), h + V(.1f, .1f, 0), .012f, Cream); foreach (int k in new[] { -1, 1 }) Rod(h + V(k * .09f, .1f, 0), h + V(k * .09f, 0, 0), .011f, Cream); Rod(h + V(-.12f, 0, 0), h + V(.12f, 0, 0), .03f, dark); } // two handles, like on a bus
        Batch.Kit(kit, t); return g;
    }
    /// What goes round your head when you've been hit on it.
    public static Transform Stars(Transform parent) {
        var t = Root("Stars", parent).transform; if (Batch.Have("Stars", t)) return t; for (int i = 0; i < 5; i++) { var q = Quaternion.Euler(0, i * 72, 0); Plate(t, i % 2 == 0 ? Banana : Gilt, .035f, .5f, StarShape(i % 2 == 0 ? .1f : .078f, .48f)).transform.SetLocalPositionAndRotation(q * V(0, i % 2 * .05f, .46f), q * Quaternion.Euler(0, 0, i * 25)); } Batch.Kit("Stars", t); return t;
    }
}

/// A chest's lid. Only awake while it's moving.
public class ChestLid : MonoBehaviour {
    public Transform lid; public GameObject glow; bool open; float at; readonly float born = Time.time;
    public bool IsOpen => open;
    public void Open() { if (open) return; open = true; glow.SetActive(false); at = Time.time; if (Time.time - born < .1f) { Pose(1); return; } enabled = true; Fx.Puff(transform.TransformPoint(0, .5f, 0), new Color(1, .82f, .25f), 7); }
    void Pose(float k) { float b = k - 1; lid.localEulerAngles = new Vector3(-108 * (1 + 2.4f * b * b * b + 1.4f * b * b), 0, 0); } // swings a bit too far, and back
    void Update() { float k = Mathf.Clamp01((Time.time - at) / .5f); Pose(k); if (k >= 1) enabled = false; }
}
/// A crate's parachute: sways while it falls, then flops over and is gone.
public class Parachute : MonoBehaviour {
    const float FOLD = 1.3f; Transform chute; bool falling; float at;
    public void Set(bool f) { if (f == falling) return; falling = f; at = Time.time; if (f) { if (!chute) chute = Models.Chute(transform); chute.localScale = Vector3.one; } enabled = chute; }
    void Update() {
        float t = Time.time - at; if (falling) { chute.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 5, t * 9, Mathf.Cos(t * 1.1f) * 5); chute.localScale = new Vector3(1, 1, 1) + new Vector3(1, -1, 1) * (.02f * Mathf.Sin(t * 4)); return; }
        float k = t / FOLD; if (k >= 1) { Destroy(chute.gameObject); chute = null; enabled = false; return; }
        float s = k * k; chute.localRotation = Quaternion.Slerp(chute.localRotation, Quaternion.Euler(0, 0, 88), Time.deltaTime * 4 * (.3f + k)); chute.localScale = new Vector3(1 - .75f * s, 1 - .45f * s, 1 - .3f * s) * (k > .8f ? (1 - k) / .2f : 1); // the air goes out of it
    }
}

public partial class Avatar3D {
    float down, glide, use, useT; int poseFrame = -1; Transform glider, stars; bool posed;
    /// Glider, lying down hurt, drinking. The hat comes with the body, see Build. Costs nothing when nothing's going on. Update calls it itself, last thing, so that it wins from walking and emotes; calling it again does no harm.
    public void Royale(PlayerInfo p) {
        if (!vis || !p.alive || !posed && !p.knocked && !p.gliding && !p.usingItem) return; posed = true; float dt = Time.deltaTime, now = Time.time;
        if (poseFrame != Time.frameCount) { poseFrame = Time.frameCount; down = Mathf.MoveTowards(down, p.knocked ? 1 : 0, dt / .3f); glide = Mathf.MoveTowards(glide, p.gliding && !p.knocked ? 1 : 0, dt / .28f); use = Mathf.MoveTowards(use, p.usingItem && !p.knocked && !p.gliding ? 1 : 0, dt / .18f); useT = use > 0 ? useT + dt : 0; }
        float d = Mathf.SmoothStep(0, 1, down), g = Mathf.SmoothStep(0, 1, glide), u = Mathf.SmoothStep(0, 1, use), low = Mathf.SmoothStep(0, 1, duck); var handAt = Vector3.Lerp(new Vector3(.4f, 1, .42f), new Vector3(.42f, .52f, .4f), low); float labelY = Mathf.Lerp(2.25f, 1.6f, low);

        // on its belly, dragging itself along. The whole body tips over, so the hitboxes on it do too
        float drag = .4f + .6f * Mathf.Clamp01(speed / 1.5f), s = Mathf.Sin(phase * 1.5f), sway = Mathf.Sin(now * 1.7f + id); if (d > 0 && !measured) { measured = true; headBox = Box(head); bodyBox = Box(wob); }
        float belly = measured ? Mathf.Clamp(bodyBox.max.z * .72f, .27f, .5f) : .33f; vis.localRotation = Quaternion.Euler(82 * d + 15 * g + 3 * g * Mathf.Sin(now * 2.1f + id), 0, (s * 7 * drag) * d + sway * 7 * g); vis.localPosition = new Vector3(0, (belly + .03f * Mathf.Abs(s) * drag) * d, -.8f * doll.headY / 1.46f * d);
        if (d > 0) {
            wob.localRotation = Quaternion.Slerp(wob.localRotation, Quaternion.Euler(0, s * 9 * drag, 0), d); wob.localPosition = Vector3.Lerp(wob.localPosition, Vector3.zero, d); float woozy = Mathf.Sin(now * 2.3f + id); head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-66 + 7 * woozy, 0, 15 * Mathf.Sin(now * 1.6f)), d);
            armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(-138 - 32 * s * drag, 0, -16), d); armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(-138 + 32 * s * drag, 0, 16), d);
            legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(6 + 20 * s * drag, 0, -14), d); legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(6 - 20 * s * drag, 0, 14), d);
            if (!stars) { stars = Models.Stars(vis); foreach (var r in stars.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } float big = head.localScale.x; stars.SetPositionAndRotation(head.position + Vector3.up * (.42f * big + .08f), Quaternion.Euler(9 * Mathf.Sin(now * 2), now * 190, 9 * Mathf.Cos(now * 2))); stars.localScale = Vector3.one * (d * Mathf.Lerp(1, big, .7f));
        } else if (stars) { Destroy(stars.gameObject); stars = null; }

        // hanging from the glider, legs in the wind
        if (g > 0) {
            if (!glider) { glider = Models.Glider(vis, G.TeamColors[Mathf.Clamp(team, 0, G.MAX_TEAMS - 1)]).transform; } glider.localScale = new Vector3(g, .4f + .6f * g, g); var lift = new Vector3(0, armL.localPosition.y - 1.02f, 0); glider.localPosition = lift; /* hung to suit the shoulders */ float kick = Mathf.Sin(now * 3.1f + id * 2);
            armL.localRotation = Quaternion.Slerp(armL.localRotation, Aim(armL, RoyaleModels.Handle(-1) + lift), g); armR.localRotation = Quaternion.Slerp(armR.localRotation, Aim(armR, RoyaleModels.Handle(1) + lift), g);
            legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(22 + 17 * kick, 0, -7), g); legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(22 - 17 * kick, 0, 7), g); labelY = Mathf.Lerp(labelY, 3.2f, g);
        } else if (glider) { Destroy(glider.gameObject); glider = null; }

        // bottoms up
        if (u > 0) {
            var mouth = head.localPosition + new Vector3(.02f, -.17f, .33f) * head.localScale.x; Vector3 to; Quaternion turn; float tall = RoyaleModels.Tall(held) / 2;
            if (held == Item.Mini || held == Item.Big) { float tip = 98 + 13 * Mathf.Sin(useT * 11) + 12 * Mathf.Clamp01(useT); turn = Quaternion.Euler(-tip, 0, 0) * Quaternion.Euler(0, held == Item.Big ? -90 : 0, 0); to = mouth - turn * Vector3.up * tall; head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-16 + 3 * Mathf.Sin(useT * 11), 0, 0), u); }
            else if (held == Item.Bandage) { float a = useT * 8; var arm = Quaternion.Euler(-68, 38, 0); armL.localRotation = Quaternion.Slerp(armL.localRotation, arm, u); to = armL.localPosition + arm * Vector3.down * .42f * armL.localScale.y + arm * new Vector3(Mathf.Cos(a) * .21f, 0, Mathf.Sin(a) * .21f); turn = Quaternion.Euler(0, 60, a * 20); head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(16, -16, 6 * Mathf.Sin(a * .5f)), u); } // round and round the other arm
            else { to = head.localPosition + new Vector3(.06f, .5f * head.localScale.x + .06f * Mathf.Sin(useT * 6), .12f); turn = Quaternion.Euler(0, 180, 0); } // a hat goes where hats go
            hand.localPosition = Vector3.Lerp(handAt, to, u); hand.localRotation = Quaternion.Slerp(hand.localRotation, turn, u); armR.localRotation = Quaternion.Slerp(armR.localRotation, Aim(armR, to), u);
        } else hand.localPosition = handAt;

        if (label.gameObject.activeSelf) label.position = Vector3.Lerp(vis.TransformPoint(0, labelY, 0), transform.position + Vector3.up * 1.45f, d);
        if (down + glide + use <= 0 && !p.knocked && !p.gliding && !p.usingItem) Upright();
    }
    /// Which way an arm has to hang to point at something, both seen from the feet.
    static Quaternion Aim(Transform arm, Vector3 at) => Quaternion.FromToRotation(Vector3.down, at - arm.localPosition);
    /// Everything back to how walking about left it.
    void Upright() {
        posed = false; down = glide = use = useT = 0; if (stars) Destroy(stars.gameObject); if (glider) Destroy(glider.gameObject); stars = glider = null; if (!vis) return;
        vis.localPosition = Vector3.zero; vis.localRotation = Quaternion.identity; float low = Mathf.SmoothStep(0, 1, duck); hand.localPosition = Vector3.Lerp(new Vector3(.4f, 1, .42f), new Vector3(.42f, .52f, .4f), low); label.localPosition = new Vector3(0, Mathf.Lerp(2.25f, 1.6f, low), 0);
    }
}
