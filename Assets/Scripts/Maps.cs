// Procedural islands, silly scenery and physics sheep.
using System.Collections.Generic;
using UnityEngine;

public static class Maps {
    static System.Random rng; static Transform root; static MapInfo info; static int style;
    static readonly List<Vector3> avoid = new List<Vector3>();
    static readonly Color White = new Color(.96f, .95f, .92f), Dark = new Color(.18f, .15f, .18f), Wood = new Color(.6f, .4f, .22f), Wood2 = new Color(.7f, .49f, .28f),
        Leaf = new Color(.25f, .6f, .25f), Grass = new Color(.47f, .82f, .33f), Rock = new Color(.5f, .4f, .36f), Pink = new Color(1f, .55f, .7f);

    static float F(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static Color C(float r, float g, float b) => new Color(r, g, b);
    static Vector3 Yaw(Vector3 d) => new Vector3(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
    static Transform Group(string n, Vector3 p, Vector3 euler) {
        var o = new GameObject(n); o.transform.SetParent(root, false); o.transform.localPosition = p; o.transform.localEulerAngles = euler; return o.transform;
    }

    /// skyOnly: just the light and the colours, for the menu and the lobby, where the map itself is never in view.
    public static MapInfo Build(int index, bool skyOnly = false) {
        if (index == G.ROYALE_MAP) { if (root) Object.Destroy(root.gameObject); root = null; if (!skyOnly) return info = RoyaleMap.Show(); root = new GameObject("Sky").transform; return info = RoyaleMap.SkyOnly(root); } if (!skyOnly) RoyaleMap.Forget();
        style = Mathf.Clamp(index, 0, 3); // 0 meadow, 1 docks, 2 breakfast, 3 snow (two teams)
        rng = new System.Random(1337 + style * 77); avoid.Clear();
        if (root) Object.Destroy(root.gameObject);
        root = new GameObject("Map " + G.MapNames[style]).transform;
        info = new MapInfo { name = G.MapNames[style], root = root, voidY = style == 1 ? -9f : -25f, gravity = style == 2 ? -11f : -22f };
        SheepMob.floorY = info.voidY;
        Atmosphere(); if (skyOnly) return info;
        if (style == 3) { Versus(); return info; }
        for (int t = 0; t < 4; t++) Base(t, 46);
        Centre();
        for (int i = 0; i < 4; i++) Diagonal(i);
        Routes();
        Scenery();
        Flock();
        return info;
    }

    static void Atmosphere() {
        info.sky = style == 3 ? C(.5f, .62f, .86f) : style == 0 ? C(.5f, .82f, 1f) : style == 1 ? C(1f, .58f, .32f) : C(.09f, .04f, .16f);
        var l = new GameObject("Sun").AddComponent<Light>(); l.transform.SetParent(root, false);
        l.type = LightType.Directional; l.shadows = LightShadows.Soft; l.shadowStrength = .7f;
        l.intensity = style == 1 ? 1.1f : 1f; l.color = style == 3 ? C(1f, .9f, .85f) : style == 0 ? C(1f, .97f, .88f) : style == 1 ? C(1f, .75f, .5f) : C(.95f, .9f, 1f);
        l.transform.eulerAngles = style == 1 ? new Vector3(28, -50, 0) : new Vector3(52, -35, 0);
        RenderSettings.skybox = null; RenderSettings.sun = l;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = style == 3 ? C(.45f, .52f, .68f) : style == 0 ? C(.55f, .6f, .65f) : style == 1 ? C(.6f, .45f, .45f) : C(.45f, .4f, .55f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = info.sky;
        RenderSettings.fogStartDistance = style == 2 ? 120 : 70; RenderSettings.fogEndDistance = style == 2 ? 420 : 260;
        var cam = Camera.main; if (cam) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = info.sky; }
    }

    // ---------- meshes ----------
    static void Tri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 outward) {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) { var s = b; b = c; c = s; }
        int n = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(n); t.Add(n + 1); t.Add(n + 2);
    }
    static GameObject MeshObj(string name, Vector3 pos, List<Vector3> v, List<int> t0, List<int> t1, Color c0, Color c1, Vector3 euler = default) {
        var m = new Mesh { name = name }; m.SetVertices(v); m.subMeshCount = t1 == null ? 1 : 2; m.SetTriangles(t0, 0); if (t1 != null) m.SetTriangles(t1, 1);
        m.RecalculateNormals(); m.RecalculateBounds(); Batch.Bin(root).Add(m);
        var o = Group(name, pos, euler).gameObject; o.AddComponent<MeshFilter>().sharedMesh = m;
        o.AddComponent<MeshRenderer>().sharedMaterials = t1 == null ? new[] { G.Mat(c0) } : new[] { G.Mat(c0), G.Mat(c1) };
        o.AddComponent<MeshCollider>().sharedMesh = m; return o;
    }
    /// Jagged N-gon: flat top at center.y, tapering to a rocky point below.
    static GameObject Island(Vector3 center, float radius, Color top, Color rock, int seed, float depth) {
        var r = new System.Random(seed); int n = radius > 5 ? 16 : 8;
        var a = new Vector3[n]; var b = new Vector3[n]; var v = new List<Vector3>(); var t0 = new List<int>(); var t1 = new List<int>();
        for (int i = 0; i < n; i++) {
            float ang = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            a[i] = d * radius * (.95f + (float)r.NextDouble() * .13f);
            b[i] = d * radius * (.5f + (float)r.NextDouble() * .3f) + Vector3.down * depth * (.3f + (float)r.NextDouble() * .2f);
        }
        var tip = new Vector3(((float)r.NextDouble() - .5f) * radius * .4f, -depth, 0);
        for (int i = 0; i < n; i++) {
            int j = (i + 1) % n; var o = a[i] + a[j];
            Tri(v, t0, Vector3.zero, a[i], a[j], Vector3.up);
            Tri(v, t1, a[i], a[j], b[i], o); Tri(v, t1, a[j], b[j], b[i], o); Tri(v, t1, b[i], b[j], tip, o + Vector3.down * radius);
        }
        return MeshObj("Island", center, v, t0, t1, top, rock);
    }
    static void Donut(Vector3 pos, float R, float r, Color icing, Color dough, Vector3 euler) {
        const int N = 14, M = 8; var v = new List<Vector3>(); var t0 = new List<int>(); var t1 = new List<int>();
        Vector3 Mid(int i) { float a = i * Mathf.PI * 2 / N; return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R; }
        Vector3 P(int i, int k) { float b = k * Mathf.PI * 2 / M; return Mid(i) + Mid(i) / R * (Mathf.Cos(b) * r) + Vector3.up * (Mathf.Sin(b) * r); }
        for (int i = 0; i < N; i++) for (int k = 0; k < M; k++) {
            Vector3 p = P(i, k), q = P(i + 1, k), s = P(i, k + 1), u = P(i + 1, k + 1), o = (p + q + s + u) / 4 - (Mid(i) + Mid(i + 1)) / 2;
            var t = k < M / 2 ? t0 : t1; Tri(v, t, p, q, s, o); Tri(v, t, q, u, s, o);
        }
        var g = MeshObj("Donut", pos, v, t0, t1, icing, dough, euler).transform;
        for (int i = 0; i < 12; i++) G.Prim(PrimitiveType.Cube, g, Mid(i) + Vector3.up * r * .95f, new Vector3(.15f, .15f, .6f), G.TeamColors[i % 4], false, new Vector3(0, F(0, 360), 0));
    }
    /// Primitive with an exact mesh collider (squashed spheres/cylinders get bad default colliders).
    static GameObject Solid(PrimitiveType t, Transform p, Vector3 pos, Vector3 scale, Color c, Vector3 euler = default, float emit = 0) {
        var o = G.Prim(t, p, pos, scale, c, false, euler, emit); o.AddComponent<MeshCollider>().sharedMesh = o.GetComponent<MeshFilter>().sharedMesh; return o;
    }
    static GameObject Disc(Vector3 top, float r, float h, Color c) => Solid(PrimitiveType.Cylinder, root, top + Vector3.down * h / 2, new Vector3(r * 2, h / 2, r * 2), c);
    static void Pad(Vector3 p, float r, Color rim, Color mid) { // purely visual, so the ground stays flat
        G.Prim(PrimitiveType.Cylinder, root, p, new Vector3(r * 2, .03f, r * 2), rim, false);
        G.Prim(PrimitiveType.Cylinder, root, p, new Vector3(r * 1.5f, .05f, r * 1.5f), mid, false, default, .3f);
    }

