// The barnyard: before a match everyone's sheep stands on the stage together, and after it the winners get the podium. Own set, own camera, far below the map.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public class Barnyard : MonoBehaviour {
    class Actor { public string key; public Transform root; public Doll doll; public Emoter em; public Vector3 pos; public float yaw, hop = -9, seed; public bool placed; }
    readonly Dictionary<int, Actor> cast = new Dictionary<int, Actor>(); Transform set, blades, flock; readonly List<Transform> grazers = new List<Transform>(); float shownAt, spread = 4; Font font;
    static readonly Color Red = new Color(.72f, .16f, .14f), White = new Color(.96f, .94f, .88f), Wood = new Color(.58f, .39f, .22f), Hay = new Color(.93f, .76f, .3f), Dark = new Color(.13f, .09f, .09f), Grass = new Color(.42f, .74f, .33f);
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    const float STAGE = .32f;

    public static Barnyard Create(Transform parent) { var o = new GameObject("Barnyard"); o.transform.SetParent(parent, false); o.transform.SetPositionAndRotation(new Vector3(0, -400, 0), Quaternion.Euler(0, 168, 0)); return o.AddComponent<Barnyard>(); }
    public void Show(bool on) {
        if (gameObject.activeSelf == on && set) return; gameObject.SetActive(on);
        if (on) { if (!set) Build(); shownAt = castAt = Time.time; } else { foreach (var a in cast.Values) Remove(a); cast.Clear(); }
    }
    /// While you dress up there's nobody on stage: the outfit screen has its own sheep, and the yard is only its background.
    public bool Empty { set { if (value == empty) return; empty = value; castAt = Time.time; if (empty) { foreach (var a in cast.Values) Remove(a); cast.Clear(); } } } bool empty; float castAt; Transform sign;
    static void Remove(Actor a) { a.em.End(); a.root.gameObject.SetActive(false); Destroy(a.root.gameObject); }

    // ---------- the set ----------
    GameObject Box(Vector3 p, Vector3 s, Color c, Vector3 e = default, float emit = 0) => G.Prim(PrimitiveType.Cube, set, p, s, c, false, e, emit);
    void Build() {
        set = Models.Root("Set", transform).transform; G.Prim(PrimitiveType.Cylinder, set, V(0, -.5f, 0), V(260, .5f, 260), Grass, false);
        var rnd = new System.Random(7); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        for (int i = 0; i < 15; i++) { float a = R(-200, 20) * Mathf.Deg2Rad, r = R(45, 85), s = R(22, 42); Models.Ball(set, V(Mathf.Cos(a) * r, -s * .16f, Mathf.Sin(a) * r), V(s, s * R(.4f, .75f), s), Color.Lerp(Grass, new Color(.25f, .55f, .3f), R(0, .8f)), false, V(0, R(0, 360), 0)); }
        // stage
        for (int i = 0; i < 13; i++) Box(V(-7.2f + i * 1.2f, STAGE / 2, .4f), V(1.16f, STAGE, 6.4f), Color.Lerp(Wood, White, .1f + i % 3 * .09f)); Box(V(0, STAGE * .45f, 3.62f), V(15.7f, STAGE * .8f, .12f), Red);
        for (int i = 0; i < 9; i++) Models.Ball(set, V(-7.2f + i * 1.8f, STAGE * .45f, 3.72f), Vector3.one * .16f, new Color(1f, .85f, .4f), false, default, .9f);
        // barn
        float z = -8; Box(V(0, 3, z), V(13, 6, 5), Red); Box(V(0, 2.3f, z + 2.52f), V(5, 4.6f, .1f), Dark); foreach (int s in new[] { -1, 1 }) {
            Box(V(s * 3.5f, 7.35f, z), V(8.1f, .35f, 6), new Color(.32f, .3f, .36f), V(0, 0, -s * 30)); Box(V(s * 6.45f, 3, z + 2.55f), V(.35f, 6, .15f), White); Box(V(s * 2.6f, 2.35f, z + 2.6f), V(.3f, 4.7f, .15f), White);
            Box(V(s * 3.9f, 2.35f, z + 2.85f), V(2.3f, 4.6f, .16f), Red * .88f + Color.black * .12f, V(0, s * -12, 0)); foreach (int k in new[] { -1, 1 }) Box(V(s * 3.9f, 2.35f, z + 2.98f), V(.2f, 4.7f, .1f), White, V(0, s * -12, k * 25));
        }
        for (int i = 0; i < 7; i++) Box(V(0, 6.2f + i * .5f, z), V(11.6f - i * 1.72f, .52f, 4.9f), Red); Box(V(0, 4.75f, z + 2.6f), V(5.5f, .3f, .15f), White); Models.Ball(set, V(0, 7.35f, z + 2.5f), V(1.7f, 1.7f, .2f), Dark);
        var sheep = Models.Sheep(set).transform; sheep.localPosition = V(0, 6.75f, z + 2.4f); sheep.localScale = Vector3.one * 1.15f; // someone lives up there
        Sign("BAAD WARS", V(0, 5.45f, z + 2.75f), .19f);
        // hay
        void Bale(Vector3 p, float yaw, float roll = 0) { G.Prim(PrimitiveType.Cylinder, set, p, V(1.7f, .62f, 1.7f), Hay, false, V(90 - roll, yaw, 0)); G.Prim(PrimitiveType.Cylinder, set, p, V(1.72f, .06f, 1.72f), Wood, false, V(90 - roll, yaw, 0)); }
        Bale(V(-9.4f, .85f, -1.5f), 25); Bale(V(-10.8f, .85f, .4f), 50); Bale(V(-10, 2.3f, -.8f), 35); Bale(V(9.6f, .85f, -1.8f), -30); Bale(V(11, .62f, .6f), 0, 90); Bale(V(8.6f, .85f, -4.2f), 10);
        // fence, bunting lights
        for (int i = -9; i <= 9; i++) if (Mathf.Abs(i) > 3) { float x = i * 2.6f, zz = -5 - Mathf.Abs(i) * .5f; Box(V(x, .75f, zz), V(.24f, 1.5f, .24f), White); foreach (var y in new[] { .55f, 1.1f }) Box(V(x + 1.3f, y, zz - Mathf.Sign(i) * .25f), V(2.7f, .18f, .1f), White, V(0, Mathf.Sign(i) * 11, 0)); }
        foreach (int s in new[] { -1, 1 }) Box(V(s * 7.9f, 2.6f, 2.6f), V(.2f, 5.2f, .2f), Wood);
        for (int k = 0; k < 2; k++) for (int i = 0; i <= 16; i++) { float u = i / 8f - 1, zz = k == 0 ? 2.6f : -5.3f; Models.Ball(set, V(u * 7.9f, 5 + u * u * 1.1f - 1.1f, zz), Vector3.one * .2f, Skin.Hues[i % 6], false, default, 1); if (i < 16) Box(V((u + .0625f) * 7.9f, 5.08f + u * u * 1.1f - 1.1f, zz), V(1, .03f, .03f), Dark); }
        // windmill
        Box(V(17, 5, -16), V(1.3f, 10, 1.3f), White, V(0, 20, 0)); blades = Models.Root("Blades", set).transform; blades.gameObject.AddComponent<Own>(); blades.localPosition = V(17, 10, -15); for (int i = 0; i < 6; i++) { var b = G.Prim(PrimitiveType.Cube, blades, Quaternion.Euler(0, 0, i * 60) * V(0, 2.1f, 0), V(.9f, 3.6f, .1f), i % 2 == 0 ? Red : White, false); b.transform.localEulerAngles = V(0, 0, i * 60); } Models.Ball(blades, Vector3.zero, Vector3.one * .8f, Hay); Batch.Weld(blades);
        for (int i = 0; i < 6; i++) { var g = Models.Sheep(set).transform; g.gameObject.AddComponent<Own>(); float a = R(0, 1); g.localPosition = V((i % 2 == 0 ? -1 : 1) * R(11, 20), 0, R(-9, 3)); g.localEulerAngles = V(0, R(0, 360), 0); grazers.Add(g); }
        BuildPodium(); foreach (var c in set.GetComponentsInChildren<Collider>()) DestroyImmediate(c); Batch.Weld(set);
    }
    // ---------- the winners' podium ----------
    Transform podium; readonly Transform[] steps = new Transform[3]; readonly List<(Transform t, Vector3 at, float speed)> confetti = new List<(Transform, Vector3, float)>(); float nextPop; bool party;
    static readonly float[] StepH = { .95f, .6f, .35f }; static readonly Color[] Medal = { new Color(1f, .8f, .2f), new Color(.8f, .84f, .9f), new Color(.82f, .52f, .28f) };
    void BuildPodium() {
        podium = Models.Root("Podium", set).transform; podium.gameObject.AddComponent<Own>();
        for (int i = 0; i < 3; i++) { // painted crates, tallest for the top sheep
            var s = steps[i] = Models.Root("Step", podium).transform; float h = StepH[i]; G.Prim(PrimitiveType.Cube, s, V(0, h / 2, 0), V(1.6f, h, 1.5f), Color.Lerp(Wood, White, .25f), false); G.Prim(PrimitiveType.Cube, s, V(0, h - .05f, 0), V(1.7f, .12f, 1.6f), Medal[i], false, default, .15f);
            var t = Models.Root("No", s).AddComponent<TextMesh>(); t.transform.localPosition = V(0, h * .45f, .77f); t.transform.localEulerAngles = V(0, 180, 0); t.font = font; t.GetComponent<MeshRenderer>().sharedMaterial = font.material; t.text = (i + 1).ToString(); t.fontSize = 60; t.fontStyle = FontStyle.Bold; t.characterSize = .04f + h * .04f; t.anchor = TextAnchor.MiddleCenter; t.color = Medal[i]; Batch.Weld(s);
        }
        var rnd = new System.Random(3); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        for (int i = 0; i < 90; i++) confetti.Add((G.Prim(PrimitiveType.Cube, podium, Vector3.zero, V(.13f, .015f, .08f), Skin.Hues[i % 6], false, default, .35f).transform, V(R(-6, 6), R(0, 1), R(-3, 4.5f)), R(.1f, .2f)));
    }
    /// Who gets the crates, best first. Nobody won: the three with the most kills.
    public static List<PlayerInfo> Winners() { var all = G.players.Values.Where(p => G.winner >= 0 ? p.team == G.winner : G.winner != Game.BOTS_WON || (p.bot && !p.eliminated)); return all.OrderByDescending(p => p.kills + p.beds * 2).ThenBy(p => p.deaths).ThenBy(p => p.id).Take(G.winner >= 0 ? 5 : 3).ToList(); }
    static Vector3 PodiumSpot(int i, int n) { float mid = n == 2 ? .85f : 0; return i == 0 ? V(mid, STAGE + StepH[0], .9f) : i == 1 ? V(mid - 1.7f, STAGE + StepH[1], .9f) : i == 2 ? V(1.7f, STAGE + StepH[2], .9f) : V(i == 3 ? -.85f : .85f, STAGE, 2.3f); }
    static Vector3 LoserSpot(int i) => V((i % 2 == 0 ? -1 : 1) * (2.95f + i / 2 * 1.05f), STAGE, 1.5f - i / 2 * .4f);
    void Celebrate(float t, int n) {
        for (int i = 0; i < 3; i++) { steps[i].gameObject.SetActive(i < n); var p = PodiumSpot(i, n); steps[i].localPosition = V(p.x, STAGE, p.z); }
        bool won = G.winner >= 0; for (int i = 0; i < confetti.Count; i++) { var c = confetti[i]; if (c.t.gameObject.activeSelf != won) c.t.gameObject.SetActive(won); if (!won) continue; float u = c.at.y + (t - shownAt) * c.speed; c.t.localPosition = V(c.at.x + Mathf.Sin(t * 1.7f + i) * .3f, 7.5f - Mathf.Repeat(u, 1) * 7.2f, c.at.z); c.t.localEulerAngles = V(t * 190 + i * 40, i * 77, t * 130); }
        if (won && t > nextPop) { nextPop = t + Random.Range(.35f, .9f); Fx.Puff(transform.TransformPoint(V(Random.Range(-7f, 7f), Random.Range(5.5f, 8f), -4.5f)), Random.value < .5f ? G.TeamColors[G.winner] : Skin.Hues[Random.Range(0, 6)], 16); }
    }
    static readonly int[] WinDance = { 0, 4, 12, 2, 3 }, SadMove = { 9, 11, 9, 10 };
    void Sign(string s, Vector3 p, float size) {
        if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); sign = Models.Root("Sign", set).transform; sign.gameObject.AddComponent<Own>(); sign.localPosition = p; G.Prim(PrimitiveType.Cube, sign, Vector3.zero, V(5.2f, .95f, .12f), Wood, false, V(0, 0, 2)); var t = Models.Root("Text", sign).AddComponent<TextMesh>(); t.transform.localPosition = V(0, 0, .09f); t.transform.localEulerAngles = V(0, 180, -2);
        t.font = font; t.GetComponent<MeshRenderer>().sharedMaterial = font.material; t.text = s; t.fontSize = 60; t.fontStyle = FontStyle.Bold; t.characterSize = size * .62f; t.anchor = TextAnchor.MiddleCenter; t.color = White;
    }

    // ---------- the cast ----------
    /// You are front and centre, the others fan out either side, a second row behind.
    static Vector3 Spot(int i) { if (i == 0) return V(0, STAGE, 1.7f); int k = i - 1, row = k / 6, n = k % 6, side = n % 2 == 0 ? -1 : 1; float x = side * (n / 2 + 1) * 1.75f + (row % 2 == 1 ? side * -.85f : 0); return V(x, STAGE, 1.35f - n / 2 * .45f - row * 1.7f); }
    void Update() {
        party = UI.Party; bool menu = G.phase == Phase.Menu; if (G.phase != Phase.Lobby && !party && !menu) return; if (podium.gameObject.activeSelf != party) podium.gameObject.SetActive(party); if (sign.gameObject.activeSelf == (menu || empty)) sign.gameObject.SetActive(!menu && !empty); /* those screens have a title of their own */ float t = Time.time, dt = Time.deltaTime; blades.localEulerAngles = V(0, 0, t * 40);
        for (int i = 0; i < grazers.Count; i++) { var g = grazers[i]; float h = Mathf.Repeat(t * .5f + i * .37f, 1); var p = g.localPosition; p.y = h < .18f ? Mathf.Sin(h / .18f * Mathf.PI) * .35f : 0; g.localPosition = p; if (h < .18f) g.Rotate(0, dt * (i % 2 == 0 ? 120 : -120), 0); }
        if (empty) return; if (!menu && G.Me != null && cast.TryGetValue(MENU, out var self)) { cast.Remove(MENU); if (cast.ContainsKey(G.myId)) Remove(self); else cast[G.myId] = self; } // the sheep from the menu is you
        foreach (var id in cast.Keys.Where(k => !G.players.ContainsKey(k) && !(menu && k == MENU)).ToList()) { Fx.Puff(cast[id].root.position + Vector3.up, Color.white, 12); Remove(cast[id]); cast.Remove(id); }
        var order = G.players.Values.Where(p => !p.bot).OrderBy(p => p.id == G.myId ? -1 : p.id).ToList(); spread = Mathf.Lerp(spread, 6.3f + Mathf.Max(0, Mathf.Min(order.Count, 7) - 3) * .95f, 1 - Mathf.Exp(-2 * dt));
        if (menu) { me.skin = UI.MySkin; float idle = Mathf.Repeat(t - shownAt, 9); int n = Mathf.FloorToInt((t - shownAt) / 9); me.emote = idle > 5.5f ? Idle[n % Idle.Length] : -1; me.emoteAt = t - idle + 5.5f; order.Clear(); order.Add(me); }
        int stars = 0; if (party) { order = Winners(); stars = order.Count; order.AddRange(G.players.Values.Where(p => !order.Contains(p)).OrderBy(p => p.id == G.myId ? 0 : p.bot ? 2 : 1).ThenBy(p => p.id).Take(4).ToList()); Celebrate(t, stars); foreach (var id in cast.Keys.Where(k => !order.Exists(p => p.id == k)).ToList()) { Remove(cast[id]); cast.Remove(id); } }
        for (int i = 0; i < order.Count; i++) {
            var p = order[i]; string key = p.skin + p.team; if (!cast.TryGetValue(p.id, out var a)) { cast[p.id] = a = new Actor { root = Models.Root("Actor" + p.id, transform).transform, seed = p.id * 1.7f }; }
            if (a.key != key) { // new outfit or team: poof
                if (a.key != null) { a.hop = t; Fx.Puff(a.root.position + Vector3.up, G.TeamColors[Mathf.Clamp(p.team, 0, G.MAX_TEAMS - 1)], 14); a.em.End(); a.doll.vis.gameObject.SetActive(false); Destroy(a.doll.vis.gameObject); }
                a.key = key; var vis = Models.Root("Vis", a.root).transform; a.doll = Doll.Make(vis, G.TeamColors[Mathf.Clamp(p.team, 0, G.MAX_TEAMS - 1)], p.id, p.skin); a.em = new Emoter(a.doll);
            }
            var want = !party ? Spot(i) : i < stars ? PodiumSpot(i, stars) : LoserSpot(i - stars); if (!a.placed) { a.placed = true; a.pos = i == 0 || t < castAt + 1 ? want : V(want.x < 0 ? -11 : 11, STAGE, want.z); } // people who join later walk on
            var step = want - a.pos; float d = step.magnitude; bool walk = d > .03f; a.pos = Vector3.MoveTowards(a.pos, want, dt * Mathf.Max(3.4f, d * 1.6f));
            float face = walk && d > .3f ? Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg : -a.pos.x * (party && i >= stars ? 9 : 3); a.yaw = Mathf.LerpAngle(a.yaw, face, 1 - Mathf.Exp(-9 * dt));
            float hop = Mathf.Clamp01((t - a.hop) / .5f), lift = Mathf.Sin(hop * Mathf.PI) * .45f, go = G.startAt > 0 ? 1 : 0; if (go > 0) lift = Mathf.Abs(Mathf.Sin(t * 7 + a.seed)) * .28f; // it's starting!
            a.root.localPosition = a.pos + Vector3.up * lift; a.root.localEulerAngles = V(0, a.yaw + (hop < 1 ? hop * 360 : 0), 0);
            var o = a.doll; float b = Mathf.Sin(t * 2.4f + a.seed), w = walk ? Mathf.Sin(t * 13) : 0; o.Rest();
            o.wob.localEulerAngles = V(0, 0, b * 2.5f + w * 7); o.wob.localScale = V(1 + b * .012f, 1 - b * .016f, 1 + b * .012f); o.head.localEulerAngles = V(Mathf.Sin(t * .9f + a.seed) * 5, Mathf.Sin(t * .55f + a.seed * 2) * 22, -b * 4); o.legL.localEulerAngles = V(w * 42, 0, 0); o.legR.localEulerAngles = V(-w * 42, 0, 0);
            o.armL.localEulerAngles = V(-w * 34, 0, -20 - go * 130 + b * 4); o.armR.localEulerAngles = V(w * 34, 0, 20 + go * 130 + b * 4); for (int k = 0; k < 2; k++) o.pupils[k].localPosition = o.rest[k] + V(Mathf.Sin(t * 1.3f + a.seed + k) * .03f, Mathf.Cos(t * 1.9f + a.seed) * .025f, 0);
            if (!party || p.emote >= 0) a.em.Tick(p.emote, p.emoteAt, !menu);
            else { bool star = i < stars && G.winner != -1; int e = star ? WinDance[i % 5] : SadMove[(i - stars + 4) % 4]; float len = Emotes.Get(e).len, since = shownAt + (star ? 0 : .5f + i * .2f); if (len > 0 && t > since) since += Mathf.Floor((t - since) / len) * len; if (t > since) a.em.Tick(e, since, star && i == 0); } // until they pick their own
        }
    }
    /// Swoops down over the yard when you arrive, then drifts. Pushes in while the countdown runs.
    public void Shoot(Camera cam) {
        int shot = party ? 1 : G.phase == Phase.Menu ? 2 : 0; if (shot != wasShot) { wasShot = shot; if (Time.time > shownAt + .1f) { blendAt = Time.time; blendPos = cam.transform.position; blendRot = cam.transform.rotation; } }
        float t = Time.time - shownAt, k = 1 - Mathf.Pow(1 - Mathf.Clamp01(t / 2.8f), 3), go = G.startAt > 0 ? Mathf.Clamp01(1 - (G.startAt - Time.time) / COUNT) : 0;
        var end = V(Mathf.Sin(t * .22f) * 1.3f, 2.15f + Mathf.Sin(t * .31f) * .18f, 1.7f + spread - go * go * 2.2f); var from = V(17, 12, 21); var look = Vector3.Lerp(V(0, 5, -8), V(0, 1.55f + go * .1f, .6f), k);
        if (party) { end = V(Mathf.Sin(t * .25f) * .9f, 2.3f + Mathf.Sin(t * .35f) * .15f, 11); from = V(-4.5f, .9f, 4.6f); look = Vector3.Lerp(V(.4f, 2.4f, .9f), V(0, 1.95f, .9f), k); }
        if (shot == 2) { end = V(.9f + Mathf.Sin(t * .22f) * .25f, 1.75f + Mathf.Sin(t * .31f) * .1f, 6.6f); look = Vector3.Lerp(V(0, 5, -8), V(1.25f, 1.55f, .6f), k); }
        cam.transform.position = transform.TransformPoint(Vector3.Lerp(from, end, k) + V(0, party ? 0 : Mathf.Sin(k * Mathf.PI) * 1.2f, 0)); cam.transform.LookAt(transform.TransformPoint(look)); cam.fieldOfView = 48;
        float bl = Mathf.SmoothStep(0, 1, (Time.time - blendAt) / 1.3f); if (bl < 1) cam.transform.SetPositionAndRotation(Vector3.Lerp(blendPos, cam.transform.position, bl), Quaternion.Slerp(blendRot, cam.transform.rotation, bl)); // podium to line-up in one move
    }
    public const int MENU = -7; readonly PlayerInfo me = new PlayerInfo { id = MENU }; static readonly int[] Idle = { 6, 7, 2, 8, 12, 10 }; // the main menu's sheep, and what it does when it's bored
    int wasShot; float blendAt = -9; Vector3 blendPos; Quaternion blendRot = Quaternion.identity;
    public const float COUNT = 3.5f;
    /// Where a player's name goes, in the world.
    public bool Label(int id, out Vector3 at) { at = default; if (!cast.TryGetValue(id, out var a)) return false; at = a.root.position + Vector3.up * 2.35f; return true; }
}
