// The battle royale: glide in, loot, stay out of the Wolf Fog, be the last flock standing. The host decides everything here, like in Game.cs.
// Where things are: the numbers and the fog below, the host's side and what everyone sees in the Game part under it. Your own sheep: RoyalePlayer.cs. Bots: RoyaleBots.cs. Screens: RoyaleUI.cs. The map: RoyaleMap.cs. Models: RoyaleModels.cs.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public static class Royale {
    // ---------- balance: change it here ----------
    public const float GLIDE_HEIGHT = 58, GLIDE_FALL = 7, GLIDE_DIVE = 20, GLIDE_SPEED = 16, GLIDE_TIME = 30; // metres, metres per second; nobody floats longer than GLIDE_TIME
    public const float FALL_SAFE = 17, FALL_HURT = 5;                 // landing faster than this hurts this much per m/s: about 7 m up is free, 30 m is not
    public const float HOOK_WAIT = 14, HOOK_KICK = 11, HOOK_PULL = 75, HOOK_MAX = 42, HOOK_TIME = 1.4f, HOOK_UP = 14; // the grapple here: one hard yank, then a long wait
    public const float DOWN_TIME = 40, HELP_TIME = 4, HELP_DIST = 3;  // seconds until a knocked sheep is gone, seconds to get it back up
    public const int DOWN_HP = 60, UP_HP = 30, BUCKET = 1, HELM = 3;  // helmets: how many headshots they take
    public const float HELMET_CAP = 60, SNIPER = .85f;                // a stopped headshot never does more than this; snipers don't kill from full health with one body shot
    public static readonly (float wait, float shrink, float size, float hurt)[] Stages = { (100, 40, .6f, 1), (40, 30, .33f, 2), (30, 25, .15f, 4), (20, 20, .05f, 7), (10, 20, 0, 10) }; // size: share of the first circle. hurt: health a second outside
    static readonly float[] Crates = { 115, 205 }; public static int Drops => Crates.Length; // when supply drops come, each with a sniper
    /// How big the first circle is. Small matches start with most of the valley already gone, so there's always a fight about three minutes in.
    public static float StartRadius(int sheep) => Mathf.Clamp(26.5f * Mathf.Sqrt(sheep), 55, 125);

    public static readonly Color[] RareColors = { new Color(.72f, .74f, .78f), new Color(.35f, .85f, .35f), new Color(.3f, .6f, 1f), new Color(.75f, .4f, 1f), new Color(1f, .72f, .15f) };
    public static readonly string[] RareNames = { "COMMON", "UNCOMMON", "RARE", "EPIC", "LEGENDARY" };
    /// Purple guns are rifles, gold guns are snipers, so the glow tells you what it is
    public static int Rarity(Item i) { switch (i) {
        case Item.Smg: case Item.Shotgun: case Item.Mini: case Item.Bucket: return 1; case Item.Cannon: case Item.Ewezi: case Item.Big: case Item.Pearl: return 2;
        case Item.Rifle: case Item.Ram: case Item.Helm: case Item.Grapple: case Item.SheepBomb: return 3; case Item.Shears: case Item.Sniper: return 4; default: return 0; } }
    /// The most you can carry
    public static int Cap(Item i) { switch (i) { case Item.Bandage: return 9; case Item.Mini: return 6; case Item.Big: return 2; case Item.Frag: case Item.Smoke: return 3; case Item.Pearl: case Item.SheepBomb: return 2; default: return 1; } }
    public static bool Heals(Item i) => i >= Item.Bandage && i <= Item.Big; public static bool Throws(Item i) => i >= Item.Frag && i <= Item.SheepBomb; public static bool Hat(Item i) => i == Item.Bucket || i == Item.Helm;
    public static float UseTime(Item i) => i == Item.Bandage ? 3 : i == Item.Mini ? 2 : 4.5f;
    public static bool CanUse(PlayerInfo p, Item i) => p.items[(int)i] > 0 && !p.knocked && (i == Item.Bandage ? p.hp < 100 : i == Item.Mini ? p.shield < 50 : p.shield < 100);
    public static int Guns(PlayerInfo p) { int n = 0; for (int i = 0; i < G.ITEMS; i++) if (p.items[i] > 0 && G.Gun((Item)i) != null) n++; return n; }
    public static int HatOf(Item i) => i == Item.Bucket ? 1 : 2; public static int HatHits(int hat) => hat == 1 ? BUCKET : hat == 2 ? HELM : 0;
    /// Worth taking without being asked
    public static bool Wants(PlayerInfo p, Item i) => G.Gun(i) != null ? p.items[(int)i] == 0 && Guns(p) < 2 : Hat(i) ? HatHits(HatOf(i)) > p.helmet : p.items[(int)i] < Cap(i);
    /// You can take it if you ask: a gun for the one in your hands
    public static bool Swaps(PlayerInfo p, Item i) => G.Gun(i) != null && p.items[(int)i] == 0 && Guns(p) >= 2;

    // ---------- the fog: a circle that waits, then closes. Everyone works out where it is from the same two circles ----------
    public static Vector3 c0, c1; public static float r0, r1, from, to; public static int stage = -1;
    public static void Fog(out Vector3 c, out float r) { float k = to > from ? Mathf.Clamp01((Time.time - from) / (to - from)) : 1; c = Vector3.Lerp(c0, c1, k); r = Mathf.Lerp(r0, r1, k); }
    public static float FogDepth(Vector3 p) { if (stage < 0) return -1; Fog(out var c, out float r); p.y = c.y = 0; return (p - c).magnitude - r; } // above 0: in it
    public static bool InFog(Vector3 p) => FogDepth(p) > 0;
    public static bool Closing => Time.time >= from && Time.time < to;
    public static float Hurt => Stages[Mathf.Clamp(stage, 0, Stages.Length - 1)].hurt;

    /// Nothing solid between you and it, so nobody helps or opens through a wall. Sheep don't count, and neither does the thing itself.
    public static bool Reach(Vector3 eye, Vector3 at, Transform it) { foreach (float up in heights) { var d = at + Vector3.up * up - eye; int n = Physics.RaycastNonAlloc(eye, d.normalized, rays, Mathf.Max(0, d.magnitude - .3f), ~(1 << 2), QueryTriggerInteraction.Ignore); bool ok = true; for (int i = 0; i < n; i++) if (!rays[i].rigidbody && !(it && rays[i].transform.IsChildOf(it)) && !rays[i].collider.GetComponentInParent<Avatar3D>()) ok = false; if (ok) return true; } return false; }
    static readonly float[] heights = { .45f, 1 }; static readonly RaycastHit[] rays = new RaycastHit[16];

    // ---------- what lies about ----------
    public class Thing { public int id, count, by; public Item item; public Vector3 pos; public float at; public GameObject go; public Transform spin; }
    public class Box { public int id; public Vector3 pos; public float yaw, landAt; public bool open, crate; public GameObject go; } // a chest, or a supply drop
    public static readonly Dictionary<int, Thing> things = new Dictionary<int, Thing>(); public static readonly Dictionary<int, Box> boxes = new Dictionary<int, Box>(); const int CRATE = 1000;
    public static void Clear() { stage = -1; foreach (var t in things.Values) if (t.go) Object.Destroy(t.go); foreach (var b in boxes.Values) if (b.go) Object.Destroy(b.go); things.Clear(); boxes.Clear(); if (wall) Object.Destroy(wall.gameObject); wall = null; foreach (var e in eyes) if (e) Object.Destroy(e.gameObject); eyes.Clear(); }

    static readonly (Item item, int count, int floor, int chest)[] GunOdds = { (Item.Pistol, 1, 22, 5), (Item.Smg, 1, 15, 14), (Item.Shotgun, 1, 14, 14), (Item.Cannon, 1, 11, 13), (Item.Ewezi, 1, 10, 13) }; // rifles and snipers are counted out, see below
    static readonly (Item item, int count, int floor, int chest)[] ExtraOdds = { (Item.Bandage, 3, 28, 0), (Item.Mini, 2, 26, 0), (Item.Big, 1, 12, 0), (Item.Bucket, 1, 11, 24), (Item.Helm, 1, 3, 14), (Item.Frag, 2, 8, 14), (Item.Smoke, 2, 5, 8), (Item.Pearl, 1, 3, 10), (Item.SheepBomb, 1, 2, 10), (Item.Grapple, 1, 3, 12) };
    static readonly (Item item, int count, int floor, int chest)[] HealOdds = { (Item.Bandage, 3, 0, 30), (Item.Mini, 3, 0, 40), (Item.Big, 1, 0, 30) };
    static (Item, int) Pick((Item item, int count, int floor, int chest)[] odds, bool chest) {
        bool Out(Item i) => i == Item.Grapple && BattleRules.Now.Hooks != 0; int all = 0; foreach (var o in odds) if (!Out(o.item)) all += chest ? o.chest : o.floor; int r = Random.Range(0, all);
        foreach (var o in odds) if (!Out(o.item) && (r -= chest ? o.chest : o.floor) < 0) return (o.item, o.count); return (Item.Bandage, 3);
    }
    public static (Item, int) OnFloor() => Pick(Random.value < .55f ? GunOdds : ExtraOdds, false);
    public const int SNIPERS = 5, RIFLES = 10; // in a whole match, both kinds together and supply drops included. Fewer with less than 12 sheep
    public static int Share(int most, int sheep) => Mathf.Clamp(Mathf.CeilToInt(most * sheep / 12f), 1, most);
    public static Item ASniper => Random.value < .5f ? Item.Shears : Item.Sniper; public static Item ARifle => Random.value < .6f ? Item.Rifle : Item.Ram;
    /// special: the rifle or sniper that was put in this one, or Bat for whatever comes up
    public static IEnumerable<(Item, int)> InBox(bool crate, Item special) {
        if (crate) yield return (ASniper, 1); else if (special != Item.Bat) yield return (special, 1); else yield return Pick(GunOdds, true); if (crate) { yield return (Item.Big, 2); yield return (Item.Helm, 1); } else yield return Pick(HealOdds, true); yield return Pick(ExtraOdds, true);
    }

    // ---------- teams ----------
    /// How many teams there will be
    public static int TeamsFor(BattleRules r, int people) => Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(r.Flock, people, r.SquadSize * 2) / (float)r.SquadSize), 2, G.MAX_TEAMS);
    public static bool Solo => (G.phase == Phase.Lobby ? BattleRules.Next : BattleRules.Now).SquadSize == 1;
    /// What to call a team: in solo it's one sheep, so by its name
    public static string TeamName(int t) { if (G.Royale && Solo) foreach (var p in G.players.Values) if (p.team == t) return p.name; return G.TeamNames[t]; }
    public static int Standing(int team) { int n = 0; foreach (var p in G.players.Values) if (p.team == team && p.alive && !p.knocked) n++; return n; }
    public static int TeamsLeft { get { int n = 0; for (int t = 0; t < G.TeamCount; t++) foreach (var p in G.players.Values) if (p.team == t && !p.eliminated) { n++; break; } return n; } }
    public static int SheepLeft { get { int n = 0; foreach (var p in G.players.Values) if (!p.eliminated) n++; return n; } }

    /// When the next supply drop comes, in seconds of the match
    public static float CrateAt(int i) => i < Crates.Length ? Crates[i] * BattleRules.Now.StormPace : 1e9f;
    public static int NewCrate(int i) => CRATE + i;

    // ---------- what everyone sees, every frame ----------
    static Transform wall; static Mesh wallMesh; static readonly Material[] wallMats = new Material[4]; static readonly List<Transform> eyes = new List<Transform>(); static float nextFar, nextCough; static float fogNear, fogFar; static Color fogTint; static bool foggy;
    static readonly Color Purple = new Color(.42f, .3f, .55f);
    public static void Tick() {
        var c = PlayerCtl.I ? PlayerCtl.I.cam.transform : null; if (!c || stage < 0) return; float t = Time.time; var at = c.position;
        foreach (var p in G.players.Values) if (p.avatar) p.avatar.Royale(p);
        bool far = t > nextFar; if (far) nextFar = t + .3f; if (t > nextCough && G.Me != null && G.Me.alive && !G.Me.gliding && InFog(at)) { nextCough = t + 3; Sfx.Play2D("fog"); }
        foreach (var x in things.Values) { if (!x.go) continue; if (far) { bool near = (x.pos - at).sqrMagnitude < 70 * 70; if (x.go.activeSelf != near) x.go.SetActive(near); } if (x.go.activeSelf) { x.spin.localEulerAngles = new Vector3(0, t * 60 + x.id * 40, 0); x.spin.localPosition = Vector3.up * (.42f + Mathf.Sin(t * 2 + x.id) * .07f); } }
        foreach (var b in boxes.Values) if (b.crate && b.go) { float left = b.landAt - t; b.go.transform.position = b.pos + Vector3.up * Mathf.Max(0, left * 6); if (left <= 0 && b.yaw >= 0) { b.yaw = -1; RoyaleModels.Falling(b.go, false); Fx.Puff(b.pos + Vector3.up, Color.white, 20); } }
        // the wall, with somebody looking out of it
        if (!wall) Wall(); Fog(out var mid, out float r); wall.position = new Vector3(mid.x, -30, mid.z); wall.localScale = new Vector3(Mathf.Max(r, .05f), 1, Mathf.Max(r, .05f));
        for (int i = 0; i < eyes.Count; i++) { float a = i * 6.2832f / eyes.Count + Mathf.Sin(t * .13f + i) * .3f; var q = new Vector3(mid.x + Mathf.Cos(a) * (r + 1.5f), 0, mid.z + Mathf.Sin(a) * (r + 1.5f)); bool on = Mathf.Repeat(t * .25f + i * .37f, 1) < .8f && r > 4; if (eyes[i].gameObject.activeSelf != on) eyes[i].gameObject.SetActive(on); if (!on) continue; q.y = (G.map.height != null ? G.map.height(q.x, q.z) : 0) + 1.5f; eyes[i].position = q; eyes[i].LookAt(new Vector3(mid.x, q.y, mid.z)); }
        // inside it you can't see far
        bool inside = InFog(at); if (!foggy) { fogNear = RenderSettings.fogStartDistance; fogFar = RenderSettings.fogEndDistance; fogTint = RenderSettings.fogColor; foggy = true; } float k = 1 - Mathf.Exp(-Time.deltaTime * 4);
        RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, inside ? 3 : fogNear, k); RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, inside ? 45 : fogFar, k); RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, inside ? Purple : fogTint, k); PlayerCtl.I.cam.backgroundColor = Color.Lerp(G.map.sky, Purple, Mathf.InverseLerp(fogFar, 45, RenderSettings.fogEndDistance));
    }
    public static void HideWall(bool h) { if (wall) wall.gameObject.SetActive(!h); if (h) foreach (var e in eyes) if (e) e.gameObject.SetActive(false); }
    public static void ClearSky() { if (foggy) { RenderSettings.fogStartDistance = fogNear; RenderSettings.fogEndDistance = fogFar; RenderSettings.fogColor = fogTint; if (PlayerCtl.I && G.map != null) PlayerCtl.I.cam.backgroundColor = G.map.sky; } foggy = false; }
    static void Wall() {
        const int N = 64; const float TOP = 130; wall = Models.Root("Wolf Fog", G.map.root).transform; var v = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i <= N; i++) { float a = i * 6.2832f / N; var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(p); v.Add(p + Vector3.up * TOP); }
        for (int i = 0; i < N; i++) { int a = i * 2; tri.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3, a, a + 2, a + 1, a + 2, a + 3, a + 1 }); } // both sides
        var m = wallMesh; if (!m) { m = wallMesh = new Mesh { name = "Fog" }; m.SetVertices(v); m.SetTriangles(tri, 0); m.normals = v.Select(p => Vector3.up).ToArray(); /* lit from above, the same all the way round */ m.RecalculateBounds(); } int k = 0;
        foreach (var (size, high, a) in new[] { (1f, 1f, .28f), (1.012f, .5f, .3f), (1.024f, .37f, .34f), (1.036f, .3f, .34f) }) { /* thickest near the ground */ var o = Models.Root("Side", wall); o.transform.localScale = new Vector3(size, high, size); o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterial = wallMats[k] ? wallMats[k] : wallMats[k] = G.FadeMat(new Color(.74f, .5f, 1f, a)); k++; }
        eyes.Clear(); for (int i = 0; i < 14; i++) { var e = Models.Root("Eyes", G.map.root).transform; foreach (int s in new[] { -1, 1 }) G.Prim(PrimitiveType.Sphere, e, new Vector3(s * .22f, 0, 0), new Vector3(.2f, .13f, .1f), new Color(1, .85f, .2f), false, new Vector3(0, 0, s * 20), 1.5f); eyes.Add(e); }
    }
    public static GameObject Show(Thing x, Transform on = null) {
        var g = Models.Root("Loot", on ? on : G.map.root); g.transform.position = x.pos; x.spin = Models.Root("Spin", g.transform).transform; var m = Models.Weapon(x.item, x.spin); foreach (var c in m.GetComponentsInChildren<Collider>()) { c.enabled = false; Object.Destroy(c); }
        bool gun = G.Gun(x.item) != null; m.transform.localScale *= gun ? 1.5f : Throws(x.item) || x.item == Item.Grapple ? 1.2f : 1.35f; if (gun) m.transform.localPosition = Vector3.back * .35f; int rare = Rarity(x.item); var haze = RoyaleModels.Haze(g.transform, RareColors[rare], .8f + rare * .1f); if (Physics.Raycast(x.pos + Vector3.up * .6f, Vector3.down, out var h, 1.5f, ~(1 << 2), QueryTriggerInteraction.Ignore) && !h.rigidbody) haze.SetPositionAndRotation(h.point, Quaternion.FromToRotation(Vector3.up, h.normal)); // lies along the slope
        g.SetActive(false); return g;
    }
}