    static readonly Color Slate = new Color(.2f, .19f, .26f), Slate2 = new Color(.31f, .3f, .39f);
    /// Where money comes out of the ground: always dark, so whatever lies on it stands out.
    static void Mine(Vector3 p, float r, bool diamond) {
        G.Prim(PrimitiveType.Cylinder, root, p, new Vector3(r * 2, .03f, r * 2), Slate, false); G.Prim(PrimitiveType.Cylinder, root, p, new Vector3(r * 1.6f, .05f, r * 1.6f), Slate2, false); Models.Ore(root, p, r * 1.02f, diamond); if (diamond) Models.Beacon(root, p);
    }

    // ---------- platforms ----------
    static void Pier(Vector3 c, float half) {
        var col = Group("Pier", c, Vector3.zero).gameObject.AddComponent<BoxCollider>(); col.center = Vector3.down * .3f; col.size = new Vector3(half * 2, .6f, half * 2);
        int n = Mathf.Max(3, Mathf.RoundToInt(half * 2 / 1.5f)); float w = half * 2 / n;
        for (int i = 0; i < n; i++)
            G.Prim(PrimitiveType.Cube, root, c + new Vector3(-half + w * (i + .5f), -.2f, F(-.15f, .15f)), new Vector3(w * .95f, .4f, half * 2 + F(0, .5f)), i % 2 == 0 ? Wood : Wood2, false);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
            G.Prim(PrimitiveType.Cylinder, root, c + new Vector3(x * half * .85f, -5.5f, z * half * .85f), new Vector3(.7f, 5.1f, .7f), Dark, true, new Vector3(F(-4, 4), 0, F(-4, 4)));
    }
    static void Toast(Vector3 c, float half, float yaw) {
        var g = Group("Toast", c, new Vector3(0, yaw, 0));
        G.Prim(PrimitiveType.Cube, g, new Vector3(0, -.65f, 0), new Vector3(half * 2 + .6f, 1.1f, half * 2 + .6f), C(.62f, .36f, .15f));
        G.Prim(PrimitiveType.Cube, g, new Vector3(0, -.5f, 0), new Vector3(half * 2, 1f, half * 2), C(.96f, .8f, .5f));
    }
    static void Bacon(Vector3 c, Vector3 dir, float len) {
        var g = Group("Bacon", c, Yaw(dir)); int n = 6;
        for (int i = 0; i < n; i++) {
            float z = (i + .5f) / n * len - len / 2, tilt = i % 2 == 0 ? 10 : -10;
            G.Prim(PrimitiveType.Cube, g, new Vector3(0, -.15f, z), new Vector3(2.4f, .25f, len / n + .1f), C(.78f, .2f, .18f), true, new Vector3(tilt, 0, 0));
            G.Prim(PrimitiveType.Cube, g, new Vector3(.45f, -.13f, z), new Vector3(.5f, .27f, len / n + .1f), C(1f, .8f, .7f), false, new Vector3(tilt, 0, 0));
        }
    }
    static void Stone(Vector3 c, float r, Vector3 dir) {
        if (style == 3) Island(c, r, Snow, Ice, rng.Next(), r * 2);
        else if (style == 0) Island(c, r, Grass, Rock, rng.Next(), r * 2);
        else if (style == 1) Pier(c, r * .9f);
        else if (rng.Next(3) == 0) Toast(c, r * .85f, F(0, 90));
        else Bacon(c, dir, r * 2.6f);
    }

