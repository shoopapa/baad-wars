using System.Collections.Generic;
using UnityEngine;

// Host-only bot brains. Bots have no rigidbody: they walk by raycast and cross gaps with silly grapple leaps.
public partial class Bots : MonoBehaviour { // the battle royale's own brains are in RoyaleBots.cs
    class Brain {
        public bool attacking, wandering, leaping, reachable = true;
        public Vector3 goal, node, from, to, foeLast; public bool hasNode;
        public float goalUntil, leapT, leapDur, leapH, nextLeap, vy, stuckAt, bestDist = 1e9f;
        public PlayerInfo foe; public float scanAt, reactAt, nextShot, foeSpeed, strafe = 1, strafeAt; public int burst, jams;
        public float buyAt, bedAt, throwAt, fellAt, buildAt, buildShow, alarmAt; public bool defending; public Vector3 buildLook;
    }
    /// How good they are. The numbers here are Normal.
    class Skill {
        public float react0 = .35f, react1 = .8f, pause0 = .4f, pause1 = .9f, rate = .35f, aim = 1, head = .08f; public int burst0 = 2, burst1 = 5; // guns: how soon they notice you, how long they stop between bursts, share of the gun's fire rate, chance to hit
        public float batEvery = .7f, bat = 20, bedEvery = .6f, bed = 6, buy0 = 1.5f, buy1 = 3, first0 = 5, first1 = 12, throw0 = 6, throw1 = 14, leap0 = 2, leap1 = 5, speed = 5.6f, raid = 50, idle = .22f; // raid: seconds before they come for beds. idle: how often they just hang around
    }
    static readonly Skill[] Skills = { // same order as Rule.Skill in MatchRules.cs
        new Skill { react0 = .8f, react1 = 1.6f, pause0 = .8f, pause1 = 1.7f, rate = .25f, aim = .55f, head = .02f, burst1 = 4, batEvery = 1.1f, bat = 14, bedEvery = .9f, bed = 5, buy0 = 3, buy1 = 6, first0 = 15, first1 = 30, throw0 = 14, throw1 = 28, leap0 = 3, leap1 = 7, speed = 4.8f, raid = 80, idle = .35f },
        new Skill(),
        new Skill { react0 = .18f, react1 = .42f, pause0 = .2f, pause1 = .5f, rate = .5f, aim = 1.45f, head = .14f, burst0 = 3, burst1 = 7, batEvery = .55f, bat = 28, bedEvery = .5f, bed = 10, buy0 = .8f, buy1 = 1.6f, throw0 = 4, throw1 = 10, leap0 = 1.2f, leap1 = 3, speed = 6.4f, raid = 35, idle = .12f },
        new Skill { react0 = .05f, react1 = .15f, pause0 = .05f, pause1 = .2f, rate = .8f, aim = 2.4f, head = .25f, burst0 = 6, burst1 = 12, batEvery = .42f, bat = 40, bedEvery = .4f, bed = 16, buy0 = .4f, buy1 = .8f, first0 = 2, first1 = 5, throw0 = 2.5f, throw1 = 6, leap0 = .5f, leap1 = 1.5f, speed = 7.5f, raid = 15, idle = .05f },
    };
    public static int[] TestSkill; // tests only: a skill per team, to let them fight each other
    static Skill S(PlayerInfo p) => Skills[TestSkill != null ? TestSkill[p.team] : BattleRules.Now[Rule.Skill]];
    static Bots I;
    static readonly RaycastHit[] hits = new RaycastHit[32];
    readonly Dictionary<int, Brain> brains = new Dictionary<int, Brain>();
    readonly List<PlayerInfo> list = new List<PlayerInfo>();

    public static void Begin() { End(); if (Net.isHost) I = new GameObject("Bots").AddComponent<Bots>(); }
    public static void End() { if (I) Destroy(I.gameObject); I = null; }