public partial class Game {
    // ================= SERVER, battle royale =================
    readonly Dictionary<int, Item> special = new Dictionary<int, Item>(); /* which chests have a rifle or a sniper in them */ int thingId, crates; float nextTake, nextFogHurt; readonly Dictionary<int, (int who, float since)> helping = new Dictionary<int, (int, float)>(); readonly Dictionary<int, int> downBy = new Dictionary<int, int>(); readonly Dictionary<int, float> glideUntil = new Dictionary<int, float>(), usingSince = new Dictionary<int, float>();
    /// Puts everyone in a team that exists and has room. Friends end up together unless they pick otherwise.
    void FitRoyale() {
        var r = BattleRules.Next; var people = G.players.Values.Where(p => !p.bot).OrderBy(p => p.id).ToList(); if (r.SquadSize > fitted && (r.Flock > 0 || people.Count > r.SquadSize)) { people = people.OrderBy(p => p.team).ThenBy(p => p.id).ToList(); foreach (var p in people) p.team = -1; } fitted = r.SquadSize; /* bigger flocks: friends together, not against each other. Pairs stay pairs, and without bots somebody has to be the other side */ int teams = Royale.TeamsFor(r, people.Count); if (r.SquadSize > 1 && people.Count >= teams * r.SquadSize) teams = Mathf.Min(teams + 1, G.MAX_TEAMS); /* every place taken: a spare team, or nobody could swap */ if (teams != G.royaleTeams) { G.royaleTeams = teams; SendPhase(); }
        var n = new int[teams]; foreach (var p in people) { int t = p.team; if (t < 0 || t >= teams || n[t] >= r.SquadSize) t = System.Array.FindIndex(n, x => x < r.SquadSize); n[t]++; if (t != p.team) { p.team = t; SendPlayer(p); } }
    }
    /// The circles, the chests, the loot and everybody in the air above it all.
    void BeginRoyale() {
        thingId = crates = 0; zoneAgain = Time.time + 6; nextTake = nextFogHurt = 0; helping.Clear(); downBy.Clear(); glideUntil.Clear(); usingSince.Clear();
        float r = Mathf.Min(Royale.StartRadius(G.players.Count), G.map.radius); var c = Random.insideUnitCircle * (G.map.radius - r); var mid = new Vector3(c.x, 0, c.y); Royale.c1 = mid; Royale.r1 = r; NextFog(0);
        // the good guns are dealt out like cards: snipers in chests and supply drops, rifles in chests and a few on the ground
        special.Clear(); int people = G.players.Count, snipers = Mathf.Max(0, Royale.Share(Royale.SNIPERS, people) - Royale.Drops), rifles = Royale.Share(Royale.RIFLES, people); var shut = Royale.boxes.Keys.OrderBy(_ => Random.value).ToList(); var floor = G.map.loot.Where(p => !Royale.InFog(p)).OrderBy(_ => Random.value).ToList();
        int lying = Mathf.Min(Mathf.Max(rifles * 2 / 5, rifles + snipers - shut.Count), floor.Count); for (int i = 0; i < shut.Count && i < snipers + rifles - lying; i++) special[shut[i]] = i < snipers ? Royale.ASniper : Royale.ARifle;
        for (int i = 0; i < floor.Count; i++) { var (item, n) = i < lying ? (Royale.ARifle, 1) : Royale.OnFloor(); Drop(item, n, floor[i]); }
        var order = Enumerable.Range(0, G.TeamCount).OrderBy(_ => Random.value).ToList(); float turn = Random.value * 360;
        foreach (var p in G.players.Values.ToList()) {
            var away = Quaternion.Euler(0, turn + order.IndexOf(p.team) * 360f / G.TeamCount, 0) * Vector3.forward; var j = Random.insideUnitCircle * 3; var at = mid + away * r * .72f + new Vector3(j.x, 0, j.y); at.y = G.map.height(at.x, at.z) + Royale.GLIDE_HEIGHT + p.id % 4;
            p.alive = p.gliding = true; p.hp = 100; p.shield = p.helmet = p.hat = 0; p.knocked = p.usingItem = false; p.dealt = 0; p.pos = at; p.yaw = Quaternion.LookRotation(-away).eulerAngles.y; p.invulnUntil = Time.time + 99; glideUntil[p.id] = Time.time + Royale.GLIDE_TIME; SendPlayer(p); Net.ToAll(Msg.Respawn, p.id, p.pos, p.yaw);
        }
        Bots.Begin(); Shout(BattleRules.Now.SquadSize == 1 ? "TRUST NO EWE" : "STICK WITH YOUR FLOCK", 4);
    }
    void Shout(string s, float dur = 3) => Net.ToAll(Msg.Banner, s, dur, 0, "", 0f);
    void NextFog(int stage) { // the next circle lies somewhere inside this one
        var s = Royale.Stages[stage]; float pace = BattleRules.Now.StormPace, first = stage == 0 ? Royale.r1 : fogFirst; fogFirst = first; float r = first * s.size; var j = Random.insideUnitCircle * Mathf.Max(0, Royale.r1 - r) * .9f; var next = Royale.c1 + new Vector3(j.x, 0, j.y);
        Net.ToAll(Msg.Zone, stage, Royale.c1, Royale.r1, next, r, s.wait * pace, s.shrink * pace);
    }
    readonly Dictionary<int, float> knockedAt = new Dictionary<int, float>(); float fogFirst, zoneAgain; int fitted;
    void Drop(Item item, int count, Vector3 pos, int by = -1) => Net.ToAll(Msg.LootAdd, thingId++, (int)item, count, pos, by);
    /// Puts things in a ring around a spot, on whatever is under it.
    void Scatter(List<(Item, int)> l, Vector3 mid, float size, int by, float turn = 0, float arc = 360) {
        for (int i = 0; i < l.Count; i++) {
            float a = turn + (l.Count == 1 ? 0 : arc >= 360 ? i * 360f / l.Count : (i / (l.Count - 1f) - .5f) * arc); var d = Quaternion.Euler(0, a, 0) * Vector3.forward; float far = Physics.Raycast(mid + Vector3.up * .9f, d, out var h, size + .3f, ~(1 << 2), QueryTriggerInteraction.Ignore) && !h.rigidbody ? Mathf.Max(0, h.distance - .4f) : size;
            var at = mid + d * far; at.y = Ground(at, mid.y); Drop(l[i].Item1, l[i].Item2, at, by);
        }
    }
    static float Ground(Vector3 at, float other) { float best = float.MinValue; foreach (var h in Physics.RaycastAll(new Vector3(at.x, at.y + 1.2f, at.z), Vector3.down, 60, ~(1 << 2), QueryTriggerInteraction.Ignore)) if (!h.rigidbody && h.point.y > best) best = h.point.y; return best > float.MinValue ? best : other; }