    // ---------- islands ----------
    static void Base(int t, float dist) {
        var d = t == 0 ? Vector3.forward : style == 3 ? Vector3.back : t == 1 ? Vector3.right : t == 2 ? Vector3.back : Vector3.left;
        var r = new Vector3(d.z, 0, -d.x); var c = d * dist; var tc = G.TeamColors[t];
        if (style == 3) Island(c, 11, Color.Lerp(Snow, tc, .14f), Ice, 100 + t, 14);
        else if (style == 0) Island(c, 11, Color.Lerp(Grass, tc, .18f), Rock, 100 + t, 13);
        else if (style == 1) Pier(c, 10);
        else {
            Disc(c, 11, .9f, C(.93f, .68f, .33f));
            for (int i = 1; i < 4; i++) Disc(c + new Vector3(F(-.5f, .5f), -i * .9f, F(-.5f, .5f)), 11 + F(-.3f, .5f), .9f, i % 2 == 0 ? C(.93f, .68f, .33f) : C(.8f, .5f, .2f));
            Disc(c + Vector3.down * 3.6f, 14, .5f, White); Disc(c + Vector3.down * 4.1f, 9, .6f, tc);
        }
        info.spawn[t] = c; info.bed[t] = c + d * 7; info.gen[t] = c + r * 6.5f; info.shop[t] = c - r * 6.5f;
        avoid.Add(info.spawn[t]); avoid.Add(info.bed[t]); avoid.Add(info.gen[t]); avoid.Add(info.shop[t]);
        info.nodes.Add(c - d * 8); info.nodes.Add(c + d * 3.5f); info.nodes.Add(c - d * 3 + r * 3); info.nodes.Add(c - d * 3 - r * 3);
        Mine(info.gen[t], 1.7f, false); Pad(info.spawn[t], 1.5f, White, tc); Pad(info.shop[t], 1.7f, tc, Wood2); Pad(info.bed[t], 2f, tc, White);
        for (int s = -1; s <= 1; s += 2) {
            var g = Group("Flag", c - d * 7 + r * s * 6, Yaw(d) + new Vector3(0, 0, s * 5));
            G.Prim(PrimitiveType.Cylinder, g, Vector3.up * 2.5f, new Vector3(.2f, 2.5f, .2f), White);
            G.Prim(PrimitiveType.Cube, g, new Vector3(-s * 1.05f, 4.2f, 0), new Vector3(2, 1.2f, .08f), tc, false, new Vector3(0, 12, -s * 6), .2f);
            Crate(c - d * 5.5f + r * s * 3, 1.4f, tc);
            Tall(c + d * 5.5f + r * s * 7.2f);
        }
        for (int i = -2; i <= 2; i++) { // back fence in team colours
            var e = Quaternion.Euler(0, i * 14, 0) * d; var g = Group("Fence", c + e * 9.5f, Yaw(e) + new Vector3(0, 0, F(-4, 4)));
            G.Prim(PrimitiveType.Cube, g, Vector3.up * .5f, new Vector3(.25f, 1.1f, .25f), White);
            G.Prim(PrimitiveType.Cube, g, Vector3.up * .8f, new Vector3(2.3f, .22f, .12f), tc); G.Prim(PrimitiveType.Cube, g, Vector3.up * .35f, new Vector3(2.3f, .22f, .12f), tc);
        }
    }
    static void Crate(Vector3 p, float s, Color band) {
        avoid.Add(p); var g = Group("Cover", p, new Vector3(0, F(-20, 20), 0));
        if (style == 2) { // milk carton
            G.Prim(PrimitiveType.Cube, g, Vector3.up * s * .75f, new Vector3(s, s * 1.5f, s), White);
            G.Prim(PrimitiveType.Cube, g, Vector3.up * s * .7f, new Vector3(s * 1.02f, s * .5f, s * 1.02f), band, false);
            G.Prim(PrimitiveType.Cube, g, Vector3.up * s * 1.5f, new Vector3(s * .98f, s * .7f, s * .7f), White, true, new Vector3(45, 0, 0));
        } else if (style == 3) { // Christmas present
            var paper = PresentCol[rng.Next(PresentCol.Length)];
            G.Prim(PrimitiveType.Cube, g, Vector3.up * s * .5f, Vector3.one * s, paper);
            G.Prim(PrimitiveType.Cube, g, Vector3.up * s * .5f, new Vector3(s * 1.03f, s * 1.03f, s * .2f), band, false); G.Prim(PrimitiveType.Cube, g, Vector3.up * s * .5f, new Vector3(s * .2f, s * 1.03f, s * 1.03f), band, false);
            for (int k = -1; k <= 1; k += 2) G.Prim(PrimitiveType.Cube, g, new Vector3(k * s * .17f, s * 1.1f, 0), new Vector3(s * .32f, s * .2f, s * .12f), band, false, new Vector3(0, 0, k * 28));
        } else {
            G.Prim(PrimitiveType.Cube, g, Vector3.up * s * .5f, Vector3.one * s, style == 0 ? C(.95f, .82f, .4f) : Wood2);
            G.Prim(PrimitiveType.Cube, g, Vector3.up * s * .5f, new Vector3(s * 1.03f, s * .22f, s * 1.03f), band, false);
        }
    }
    static void Tall(Vector3 p) { // tree / lamp post / fork
        avoid.Add(p); var g = Group("Tall", p, new Vector3(F(-7, 7), F(0, 360), F(-7, 7)));
        if (style == 3) Pine(g, 1);
        else if (style == 0) {
            G.Prim(PrimitiveType.Cylinder, g, Vector3.up * 1.4f, new Vector3(.5f, 1.5f, .5f), Wood);
            G.Prim(PrimitiveType.Sphere, g, Vector3.up * 3.6f, Vector3.one * 2.8f, Leaf); G.Prim(PrimitiveType.Sphere, g, new Vector3(.7f, 5f, .2f), Vector3.one * 1.8f, C(.35f, .7f, .28f));
            for (int s = -1; s <= 1; s += 2) { G.Prim(PrimitiveType.Sphere, g, new Vector3(s * .45f, 3.9f, 1.25f), Vector3.one * .5f, White, false); G.Prim(PrimitiveType.Sphere, g, new Vector3(s * .4f, 3.9f, 1.47f), Vector3.one * .2f, Dark, false); }
        } else if (style == 1) {
            G.Prim(PrimitiveType.Cylinder, g, Vector3.up * 1.9f, new Vector3(.25f, 2f, .25f), Dark);
            G.Prim(PrimitiveType.Sphere, g, Vector3.up * 4.1f, Vector3.one * .8f, C(1f, .85f, .4f), true, default, 1f);
        } else {
            G.Prim(PrimitiveType.Cylinder, g, Vector3.up * 2f, new Vector3(.3f, 2.1f, .3f), C(.75f, .75f, .8f));
            G.Prim(PrimitiveType.Cube, g, Vector3.up * 4.1f, new Vector3(1.4f, .5f, .2f), C(.75f, .75f, .8f));
            for (int i = -1; i <= 1; i++) G.Prim(PrimitiveType.Cube, g, new Vector3(i * .55f, 4.9f, 0), new Vector3(.2f, 1.4f, .2f), C(.75f, .75f, .8f));
        }
    }
    static void Centre() {
        var c = Vector3.up * 1.5f;
        if (style == 0) Island(c, 14, Grass, Rock, 500, 17);
        else if (style == 1) Pier(c, 12.5f);
        else {
            Island(c, 14, White, C(.9f, .85f, .75f), 502, 1.2f); Disc(c + Vector3.down * 1.3f, 16.5f, 1.2f, Dark);
            G.Prim(PrimitiveType.Cube, root, Quaternion.Euler(0, 22.5f, 0) * new Vector3(0, -.4f, 20.5f), new Vector3(2.2f, .8f, 9), Dark, true, new Vector3(0, 22.5f, 0));
        }
        for (int s = -1; s <= 1; s += 2) {
            var dp = c + new Vector3(6.5f * s, 0, 6.5f * s); info.diamonds.Add(dp); info.nodes.Add(dp); Mine(dp, 1.5f, true);
            var k = c + new Vector3(6.5f * s, 0, -6.5f * s); Crate(k, 1.8f, Pink); Crate(k + new Vector3(1.9f, 0, .4f), 1.3f, G.ResColors[1]); Crate(k + new Vector3(-.3f, 0, 2f), 1.4f, C(.55f, .35f, .85f));
        }
        for (int i = 0; i < 4; i++) {
            var d = Quaternion.Euler(0, i * 90, 0) * Vector3.forward; info.nodes.Add(c + d * 10.5f);
            avoid.Add(c + d * 7.2f);
            G.Prim(PrimitiveType.Cube, root, c + d * 7.2f + Vector3.up * .8f, new Vector3(3.6f, 1.7f, .6f), style == 2 ? C(.96f, .8f, .5f) : style == 1 ? Wood : Rock, true, Yaw(d) + new Vector3(0, F(-8, 8), F(-3, 3)));
        }
        if (style == 0) GiantSheep(c, 1f, 25, true);
        else if (style == 1) {
            for (int i = 0; i < 6; i++) { float w = 6 - i * .55f; Solid(PrimitiveType.Cylinder, root, c + new Vector3(i * .12f, 1.25f + i * 2.5f, 0), new Vector3(w, 1.25f, w), i % 2 == 0 ? White : G.TeamColors[0]); }
            Solid(PrimitiveType.Cylinder, root, c + new Vector3(.7f, 15.2f, 0), new Vector3(4.8f, .2f, 4.8f), Dark);
            G.Prim(PrimitiveType.Sphere, root, c + new Vector3(.7f, 16.6f, 0), Vector3.one * 2.4f, C(1f, .95f, .5f), true, default, 1f);
            G.Prim(PrimitiveType.Cube, root, c + new Vector3(.7f, 18.2f, 0), new Vector3(3, .7f, 3), G.TeamColors[0], true, new Vector3(0, 45, 6));
        } else {
            Solid(PrimitiveType.Sphere, root, c, new Vector3(9, 6, 9), C(1f, .78f, .1f), default, .15f);
            Solid(PrimitiveType.Cylinder, root, c + Vector3.up * 5.5f, new Vector3(1.6f, 3f, 1.6f), C(.55f, .3f, .2f), new Vector3(8, 0, 5)); // one heroic sausage
        }
    }
    static void GiantSheep(Vector3 p, float s, float yaw, bool legs) {
        var g = Group("Giant Sheep", p, new Vector3(0, yaw, 0)); g.localScale = Vector3.one * s;
        G.Prim(PrimitiveType.Sphere, g, new Vector3(0, 5, 0), Vector3.one * 5, White);
        for (int i = 0; i < 9; i++) { float a = i * 40 * Mathf.Deg2Rad; G.Prim(PrimitiveType.Sphere, g, new Vector3(Mathf.Cos(a) * 1.9f, 5 + F(-1, 1.3f), Mathf.Sin(a) * 2.5f), Vector3.one * F(2.2f, 3f), White); }
        G.Prim(PrimitiveType.Sphere, g, new Vector3(0, 6.4f, 4.2f), Vector3.one * 2.6f, Dark); G.Prim(PrimitiveType.Sphere, g, new Vector3(0, 7.6f, 3.8f), Vector3.one * 1.8f, White);
        for (int x = -1; x <= 1; x += 2) {
            G.Prim(PrimitiveType.Sphere, g, new Vector3(x * .65f, 6.9f, 5.2f), Vector3.one * (x > 0 ? 1f : .7f), White, false);
            G.Prim(PrimitiveType.Sphere, g, new Vector3(x * .6f, 6.9f, 5.62f), Vector3.one * .35f, Color.black, false);
            G.Prim(PrimitiveType.Cube, g, new Vector3(x * 1.6f, 6.6f, 4f), new Vector3(1.4f, .3f, .7f), Dark, false, new Vector3(0, 0, -x * 25));
            if (legs) for (int z = -1; z <= 1; z += 2) G.Prim(PrimitiveType.Cylinder, g, new Vector3(x * 1.4f, 1.6f, z * 1.6f), new Vector3(.9f, 1.7f, .9f), Dark);
        }
    }
    static Vector3 DiagPos(int i) => Quaternion.Euler(0, 45 + i * 90, 0) * Vector3.forward * 35.4f + Vector3.up * 1.5f;
    static void Diagonal(int i) {
        var c = DiagPos(i); var o = new Vector3(c.x, 0, c.z).normalized; var r = new Vector3(o.z, 0, -o.x);
        if (style == 0) Island(c, 6, C(.55f, .86f, .4f), Rock, 700 + i, 8); else if (style == 1) Pier(c, 5.3f); else Toast(c, 5.2f, 45 + F(-8, 8));
        info.diamonds.Add(c); Mine(c, 1.4f, true); avoid.Add(c);
        info.nodes.Add(c + r * 3.2f); info.nodes.Add(c - r * 3.2f); info.nodes.Add(c + o * 3);
        Crate(c - o * 2.7f + r * 2.7f, 1.5f, G.TeamColors[i]); Crate(c - o * 2.7f - r * 2.7f, 1.3f, Pink);
    }