    void Update() {
        if (G.phase != Phase.Playing || G.map == null) return; if (G.Royale) { Royale_(); return; }
        list.Clear(); list.AddRange(G.players.Values); if (shell == null) FindShells();
        if (Time.time > nextThreat) { nextThreat = Time.time + .25f; for (int t = 0; t < G.TeamCount; t++) FindThreat(t); }
        foreach (var p in list) {
            if (!p.bot) continue;
            if (!p.alive) { if (brains.Remove(p.id)) p.grappling = false; continue; }   // fresh brain on respawn
            if (!brains.TryGetValue(p.id, out var b)) {
                float now = Time.time;
                brains[p.id] = b = new Brain { nextLeap = now + Random.Range(1f, 4f), buyAt = now + Random.Range(1f, 3f), throwAt = now + Random.Range(S(p).first0, S(p).first1), stuckAt = now };
                p.grappling = false;
            }
            Think(p, b, Mathf.Min(Time.deltaTime, .05f));
        }
    }

    // ---- world queries: anything with a rigidbody (avatars, sheep, projectiles) is not world ----
    static bool World(Vector3 from, Vector3 dir, float dist, out RaycastHit best) {
        best = default; float bd = float.MaxValue; bool found = false;
        int n = Physics.RaycastNonAlloc(from, dir, hits, dist, ~(1 << 2), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (!hits[i].rigidbody && hits[i].distance < bd) { bd = hits[i].distance; best = hits[i]; found = true; }
        return found;
    }
    static bool Blocked(Vector3 a, Vector3 b) { var d = b - a; return World(a, d.normalized, d.magnitude, out _); }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    static Vector3 Eye(PlayerInfo p) => p.pos + Vector3.up * 1.6f;
    static Vector3 Chest(PlayerInfo p) => p.Chest;

    void Think(PlayerInfo p, Brain b, float dt) {
        float now = Time.time;
        if (p.pos.y < G.map.voidY) { if (now > b.fellAt) { b.fellAt = now + 1f; Net.ServerFrom(p.id, Msg.Fell); } return; }
        if (now >= b.buyAt) { b.buyAt = now + Random.Range(S(p).buy0, S(p).buy1); TryBuy(p); }
        if (now >= b.scanAt) { b.scanAt = now + .2f; Scan(p, b); }
        if (now >= b.goalUntil) PickGoal(p, b);
        Vector3 moved = b.leaping ? Leap(p, b, dt) : Walk(p, b, dt);
        if (now > b.alarmAt) { b.alarmAt = now + .4f; if (threat[p.team] != null && !b.defending && !b.leaping && CanDefend(p)) b.goalUntil = 0; }
        Build(p, b); Fight(p, b, dt, moved);
        if (now < b.buildShow) p.held = Item.Wool;
    }

    // ---- bed defence: one guard per team walls the bed in with wool, repairs it and stays home; everyone comes back when an enemy gets close ----
    List<Vector3Int>[] shell; readonly PlayerInfo[] threat = new PlayerInfo[G.MAX_TEAMS]; float nextThreat;
    void FindShells() { // the cells wrapping each bed: a ring around it, then a roof
        shell = new List<Vector3Int>[G.TeamCount]; Physics.SyncTransforms(); var tags = Object.FindObjectsByType<BedTag>(FindObjectsSortMode.None);
        for (int t = 0; t < shell.Length; t++) {
            shell[t] = new List<Vector3Int>(); var bd = new Bounds(G.map.bed[t] + Vector3.up * .4f, new Vector3(1.2f, .6f, 1.2f)); foreach (var x in tags) if (x.team == t) foreach (var c in x.GetComponentsInChildren<Collider>()) bd.Encapsulate(c.bounds);
            var lo = G.ToCell(bd.min + new Vector3(.12f, .15f, .12f)); var hi = G.ToCell(bd.max - Vector3.one * .12f);
            for (int y = lo.y; y <= hi.y + 1; y++) for (int x = lo.x - 1; x <= hi.x + 1; x++) for (int z = lo.z - 1; z <= hi.z + 1; z++) {
                bool ix = x >= lo.x && x <= hi.x, iz = z >= lo.z && z <= hi.z; if (y > hi.y ? ix && iz : ix != iz) shell[t].Add(new Vector3Int(x, y, z)); // corners can stay open: they don't touch the bed
            }
        }
    }
    int Missing(int team) { int n = 0; foreach (var c in shell[team]) if (!Game.I.IsBlockAt(c)) n++; return n; }
    /// Share of the bed's wool shell that is standing, 0-1 (used by tests).
    public static float Cover(int team) => I && I.shell != null ? 1 - I.Missing(team) / (float)I.shell[team].Count : 0;
    void FindThreat(int t) {
        threat[t] = null; if (!G.teams[t].bed) return; float best = 15; foreach (var e in list) if (e.alive && e.team != t) { float d = (e.pos - G.map.bed[t]).magnitude; if (d < best) { best = d; threat[t] = e; } }
    }
    bool CanDefend(PlayerInfo p) => G.teams[p.team].bed && Flat(G.map.bed[p.team] - p.pos).magnitude < 50;
    bool Guard(PlayerInfo p) { if (!G.teams[p.team].bed) return false; foreach (var o in list) if (o.bot && o.team == p.team && o.id < p.id) return false; return true; }
    bool Builder(PlayerInfo p) => G.teams[p.team].bed && (Guard(p) || Time.time - G.matchStart < 30); // everyone helps at the start
    Vector3 BedSide(int t, float dist) => G.map.bed[t] + Flat(G.map.spawn[t] - G.map.bed[t]).normalized * dist;
    void Build(PlayerInfo p, Brain b) {
        float now = Time.time; if (now < b.buildAt || b.leaping || p.items[(int)Item.Wool] <= 0 || !Builder(p) || (G.map.bed[p.team] - p.pos).magnitude > 7) return; b.buildAt = now + .45f;
        if (b.foe != null && (b.foe.pos - p.pos).magnitude < 12) return; // fight first
        foreach (var c in shell[p.team]) {
            if (Game.I.IsBlockAt(c)) continue; var at = G.CellCenter(c); bool busy = false; foreach (var e in list) if (e.alive && Mathf.Abs(e.pos.x - at.x) < 1.15f && Mathf.Abs(e.pos.z - at.z) < 1.15f && e.pos.y < at.y + .8f && e.pos.y + 1.8f > at.y - .8f) busy = true;
            if (busy) continue; // never wall anyone in
            Net.ServerFrom(p.id, Msg.Place, c); b.buildShow = now + .4f; b.buildLook = at; return;
        }
    }

    // ---- goals ----
    void PickGoal(PlayerInfo p, Brain b) {
        var m = G.map; b.goalUntil = Time.time + Random.Range(8f, 15f); b.hasNode = false; b.attacking = b.wandering = false; b.bestDist = 1e9f; b.stuckAt = Time.time;
        float r = Random.value, now = Time.time; int team = p.team; b.defending = false;
        if (threat[team] != null && CanDefend(p)) { b.defending = true; b.goal = m.bed[team] + Vector3.ClampMagnitude(Flat(threat[team].pos - m.bed[team]), 4.5f); b.goalUntil = now + 2; return; }
        if (Builder(p)) {
            int missing = Missing(team); var c = Random.insideUnitCircle * 1.5f; var jitter = new Vector3(c.x, 0, c.y);
            if (missing > 0) { bool wool = p.items[(int)Item.Wool] > 0; b.goal = (wool ? BedSide(team, 3.8f) : m.gen[team]) + jitter; b.goalUntil = now + (wool ? 2.5f : 1.5f); return; }
            if (Guard(p)) { b.goal = (r < .4f ? m.gen[team] : BedSide(team, Random.Range(3.5f, 6f))) + jitter; b.goalUntil = now + Random.Range(3f, 6f); return; }
        }
        if (Time.time - G.matchStart < S(p).raid + p.id % 5 * 2f || r < S(p).idle) { Wander(p, b); return; }
        if (r < .45f && m.diamonds.Count > 0) { b.goal = m.diamonds[Random.Range(0, m.diamonds.Count)]; return; }
        float best = 1e9f; bool any = false;
        for (int t = 0; t < G.TeamCount; t++) {
            if (t == p.team || !G.teams[t].bed || !TeamInPlay(t)) continue;
            float d = (m.bed[t] - p.pos).magnitude * Random.Range(.5f, 1.5f); if (d < best) { best = d; b.goal = m.bed[t]; any = true; }
        }
        if (!any) foreach (var e in list) if (e.alive && e.team != p.team) {
            float d = (e.pos - p.pos).magnitude; if (d < best) { best = d; b.goal = e.pos; any = true; }
        }
        if (any) b.attacking = true; else Wander(p, b);
    }
    bool TeamInPlay(int t) { foreach (var e in list) if (e.team == t && !e.eliminated) return true; return false; }
    void Wander(PlayerInfo p, Brain b) {
        var c = Random.insideUnitCircle * 4f; b.wandering = true;
        b.goal = (Random.value < .65f ? G.map.gen[p.team] : G.map.bed[p.team]) + new Vector3(c.x, 0, c.y);
        b.goalUntil = Mathf.Min(b.goalUntil, Time.time + Random.Range(3f, 6f));
    }

    // Nearest stepping stone that makes progress toward the goal.
    bool FindNode(PlayerInfo p, Brain b, out Vector3 node) {
        Vector3 to = Flat(b.goal - p.pos); float gd = to.magnitude, best = 1e9f, alt = 1e9f; bool hit = false, hasAlt = false; node = p.pos; Vector3 altNode = p.pos;
        foreach (var n in G.map.nodes) {
            float d = (n - p.pos).magnitude, left = Flat(b.goal - n).magnitude;
            if (d < 2.5f || d > 34f || left > gd - 1.5f) continue;
            if (Vector3.Dot(Flat(n - p.pos).normalized, to.normalized) > .35f && d < best) { best = d; node = n; hit = true; }
            if (left < alt) { alt = left; altNode = n; hasAlt = true; }
        }
        if (!hit && hasAlt) { node = altNode; hit = true; }
        return hit;
    }
    bool RandomNode(PlayerInfo p, out Vector3 node) {
        node = p.pos; int seen = 0;
        foreach (var n in G.map.nodes) { float d = (n - p.pos).magnitude; if (d > 3f && d < 34f && Random.Range(0, ++seen) == 0) node = n; }
        return seen > 0;
    }

    // ---- movement; returns the direction walked this frame ----
    Vector3 Walk(PlayerInfo p, Brain b, float dt) {
        float now = Time.time; Vector3 dir = Vector3.zero;
        bool ground = World(p.pos + Vector3.up * 1.2f, Vector3.down, 60f, out var g);
        if (!ground || g.point.y < p.pos.y - .12f) {
            b.vy += G.map.gravity * dt; p.pos.y += b.vy * dt;
            if (ground && p.pos.y <= g.point.y) { p.pos.y = g.point.y; b.vy = 0; }
            if (!ground) return dir;
        } else { b.vy = 0; p.pos.y = Mathf.MoveTowards(p.pos.y, g.point.y, 10f * dt); }

        float speed = S(p).speed * (1f + .08f * G.teams[p.team].boots), goalDist = Flat(b.goal - p.pos).magnitude;
        if (b.foe != null) {
            if (now > b.strafeAt) { b.strafeAt = now + Random.Range(.5f, 1.4f); b.strafe = Random.value < .5f ? -1 : 1; }
            Vector3 f = Flat(b.foe.pos - p.pos); float fd = f.magnitude; f = f.normalized;
            bool melee = BestGun(p, fd) == Item.Bat;
            if (melee ? fd < 15f : fd < 18f && goalDist > 5f) {
                dir = melee ? (fd > 1.6f ? f : Vector3.zero) : (Vector3.Cross(Vector3.up, f) * b.strafe + f * (fd > 10f ? .4f : -.2f)).normalized;
                if (dir != Vector3.zero && !Step(p, ref dir, speed * .8f, dt, false)) b.strafe = -b.strafe;
                b.stuckAt = now; return dir;
            }
        }
        if (goalDist < (b.attacking ? 2.6f : 1.2f)) { if (b.wandering && Random.value < dt) Wander(p, b); b.stuckAt = now; return dir; }

        if (b.hasNode && Flat(b.node - p.pos).magnitude < 1.5f) b.hasNode = false;
        if (!b.hasNode && goalDist > 9f) { b.hasNode = FindNode(p, b, out b.node) || RandomNode(p, out b.node); b.bestDist = 1e9f; b.stuckAt = now; }
        Vector3 target = b.hasNode ? b.node : b.goal; float dist = Flat(target - p.pos).magnitude;
        if (dist < b.bestDist - .3f) { b.bestDist = dist; b.stuckAt = now; }
        dir = Flat(target - p.pos).normalized;
        bool ok = Step(p, ref dir, speed, dt, true), stuck = now - b.stuckAt > 2.5f;
        if (now >= b.nextLeap && (!ok || stuck || dist > 9f)) {
            if (!b.hasNode) b.hasNode = FindNode(p, b, out b.node) || RandomNode(p, out b.node);
            if (b.hasNode) StartLeap(p, b, b.node); else b.goalUntil = 0;
        }
        return ok ? dir : Vector3.zero;
    }

    // Tries the wanted direction, then detours. Never steps off an edge.
    bool Step(PlayerInfo p, ref Vector3 dir, float speed, float dt, bool detour) {
        Vector3 want = dir;
        for (int i = 0; i < (detour ? 5 : 1); i++) {
            float a = i == 0 ? 0 : (i % 2 == 1 ? 1 : -1) * (i < 3 ? 45f : 85f);
            Vector3 d = Quaternion.Euler(0, a, 0) * want, probe = p.pos + d * .6f;
            if (!World(probe + Vector3.up * 1.9f, Vector3.down, 4.4f, out var g)) continue;
            float rise = g.point.y - p.pos.y; if (rise > 1.65f) continue;
            if (World(p.pos + Vector3.up * (Mathf.Max(rise, 0) + .7f), d, .6f, out _)) continue;
            p.pos += d * (speed * dt);
            if (rise > .3f) p.pos.y = Mathf.MoveTowards(p.pos.y, g.point.y, 9f * dt);
            dir = d; return true;
        }
        return false;
    }

    void StartLeap(PlayerInfo p, Brain b, Vector3 to, bool rope = true) {
        float d = (to - p.pos).magnitude;
        b.leaping = true; b.from = p.pos; b.to = to; b.leapT = 0; b.leapDur = Mathf.Max(.6f, d / 14f); b.leapH = 2f + d * .22f; b.vy = 0;
        p.grappling = true; p.hook = (p.pos + to) * .5f + Vector3.up * (b.leapH + 2f);
        if (rope) Sfx.Play("grapple", p.pos, .6f, Random.Range(.9f, 1.3f));
    }
    Vector3 Leap(PlayerInfo p, Brain b, float dt) {
        b.leapT += dt / b.leapDur; float t = Mathf.Clamp01(b.leapT);
        p.pos = Vector3.Lerp(b.from, b.to, t) + Vector3.up * (b.leapH * 4f * t * (1f - t));
        if (t > .75f) p.grappling = false;
        if (t >= 1f) { b.leaping = false; b.hasNode = false; b.bestDist = 1e9f; b.stuckAt = Time.time; b.nextLeap = Time.time + Random.Range(S(p).leap0, S(p).leap1); p.grappling = false; }
        return Flat(b.to - b.from).normalized;
    }

    // ---- combat ----
    static Item BestGun(PlayerInfo p, float dist) {
        bool Has(Item i) => p.items[(int)i] > 0;
        if (dist > 22f && Has(Item.Sniper)) return Item.Sniper;
        if (dist > 22f && Has(Item.Shears)) return Item.Shears;
        if (dist < 9f && Has(Item.Shotgun)) return Item.Shotgun;
        if (dist < 14f && Has(Item.Ewezi)) return Item.Ewezi;
        if (Has(Item.Ram)) return Item.Ram;
        if (Has(Item.Rifle)) return Item.Rifle;
        if (Has(Item.Smg)) return Item.Smg;
        if (Has(Item.Ewezi)) return Item.Ewezi;
        if (Has(Item.Shears)) return Item.Shears;
        if (Has(Item.Cannon)) return Item.Cannon;
        if (Has(Item.Pistol)) return Item.Pistol;
        if (Has(Item.Shotgun)) return Item.Shotgun;
        return Has(Item.Sniper) ? Item.Sniper : Item.Bat;
    }

    void Scan(PlayerInfo p, Brain b) {
        PlayerInfo best = null; float bd = 45f; if (G.Royale) bd = Mathf.Lerp(9, 60, ((Time.time - G.matchStart) / BattleRules.Now.StormPace - 105) / 100); // busy looting at first: they only mind who comes close, or whoever hit them
        foreach (var e in list) {
            if (e.team == p.team || !e.alive || e.Invuln) continue;
            float d = (e.pos - p.pos).magnitude; if (e.gliding) continue; if (e.knocked) d = d * 2 + 12; if (e == threat[p.team]) d *= .4f; if (G.Royale && Game.I.HitBy(p.id) == e.id) d *= .2f; if (d < bd && !Blocked(Eye(p), Chest(e))) { bd = d; best = e; } // whoever is at our bed comes first
        }
        if (best != null && best == b.foe) b.foeSpeed = (best.pos - b.foeLast).magnitude / .2f;
        else if (best != null) { b.reactAt = Time.time + Random.Range(S(p).react0, S(p).react1); b.burst = Random.Range(S(p).burst0, S(p).burst1); b.foeSpeed = 0; }
        b.foe = best; if (best != null) b.foeLast = best.pos;
    }

    void Fight(PlayerInfo p, Brain b, float dt, Vector3 moved) {
        float now = Time.time; var foe = b.foe; var sk = S(p);
        if (foe != null && (!foe.alive || foe.Invuln || !G.players.ContainsKey(foe.id))) foe = b.foe = null;

        int bed = -1;
        for (int t = 0; t < G.TeamCount; t++) if (t != p.team && G.teams[t].bed && (G.map.bed[t] - p.pos).magnitude < 4f) bed = t;
        if (bed >= 0 && now >= b.bedAt) { // wool in the way has to be broken first, same as for people
            b.bedAt = now + sk.bedEvery; var to = G.map.bed[bed] + Vector3.up * .4f - Eye(p); var wool = World(Eye(p), to.normalized, to.magnitude, out var wh) ? wh.collider.GetComponentInParent<BlockTag>() : null;
            if (wool) Net.ServerFrom(p.id, Msg.HitBlock, wool.cell, 1f); else Net.ServerFrom(p.id, Msg.HitBed, bed, sk.bed);
        }

        Vector3 look = foe != null ? Chest(foe) - Eye(p) : bed >= 0 ? G.map.bed[bed] + Vector3.up * .4f - Eye(p) : now < b.buildShow ? b.buildLook - Eye(p) : moved;
        if (look.sqrMagnitude > .01f) {
            var e = Quaternion.LookRotation(look).eulerAngles; float k = 1f - Mathf.Exp(-9f * dt);
            p.yaw = Mathf.LerpAngle(p.yaw, e.y, k); p.pitch = Mathf.LerpAngle(p.pitch, Mathf.DeltaAngle(0, e.x), k);
        }
        float dist = foe != null ? look.magnitude : 15f; Item gun = BestGun(p, dist);
        p.held = foe == null && bed >= 0 ? Item.Bat : gun;
        if (foe == null || now < b.reactAt || now < b.nextShot || Mathf.Abs(Mathf.DeltaAngle(p.yaw, Quaternion.LookRotation(look).eulerAngles.y)) > 14f) return;

        Vector3 dir = look.normalized, from = Eye(p) + dir * .5f, chest = Chest(foe);
        if (gun == Item.Bat) {
            if (dist > 2.8f) return;
            b.nextShot = now + sk.batEvery; Net.ServerFrom(p.id, Msg.Fire, (int)Item.Bat, from, chest);
            Net.ServerFrom(p.id, Msg.Hit, foe.id, sk.bat, false, (int)Item.Bat, dir); return;
        }
        if (now >= b.throwAt && dist > 7f && dist < 32f) { b.throwAt = now + Random.Range(sk.throw0, sk.throw1); if (TryThrow(p, foe)) { b.nextShot = now + .8f; return; } }

        var gs = G.Gun(gun); b.nextShot = now + 60f / gs.rpm / sk.rate;
        if (--b.burst <= 0) { b.burst = Random.Range(sk.burst0, sk.burst1); b.nextShot += Random.Range(sk.pause0, sk.pause1); }
        if (dist > gs.range) return;
        float chance = Mathf.Lerp(.36f, .08f, Mathf.InverseLerp(5f, 40f, dist)) * (1f - .4f * Mathf.Clamp01(b.foeSpeed / 9f)) * sk.aim;
        if (Random.value < chance && !Blocked(Eye(p), chest)) {
            bool head = Random.value < sk.head;
            float dmg = gs.dmg * (gs.pellets > 1 ? Mathf.Max(1, Mathf.Round(gs.pellets * Mathf.Lerp(.7f, .15f, dist / 25f))) : 1) * (head ? gs.head : 1f);
            Net.ServerFrom(p.id, Msg.Fire, (int)gun, from, head ? foe.pos + Vector3.up * (foe.crouch ? PlayerCtl.LOW_HEAD : 1.65f) : chest);
            Net.ServerFrom(p.id, Msg.Hit, foe.id, dmg, head, (int)gun, dir);
        } else {
            Vector3 miss = (chest + Random.onUnitSphere * Random.Range(.7f, 1.6f) - from).normalized;
            Vector3 end = World(from, miss, 80f, out var h) ? h.point : from + miss * 80f;
            Net.ServerFrom(p.id, Msg.Fire, (int)gun, from, end);
        }
    }

    bool TryThrow(PlayerInfo p, PlayerInfo foe) {
        Item[] opts = { Item.SheepBomb, Item.Frag, Item.Smoke }; int s = Random.Range(0, 3);
        for (int i = 0; i < 3; i++) {
            Item it = opts[(s + i) % 3]; if (p.items[(int)it] <= 0) continue;
            Vector3 from = Eye(p) + Flat(foe.pos - p.pos).normalized * .6f, d = foe.pos + Vector3.up * .3f - from;
            float t = Mathf.Clamp(d.magnitude / 16f, .5f, 1.8f);
            Net.ServerFrom(p.id, Msg.Throw, (int)it, from, d / t - Physics.gravity * (.5f * t)); return true;
        }
        return false;
    }

    // ---- shopping: guns first, toys sometimes ----
    void TryBuy(PlayerInfo p) {
        if (Mathf.Min((G.map.shop[p.team] - p.pos).magnitude, (G.map.gen[p.team] - p.pos).magnitude) > 14f) return;
        if (Builder(p) && p.items[(int)Item.Wool] < Missing(p.team)) for (int i = 0; i < G.Shop.Length; i++) if (G.Shop[i].item == Item.Wool && G.Shop[i].cat == Cat.Utility && G.Shop[i].upgrade == null) { if (G.CanBuy(p, G.Shop[i]) == BuyState.Ok) Net.ServerFrom(p.id, Msg.Buy, i); return; } // bed before guns
        int pick = -1, seen = 0; bool gunPick = false;
        for (int i = 0; i < G.Shop.Length; i++) {
            var e = G.Shop[i]; if (G.CanBuy(p, e) != BuyState.Ok) continue;
            if (e.cat == Cat.Ranged) { pick = i; gunPick = true; break; }
            bool want = e.cat == Cat.Team || e.cat == Cat.Melee || (e.upgrade == "heal" ? p.hp < 60 : (e.item == Item.Frag || e.item == Item.Smoke || e.item == Item.SheepBomb) && p.items[(int)e.item] < 2);
            if (want && Random.Range(0, ++seen) == 0) pick = i;
        }
        if (pick >= 0 && (gunPick || Random.value < .4f)) Net.ServerFrom(p.id, Msg.Buy, pick);
    }
}