    /// The royale's own messages, and the ones that work differently in it. True: that was it.
    bool ServerRoyale(PlayerInfo p, Msg m, Pk k) {
        switch (m) {
            case Msg.Landed: { float v = k.F(); if (p.gliding) { p.gliding = false; p.invulnUntil = Time.time + 1; dirty.Add(p.id); } else if (v > Royale.FALL_SAFE) Damage(p, (Mathf.Min(v, 99) - Royale.FALL_SAFE) * Royale.FALL_HURT, null, "gravity"); return true; }
            case Msg.Place: case Msg.Buy: case Msg.Shear: case Msg.HitBed: case Msg.HitBlock: return true;
        }
        if (p.gliding || p.knocked) return m == Msg.Use || m == Msg.Loot || m == Msg.OpenChest || m == Msg.Revive || m == Msg.Hit || m == Msg.Fire || m == Msg.Throw;
        switch (m) {
            case Msg.Use: { int i = k.I(); bool done = k.B(); bool ok = i >= 0 && i < G.ITEMS && Royale.Heals((Item)i) && Royale.CanUse(p, (Item)i); if (p.usingItem != (ok && !done)) { p.usingItem = ok && !done; dirty.Add(p.id); } if (ok && !done) { usingSince[p.id] = Time.time; p.held = (Item)i; }
                if (!ok || !done || !usingSince.TryGetValue(p.id, out float s) || Time.time - s < Royale.UseTime((Item)i) - .6f) return true; usingSince.Remove(p.id); p.items[i]--; dirty.Add(p.id);
                if (i == (int)Item.Bandage) p.hp = Mathf.Min(100, p.hp + 25); else p.shield = i == (int)Item.Mini ? Mathf.Min(50, p.shield + 25) : Mathf.Min(100, p.shield + 50); return true; }
            case Msg.Loot: { int id = k.I(); var old = (Item)k.I(); if (Royale.things.TryGetValue(id, out var x) && (x.pos - p.pos).magnitude < 5) Take(p, x, old); return true; }
            case Msg.OpenChest: { if (Royale.boxes.TryGetValue(k.I(), out var b) && !b.open && (b.pos - p.pos).magnitude < 5 && Time.time >= b.landAt) OpenBox(b); return true; }
            case Msg.Revive: { int id = k.I(); bool on = k.B(); var v = P(id); if (on && v != null && v.knocked && v.team == p.team && (v.pos - p.pos).magnitude < Royale.HELP_DIST + 1) helping[p.id] = (id, Time.time); else StopHelp(p.id); return true; }
        }
        return false;
    }
    void StopHelp(int id) { if (helping.TryGetValue(id, out var h)) { helping.Remove(id); if (P(h.who) != null) dirty.Add(h.who); } } // tells everyone how long they really have left
    bool Helped(int id) { foreach (var h in helping.Values) if (h.who == id) return true; return false; }
    void OpenBox(Royale.Box b) { Net.ToAll(Msg.Chest, b.id); Scatter(Royale.InBox(b.crate, special.TryGetValue(b.id, out var gun) ? gun : Item.Bat).ToList(), b.pos, b.crate ? 2 : 1.3f, -1, b.crate ? 0 : b.yaw, b.crate ? 360 : 110); }
    void Take(PlayerInfo p, Royale.Thing x, Item old) {
        int i = (int)x.item, n = 1;
        if (Royale.Wants(p, x.item)) {
            if (Royale.Hat(x.item)) { if (p.helmet > 0 && p.hat > 0 && p.helmet == Royale.HatHits(p.hat)) Drop(p.hat == 1 ? Item.Bucket : Item.Helm, 1, x.pos, p.id); p.hat = Royale.HatOf(x.item); p.helmet = Royale.HatHits(p.hat); }
            else { n = Mathf.Min(x.count, Royale.Cap(x.item) - p.items[i]); p.items[i] += n; if (n < x.count) Drop(x.item, x.count - n, x.pos, p.id); }
        } else if (Royale.Swaps(p, x.item)) { if (G.Gun(old) == null || p.items[(int)old] == 0) for (int g = 0; g < G.ITEMS; g++) if (p.items[g] > 0 && G.Gun((Item)g) != null) { old = (Item)g; break; } p.items[(int)old] = 0; p.items[i] = 1; Drop(old, 1, x.pos, p.id); }
        else return;
        Net.ToAll(Msg.LootGone, x.id, p.id, n); dirty.Add(p.id);
    }
    /// Shield first, a helmet for the head, and squadmates get knocked down instead of out. True: nobody died of it here, or it's been dealt with.
    void HurtRoyale(PlayerInfo v, float dmg, PlayerInfo by, string how, bool head) {
        if (v.knocked && knockedAt.TryGetValue(v.id, out float ka) && Time.time < ka + .35f) return; // the rest of the blast that knocked them over
        if (how == UI.ItemNames[(int)Item.Sniper] && !head) dmg *= Royale.SNIPER;
        if (head && v.helmet > 0 && !v.knocked) { float gun = 2; for (int i = 0; i < UI.ItemNames.Length; i++) if (UI.ItemNames[i] == how && G.Gun((Item)i) is GunStats g) gun = g.head; dmg = Mathf.Min(dmg / gun, Royale.HELMET_CAP); v.helmet--; if (v.helmet == 0) v.hat = 0; Net.ToAll(Msg.Bonk, v.id, v.helmet > 0 ? 0 : 1); head = false; }
        int all = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(dmg, 400))), left = all; bool past = how == "fog" || how == "gravity" || v.knocked; // the fog and the ground don't care about shields
        if (!past && v.shield > 0) { int s = Mathf.Min(v.shield, all); v.shield -= s; left -= s; Net.ToAll(Msg.Bonk, v.id, v.shield > 0 ? 2 : 3); } if (by != null && by != v) { by.dealt += Mathf.Min(all, v.hp + all - left); dirty.Add(by.id); } v.hp -= left;
        if (v.hp > 0) return; if (v.knocked || G.players.Values.All(p => p == v || p.team != v.team || !p.alive || p.knocked)) { Kill(v, by, how, head); return; }
        v.knocked = true; knockedAt[v.id] = Time.time; v.hp = Royale.DOWN_HP; v.shield = 0; v.usingItem = v.grappling = false; v.bleedAt = Time.time + Royale.DOWN_TIME; if ((by == null || by == v) && lastHit.TryGetValue(v.id, out var lh) && Time.time - lh.Item2 < 8) by = P(lh.Item1); if (by != null && by != v) downBy[v.id] = by.id; else downBy.Remove(v.id);
        Net.ToAll(Msg.Bonk, v.id, 4); Feed(by != null && by != v ? $"{Tag(by)} knocked over {Tag(v)}" : $"{Tag(v)} fell over"); dirty.Add(v.id);
    }
    PlayerInfo KnockedBy(PlayerInfo v) => downBy.TryGetValue(v.id, out int id) ? P(id) : null;
    /// Everything they had, on the ground. Then, if nobody in the team is on their feet, the rest of it goes too.
    void OutRoyale(PlayerInfo v) {
        var l = new List<(Item, int)>(); for (int i = 1; i < G.ITEMS; i++) if (v.items[i] > 0 && (i != (int)Item.Grapple || BattleRules.Now.Hooks == 0)) l.Add(((Item)i, v.items[i])); if (v.helmet > 0 && v.helmet == Royale.HatHits(v.hat)) l.Add((v.hat == 1 ? Item.Bucket : Item.Helm, 1));
        Scatter(l, v.pos, .7f + l.Count * .12f, -1, v.id * 50); v.items = new int[G.ITEMS]; v.items[0] = 1; v.knocked = v.gliding = v.usingItem = false; v.shield = v.helmet = v.hat = 0; downBy.Remove(v.id); StopHelp(v.id);
    }
    void WipeRoyale(int team) { if (Royale.Standing(team) == 0) foreach (var p in G.players.Values.Where(p => p.team == team && p.alive && p.knocked).ToList()) if (G.phase == Phase.Playing) Kill(p, KnockedBy(p), "last one standing"); }

    void TickRoyale() {
        float t = Time.time, el = t - G.matchStart; if (Royale.stage < 0) return;
        if (t > zoneAgain) { zoneAgain = 1e9f; if (Royale.stage == 0) Net.ToAll(Msg.Zone, 0, Royale.c0, Royale.r0, Royale.c1, Royale.r1, Royale.from - t, Royale.to - Royale.from); } // friends were still building the map the first time, so their clocks ran late
        if (t >= Royale.to && Royale.stage + 1 < Royale.Stages.Length) { NextFog(Royale.stage + 1); }
        if (el > Royale.CrateAt(crates)) { var spots = G.map.nodes.Where(n => { var d = n - Royale.c1; d.y = 0; return d.magnitude < Mathf.Max(Royale.r1 * .8f, 6); }).ToList(); if (spots.Count == 0) spots.Add(new Vector3(Royale.c1.x, G.map.height(Royale.c1.x, Royale.c1.z), Royale.c1.z)); Net.ToAll(Msg.Crate, Royale.NewCrate(crates), spots[Random.Range(0, spots.Count)], 12f); crates++; Shout("SUPPLY DROP! Follow the parachute", 4); }
        if (t > nextFogHurt) { nextFogHurt = t + 1; everyone.Clear(); everyone.AddRange(G.players.Values); foreach (var p in everyone) if (p.alive && !p.gliding && Royale.InFog(p.pos)) Damage(p, Royale.Hurt, null, "fog"); foreach (var h in helping.Values) if (P(h.who) != null) dirty.Add(h.who); /* their clocks stand still too */ }
        if (G.phase != Phase.Playing) return;
        everyone.Clear(); everyone.AddRange(G.players.Values); foreach (var p in everyone) {
            if (p.gliding && glideUntil.TryGetValue(p.id, out float g) && t > g) { p.gliding = false; p.invulnUntil = t + 1; dirty.Add(p.id); }
            if (p.alive && p.knocked) { if (Helped(p.id)) p.bleedAt += Time.deltaTime; else if (t > p.bleedAt) { Kill(p, KnockedBy(p), "bled wool"); if (G.phase != Phase.Playing) return; } } // the clock stands still while someone helps
        }
        if (helping.Count > 0) foreach (var h in helping.ToList()) { var m = P(h.Key); var v = P(h.Value.who); if (m == null || v == null || !m.alive || m.knocked || !v.alive || !v.knocked || (m.pos - v.pos).magnitude > Royale.HELP_DIST + 1) { StopHelp(h.Key); continue; } if (t < h.Value.since + Royale.HELP_TIME) continue; helping.Remove(h.Key); v.knocked = false; v.hp = Royale.UP_HP; downBy.Remove(v.id); lastHit.Remove(v.id); dirty.Add(v.id); Net.ToAll(Msg.Bonk, v.id, 5); Feed($"{Tag(m)} got {Tag(v)} back on their hooves"); }
        if (t > nextTake) {
            nextTake = t + .12f; foreach (var p in G.players.Values) { if (!p.alive || p.knocked || p.gliding) continue; taken.Clear(); foreach (var x in Royale.things.Values) { var d = x.pos - p.pos; if (d.x * d.x + d.z * d.z < 1.7f && Mathf.Abs(d.y) < 1.8f && !(x.by == p.id && t < x.at + 6) && Royale.Wants(p, x.item) && (d.x * d.x + d.z * d.z < .3f || Royale.Reach(p.pos + Vector3.up * 1.3f, x.pos, null))) taken.Add(x); } foreach (var x in taken) if (Royale.Wants(p, x.item)) Take(p, x, p.held); }
        }
    }
    readonly List<Royale.Thing> taken = new List<Royale.Thing>(); readonly List<PlayerInfo> everyone = new List<PlayerInfo>();
    /// Who hurt them in the last few seconds, or -1
    public int HitBy(int id) => lastHit.TryGetValue(id, out var h) && Time.time - h.Item2 < 4 ? h.Item1 : -1;
    /// Rifles (3) or snipers (4) in this match, wherever they are, before anyone opened anything
    public int TestGuns(int rare) => special.Values.Count(i => Royale.Rarity(i) == rare) + Royale.things.Values.Count(x => G.Gun(x.item) != null && Royale.Rarity(x.item) == rare) + (rare == 4 ? Royale.Drops : 0);
    public void TestDrop(Item i, int n, Vector3 at) => Drop(i, n, at); public void TestHurt(PlayerInfo v, float dmg, PlayerInfo by, string how, bool head = false) => Damage(v, dmg, by, how, head); public void TestFog(int stage) => NextFog(stage);

    // ================= CLIENT, battle royale =================
    void ClientRoyale(Msg m, Pk k) {
        if (G.map == null) return; var me = G.Me;
        switch (m) {
            case Msg.Zone: { int s = k.I(); bool again = s == Royale.stage; Royale.c0 = k.V(); Royale.r0 = k.F(); Royale.c1 = k.V(); Royale.r1 = k.F(); Royale.from = Time.time + k.F(); Royale.to = Royale.from + k.F(); Royale.stage = s; if (again) break; if (s > 0) { Sfx.Play2D("howl"); break; }
                for (int i = 0; i < G.map.chests.Count; i++) if (!Royale.InFog(G.map.chests[i])) { var b = new Royale.Box { id = i, pos = G.map.chests[i], yaw = i < G.map.chestYaw.Count ? G.map.chestYaw[i] : 0, go = RoyaleModels.Chest(G.map.root) }; b.go.transform.SetPositionAndRotation(b.pos, Quaternion.Euler(0, b.yaw, 0)); Royale.boxes[i] = b; } break; }
            case Msg.LootAdd: { var x = new Royale.Thing { id = k.I(), item = (Item)k.I(), count = k.I(), pos = k.V(), by = k.I(), at = Time.time }; x.go = Royale.Show(x); Royale.things[x.id] = x; break; }
            case Msg.LootGone: { int id = k.I(), who = k.I(), n = k.I(); if (!Royale.things.TryGetValue(id, out var x)) break; Royale.things.Remove(id); if (x.go) Destroy(x.go); if (who == G.myId) { Sfx.Play2D("loot"); UI.I.Got(x.item, n); } break; }
            case Msg.Chest: { if (Royale.boxes.TryGetValue(k.I(), out var b)) { b.open = true; RoyaleModels.Open(b.go); Sfx.Play("chest", b.pos); Fx.Puff(b.pos + Vector3.up * .8f, new Color(1, .85f, .3f), 14); } break; }
            case Msg.Crate: { int id = k.I(); var pos = k.V(); float fall = k.F(); var b = new Royale.Box { id = id, pos = pos, crate = true, landAt = Time.time + fall, go = RoyaleModels.Crate(G.map.root) }; b.go.transform.position = pos + Vector3.up * fall * 6; RoyaleModels.Falling(b.go, true); Royale.boxes[id] = b; Sfx.Play2D("crate"); break; }
            case Msg.Bonk: { int id = k.I(), what = k.I(); if (!G.players.TryGetValue(id, out var p)) break; var at = p.pos + Vector3.up * 1.6f; bool mine = id == G.myId; if (what == 5 && mine) { PlayerCtl.I.GotUp(); }
                string s = what == 0 ? "clang" : what == 1 ? "helmetbreak" : what == 2 ? "shieldhit" : what == 3 ? "shieldbreak" : what == 4 ? "knocked" : "revive"; if (mine) Sfx.Play2D(s); else Sfx.Play(s, at); if (what < 2) Fx.Puff(at, new Color(.8f, .82f, .88f), what == 1 ? 14 : 6); else if (what < 4) Fx.Puff(at + Vector3.down * .5f, new Color(.3f, .7f, 1f), what == 3 ? 18 : 4); break; }
        }
    }
}
