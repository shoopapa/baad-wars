// Bots in the battle royale. They glide to a spot, loot, heal, stay out of the fog, help their squad up and pick fights. Fighting and looking around are the same as in Bots.cs.
// They find their way over a grid of 2 m squares, worked out from the real map while everyone is still in the air.
using System.Collections.Generic;
using UnityEngine;

public partial class Bots {
    class Plan {
        public Vector3 land; public bool picked; public readonly List<Vector3> path = new List<Vector3>(); public int at; public float jamAt, thinkAt, pathAt, healAt = -1, helpAt = -1, movedAt, slowAt; public Item heal; public int help = -1; public Vector3 goal, was; public bool want, hurry; public int why, target = -1; // why: 0 roam, 1 loot, 2 chest, 3 help, 4 run, 5 follow
        public readonly HashSet<int> skip = new HashSet<int>(); // things it couldn't get to
    }
    readonly Dictionary<int, Plan> plans = new Dictionary<int, Plan>(); int walker; const float NEAR = 1.1f;

    void Royale_() {
        list.Clear(); list.AddRange(G.players.Values); if (Royale.stage < 0) return; if (cells == null) StartCoroutine(MapOut());
        float dt = Mathf.Min(Time.deltaTime, .05f), now = Time.time; walker++;
        foreach (var p in list) {
            if (!p.bot) continue; if (!p.alive) { p.grappling = false; if (plans.TryGetValue(p.id, out var gone)) gone.helpAt = gone.healAt = -1; continue; }
            if (!brains.TryGetValue(p.id, out var b)) brains[p.id] = b = new Brain { throwAt = now + Random.Range(S(p).first0, S(p).first1) + 20, stuckAt = now }; if (!plans.TryGetValue(p.id, out var q)) plans[p.id] = q = new Plan { movedAt = now };
            p.crouch = p.knocked; p.grappling = false; if (p.gliding) { Glide(p, q, dt); continue; }
            if (p.knocked) { q.helpAt = q.healAt = -1; q.want = false; b.leaping = false; p.held = Item.Bat; Settle(p, b, dt); Crawl(p, dt); continue; }
            if (p.pos.y < G.map.voidY) { Net.ServerFrom(p.id, Msg.Fell); continue; }
            if (now >= b.scanAt) { b.scanAt = now + .2f + Random.value * .05f; Scan(p, b); }
            if (now >= q.thinkAt) { q.thinkAt = now + Random.Range(.35f, .6f); Decide(p, b, q); }
            var moved = Go(p, b, q, dt); bool busy = q.healAt >= 0 || q.helpAt >= 0; if (!busy) Fight(p, b, dt, moved); else if (q.healAt >= 0) p.held = q.heal;
        }
    }
    // ---------- coming down ----------
    void Glide(PlayerInfo p, Plan q, float dt) {
        if (!q.picked) { // squadmates land near each other, everyone else spreads out
            q.picked = true; PlayerInfo boss = Boss(p); if (boss != null && plans.TryGetValue(boss.id, out var bq) && bq.picked && boss.bot) { var j = Random.insideUnitCircle.normalized * Random.Range(4f, 9f); q.land = bq.land + new Vector3(j.x, 0, j.y); }
            else { float best = 1e9f; q.land = p.pos; foreach (var x in Royale.boxes.Values) { var d = Flat(x.pos - p.pos); float s = d.magnitude; if (s > 85) continue; s = Random.Range(0f, 40f) + s * .25f; foreach (var o in plans.Values) if (o != q && o.picked && Flat(o.land - x.pos).magnitude < 14) s += 25; if (s < best) { best = s; q.land = x.pos + Flat(Random.insideUnitSphere).normalized * 2.5f; } } }
        }
        var to = Flat(q.land - p.pos); float floor = World(p.pos + Vector3.up * .5f, Vector3.down, 120, out var g) ? g.point.y : G.map.height(p.pos.x, p.pos.z), up = p.pos.y - floor; if (to.magnitude > .3f) p.yaw = Mathf.LerpAngle(p.yaw, Quaternion.LookRotation(to).eulerAngles.y, dt * 4); p.pitch = 20;
        var step = Vector3.ClampMagnitude(to, Royale.GLIDE_SPEED * dt); if (!World(p.pos + Vector3.up, step.normalized, step.magnitude + .5f, out _)) p.pos += step; p.pos.y -= (to.magnitude < 4 ? Royale.GLIDE_DIVE : Royale.GLIDE_FALL) * dt;
        if (up < .3f) { p.pos.y = floor; Net.ServerFrom(p.id, Msg.Landed, 0f); }
    }
    PlayerInfo Boss(PlayerInfo p) { PlayerInfo best = null; foreach (var m in list) if (m != p && m.team == p.team && m.alive && !m.knocked && (best == null || !m.bot && best.bot || m.bot == best.bot && m.id < best.id)) best = m; return best != null && (!best.bot || best.id < p.id) ? best : null; } // people lead, then the oldest bot
    /// Towards whoever could help
    void Crawl(PlayerInfo p, float dt) { var m = Boss(p); if (m == null) foreach (var o in list) if (o != p && o.team == p.team && o.alive && !o.knocked) m = o; if (m == null) return; var d = Flat(m.pos - p.pos); if (d.magnitude < 2) return; d.Normalize(); p.yaw = Quaternion.LookRotation(d).eulerAngles.y; Step(p, ref d, 1.4f, dt, true); }
    /// Down onto whatever is below
    void Settle(PlayerInfo p, Brain b, float dt) {
        bool ground = World(p.pos + Vector3.up * 1.2f, Vector3.down, 90, out var g); if (!ground || g.point.y < p.pos.y - .12f) { b.vy += G.map.gravity * dt; p.pos.y += b.vy * dt; if (ground && p.pos.y <= g.point.y) { p.pos.y = g.point.y; if (-b.vy > Royale.FALL_SAFE) Net.ServerFrom(p.id, Msg.Landed, -b.vy); b.vy = 0; } }
        else { b.vy = 0; p.pos.y = Mathf.MoveTowards(p.pos.y, g.point.y, 10 * dt); }
    }