    // ---------- routes and scenery ----------
    static void Routes() {
        for (int i = 0; i < 4; i++) {
            var d = Quaternion.Euler(0, i * 90, 0) * Vector3.forward; var r = new Vector3(d.z, 0, -d.x);
            Stone(d * 20 + r * 2 + Vector3.up * .9f, 2f, d); Stone(d * 28.3f - r * 2 + Vector3.up * .2f, 2.1f, d);
            Floaty(d * 25 + r * 3 + Vector3.up * F(12, 15), r, true);
            var g = DiagPos(i); var gd = new Vector3(g.x, 0, g.z).normalized;
            Stone(gd * 21.6f + Vector3.up * 1.2f, 1.9f, gd); Floaty(gd * 23 + Vector3.up * F(11, 14), new Vector3(gd.z, 0, -gd.x), false);
            for (int k = 0; k < 2; k++) {
                var b = Quaternion.Euler(0, (i + k) * 90, 0) * Vector3.forward * 46; var to = new Vector3(g.x, 0, g.z) - b; to.Normalize();
                Stone(b + to * 18.8f + Vector3.up * .7f, 2f, to); Floaty(b + to * 18 + Vector3.up * F(10, 13), b.normalized, false);
            }
        }
    }
    static void Floaty(Vector3 p, Vector3 side, bool big) {
        if (style == 3) Bauble(p, big ? 4.4f : 3.2f, G.TeamColors[rng.Next(4)]);
        else if (style == 0) {
            if (big) GiantSheep(p + Vector3.down * 3, .8f, F(0, 360), false);
            else for (int i = 0; i < 4; i++) G.Prim(PrimitiveType.Sphere, root, p + new Vector3(i * 1.3f - 2, F(-.4f, .4f), F(-.6f, .6f)), Vector3.one * F(2f, 3.2f), White);
        } else if (style == 1) { // crane: mast in the sea, arm over the route
            var g = Group("Crane", new Vector3(p.x, 0, p.z) + side * 5.5f, Yaw(-side)); var y = C(.95f, .7f, .1f);
            G.Prim(PrimitiveType.Cube, g, new Vector3(0, p.y / 2 - 5, 0), new Vector3(.9f, p.y + 10, .9f), y);
            G.Prim(PrimitiveType.Cube, g, new Vector3(0, p.y, 3.5f), new Vector3(.9f, .9f, 10), y, true, new Vector3(-4, 0, 0));
            G.Prim(PrimitiveType.Cube, g, new Vector3(0, p.y - .2f, -1.6f), new Vector3(1.8f, 1.8f, 1.8f), Dark);
            G.Prim(PrimitiveType.Cube, g, new Vector3(0, p.y - 1.2f, 7), new Vector3(.1f, 2.4f, .1f), Dark, false);
            G.Prim(PrimitiveType.Cube, g, new Vector3(0, p.y - 3, 7), Vector3.one * (big ? 2.4f : 1.6f), G.TeamColors[rng.Next(4)], true, new Vector3(0, F(0, 90), 8));
        } else if (big || rng.Next(2) == 0) Donut(p, big ? 3f : 2.1f, big ? 1.2f : .9f, rng.Next(2) == 0 ? Pink : C(.45f, .25f, .15f), C(.9f, .65f, .35f), new Vector3(F(-35, 35), 0, F(-35, 35)));
        else {
            G.Prim(PrimitiveType.Capsule, root, p, Vector3.one * 2.4f, C(.75f, .35f, .22f), true, new Vector3(F(0, 90), F(0, 360), 70));
            Solid(PrimitiveType.Cylinder, root, p, new Vector3(5.5f, .06f, 5.5f), C(1f, .85f, .2f), new Vector3(18, 0, 14)); // mustard ring
        }
    }
    static void Scenery() {
        if (style == 0) {
            for (int i = 0; i < 9; i++) { float a = (i * 40 + 12) * Mathf.Deg2Rad; GiantSheep(new Vector3(Mathf.Cos(a) * F(75, 110), F(8, 34), Mathf.Sin(a) * F(75, 110)), F(1.4f, 3f), F(0, 360), i % 3 == 0); }
        } else if (style == 1) {
            G.Prim(PrimitiveType.Plane, root, Vector3.up * -8.7f, new Vector3(80, 1, 80), C(.16f, .42f, .5f), false);
            G.Prim(PrimitiveType.Sphere, root, new Vector3(150, 12, -130), Vector3.one * 45, C(1f, .85f, .4f), false, default, 1f);
            for (int i = 0; i < 40; i++) G.Prim(PrimitiveType.Cube, root, new Vector3(F(-100, 100), -8.65f, F(-100, 100)), new Vector3(F(2, 6), .08f, .25f), C(.5f, .75f, .78f), false, new Vector3(0, F(-15, 15), 0));
            for (int i = 0; i < 6; i++) {
                float a = (i * 60 + 20) * Mathf.Deg2Rad; var at = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * F(64, 78);
                var b = Group("Wreck", at + Vector3.down * 8, new Vector3(F(-20, 20), F(0, 360), F(-28, 28))); var hull = G.TeamColors[i % 4];
                G.Prim(PrimitiveType.Cube, b, Vector3.zero, new Vector3(5, 3, 11), hull); G.Prim(PrimitiveType.Cube, b, new Vector3(0, 0, 5.5f), new Vector3(3.5f, 2.9f, 3.5f), hull, true, new Vector3(0, 45, 0));
                G.Prim(PrimitiveType.Cube, b, new Vector3(0, 2.6f, -2), new Vector3(3.2f, 2.4f, 3.5f), White); G.Prim(PrimitiveType.Cylinder, b, new Vector3(0, 6, 1.5f), new Vector3(.35f, 5, .35f), Wood);
                G.Prim(PrimitiveType.Cube, b, new Vector3(0, 7, 2.6f), new Vector3(.1f, 5, 2.6f), White, false, new Vector3(12, 0, 0));
                a += .5f; var f = Group("Giant Fish", new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * F(58, 74) + Vector3.down * F(4, 7), new Vector3(F(-60, -30), F(0, 360), 0));
                var fc = i % 2 == 0 ? C(1f, .5f, .3f) : C(.4f, .7f, .9f);
                Solid(PrimitiveType.Sphere, f, Vector3.zero, new Vector3(3.5f, 5, 10), fc); G.Prim(PrimitiveType.Cube, f, new Vector3(0, 0, -5.5f), new Vector3(.5f, 3.5f, 3.5f), fc, true, new Vector3(45, 0, 0));
                for (int s = -1; s <= 1; s += 2) { G.Prim(PrimitiveType.Sphere, f, new Vector3(s * 1.4f, .9f, 2.9f), Vector3.one * 1.3f, White, false); G.Prim(PrimitiveType.Sphere, f, new Vector3(s * 1.95f, .9f, 3.2f), Vector3.one * .5f, Color.black, false); }
            }
        } else {
            for (int i = 0; i < 220; i++) {
                var v = new Vector3(F(-1, 1), F(-.7f, 1), F(-1, 1)); if (v.sqrMagnitude < .05f) continue;
                G.Prim(PrimitiveType.Cube, root, v.normalized * F(150, 190), Vector3.one * F(.4f, 1.3f), i % 5 == 0 ? C(1f, .8f, .5f) : White, false, new Vector3(45, F(0, 90), 45), 1f);
            }
            for (int i = 0; i < 7; i++) {
                float a = (i * 51 + 9) * Mathf.Deg2Rad; var p = new Vector3(Mathf.Cos(a) * F(78, 105), F(-15, 35), Mathf.Sin(a) * F(78, 105));
                if (i % 2 == 0) Donut(p, 9, 3.6f, i % 4 == 0 ? Pink : C(.45f, .25f, .15f), C(.9f, .65f, .35f), new Vector3(F(-60, 60), 0, F(-60, 60)));
                else G.Prim(PrimitiveType.Capsule, root, p, Vector3.one * 9, C(.75f, .35f, .22f), true, new Vector3(F(0, 90), F(0, 360), 60));
            }
        }
    }
    static void Flock() {
        int perBase = style == 0 ? 6 : 2, mid = style == 0 ? 15 : 5;
        for (int t = 0; t < 4; t++) for (int i = 0; i < perBase; i++) MapSheep(info.spawn[t], 2.5f, 8.5f);
        for (int i = 0; i < mid; i++) MapSheep(Vector3.up * 1.5f, 5.5f, 11.3f);
    }
    // ---------- Ewe Vs Ewe: RED and BLUE straight across from each other, one main lane and a flank on each side ----------
    static readonly Color Snow = new Color(.93f, .96f, 1f), Ice = new Color(.5f, .66f, .86f), Needle = new Color(.13f, .42f, .3f), Gold = new Color(1f, .82f, .25f);
    static readonly Color[] PresentCol = { new Color(.85f, .2f, .25f), new Color(.2f, .6f, .35f), new Color(.95f, .92f, .86f), new Color(.55f, .3f, .75f) };
    static void Versus() {
        info.spawn = new Vector3[2]; info.bed = new Vector3[2]; info.shop = new Vector3[2]; info.gen = new Vector3[2];
        const float D = 37; Base(0, D); Base(1, D);
        var c = Vector3.up * 1.5f; Island(c, 10.5f, Snow, Ice, 900, 14);
        // middle: a big tree and walls, so nobody can shoot bed to bed
        var tree = Group("Big Tree", c, Vector3.zero); Pine(tree, 2.7f); avoid.Add(c);
        for (int i = 0; i < 26; i++) { float h = F(4.5f, 13.5f), a = i * 137.5f * Mathf.Deg2Rad, r = Mathf.Lerp(3.9f, .5f, (h - 4.5f) / 9.6f); G.Prim(PrimitiveType.Sphere, tree, new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), Vector3.one * .55f, G.TeamColors[i % 4], false, default, .8f); }
        for (int i = 0; i < 2; i++) G.Prim(PrimitiveType.Cube, tree, Vector3.up * 16.2f, new Vector3(1.7f, 1.7f, .5f), Gold, true, new Vector3(0, 0, i * 45), 1f);
        for (int s = -1; s <= 1; s += 2) { // everything is mirrored through the centre, so both sides are equal
            var dp = c + new Vector3(s * 7f, 0, 0); info.diamonds.Add(dp); info.nodes.Add(dp); Mine(dp, 1.5f, true); avoid.Add(dp);
            info.nodes.Add(c + new Vector3(0, 0, s * 8.6f)); avoid.Add(c + new Vector3(0, 0, s * 6));
            G.Prim(PrimitiveType.Cube, root, c + new Vector3(0, .9f, s * 6f), new Vector3(5f, 1.9f, .8f), Ice, true, new Vector3(0, s * 6, 0)); G.Prim(PrimitiveType.Cube, root, c + new Vector3(0, 1.9f, s * 6f), new Vector3(5.3f, .3f, 1.1f), Snow, false, new Vector3(0, s * 6, 0));
            Crate(c + new Vector3(s * 5f, 0, s * 5.2f), 1.8f, Gold); Crate(c + new Vector3(-s * 5.4f, 0, s * 4.8f), 1.4f, White);
            // main lane
            Stone(new Vector3(s * .8f, .9f, s * 18.6f), 2.4f, Vector3.forward); Floaty(new Vector3(-s * 2.5f, F(13, 15), s * 19), Vector3.right, true);
            // flank island
            var f = new Vector3(s * 25, 1.2f, 0); Island(f, 6.5f, Snow, Ice, 910 + s, 9); info.diamonds.Add(f); Mine(f, 1.4f, true); avoid.Add(f);
            info.nodes.Add(f + new Vector3(0, 0, 3.6f)); info.nodes.Add(f + new Vector3(0, 0, -3.6f)); info.nodes.Add(f + new Vector3(s * 3.4f, 0, 0));
            Crate(f + new Vector3(-s * 3.2f, 0, 2.6f), 1.5f, Gold); Crate(f + new Vector3(-s * 3.2f, 0, -2.6f), 1.5f, White); Floaty(new Vector3(s * 16.5f, F(11, 13), 0), Vector3.forward, false);
            for (int z = -1; z <= 1; z += 2) { Stone(new Vector3(s * 12.2f, .4f, z * 21.5f), 2f, Vector3.right); Stone(new Vector3(s * 18, .8f, z * 12.8f), 2f, Vector3.right); Floaty(new Vector3(s * 17, F(11, 14), z * 18), Vector3.right, false); }
        }
        for (int i = 0; i < 10; i++) { // snowy islets, giant presents and sheep in the distance
            float a = (i * 36 + 10) * Mathf.Deg2Rad, r = F(68, 105); var p = new Vector3(Mathf.Cos(a) * r, F(-14, 22), Mathf.Sin(a) * r);
            if (i % 3 == 0) GiantSheep(p, F(1.4f, 2.4f), F(0, 360), true);
            else if (i % 3 == 1) { Crate(p, F(7, 11), Gold); }
            else { float w = F(7, 11); Island(p, w, Snow, Ice, 930 + i, w * 1.4f); for (int k = 0; k < 4; k++) Pine(Group("Pine", p + new Vector3(F(-.5f, .5f) * w, 0, F(-.5f, .5f) * w), new Vector3(0, F(0, 360), 0)), F(1f, 1.9f)); }
        }
        for (int t = 0; t < 2; t++) for (int i = 0; i < 5; i++) MapSheep(info.spawn[t], 2.5f, 8.5f); for (int i = 0; i < 6; i++) MapSheep(c, 5.5f, 9f);
        Snowfall();
    }
    static void Cone(Transform parent, float y, float r, float h, Color c) {
        const int N = 9; var v = new List<Vector3>(); var t = new List<int>(); var top = Vector3.up * h;
        for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N; var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r; var q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * r; Tri(v, t, p, q, top, p + q + Vector3.up * .1f); Tri(v, t, p, q, Vector3.zero, Vector3.down); }
        var o = MeshObj("Cone", Vector3.zero, v, t, null, c, c).transform; o.SetParent(parent, false); o.localPosition = Vector3.up * y;
    }
    static void Pine(Transform g, float s) { // about 5.8 * s tall
        G.Prim(PrimitiveType.Cylinder, g, Vector3.up * .8f * s, new Vector3(.5f, .9f, .5f) * s, Wood);
        for (int i = 0; i < 3; i++) { Cone(g, (1.2f + i * 1.25f) * s, (1.75f - i * .4f) * s, 2.1f * s, Needle); Cone(g, (2.25f + i * 1.25f) * s, (.92f - i * .2f) * s, 1.12f * s, Snow); }
    }
    static void Bauble(Vector3 p, float size, Color c) { // floating ornament to grapple
        G.Prim(PrimitiveType.Sphere, root, p, Vector3.one * size, c, true, default, .15f); G.Prim(PrimitiveType.Cylinder, root, p, new Vector3(size * 1.03f, size * .09f, size * 1.03f), Snow, false, new Vector3(12, 0, 8));
        G.Prim(PrimitiveType.Cylinder, root, p + Vector3.up * size * .53f, new Vector3(size * .24f, size * .07f, size * .24f), Gold);
    }
    static void SantaHat(Transform s) {
        var red = new Color(.85f, .15f, .18f); var g = new GameObject("Hat").transform; g.SetParent(s, false); g.localPosition = new Vector3(0, 1f, .48f); g.localEulerAngles = new Vector3(-8, 0, 14); if (Batch.Have("SantaHat", g)) return;
        G.Prim(PrimitiveType.Cylinder, g, Vector3.zero, new Vector3(.42f, .05f, .42f), White, false); G.Prim(PrimitiveType.Capsule, g, Vector3.up * .15f, new Vector3(.3f, .2f, .3f), red, false); G.Prim(PrimitiveType.Capsule, g, new Vector3(.07f, .33f, 0), new Vector3(.16f, .15f, .16f), red, false, new Vector3(0, 0, -35)); G.Prim(PrimitiveType.Sphere, g, new Vector3(.17f, .42f, 0), Vector3.one * .15f, White, false); Batch.Kit("SantaHat", g);
    }
    static void Snowfall() { // cosmetic only
        var o = Group("Snowfall", Vector3.up * 34, Vector3.zero).gameObject; var ps = o.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.loop = true; m.duration = 10; m.prewarm = true; m.startLifetime = 12; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(.08f, .2f); m.maxParticles = 1600; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 0;
        var e = ps.emission; e.rateOverTime = 125; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(95, 1, 115);
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-.9f, .5f); v.y = new ParticleSystem.MinMaxCurve(-5f, -3.4f); v.z = new ParticleSystem.MinMaxCurve(-.6f, .6f);
        var r = o.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = G.PrimMesh(PrimitiveType.Cube);
        if (G.Snow) { r.sharedMaterial = G.Snow; r.enableGPUInstancing = true; } else { r.sharedMaterial = G.FadeMat(new Color(1, 1, 1, .95f)); r.enableGPUInstancing = false; } r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; ps.Play();
    }
    static void MapSheep(Vector3 c, float r0, float r1) {
        var p = c;
        for (int k = 0; k < 30; k++) {
            float a = F(0, Mathf.PI * 2), r = F(r0, r1); p = c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            bool ok = true; foreach (var q in avoid) if ((q - p).sqrMagnitude < 5f) { ok = false; break; }
            if (ok) break;
        }
        var s = SheepMob.Spawn(p + Vector3.up * .3f, root); s.fromMap = true;
        if (style == 3) SantaHat(s.transform);
        if (style != 1) return; var ring = Models.Root("Ring", s.transform).transform; if (Batch.Have("RubberRing", ring)) return;
        for (int i = 0; i < 10; i++) {
            float a = i * 36 * Mathf.Deg2Rad; G.Prim(PrimitiveType.Sphere, ring, new Vector3(Mathf.Cos(a) * .7f, .6f, Mathf.Sin(a) * .7f), Vector3.one * .42f, i % 2 == 0 ? White : G.TeamColors[0], false);
        }
        Batch.Kit("RubberRing", ring);
    }
}

