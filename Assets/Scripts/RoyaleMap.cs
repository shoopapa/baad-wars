// The battle royale map: one valley, nine places, and a dragon that should have been left where it was.
// This file: the ground, the river, the paths, and what the rest is built with. RoyaleMapPlaces.cs: the nine places. RoyaleMapWilds.cs: everything between them. RoyaleMapLife.cs: whatever moves.
// Every machine builds its own copy, so nothing in here may roll any dice but rng, ask the physics anything, or look at the clock.
using System; using System.Collections.Generic;
using UnityEngine; using UnityEngine.Rendering;

public static partial class RoyaleMap {
    static System.Random rng; static Transform root; static MapInfo info; static RoyaleLife life;
    static float F(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z); static Color C(float r, float g, float b) => new Color(r, g, b);
    static float Sm(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

    static readonly Color Stone = C(.8f, .76f, .69f), Stone2 = C(.67f, .63f, .59f), Stone3 = C(.5f, .48f, .5f), Stone4 = C(.61f, .57f, .55f), Moss = C(.5f, .6f, .38f), Wood = C(.58f, .39f, .22f), Wood2 = C(.71f, .51f, .3f), WoodD = C(.36f, .24f, .16f),
        Plaster = C(.95f, .89f, .75f), Hay = C(.96f, .79f, .33f), Hay2 = C(.85f, .64f, .22f), Bone = C(.95f, .91f, .78f), Bone2 = C(.82f, .75f, .58f), Iron = C(.42f, .44f, .52f), Steel = C(.7f, .74f, .8f), Gold = C(1f, .79f, .2f),
        Dark = C(.13f, .11f, .15f), White = C(.97f, .95f, .9f), Royal = C(.45f, .2f, .66f), Red = C(.84f, .22f, .2f), Blue = C(.24f, .4f, .78f), Slate = C(.27f, .33f, .5f), Tile = C(.78f, .34f, .22f), Tile2 = C(.62f, .26f, .2f), Leaf = C(.33f, .66f, .27f), Leaf2 = C(.47f, .75f, .28f), Autumn = C(.92f, .58f, .2f),
        Needle = C(.13f, .4f, .3f), Needle2 = C(.18f, .49f, .33f), Pink = C(1f, .55f, .7f), Teal = C(.16f, .62f, .6f), Rock1 = C(.6f, .58f, .6f), Rock2 = C(.49f, .47f, .51f), Fire = C(1f, .55f, .12f), Glow = C(1f, .9f, .5f);

    // ---------- where everything is ----------
    class Place { public string name, tag; public float x, z, yaw, flat, blend, y, r; public Vector2 To(float wx, float wz) { float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), dx = wx - x, dz = wz - z; return new Vector2(dx * c - dz * s, dx * s + dz * c); } }
    const int CASTLE = 0, VILLAGE = 1, ABBEY = 2, FARM = 3, CAMP = 4, ARENA = 5, WHARF = 6, HENGE = 7, QUARRY = 8;
    static readonly Place[] At = {
        new Place { name = "RAMALOT CASTLE", tag = "The king is out. The crown is in. The gate is mostly over there.", x = -14, z = 30, yaw = 12, flat = 34, blend = 15, y = 6, r = 33 },
        new Place { name = "MUCH BLEATING", tag = "Everything must go. Most of the villagers already have.", x = 82, z = 36, yaw = -14, flat = 22, blend = 14, y = 2.8f, r = 27 },
        new Place { name = "BAAD HABIT ABBEY", tag = "The monks took a vow of silence. The bell did not.", x = 6, z = 97, yaw = 8, flat = 20, blend = 13, y = 4, r = 24 },
        new Place { name = "SHEAR WIND FARM", tag = "Fresh bread daily, weather and catapults permitting.", x = -92, z = 2, yaw = 0, flat = 22, blend = 16, y = 3.2f, r = 28 },
        new Place { name = "CAMP RAMPAGE", tag = "Day ninety-four of a quick siege.", x = -40, z = -42, yaw = 20, flat = 20, blend = 13, y = 3, r = 26 },
        new Place { name = "THE BAARENA", tag = "The final was a draw. Everyone took it very well.", x = -2, z = -95, yaw = 4, flat = 21, blend = 12, y = 2.2f, r = 26 },
        new Place { name = "EWE-TURN WHARF", tag = "Wool washed while you wait. And wait.", x = 46, z = -32, yaw = -16.7f, flat = 21, blend = 12, y = 1, r = 25 },
        new Place { name = "FLOCKHENGE", tag = "Older than the kingdom. Still waiting on planning permission.", x = -76, z = 78, yaw = -35, flat = 15, blend = 13, y = 6.5f, r = 25 },
        new Place { name = "BONE IDLE QUARRY", tag = "Please put the dragon back where you found it.", x = 81, z = -74, yaw = 132.5f, flat = 18, blend = 10, y = 1.8f, r = 26 },
    };
    static readonly Vector2[] river = Line(30, -138, 32, -118, 38, -100, 47, -82, 54, -66, 52, -52, 40, -12, 33, 6, 33, 30, 40, 52, 51, 72, 53, 92, 47, 112, 52, 138);
    static readonly Vector2[][] paths = {
        Line(-18, 8, -16, -5, -24, -20, -36, -34), Line(-16, -5, 2, -5, 18, -14, 33, -27), Line(58, -36, 66, -46, 74, -62), Line(8, 25, 20, 24, 45, 28, 60, 33, 72, 38), Line(80, 26, 82, 6, 70, -14, 58, -34),
        Line(-14, 52, -9, 66, 0, 78, 4, 86), Line(-6, 98, -30, 102, -52, 94, -66, 82), Line(16, 95, 34, 88, 53, 82, 70, 68, 78, 52), Line(-78, 64, -88, 46, -90, 22), Line(-80, -6, -66, -18, -50, -34),
        Line(-36, -56, -28, -68, -12, -78), Line(12, -86, 26, -88, 43, -89, 58, -84, 68, -78), Line(-18, 8, -40, 6, -62, 12, -78, 8),
    };
    static Vector2[] Line(params float[] a) { var l = new Vector2[a.Length / 2]; for (int i = 0; i < l.Length; i++) l[i] = new Vector2(a[i * 2], a[i * 2 + 1]); return l; }
    static float Off(Vector2[] l, float x, float z) { float best = 1e9f; for (int i = 0; i + 1 < l.Length; i++) { float ax = l[i].x, az = l[i].y, dx = l[i + 1].x - ax, dz = l[i + 1].y - az, k = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)), ex = ax + dx * k - x, ez = az + dz * k - z; best = Mathf.Min(best, ex * ex + ez * ez); } return Mathf.Sqrt(best); }
    static float OffPath(float x, float z) { float b = 1e9f; foreach (var p in paths) b = Mathf.Min(b, Off(p, x, z)); return b; }

    // ---------- the ground: a grid of 2 m squares, cut in two along alternating diagonals ----------
    const int N = 175, PER = 25, CHUNKS = N / PER; const float CELL = 2, EDGE = N * CELL / 2, RIM = 123; // 7 x 7 chunks of 50 m
    static readonly float[] H = new float[(N + 1) * (N + 1)], pd = new float[(N + 1) * (N + 1)], rd = new float[(N + 1) * (N + 1)];
    /// Smooth random numbers from -1 to 1. Our own, so every machine gets the same hills.
    static float Noise(float x, float z, int seed = 0) {
        int xi = Mathf.FloorToInt(x), zi = Mathf.FloorToInt(z); float u = x - xi, w = z - zi; u = u * u * (3 - 2 * u); w = w * w * (3 - 2 * w);
        return Mathf.Lerp(Mathf.Lerp(Hash(xi, zi, seed), Hash(xi + 1, zi, seed), u), Mathf.Lerp(Hash(xi, zi + 1, seed), Hash(xi + 1, zi + 1, seed), u), w);
    }
    static float Hash(int x, int z, int s) { unchecked { uint h = (uint)(x * 374761393 + z * 668265263 + s * 974634777); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffff) / 32767.5f - 1; } }
    static readonly Vector4[] hills = { new Vector4(-70, -72, 20, 7), new Vector4(-46, 58, 17, 4.5f), new Vector4(70, 0, 15, 4.5f), new Vector4(-58, 34, 14, 3.5f), new Vector4(18, -56, 17, 4.5f), new Vector4(82, 84, 17, 6), new Vector4(104, -24, 14, 6), new Vector4(24, 62, 11, 2.5f), new Vector4(-44, -96, 15, 5), new Vector4(-108, 48, 14, 6), new Vector4(-26, 118, 14, 5), new Vector4(-6, -30, 12, 2.5f) }; // x, z, how wide, how high
    static float Shape(float x, float z) {
        float h = 3.4f + Noise(x / 38, z / 38, 1) * 2.4f + Noise(x / 15, z / 15, 2) * .8f; foreach (var q in hills) h += q.w * (1 - Sm(0, q.z, Mathf.Sqrt((x - q.x) * (x - q.x) + (z - q.y) * (z - q.y))));
        foreach (var p in At) { float d = Mathf.Sqrt((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z)); h = Mathf.Lerp(h, p.y, 1 - Sm(p.flat, p.flat + p.blend, d)); }
        var q8 = At[QUARRY].To(x, z); { float d = q8.magnitude, up = q8.y / Mathf.Max(d, .1f), ramp = q8.x < 0 ? Sm(-.42f, -.3f, up) * (1 - Sm(.05f, .2f, up)) : 0; h += Mathf.Lerp((4 * Sm(17.6f, 19.4f, d) + 4 * Sm(24, 26, d)) * Sm(-.45f, .05f, up), 8 * Mathf.Clamp01((d - 14) / 14), ramp) * (1 - Sm(32, 50, d)); } // terraces cut by the diggers
        float r = Off(river, x, z); h = Mathf.Lerp(.95f, h, Sm(6.6f, 15, r)); if (r < 6.8f) h = Mathf.Lerp(-.55f, Mathf.Min(h, .95f), Sm(3f, 6.8f, r));
        float m = Mathf.Sqrt(x * x + z * z) - RIM - Noise(x / 17, z / 17, 3) * 3.5f; if (m > 0) h = Mathf.Lerp(h, 4, Sm(0, 25, m)) + 34 * (1 - Mathf.Exp(-m / 13)) + Mathf.Min(m, 30) * (Noise(x / 13, z / 13, 4) * .45f + Noise(x / 6, z / 6, 5) * .14f);
        return Mathf.Round(h * 100) / 100;
    }
    /// Height of the ground at a spot, on the very triangle that's drawn there.
    public static float Height(float x, float z) {
        float u = Mathf.Clamp((x + EDGE) / CELL, 0, N - .001f), w = Mathf.Clamp((z + EDGE) / CELL, 0, N - .001f); int i = (int)u, j = (int)w; u -= i; w -= j; int k = j * (N + 1) + i; float a = H[k], b = H[k + 1], c = H[k + N + 1], d = H[k + N + 2];
        return (i + j) % 2 == 0 ? w > u ? a + (c - a) * w + (d - c) * u : a + (b - a) * u + (d - b) * w : u + w < 1 ? a + (b - a) * u + (c - a) * w : d + (c - d) * (1 - u) + (b - d) * (1 - w);
    }

    static readonly Color[] Lawn = { C(.45f, .74f, .31f), C(.5f, .77f, .33f), C(.38f, .67f, .3f), C(.6f, .79f, .35f) }, Dirt = { C(.8f, .63f, .41f), C(.75f, .57f, .36f) }, Sand = { C(.91f, .8f, .55f), C(.87f, .74f, .48f) }, Bed = { C(.55f, .57f, .47f), C(.48f, .52f, .46f) }, Cobble = { C(.73f, .7f, .67f), C(.66f, .63f, .62f), C(.7f, .66f, .6f) },
        Cliff = { C(.61f, .57f, .59f), C(.54f, .51f, .55f), C(.66f, .61f, .6f) }, Far = { C(.62f, .64f, .74f), C(.56f, .59f, .71f) }, Snow = { C(.95f, .97f, 1f) }, Needles = { C(.29f, .53f, .29f), C(.34f, .57f, .3f), C(.27f, .47f, .29f) }, Mud = { C(.64f, .49f, .34f), C(.58f, .44f, .31f) }, Soil = { C(.72f, .52f, .27f), C(.67f, .47f, .24f) }, Chalk = { C(.84f, .79f, .7f), C(.78f, .72f, .63f) };
    static Color Paint(float x, float z, float h, float flat, float path, float r, int i) {
        float n = Noise(x / 5, z / 5, 9), n2 = Noise(x / 11, z / 11, 10), R = Mathf.Sqrt(x * x + z * z); Color Of(Color[] l) => l[(int)((Hash(i, 0, 7) * .5f + .5f) * (l.Length - .01f))];
        var q = At[QUARRY].To(x, z); if (R > RIM + 5 || R > RIM - 2 && flat < .8f) return h > 24 + n * 5 && flat > .34f ? Snow[0] : h > 15 + n * 3 ? Of(Far) : Of(Cliff);
        if (r < 8 && h < -.05f) return Of(Bed); if (r < 8.5f && h < .72f + n * .2f) return Of(Sand); if (q.magnitude < 29 + n * 2) return flat < .75f ? Of(Cliff) : q.magnitude < 24 || q.y > 0 ? Of(Chalk) : Of(Dirt);
        if (flat < .72f) return Of(Cliff); if (path < 2.1f + n * .7f) return Of(Dirt);
        q = At[CASTLE].To(x, z); if (Mathf.Abs(q.x) < 21.5f && Mathf.Abs(q.y) < 19.5f) return n2 + n * .4f > .42f ? Of(Lawn) : Of(Cobble); if (Mathf.Abs(q.x) < 4 && q.y < -18 && q.y > -27) return Of(Dirt);
        q = At[VILLAGE].To(x, z); if (q.magnitude < 13.5f + n * 1.5f) return Of(Cobble); q = At[ABBEY].To(x, z); if (Mathf.Abs(q.x + 3) < 6.2f && Mathf.Abs(q.y) < 14) return n > .35f ? Of(Lawn) : Of(Cobble);
        q = At[FARM].To(x, z); if (q.x > -20.5f && q.x < -.5f && q.y > -19 && q.y < -2.5f) return Of(Soil); if ((q - new Vector2(10, -8)).magnitude < 8 + n) return Of(Dirt); q = At[CAMP].To(x, z); if (q.magnitude < 18 + n * 3) return n2 > .45f ? Of(Lawn) : Of(Mud);
        q = At[ARENA].To(x, z); if (q.x * q.x / 400 + q.y * q.y / 90 < 1 + n * .08f) return Of(Sand); q = At[HENGE].To(x, z); if (q.magnitude < 4.6f + n) return Of(Dirt); if (q.magnitude < 13.5f + n) return Of(Lawn); if (q.magnitude < 34 + n * 5) return Of(Needles);
        q = At[WHARF].To(x, z); if (q.magnitude < 15 + n * 2) return n2 > .3f ? Of(Lawn) : Of(Sand); return n2 > .55f ? Lawn[3] : n2 < -.5f ? Lawn[2] : Lawn[Hash(i, 0, 7) > .2f ? 1 : 0];
    }
    static readonly Transform[] solid = new Transform[CHUNKS * CHUNKS], fine = new Transform[CHUNKS * CHUNKS], soil = new Transform[CHUNKS * CHUNKS]; // per chunk: things, small things (no shadow, gone from afar), the ground
    static int Chunk(Vector3 w) => Mathf.Clamp((int)((w.z + EDGE) / (PER * CELL)), 0, CHUNKS - 1) * CHUNKS + Mathf.Clamp((int)((w.x + EDGE) / (PER * CELL)), 0, CHUNKS - 1);
    static System.Collections.IEnumerable Land() {
        for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++) { float x = i * CELL - EDGE, z = j * CELL - EDGE; int k = j * (N + 1) + i; H[k] = Shape(x, z); pd[k] = OffPath(x, z); rd[k] = Off(river, x, z); }
        var v = new List<Vector3>(); var order = new List<Color>(); var tris = new Dictionary<Color, List<int>>();
        for (int c = 0; c < CHUNKS * CHUNKS; c++) {
            Transform Sub(string n) { var t = Models.Root(n + c, root).transform; t.gameObject.AddComponent<Own>(); return t; } solid[c] = Sub("Things"); fine[c] = Sub("Fine"); soil[c] = Sub("Ground"); v.Clear(); order.Clear(); tris.Clear();
            for (int b = 0; b < PER; b++) for (int a = 0; a < PER; a++) {
                int i = c % CHUNKS * PER + a, j = c / CHUNKS * PER + b, k = j * (N + 1) + i; int[] q = (i + j) % 2 == 0 ? new[] { k, k + N + 1, k + N + 2, k, k + N + 2, k + 1 } : new[] { k, k + N + 1, k + 1, k + N + 2, k + 1, k + N + 1 };
                for (int s = 0; s < 6; s += 3) {
                    Vector3 P(int o) => V(o % (N + 1) * CELL - EDGE, H[o], o / (N + 1) * CELL - EDGE); Vector3 A = P(q[s]), B = P(q[s + 1]), D = P(q[s + 2]), m = (A + B + D) / 3; float Mean(float[] f) => (f[q[s]] + f[q[s + 1]] + f[q[s + 2]]) / 3;
                    var col = Paint(m.x, m.z, m.y, Vector3.Cross(B - A, D - A).normalized.y, Mean(pd), Mean(rd), k * 2 + s); if (!tris.TryGetValue(col, out var l)) { tris[col] = l = new List<int>(); order.Add(col); } for (int e = 0; e < 3; e++) l.Add(v.Count + e); v.Add(A); v.Add(B); v.Add(D);
                }
            }
            var mesh = new Mesh { name = "Ground", subMeshCount = order.Count }; mesh.SetVertices(v); for (int s = 0; s < order.Count; s++) mesh.SetTriangles(tris[order[s]], s); mesh.RecalculateNormals(); mesh.RecalculateBounds(); Batch.Bin(root).Add(mesh);
            var o = Models.Root("Land", soil[c]); o.AddComponent<MeshFilter>().sharedMesh = mesh; o.AddComponent<MeshRenderer>().sharedMaterials = order.ConvertAll(x => G.Mat(x)).ToArray(); o.AddComponent<MeshCollider>().sharedMesh = mesh; yield return null;
        }
    }
    /// The river's surface, always at height 0. The banks do the rest.
    static Material water, mist;
    static void Water() {
        if (!water) water = G.FadeMat(new Color(.27f, .66f, .82f, .62f)); var v = new List<Vector3>(); var t = new List<int>(); Vector2 Side(int i) { var d = river[Mathf.Min(i + 1, river.Length - 1)] - river[Mathf.Max(i - 1, 0)]; d.Normalize(); return new Vector2(d.y, -d.x) * 6.6f; }
        for (int i = 0; i < river.Length; i++) { var s = Side(i); v.Add(V(river[i].x - s.x, 0, river[i].y - s.y)); v.Add(V(river[i].x + s.x, 0, river[i].y + s.y)); if (i > 0) { int n = i * 2; t.AddRange(new[] { n - 2, n, n - 1, n - 1, n, n + 1 }); } }
        var m = new Mesh { name = "River" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); Batch.Bin(root).Add(m); var o = Models.Root("River", root); o.AddComponent<Own>(); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = water; r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------- shapes, all of them few-sided and shared ----------
    static readonly Dictionary<int, Mesh> shapes = new Dictionary<int, Mesh>();
    static Mesh Shape(int key, Action<List<Vector3>> build, bool round = true) { // round: every side faces away from the middle
        if (shapes.TryGetValue(key, out var m) && m) return m; var v = new List<Vector3>(); build(v); if (round) for (int i = 0; i < v.Count; i += 3) if (Vector3.Dot(Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]), v[i] + v[i + 1] + v[i + 2]) < 0) (v[i + 1], v[i + 2]) = (v[i + 2], v[i + 1]);
        var t = new int[v.Count]; for (int i = 0; i < t.Length; i++) t[i] = i; m = new Mesh { name = "Royale" + key }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return shapes[key] = m;
    }
    static void Quad(List<Vector3> v, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { v.Add(a); v.Add(b); v.Add(c); v.Add(a); v.Add(c); v.Add(d); }
    static Mesh DrumMesh(int n, float top) => Shape(n * 1000 + Mathf.RoundToInt(top * 100), v => { // n sides, 1 wide, 1 high; top: how wide the upper end is
        Vector3 P(int k, float y, float r) { float a = (k + .5f) * Mathf.PI * 2 / n; return V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
        for (int k = 0; k < n; k++) { Vector3 a = P(k, -.5f, .5f), b = P(k + 1, -.5f, .5f), c = P(k + 1, .5f, .5f * top), d = P(k, .5f, .5f * top); if (top > 0) { Quad(v, a, b, c, d); v.Add(V(0, .5f, 0)); v.Add(c); v.Add(d); } else { v.Add(a); v.Add(b); v.Add(c); } v.Add(V(0, -.5f, 0)); v.Add(a); v.Add(b); } });
    static Mesh GableMesh => Shape(1, v => { Vector3 a = V(-.5f, -.5f, -.5f), b = V(.5f, -.5f, -.5f), c = V(0, .5f, -.5f), z = V(0, 0, 1); v.AddRange(new[] { a, b, c, a + z, b + z, c + z }); Quad(v, a, b, b + z, a + z); Quad(v, a, c, c + z, a + z); Quad(v, b, c, c + z, b + z); }); // the ridge runs along z
    static Mesh WedgeMesh => Shape(2, v => { Vector3 a = V(-.5f, -.5f, -.5f), b = V(-.5f, -.5f, .5f), c = V(-.5f, .5f, .5f), x = V(1, 0, 0); v.AddRange(new[] { a, b, c, a + x, b + x, c + x }); Quad(v, a, b, b + x, a + x); Quad(v, b, c, c + x, b + x); Quad(v, a, c, c + x, a + x); }); // climbs towards +z
    static Mesh RockMesh(int k) => Shape(10 + k, v => { // a ball that has been through a lot
        var r = new System.Random(k * 31 + 5); const int S = 7; var p = new Vector3[2, S]; for (int j = 0; j < 2; j++) for (int s = 0; s < S; s++) { float a = (s + j * .5f) * Mathf.PI * 2 / S, w = (j == 0 ? .5f : .38f) * (.75f + (float)r.NextDouble() * .35f); p[j, s] = V(Mathf.Cos(a) * w, j == 0 ? -.2f + (float)r.NextDouble() * .15f : .22f + (float)r.NextDouble() * .16f, Mathf.Sin(a) * w); }
        for (int s = 0; s < S; s++) { int n = (s + 1) % S; v.AddRange(new[] { p[0, s], p[0, n], p[1, s], p[0, n], p[1, n], p[1, s], p[1, s], p[1, n], V(.05f, .46f, 0), p[0, s], p[0, n], V(0, -.5f, 0) }); } });
    static Mesh RibMesh(int sweep) => Shape(100 + sweep, v => { // a bent, pointed bone: starts at (1,0,0), curls up and over. The thickness is for a radius of 1
        const int K = 9, S = 5; Vector3 P(int i, int s) { float u = i / (float)K, a = u * sweep * Mathf.Deg2Rad, b = s * Mathf.PI * 2 / S, w = Mathf.Lerp(.085f, .022f, u * u) * (i == 0 ? 1.25f : 1); var o = V(Mathf.Cos(a), Mathf.Sin(a), 0); return o * (1 + Mathf.Cos(b) * w) + V(0, 0, Mathf.Sin(b) * w * 1.3f); }
        for (int i = 0; i < K; i++) for (int s = 0; s < S; s++) Quad(v, P(i, s), P(i + 1, s), P(i + 1, s + 1), P(i, s + 1)); for (int s = 1; s + 1 < S; s++) { v.Add(P(0, 0)); v.Add(P(0, s)); v.Add(P(0, s + 1)); v.Add(P(K, 0)); v.Add(P(K, s + 1)); v.Add(P(K, s)); } }, false);
    static Mesh BloomMesh => Shape(4, v => { Vector3 P(int i) => Quaternion.Euler(0, i * 72, 0) * V(0, .5f, .5f); for (int i = 0; i < 5; i++) v.AddRange(new[] { V(0, -.5f, 0), P(i), P(i + 1) }); for (int i = 1; i < 4; i++) v.AddRange(new[] { P(0), P(i), P(i + 1) }); });
    static Mesh StemMesh => Shape(5, v => { foreach (var d in new[] { V(.5f, 0, 0), V(0, 0, .5f) }) v.AddRange(new[] { -d, V(0, 1.1f, 0), d, -d, d, V(0, 1.1f, 0) }); }, false);
    static Mesh TuftMesh => Shape(3, v => { for (int i = 0; i < 4; i++) { var d = Quaternion.Euler(0, i * 90 + 10, 0) * V(0, 0, 1); var s = V(d.z, 0, -d.x) * .11f; var tip = d * (.2f + i % 3 * .09f) + V(0, .75f + i % 2 * .25f, 0); v.AddRange(new[] { d * .06f - s, tip, d * .06f + s, d * .06f - s, d * .06f + s, tip }); } }, false);

    // ---------- building things. g is whatever is being built right now; everything is placed from there. A thing's position is the middle of its underside ----------
    static Transform g; static bool ghost; // ghost: nothing to bump into
    static GameObject Part(Mesh m, Vector3 p, Vector3 s, Color c, Vector3 e, bool col, float emit = 0, bool hollow = false) {
        var o = new GameObject("p"); var t = o.transform; t.SetParent(g, false); t.localPosition = p; t.localEulerAngles = e; t.localScale = s; o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterial = G.Mat(c, emit); if (col && !ghost) Hard(o, m, hollow); return o;
    }
    static void Hard(GameObject o, Mesh m, bool hollow) { if (m == G.PrimMesh(PrimitiveType.Cube)) { o.AddComponent<BoxCollider>(); return; } var k = o.AddComponent<MeshCollider>(); k.convex = !hollow; k.sharedMesh = m; }
    static GameObject Box(Vector3 p, Vector3 s, Color c, Vector3 e = default, bool col = true, float emit = 0) => Part(G.PrimMesh(PrimitiveType.Cube), p + V(0, s.y / 2, 0), s, c, e, col, emit);
    static GameObject Bit(Vector3 p, Vector3 s, Color c, Vector3 e = default, float emit = 0) => Box(p, s, c, e, false, emit);
    static GameObject Drum(Vector3 p, float dia, float h, Color c, bool col = true, float top = 1, int n = 8, Vector3 e = default, float emit = 0) => Part(DrumMesh(n, top), p + V(0, h / 2, 0), V(dia, h, dia), c, e, col, emit);
    static GameObject Ball(Vector3 mid, Vector3 s, Color c, bool col = false, Vector3 e = default, float emit = 0) => Part(Models.BallMesh, mid, s, c, e, col, emit);
    static GameObject Gable(Vector3 p, Vector3 s, Color c, float yaw = 0, bool col = true) => Part(GableMesh, p + V(0, s.y / 2, 0), s, c, V(0, yaw, 0), col);
    static GameObject Rock(Vector3 p, Vector3 s, float yaw, Color c, bool col = true) => Part(RockMesh(Mathf.Abs((int)(yaw * 7)) % 4), p + V(0, s.y * .32f, 0), s, c, V(0, yaw, 0), col);
    static GameObject Rib(Vector3 p, Vector3 e, float r, int sweep = 90, bool col = true, Color? c = null, float fat = 1) => Part(RibMesh(sweep), p, V(r, r, r * fat), c ?? Bone, e, col, 0, true);
    static GameObject Beam(Vector3 a, Vector3 b, float w, Color c, bool col = false, float h = 0) => Part(G.PrimMesh(PrimitiveType.Cube), (a + b) / 2, V(w, h > 0 ? h : w, (b - a).magnitude), c, Quaternion.LookRotation(b - a, Mathf.Abs((b - a).normalized.y) > .99f ? V(0, 0, 1) : Vector3.up).eulerAngles, col);
    static GameObject Log(Vector3 a, Vector3 b, float dia, Color c, bool col = false, float top = 1) => Part(DrumMesh(6, top), (a + b) / 2, V(dia, (b - a).magnitude, dia), c, Quaternion.FromToRotation(Vector3.up, b - a).eulerAngles, col);
    /// Only something to bump into, nothing to see.
    static GameObject Unseen(Mesh m, Vector3 p, Vector3 s, Vector3 e = default) { var o = Part(m, p + V(0, s.y / 2, 0), s, Stone, e, false); UnityEngine.Object.DestroyImmediate(o.GetComponent<MeshRenderer>()); UnityEngine.Object.DestroyImmediate(o.GetComponent<MeshFilter>()); Hard(o, m, false); return o; }
    /// Steps from a up to b: you see steps, your hooves feel a ramp.
    static void Stairs(Vector3 a, Vector3 b, float w, Color c, Color c2, bool open = false) { // open: wooden ones you can see through
        var f = b - a; float h = f.y, full = f.magnitude; f.y = 0; float run = f.magnitude, yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; var side = Quaternion.Euler(0, yaw, 0) * V(w / 2, 0, 0);
        if (open) { float tilt = Mathf.Atan2(h, run) * Mathf.Rad2Deg; var q = Quaternion.Euler(-tilt, yaw, 0); Unseen(G.PrimMesh(PrimitiveType.Cube), (a + b) / 2 - q * V(0, .12f, 0) - V(0, .12f, 0), V(w, .24f, full), q.eulerAngles); foreach (int s in new[] { -1, 1 }) Beam(a + side * s - V(0, .12f, 0), b + side * s - V(0, .12f, 0), .14f, WoodD, false, .34f); for (float y = 2.2f; y < h - .5f; y += 2.4f) foreach (int s in new[] { -1, 1 }) Bit(a + f * (y / h) + side * s * .9f - V(0, .2f, 0), V(.18f, y, .18f), WoodD, V(0, yaw, 0)); }
        else Unseen(WedgeMesh, (a + V(b.x, a.y, b.z)) / 2, V(w, h, run), V(0, yaw, 0));
        int n = Mathf.CeilToInt(h / .3f); for (int i = 0; i < n; i++) { float u = (i + .5f) / n; Bit(a + f * u + V(0, open ? h * u - .1f : 0, 0), V(w, open ? .1f : h * u, run / n * (open ? .92f : 1)), i % 2 == 0 ? c : c2, V(0, yaw, 0)); }
    }
    /// Build something in its own little corner: moved, turned, scaled.
    static Transform In(Vector3 p, Vector3 e, Action build, float s = 1) { var up = g; var t = g = Models.Root("in", up).transform; t.localPosition = p; t.localEulerAngles = e; t.localScale = Vector3.one * s; build(); g = up; return t; }
    static Transform In(Vector3 p, float yaw, Action build, float s = 1) => In(p, V(0, yaw, 0), build, s);
    static void Start(string n, float x, float z, float yaw) { var w = V(x, Height(x, z), z); g = Models.Root(n, solid[Chunk(w)]).transform; g.position = w; g.eulerAngles = V(0, yaw, 0); }
    static Vector3 On(float x, float z, float up = 0) { var w = g.TransformPoint(V(x, 0, z)); return g.InverseTransformPoint(V(w.x, Height(w.x, w.z) + up, w.z)); } // on the ground at x, z
    static float Way(float x, float z) => Mathf.Atan2(x, z) * Mathf.Rad2Deg - g.eulerAngles.y; // the yaw, in here, that looks towards a direction out there
    static float WayTo(int place) { var w = g.position; return Way(At[place].x - w.x, At[place].z - w.z); }

    /// up below 0: on the ground, wherever that is. Otherwise: at that height in here.
    static void Chest(float x, float z, float yaw, float up = -1) { var p = up < 0 ? On(x, z) : V(x, up, z); info.chests.Add(g.TransformPoint(p)); info.chestYaw.Add(Mathf.Repeat(yaw + g.eulerAngles.y, 360)); }
    static void Loot(params float[] xz) { for (int i = 0; i < xz.Length; i += 2) info.loot.Add(g.TransformPoint(On(xz[i], xz[i + 1]))); } static void LootUp(float x, float up, float z) => info.loot.Add(g.TransformPoint(V(x, up, z)));
    static void Nodes(params float[] xz) { for (int i = 0; i < xz.Length; i += 2) info.nodes.Add(g.TransformPoint(On(xz[i], xz[i + 1]))); }

    // ---------- letters: three by five dots, so a sign is a handful of flat pieces ----------
    const string Abc = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,!?-'():/"; static readonly string[] Dots = { "25755", "65656", "34443", "65556", "74647", "74644", "34553", "55755", "72227", "11152", "55655", "44447", "57755", "65555", "75557", "65644", "75571", "65655", "34216", "72222", "55557", "55552", "55775", "55255", "55222", "71247", "75557", "26227", "61247", "61216", "55711", "74616", "34757", "71222", "75757", "75716", "00002", "00024", "22202", "61202", "00700", "22000", "12221", "42224", "02020", "11244" };
    /// Words, readable from the +z side. h: how high a letter is. wide: squeeze it to fit.
    static void Text(Vector3 mid, float yaw, string s, float h, Color c, float wide = 99, float emit = 0) {
        s = s.ToUpperInvariant(); float u = h / 5, full = (s.Length * 4 - 1) * u, k = Mathf.Min(1, wide / full); var v = new List<Vector3>(); int col = 0;
        foreach (char ch in s) { int at = Abc.IndexOf(ch); if (at >= 0) for (int r = 0; r < 5; r++) { int bits = Dots[at][r] - '0'; for (int b = 0; b < 3; b++) if ((bits >> (2 - b) & 1) != 0) { int e = b; while (e < 2 && (bits >> (1 - e) & 1) != 0) e++; float x0 = full / 2 - (col + b) * u, x1 = full / 2 - (col + e + 1) * u, y1 = h / 2 - r * u, y0 = y1 - u; Quad(v, V(x0 * k, y0, 0), V(x0 * k, y1, 0), V(x1 * k, y1, 0), V(x1 * k, y0, 0)); b = e; } } col += 4; }
        for (int i = 0; i < v.Count; i += 3) if (Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]).z < 0) (v[i + 1], v[i + 2]) = (v[i + 2], v[i + 1]);
        var t = new int[v.Count]; for (int i = 0; i < t.Length; i++) t[i] = i; var m = new Mesh { name = "wear" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); // "wear": whoever welds it clears it up
        Part(m, mid, Vector3.one, c, V(0, yaw, 0), false, emit);
    }
    /// A board on a post with something to say, on both sides
    static void Board(Vector3 p, float yaw, float w, params string[] lines) => In(p, V(0, yaw, F(-4, 4)), () => { float h = lines.Length * .34f + .16f; foreach (int s in new[] { -1, 1 }) Box(V(s * w * .36f, 0, 0), V(.13f, 1.05f + h, .13f), WoodD); Box(V(0, 1, .02f), V(w, h, .12f), Wood2); for (int i = 0; i < lines.Length; i++) for (int s = 0; s < 2; s++) Text(V(0, 1 + h - .25f - i * .34f, s == 0 ? .085f : -.045f), s * 180, lines[i], .22f, Dark, w - .2f); });
    /// A crossroads: one arm per place, each pointing the right way. The words are up to whoever painted it
    static void Signpost(float x, float z, params (int to, string says)[] arms) {
        Start("Signpost", x, z, 0); Box(V(0, 0, 0), V(.2f, 1.75f + arms.Length * .48f, .2f), WoodD); Rock(V(.2f, 0, .2f), V(.9f, .5f, .8f), 30, Rock1, false); Took(x, z, 1.2f); int i = 0;
        foreach (var (to, says) in arms) { float w = Mathf.Max(1.5f, says.Length * .185f + .35f), y = 1.55f + i++ * .48f; In(V(0, y, 0), WayTo(to), () => { Bit(V(0, 0, w / 2 + .1f), V(.09f, .38f, w), i % 2 == 0 ? Wood2 : Plaster); Bit(V(0, .055f, w + .1f), V(.085f, .27f, .27f), i % 2 == 0 ? Wood2 : Plaster, V(45, 0, 0)); Text(V(.05f, .19f, w / 2 + .1f), 90, says, .22f, Dark, w - .1f); Text(V(-.05f, .19f, w / 2 + .1f), -90, says, .22f, Dark, w - .1f); }); }
    }

    // ---------- all of it ----------
    static MapInfo Info(Transform to) => new MapInfo { name = G.MapNames[G.ROYALE_MAP], root = to, voidY = -40, gravity = -22, radius = 127, sky = C(.6f, .82f, .97f), height = Height, spawn = new[] { Vector3.zero }, bed = new Vector3[0], shop = new Vector3[0], gen = new Vector3[0] };
    /// Just the light, for the lobby.
    public static MapInfo SkyOnly(Transform to) { var i = Info(to); i.height = (x, z) => 0; Sky(i); return i; }
    // It's the same valley every time and nothing in it breaks, so it's built once and kept: hidden in the lobby, back for the next match.
    // Built bit by bit while everybody's in the lobby, so a slow computer doesn't freeze when the match starts.
    static MapInfo kept; static System.Collections.IEnumerator making; static int kids;
    /// Build for a few milliseconds. The lobby calls this every frame.
    public static void Prepare() { if (making == null && kept != null && kept.root) return; making ??= Make(); var w = System.Diagnostics.Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 5) if (!making.MoveNext()) { making = null; Hide(); return; } }
    /// The whole valley, ready to play in.
    public static MapInfo Show() { if (making == null && (kept == null || !kept.root)) making = Make(); if (making != null) { while (making.MoveNext()) { } making = null; } kept.gravity = -22; kept.root.gameObject.SetActive(true); Sky(kept); return kept; }
    public static bool Is(MapInfo m) => m != null && m == kept;
    /// Put it away, without whatever the match left lying about.
    public static void Hide() { var r = kept.root; for (int i = r.childCount - 1; i >= kids; i--) UnityEngine.Object.Destroy(r.GetChild(i).gameObject); r.gameObject.SetActive(false); }
    /// Another map is coming: give the memory back.
    public static void Forget() { making = null; if (kept != null && kept.root) { kept.root.gameObject.SetActive(false); UnityEngine.Object.Destroy(kept.root.gameObject); } kept = null; }
    static System.Collections.IEnumerator Make() {
        root = new GameObject("Map " + G.MapNames[G.ROYALE_MAP]).transform; rng = new System.Random(94); kept = info = Info(root);
        life = root.gameObject.AddComponent<RoyaleLife>(); life.enabled = false; taken.Clear(); ghost = false; foreach (var _ in Land()) yield return null; Water(); info.spawn[0] = V(0, Height(0, 0), 0);
        foreach (var p in At) info.areas.Add(new Area { name = p.name, tagline = p.tag, pos = V(p.x, p.y, p.z), radius = p.r });
        int n = 0; foreach (var f in new Action[] { Castle, Village, Abbey, Farm, Camp, Arena, Wharf, Henge, Quarry }) { var p = At[n++]; Start(p.name, p.x, p.z, p.yaw); g.position = V(p.x, p.y, p.z); f(); yield return null; } // the same order as the names above
        Wilds(); yield return null; Edge(); Heavens(); yield return null;
        for (int c = 0; c < solid.Length; c++) {
            foreach (var r in solid[c].GetComponentsInChildren<MeshRenderer>()) { var b = r.bounds.size; if (b.x + b.y + b.z < 2.5f && !r.GetComponent<Collider>() && r.GetComponentInParent<Own>().transform == solid[c]) r.transform.SetParent(fine[c], true); }
            Batch.Weld(solid[c]); yield return null; Batch.Weld(fine[c]); Batch.Weld(soil[c]); life.Add(fine[c], null, 0, 72); foreach (var t in new[] { fine[c], soil[c] }) foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off; yield return null;
        }
        Batch.Weld(root); life.Ready(); life.enabled = true; g = null; kids = root.childCount;
        foreach (Item i in Enum.GetValues(typeof(Item))) { yield return null; UnityEngine.Object.Destroy(Royale.Show(new Royale.Thing { item = i, pos = V(0, -50, 0) }, root)); } yield return null; UnityEngine.Object.Destroy(RoyaleModels.Chest(root)); UnityEngine.Object.Destroy(RoyaleModels.Crate(root)); // the first one of each takes longest, so get that over with
    }
    static void Sky(MapInfo info) {
        SheepMob.floorY = info.voidY; var old = info.root.Find("Sun"); var l = old ? old.GetComponent<Light>() : new GameObject("Sun").AddComponent<Light>(); l.transform.SetParent(info.root, false); l.type = LightType.Directional; l.shadows = LightShadows.Soft; l.shadowStrength = .72f; l.intensity = .8f; l.color = C(1f, .94f, .8f); l.transform.eulerAngles = V(44, -38, 0);
        RenderSettings.skybox = null; RenderSettings.sun = l; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = C(.43f, .43f, .52f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = info.sky; RenderSettings.fogStartDistance = 120; RenderSettings.fogEndDistance = 480;
        var cam = Camera.main; if (cam) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = info.sky; }
    }
    /// Nobody leaves: unseen walls on the mountainside. Layer 2, so hooks and bullets don't notice them.
    static void Edge() { for (int i = 0; i < 32; i++) { float a = i * 11.25f * Mathf.Deg2Rad; var o = Models.Root("Edge", root); o.layer = 2; o.transform.position = V(Mathf.Sin(a) * 133, 60, Mathf.Cos(a) * 133); o.transform.eulerAngles = V(0, i * 11.25f, 0); o.AddComponent<BoxCollider>().size = V(28, 160, 3); } }
}