    // ---------- what now ----------
    static bool Armed(PlayerInfo p) => Royale.Guns(p) > 0; static float Power(Item i) => i == Item.Pistol ? 1 : i == Item.Sniper ? 4 : 1.5f + Royale.Rarity(i) * .6f;
    bool Safe(Vector3 at, float room = 4) => Flat(at - (Royale.Closing || Time.time > Royale.from - 18 ? Royale.c1 : Royale.c0)).magnitude < Mathf.Max(1.5f, (Royale.Closing || Time.time > Royale.from - 18 ? Royale.r1 : Royale.r0) - room);
    void Decide(PlayerInfo p, Brain b, Plan q) {
        float now = Time.time; bool foe = b.foe != null; float near = foe ? (b.foe.pos - p.pos).magnitude : 99;
        if (q.healAt >= 0) { if (foe && near < 28 || !Royale.CanUse(p, q.heal)) { q.healAt = -1; Net.ServerFrom(p.id, Msg.Use, -1, false); } else return; }
        if (q.helpAt >= 0) { if (!G.players.TryGetValue(q.help, out var v) || !v.knocked || !v.alive || foe && near < 12) { q.helpAt = -1; Net.ServerFrom(p.id, Msg.Revive, 0, false); } else return; }
        bool safe = Safe(p.pos); if (!safe) { if (q.why != 4 || !q.want || !Safe(q.goal, 2)) Head(q, Spot(p), 4, true); return; } if (q.why == 4) { q.want = false; q.why = 0; }
        if (!foe) {
            var h = Royale.CanUse(p, Item.Bandage) && p.hp < 75 ? Item.Bandage : Royale.CanUse(p, Item.Big) && p.shield <= 50 ? Item.Big : Royale.CanUse(p, Item.Mini) && p.shield < 50 ? Item.Mini : Royale.CanUse(p, Item.Bandage) && p.hp < 90 ? Item.Bandage : Item.Bat;
            if (h != Item.Bat) { q.heal = h; q.healAt = now; p.held = h; Net.ServerFrom(p.id, Msg.Use, (int)h, false); return; }
        }
        PlayerInfo down = null; foreach (var m in list) if (m != p && m.team == p.team && m.alive && m.knocked && (m.pos - p.pos).magnitude < 60 && !plans_Helping(m.id, p.id) && Safe(m.pos, 0)) down = m;
        if (down != null && !(foe && near < 15)) { if ((down.pos - p.pos).magnitude < 2.2f && Royale.Reach(Eye(p), down.pos, null)) { q.want = false; q.help = down.id; q.helpAt = now; Net.ServerFrom(p.id, Msg.Revive, down.id, true); } else { q.help = down.id; Head(q, down.pos, 3, true); } return; }
        if (q.why == 3) { q.want = false; q.why = 0; }
        // anything good nearby? Without a gun that's all there is
        float reach = Armed(p) ? foe ? 0 : 26 : 70, best = 1e9f; int id = -1; var at = Vector3.zero; int why = 1;
        if (reach > 0) {
            foreach (var x in Royale.boxes.Values) { if (x.open || q.skip.Contains(x.id) || now < x.landAt - 4) continue; float d = Flat(x.pos - p.pos).magnitude; if (d > (x.crate ? 90 : reach + 12) || !Safe(x.pos)) continue; d *= x.crate ? .4f : .8f; if (d < best) { best = d; id = x.id; at = x.pos; why = 2; } }
            foreach (var x in Royale.things.Values) { if (q.skip.Contains(-1 - x.id) || !(Royale.Wants(p, x.item) || Better(p, x.item)) || x.by == p.id) continue; float d = Flat(x.pos - p.pos).magnitude; if (d > reach || !Safe(x.pos) || Mathf.Abs(x.pos.y - p.pos.y) > 14) continue; if (G.Gun(x.item) != null) d *= .6f; if (d < best) { best = d; id = x.id; at = x.pos; why = 1; } }
        }
        if (id >= 0) {
            float d = (at - p.pos).magnitude; if (why == 2 && d < 2.6f && now >= Royale.boxes[id].landAt && Royale.Reach(Eye(p), at, Royale.boxes[id].go ? Royale.boxes[id].go.transform : null)) { Net.ServerFrom(p.id, Msg.OpenChest, id); q.want = false; return; } if (why == 1 && d < 2f && Royale.things.TryGetValue(id, out var x) && Better(p, x.item) && Royale.Reach(Eye(p), at, null)) { Net.ServerFrom(p.id, Msg.Loot, id, (int)Worst(p)); q.want = false; return; }
            bool other = q.target != id || q.why != why; if (other) { q.target = id; q.slowAt = now + 6 + d * .5f; } if (other || !q.want && now <= q.slowAt) Head(q, at, why, false); else if (now > q.slowAt) { q.skip.Add(why == 2 ? id : -1 - id); q.want = false; } return;
        }
        if (q.why == 1 || q.why == 2) q.want = false;
        var boss = Boss(p); if (boss != null && !foe) { float d = Flat(boss.pos - p.pos).magnitude; if (d > 11) { if (!q.want || Flat(q.goal - boss.pos).magnitude > 9) { var j = Random.insideUnitCircle * 5; Head(q, boss.pos + new Vector3(j.x, 0, j.y), 5, d > 25); } return; } if (q.why == 5) q.want = false; if (!boss.bot) return; }
        if (!q.want && !foe) { // go and find somebody
            float el = now - G.matchStart; PlayerInfo prey = null; float pd = el > 150 * BattleRules.Now.StormPace ? 400 : 60; foreach (var e in list) if (e.team != p.team && e.alive && !e.gliding) { float d = (e.pos - p.pos).magnitude * Random.Range(.8f, 1.3f); if (d < pd && Safe(e.pos, 0)) { pd = d; prey = e; } }
            var j = Random.insideUnitCircle * 8; Head(q, prey != null && (el > 130 * BattleRules.Now.StormPace || Random.value < .15f) ? prey.pos + new Vector3(j.x, 0, j.y) : Spot(p), 0, false);
        }
    }
    bool plans_Helping(int down, int me) { foreach (var kv in plans) if (kv.Key != me && kv.Value.helpAt >= 0 && kv.Value.help == down) return true; return false; }
    static Item Worst(PlayerInfo p) { var w = Item.Bat; for (int i = 1; i < G.ITEMS; i++) if (p.items[i] > 0 && G.Gun((Item)i) != null && (w == Item.Bat || Power((Item)i) < Power(w))) w = (Item)i; return w; }
    static bool Better(PlayerInfo p, Item i) => Royale.Swaps(p, i) && Power(i) > Power(Worst(p)) + .3f;
    /// Somewhere to stand that will still be fine in a while
    Vector3 Spot(PlayerInfo p) { var best = Royale.c1; best.y = G.map.height(best.x, best.z); float bd = 1e9f; for (int i = 0; i < 10; i++) { Vector3 n; if (G.map.nodes.Count > 0 && Royale.r1 > 25) n = G.map.nodes[Random.Range(0, G.map.nodes.Count)]; else { var c = Random.insideUnitCircle * Royale.r1 * .7f; n = Royale.c1 + new Vector3(c.x, 0, c.y); n.y = G.map.height(n.x, n.z); } if (Flat(n - Royale.c1).magnitude > Royale.r1 * .85f) continue; float d = Flat(n - p.pos).magnitude * Random.Range(.6f, 1.4f); if (d > 6 && d < bd) { bd = d; best = n; } } return best; }
    void Head(Plan q, Vector3 to, int why, bool hurry) { if (why == 0 || why == 5) to.y = Mathf.Max(to.y, G.map.height(to.x, to.z)); /* never under the ground, but a bridge is fine */ q.goal = to; q.why = why; q.hurry = hurry; q.want = true; q.path.Clear(); q.at = 0; q.pathAt = 0; }