public class SheepMob : MonoBehaviour {
    const int Cap = 140;
    static readonly List<SheepMob> live = new List<SheepMob>();
    public static float floorY = -25;
    public bool fromMap; public Rigidbody rb;
    Vector3 home, face; GameObject model; float nextHop, stunUntil, dieAt, respawnAt; bool gone;

    public static SheepMob Spawn(Vector3 pos, Transform parent) {
        live.RemoveAll(x => !x);
        if (live.Count >= Cap) { // evict a temporary sheep first
            int k = Mathf.Max(0, live.FindIndex(x => !x.fromMap)); var old = live[k]; live.RemoveAt(k); Destroy(old.gameObject);
        }
        var o = new GameObject("Sheep"); o.AddComponent<Own>(); o.transform.SetParent(parent, false); o.transform.position = pos;
        var s = o.AddComponent<SheepMob>(); s.model = Models.Sheep(o.transform); s.home = pos;
        if (!o.GetComponentInChildren<Collider>()) { var c = o.AddComponent<SphereCollider>(); c.center = Vector3.up * .55f; c.radius = .55f; }
        s.rb = o.AddComponent<Rigidbody>(); s.rb.mass = 25; s.rb.angularDamping = .5f;
        s.face = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward; o.transform.rotation = Quaternion.LookRotation(s.face);
        s.nextHop = Time.time + Random.Range(1f, 5f); s.dieAt = Time.time + 45; live.Add(s); return s;
    }
    public static void Rain(int count) {
        if (G.map == null || G.map.nodes.Count == 0) return;
        for (int i = 0; i < count; i++) {
            var n = G.map.nodes[Random.Range(0, G.map.nodes.Count)];
            var s = Spawn(n + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(22f, 45f), Random.Range(-1.5f, 1.5f)), G.map.root);
            s.home = n; s.stunUntil = Time.time + 2; s.rb.angularVelocity = Random.insideUnitSphere * 6;
        }
    }
    public void Whack(Vector3 vel) {
        if (gone || !rb) return;
        stunUntil = Time.time + 2.5f; rb.linearVelocity = vel; rb.angularVelocity = Random.onUnitSphere * 15;
        Sfx.Play("yelp", transform.position);
    }
    void OnDestroy() { live.Remove(this); }

    void FixedUpdate() {
        float now = Time.time;
        if (!fromMap && now > dieAt) { Destroy(gameObject); return; }
        if (gone) {
            if (now < respawnAt) return;
            gone = false; model.SetActive(true); transform.SetPositionAndRotation(home + Vector3.up, Quaternion.LookRotation(face));
            rb.isKinematic = false; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; return;
        }
        if (transform.position.y < floorY) {
            if (!fromMap) { Destroy(gameObject); return; }
            gone = true; respawnAt = now + 10; rb.isKinematic = true; model.SetActive(false); transform.position = new Vector3(home.x, floorY - 60, home.z); return;
        }
        if (now < stunUntil) return;
        var want = Quaternion.LookRotation(face);
        if (Quaternion.Angle(rb.rotation, want) > 3) { rb.angularVelocity = Vector3.zero; rb.MoveRotation(Quaternion.Slerp(rb.rotation, want, Time.fixedDeltaTime * 6)); }
        if (now < nextHop || rb.linearVelocity.sqrMagnitude > 1) return;
        nextHop = now + Random.Range(1.5f, 6f);
        var back = home - transform.position; back.y = 0;
        face = back.magnitude > 1.8f ? back.normalized : Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
        rb.linearVelocity = face * 2.2f + Vector3.up * Mathf.Sqrt(-Physics.gravity.y) * Random.Range(.7f, 1.1f);
        if (Random.value < .06f) Sfx.Play("baa", transform.position);
    }
}