    // ---------- walking ----------
    Vector3 Go(PlayerInfo p, Brain b, Plan q, float dt) {
        float now = Time.time; if (b.leaping) return Leap(p, b, dt); Settle(p, b, dt);
        if (q.healAt >= 0) { if (now > q.healAt + Royale.UseTime(q.heal) + .1f) { Net.ServerFrom(p.id, Msg.Use, (int)q.heal, true); q.healAt = -1; q.thinkAt = now + .15f; } q.movedAt = now; return Vector3.zero; }
        if (q.helpAt >= 0) { q.movedAt = now; if (now > q.helpAt + Royale.HELP_TIME + 1) q.helpAt = -1; return Vector3.zero; }
        float speed = S(p).speed * (q.hurry ? 1.15f : 1); Vector3 dir;
        if (b.foe != null && q.why != 4 && q.why != 3 && Armed(p) | (b.foe.pos - p.pos).magnitude < 9) { // fighting: sidestep, and get to the distance the gun likes
            if (now > b.strafeAt) { b.strafeAt = now + Random.Range(.5f, 1.4f); b.strafe = Random.value < .5f ? -1 : 1; } var f = Flat(b.foe.pos - p.pos); float fd = f.magnitude; f.Normalize(); var gun = BestGun(p, fd); float like = gun == Item.Bat ? 1.4f : gun == Item.Shotgun ? 6 : gun == Item.Ewezi || gun == Item.Smg ? 12 : G.Gun(gun).zoom > 1 ? 32 : 20;
            dir = gun == Item.Bat ? fd > 1.6f ? f : Vector3.zero : (Vector3.Cross(Vector3.up, f) * b.strafe + f * Mathf.Clamp((fd - like) * .12f, -.7f, 1.2f)).normalized; q.movedAt = now; q.was = p.pos;
            if (dir != Vector3.zero && Safe(p.pos + dir * 3, 0) && !Step(p, ref dir, speed * .85f, dt, false)) b.strafe = -b.strafe; return dir;
        }
        if (!q.want) { q.movedAt = now; return Vector3.zero; }
        float left = Flat(q.goal - p.pos).magnitude; if (left < (q.why == 0 || q.why == 5 ? 2.5f : NEAR)) { float up = q.goal.y - p.pos.y; if (up < -1.2f) { Hop(p, b, q.goal); return Vector3.zero; } if (up > 1.8f && (q.why == 1 || q.why == 2)) q.skip.Add(q.why == 2 ? q.target : -1 - q.target); /* it's a floor up: leave it to people */ q.want = false; q.movedAt = now; q.thinkAt = Mathf.Min(q.thinkAt, now + (q.why == 0 ? Random.Range(.3f, 1.6f) : 0)); return Vector3.zero; }
        if (q.path.Count == 0 && now > q.pathAt && ready && walker != routed) { routed = walker; q.pathAt = now + 1.5f; q.at = 0; if (!Route(p.pos, q.goal, q.path)) { if (q.why == 1 || q.why == 2) { q.skip.Add(q.why == 2 ? q.target : -1 - q.target); q.want = false; } } }
        if (q.path.Count > 0 && q.at < q.path.Count && p.pos.y - q.path[q.at].y > 2.3f && Flat(q.path[q.at] - p.pos).magnitude < 9) { Hop(p, b, q.path[Mathf.Min(q.at + 1, q.path.Count - 1)]); q.path.Clear(); q.pathAt = 0; return Vector3.zero; } // up on a roof or a wall: the squares are all down there
        var to = q.at < q.path.Count ? q.path[q.at] : q.goal; if (q.at < q.path.Count && Flat(to - p.pos).magnitude < NEAR) { q.at++; to = q.at < q.path.Count ? q.path[q.at] : q.goal; }
        dir = Flat(to - p.pos); if (dir.sqrMagnitude < .01f) return Vector3.zero; dir.Normalize(); bool ok = Step(p, ref dir, speed, dt, true);
        if (Flat(p.pos - q.was).magnitude > .8f) { q.was = p.pos; q.movedAt = now; if (b.jams > 0 && now > q.jamAt + 5) b.jams = 0; } else if (now > q.movedAt + 1.6f) { // stuck: think again, and if that doesn't help, hop to the next square but one
            q.movedAt = q.jamAt = now; b.jams++; testJams++; if (q.path.Count > 0 && b.jams > 1) Hop(p, b, q.path[Mathf.Min(q.at + b.jams / 2, q.path.Count - 1)]); q.path.Clear(); q.pathAt = 0;
        }
        return ok ? dir : Vector3.zero;
    }

    void Hop(PlayerInfo p, Brain b, Vector3 to) { to.y = Mathf.Max(to.y, G.map.height(to.x, to.z) + .02f); /* never into the ground */ StartLeap(p, b, to, false); b.leapH = Mathf.Max(1.2f, 2 - (p.pos.y - to.y) * .15f); p.grappling = false; } int testJams;
    // ---------- the way there: A* over 2 m squares ----------
    float[] cells; bool[] open; byte[] ways; int side, routed; float half; bool ready; const float SQ = 2; static readonly (int x, int z, float d)[] Dirs = { (1, 0, 1), (0, 1, 1), (-1, 0, 1), (0, -1, 1), (1, 1, 1.41f), (-1, 1, 1.41f), (-1, -1, 1.41f), (1, -1, 1.41f) };
    int At(int x, int z) => x < 0 || z < 0 || x >= side || z >= side ? -1 : z * side + x; int Cell(Vector3 p) => At(Mathf.Clamp((int)((p.x + half) / SQ), 0, side - 1), Mathf.Clamp((int)((p.z + half) / SQ), 0, side - 1)); Vector3 Mid(int i) => new Vector3(i % side * SQ - half + SQ / 2, cells[i], i / side * SQ - half + SQ / 2);
    static readonly Collider[] inside = new Collider[8];
    static bool Room(Vector3 feet) { int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * .85f, feet + Vector3.up * 1.4f, .36f, inside, ~(1 << 2), QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (!inside[i].attachedRigidbody) return false; return true; }
    System.Collections.IEnumerator MapOut() {
        half = Mathf.Ceil(G.map.radius + 6); side = (int)(half * 2 / SQ); cells = new float[side * side]; open = new bool[side * side]; ways = new byte[side * side]; int done = 0;
        for (int i = 0; i < cells.Length; i++) { var m = Mid(i); float h = G.map.height(m.x, m.z); m.y = h; if (World(m + Vector3.up * 2.4f, Vector3.down, 4, out var g) && g.normal.y > .6f) { cells[i] = g.point.y; m.y = g.point.y; open[i] = Room(m); } else cells[i] = h; if (++done % 900 == 0) yield return null; }
        for (int i = 0; i < cells.Length; i++) { if (open[i]) for (int d = 0; d < 8; d++) { int o = At(i % side + Dirs[d].x, i / side + Dirs[d].z); if (o < 0 || !open[o] || Mathf.Abs(cells[o] - cells[i]) > 1.75f * Dirs[d].d) continue; if (d > 3 && (!open[At(i % side + Dirs[d].x, i / side)] || !open[At(i % side, i / side + Dirs[d].z)])) continue; var a = Mid(i) + Vector3.up * 1.1f; var b = Mid(o) + Vector3.up * 1.1f; if (!Blocked(a, b)) ways[i] |= (byte)(1 << d); } if (++done % 700 == 0) yield return null; }
        cost = new float[cells.Length]; came = new int[cells.Length]; mark = new int[cells.Length]; ready = true;
    }
    float[] cost; int[] came, mark; int stamp; readonly List<(float f, int i)> heap = new List<(float, int)>();
    void Push(float f, int i) { heap.Add((f, i)); int c = heap.Count - 1; while (c > 0) { int p = (c - 1) / 2; if (heap[p].f <= heap[c].f) break; (heap[p], heap[c]) = (heap[c], heap[p]); c = p; } }
    int Pop() { int r = heap[0].i, last = heap.Count - 1; heap[0] = heap[last]; heap.RemoveAt(last); int c = 0; while (true) { int l = c * 2 + 1; if (l >= last) break; if (l + 1 < last && heap[l + 1].f < heap[l].f) l++; if (heap[c].f <= heap[l].f) break; (heap[c], heap[l]) = (heap[l], heap[c]); c = l; } return r; }
    int Nearest(Vector3 p) { int c = Cell(p); if (ways[c] != 0) return c; int best = -1; float bd = 1e9f; for (int z = -4; z <= 4; z++) for (int x = -4; x <= 4; x++) { int o = At(c % side + x, c / side + z); if (o < 0 || ways[o] == 0) continue; float d = (Mid(o) - p).sqrMagnitude; if (d < bd) { bd = d; best = o; } } return best; }
    /// False: can't be reached
    bool Route(Vector3 a, Vector3 b, List<Vector3> path) {
        path.Clear(); int s = Nearest(a), e = Nearest(b); if (s < 0 || e < 0) return false; stamp++; heap.Clear(); cost[s] = 0; came[s] = -1; mark[s] = stamp; Push(0, s); int looked = 0; int ex = e % side, ez = e / side;
        while (heap.Count > 0 && looked++ < 9000) {
            int i = Pop(); if (i == e) { for (int n = e; n >= 0; n = came[n]) path.Add(Mid(n)); path.Reverse(); if (path.Count > 1) path.RemoveAt(0); return true; }
            for (int d = 0; d < 8; d++) { if ((ways[i] & 1 << d) == 0) continue; int o = At(i % side + Dirs[d].x, i / side + Dirs[d].z); float c = cost[i] + Dirs[d].d + Mathf.Max(0, cells[o] - cells[i]) * .5f; if (mark[o] == stamp && cost[o] <= c) continue; mark[o] = stamp; cost[o] = c; came[o] = i; int dx = Mathf.Abs(o % side - ex), dz = Mathf.Abs(o / side - ez); Push(c + Mathf.Max(dx, dz) + .41f * Mathf.Min(dx, dz), o); }
        }
        return false;
    }
    public static string TestWhy(int id) { if (!I || !I.plans.TryGetValue(id, out var q) || !I.brains.TryGetValue(id, out var b)) return "no plan"; return $"why {q.why} want {q.want} goal {q.goal} step {q.at}/{q.path.Count} {(q.at < q.path.Count ? q.path[q.at].ToString() : "")} jams {b.jams} foe {b.foe?.name} heal {q.healAt >= 0} help {q.helpAt >= 0} leap {b.leaping}, {I.testJams} jams in all"; }
    public static string TestGrid() { if (!I || !I.ready) return "not ready"; int o = 0; foreach (var w in I.ways) if (w != 0) o++; return $"{o} of {I.ways.Length} squares can be walked"; }
    public static bool TestRoute(Vector3 a, Vector3 b) => I && I.ready && I.Route(a, b, new List<Vector3>());
}
