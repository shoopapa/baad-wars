// Match rules (host side, Server*) and applying results (every machine, Client).
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public partial class Game : MonoBehaviour {
    public static Game I; float startedAt, nextUpdateCheck; bool healthy;
    public const int BOTS_WON = -2; // G.winner when every human is out
    const float OVER_TIME = 23; readonly int[] placed = new int[G.MAX_TEAMS]; readonly HashSet<int> ready = new HashSet<int>(); // the end screen
    const float SPAWN_INVULN = 3f, BED_REST = 3f; const int BED_HEAL = 10; // beds heal this much every half second once nobody has hit them for BED_REST
    const float BED_TOUGH = .5f; // share of every player and bot hit that a bed actually takes. What the host can change (respawn time, bed strength, money, events...) is in MatchRules.cs
    readonly float[] bedHealAt = new float[G.MAX_TEAMS], bedOwed = new float[G.MAX_TEAMS]; // bedOwed: fractions of damage waiting to add up to a whole point
    // Entry point, called by Loader (also after an update is swapped in live)
    public static void Boot() { var o = new GameObject("Game"); DontDestroyOnLoad(o); I = o.AddComponent<Game>(); o.AddComponent<UI>(); if (!Web.On) o.AddComponent<Updates>(); }

    readonly Dictionary<Vector3Int, GameObject> blocks = new Dictionary<Vector3Int, GameObject>(); readonly Dictionary<Vector3Int, float> blockHp = new Dictionary<Vector3Int, float>(); readonly Dictionary<Vector3Int, int> blockTeam = new Dictionary<Vector3Int, int>();
    readonly int[] shownWool = new int[G.MAX_TEAMS]; // Tough Wool level the placed blocks are drawn at
    readonly GameObject[] beds = new GameObject[G.MAX_TEAMS]; public readonly Dictionary<int, Pile> piles = new Dictionary<int, Pile>(); int builtMap = -1; bool builtSky; // builtSky: only the light, no map
    // server only
    readonly HashSet<int> dirty = new HashSet<int>(); readonly Dictionary<int, (int, float)> lastHit = new Dictionary<int, (int, float)>(); readonly Dictionary<int, float> shearAt = new Dictionary<int, float>();
    readonly float[] pileAmt = new float[32]; readonly int[] pileSent = new int[32]; float nextState, nextPile, overUntil, nextHunger; int eventIdx, botId = 1000;
    static readonly (float t, string name)[] Events = { (120, "Diamond Rush"), (240, "SHEEPOCALYPSE"), (420, "All beds explode"), (540, "Wolf Hour"), (99999, "nothing") };
    static readonly string[] BotNames = { "Lamb Chop", "Baarry", "Ewe Tube", "Wooly Bully", "Ram Ranch", "Mutton Jeff", "Shorn", "Dolly 2", "Baabara", "Sheepish", "Fleece Lightning", "Ewegene", "Ramen", "Lambo", "Baa Rista", "Woolf", "Ewenice", "Chop Suey", "Shear Khan", "Baarnaby", "Ewesain Bolt", "Kebaab", "Wool Smith", "Lana Del Ram", "Baaxter", "Merino Joe" };

    void Start() {
#if UNITY_WEBGL
        QualitySettings.SetQualityLevel(5, true); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; QualitySettings.shadowDistance = 90; // the browser sets the pace
#else
        Application.targetFrameRate = 144; QualitySettings.shadowDistance = 90; Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount = Mathf.Min(2, Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount); /* waking every core for this little work costs more than it saves */
#endif
        PlayerCtl.Create(); ToMenu(); AutoArgs(); if (Web.On) UI.I.WebStart(); startedAt = Time.realtimeSinceStartup; Debug.Log("Drawing with " + G.Drawing);
        if (Loader.PendingIp != null) { var ip = Loader.PendingIp; Loader.PendingIp = null; Net.Join(ip, Loader.PendingName); }
    }
    void AutoArgs() {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length; i++) {
            if (a[i] == "-shots") StartCoroutine(Shots(a[i + 1]));
            if (Loader.Swapped) continue;
            if (a[i] == "-autoroyale") { Net.Host("Host", Mode.Royale); BattleRules.Next = BattleRules.Parse(a[i + 1]); Net.ToServer(Msg.SetRules, a[i + 1]); Net.ToServer(Msg.Start, true); } // -autoroyale squad=2,flock=2
            if (a[i] == "-royalelobby") { Net.Host("Host", Mode.Royale); Net.ToServer(Msg.SetRules, a[i + 1]); }
            if (a[i] == "-testroyalenet") StartCoroutine(GetComponent<UI>().TestRoyaleNet(a[i + 1]));
            if (a[i] == "-testroyale") StartCoroutine(GetComponent<UI>().TestRoyale(a[i + 1]));
            if (a[i] == "-autohost") { Net.Host("Host"); Net.ToServer(Msg.PickMap, int.Parse(a[i + 1])); Net.ToServer(Msg.Start, true); }
            if (a[i] == "-autojoin") Net.Join(a[i + 1], "Joiner");
            if (a[i] == "-autolobby") Net.Host("Host");
            if (a[i] == "-autostart") StartCoroutine(StartWith(int.Parse(a[i + 1]))); // -autolobby -autostart N: starts once N friends are in
            if (a[i] == "-testsettings") StartCoroutine(GetComponent<UI>().TestSettings(a[i + 1]));
            if (a[i] == "-testsettingsjoin") StartCoroutine(GetComponent<UI>().TestSettingsJoin(a[i + 1]));
            if (a[i] == "-testskill") StartCoroutine(GetComponent<UI>().TestSkill(int.Parse(a[i + 1])));
            if (a[i] == "-testjoin") StartCoroutine(GetComponent<UI>().TestJoin(a[i + 1]));
            if (a[i] == "-testjoiner") StartCoroutine(GetComponent<UI>().TestJoiner(a[i + 1]));
            if (a[i] == "-testspec") StartCoroutine(TestSpec(a[i + 1]));
            if (a[i] == "-testemotes") StartCoroutine(GetComponent<UI>().TestEmotes(a[i + 1]));
            if (a[i] == "-skin") UI.MySkin = a[i + 1];
            if (a[i] == "-testend") StartCoroutine(GetComponent<UI>().TestEnd(a[i + 1]));
            if (a[i] == "-testfront") StartCoroutine(GetComponent<UI>().TestFront(a[i + 1]));
            if (a[i] == "-testmenu") StartCoroutine(GetComponent<UI>().TestMenu(a[i + 1]));
            if (a[i] == "-testskins") StartCoroutine(GetComponent<UI>().TestSkins(a[i + 1]));
            if (a[i] == "-testperf") StartCoroutine(GetComponent<UI>().TestPerf(a[i + 1]));
            if (a[i] == "-testsoak") StartCoroutine(GetComponent<UI>().TestSoak(a[i + 1], int.Parse(a[i + 2]), float.Parse(a[i + 3])));
            if (a[i] == "-testnet") StartCoroutine(GetComponent<UI>().TestNet(a[i + 1], float.Parse(a[i + 2])));
            if (a[i] == "-testpix") StartCoroutine(GetComponent<UI>().TestPix(a[i + 1]));
            if (a[i] == "-testcrouch") StartCoroutine(GetComponent<UI>().TestCrouch(a[i + 1]));
            if (a[i] == "-testcrouchnet") StartCoroutine(GetComponent<UI>().TestCrouchNet(a[i + 1]));
            if (a[i] == "-speed") Time.timeScale = float.Parse(a[i + 1]);
            if (a[i] == "-testguns") StartCoroutine(GetComponent<UI>().TestGuns(a[i + 1]));
            if (a[i] == "-testlook") StartCoroutine(GetComponent<UI>().TestLook(a[i + 1]));
            if (a[i] == "-testshop") StartCoroutine(TestShop());
            if (a[i] == "-testrmap") StartCoroutine(GetComponent<UI>().TestRoyaleMap(a[i + 1])); if (a[i] == "-testrmodels") StartCoroutine(GetComponent<UI>().TestRoyaleModels(a[i + 1]));
            if (a[i] == "-testkeys") StartCoroutine(GetComponent<UI>().TestKeys(a[i + 1])); if (a[i] == "-keylog") StartCoroutine(GetComponent<UI>().KeyLog());
            if (a[i] == "-testmap") StartCoroutine(TestMap(int.Parse(a[i + 1]), a[i + 2]));
        }
    }
    System.Collections.IEnumerator StartWith(int n) { while (G.players.Count <= n) yield return null; yield return new WaitForSecondsRealtime(1); Net.ToServer(Msg.Start, true); }
    System.Collections.IEnumerator TestShop() { // run with -autohost N -testshop [dir for screenshots]
        var args = System.Environment.GetCommandLineArgs(); string dir = args[System.Array.IndexOf(args, "-testshop") + 1]; var c = PlayerCtl.I; WaitForSecondsRealtime W(float t) => new WaitForSecondsRealtime(t);
        void Snap(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); void Say(string n, bool ok) => Debug.Log($"TEST {(ok ? "pass" : "FAIL")}  {n}");
        yield return W(2); var me = G.Me; foreach (var b in G.players.Values.Where(p => p.bot).ToList()) { b.invulnUntil = 0; } Bots.End();
        c.Teleport(G.map.shop[me.team] + Flat(G.map.spawn[me.team] - G.map.shop[me.team]) * 2.5f); yield return W(.6f);
        bool Buy(int i) { var was = string.Join(",", me.items) + "|" + string.Join(",", me.res) + me.hp + G.teams[me.team].sharp; ServerBuy(me, i); return was != string.Join(",", me.items) + "|" + string.Join(",", me.res) + me.hp + G.teams[me.team].sharp; }
        me.res = new[] { 17, 2, 1 }; me.hp = 76; SendPlayer(me); G.shopOpen = true; yield return W(.8f); Snap("1_early"); yield return W(.4f);
        me.res = new[] { 300, 100, 60 }; Say("can't skip to Rifle", !Buy(5)); Say("can't skip to Metal Bat", !Buy(1)); Say("SMG", Buy(3)); Say("can't rebuy SMG", !Buy(3)); Say("Shotgun", Buy(4)); Say("Nail Bat", Buy(0)); Say("wool +8 for 4 iron", Buy(7) && me.items[6] == 20 && me.res[0] == 300 - 20 - 15 - 4);
        SendPlayer(me); yield return W(.8f); Snap("2_mid"); yield return W(.4f);
        int d0 = me.res[2]; Buy(13); int d1 = me.res[2]; Buy(13); int d2 = me.res[2]; Buy(13); int d3 = me.res[2]; Say($"team price climbs {d0 - d1},{d1 - d2},{d2 - d3}", d0 - d1 == 2 && d1 - d2 == 4 && d2 - d3 == 6); Say("team upgrade stops at 3", !Buy(13));
        Say("Rifle", Buy(5)); Say("Sniper", Buy(6)); Say("Metal", Buy(1)); Say("Golden", Buy(2)); SendPlayer(me); yield return W(.8f); Snap("3_maxed"); yield return W(.4f); G.shopOpen = false;
        var cell = G.ToCell(me.pos + Vector3.up * 9); for (int t = 1; t <= 4; t++) { me.items[0] = t; SetBlock(cell, 0); int n = 0; while (blockHp.ContainsKey(cell) && n < 9) { Net.ToServer(Msg.HitBlock, cell, 1f); n++; yield return null; yield return null; } Say($"tier {t} wool in {n}", n == G.Melee[t - 1].woolHits); }
        G.players.Values.First(p => p.team == 1); var mine = cell + Vector3Int.up * 3; var theirs = cell + Vector3Int.up * 5; SetBlock(theirs, 1); me.res[2] = 60;
        IEnumerable<int> Break(Vector3Int at, int bat) { me.items[0] = bat; int n = 0; while (blockHp.ContainsKey(at) && n < 12) { Net.ToServer(Msg.HitBlock, at, 1f); n++; yield return n; } yield return -n; }
        for (int lv = 1; lv <= 3; lv++) {
            SetBlock(cell, 0); SetBlock(mine, 0); bool ok = Buy(17); int n1 = 0, n2 = 0, n3 = 0; Say($"wool level {lv} bought", ok && G.teams[0].wool == lv); // blocks placed BEFORE buying
            foreach (var n in Break(cell, 1)) { if (n < 0) n1 = -n; else yield return null; } SetBlock(cell, 0); foreach (var n in Break(cell, 1)) { if (n < 0) n2 = -n; else yield return null; } foreach (var n in Break(mine, 4)) { if (n < 0) n3 = -n; else yield return null; }
            Say($"level {lv}: already placed {n1}, placed after {n2}, golden bat {n3}", n1 == 3 + lv && n2 == 3 + lv && n3 == 1 + lv);
        }
        Say("wool upgrade stops at 3", !Buy(17)); int n4 = 0; foreach (var n in Break(theirs, 1)) { if (n < 0) n4 = -n; else yield return null; } Say($"enemy wool unchanged {n4}", n4 == 3); me.items[0] = 4;
        var fw = c.cam.transform.forward; fw.y = 0; fw.Normalize(); var wc = G.ToCell(me.pos + fw * 6 + Vector3.up * .6f); for (int lv = 0; lv < 4; lv++) { G.teams[0].wool = lv; SendTeam(0); for (int a = -1; a <= 1; a++) for (int b = 0; b < 2; b++) { var q = wc + new Vector3Int(a, b, 0); if (!blockHp.ContainsKey(q)) SetBlock(q, 0); } SetBlock(wc + Vector3Int.up * 2, 1); c.held = Item.Wool; yield return W(.5f); Snap("wool" + lv); yield return W(.3f); }
        G.shopOpen = true; yield return W(.4f); Snap("6_wool_shop"); yield return W(.3f); G.shopOpen = false;
        for (int t = 1; t <= 4; t++) { me.items[0] = t; SendPlayer(me); c.held = Item.Bat; yield return W(.5f); Snap("bat" + t); yield return W(.3f); }
        c.held = Item.Rifle; me.hp = 100; me.invulnUntil = 0; var foe = G.players.Values.First(p => p.team != me.team); var right = c.cam.transform.right; right.y = 0;
        foe.pos = me.pos + right * 15; Damage(me, 20, foe, "Rifle"); Damage(me, 20, foe, "Frag", false, me.pos - c.cam.transform.forward * 6 - right * 6); yield return W(.25f); Snap("4_hurt"); yield return W(.4f); c.yaw += 90; yield return W(.15f); Snap("5_hurt_turned"); yield return W(.3f);
        me.items[0] = 4; Kill(me, foe, "Rifle"); Say($"death drops one tier: gun {G.RangedLevel(me)}, bat {G.MeleeLevel(me)}", G.RangedLevel(me) == 4 && G.MeleeLevel(me) == 3); for (int n = 0; n < 5; n++) Kit(me); Say("first upgrade kept", G.RangedLevel(me) == 2 && G.MeleeLevel(me) == 2);
        yield return W(6); var bo = G.players.Values.First(p => p.bot); bo.res = new[] { 300, 100, 60 }; Say("bot rules same", G.CanBuy(bo, G.Shop[5]) == BuyState.Locked); Debug.Log("TEST done");
    }
    System.Collections.IEnumerator TestSpec(string dir) { // -autohost 0 -testspec dir: dying puts you behind your teammates' eyes. With a friend too: -autolobby -autostart 1 -testspec dir
        WaitForSecondsRealtime W(float t) => new WaitForSecondsRealtime(t); void Snap(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); void Say(string n, bool ok) => Debug.Log($"TEST {(ok ? "pass" : "FAIL")}  {n}");
        while (G.phase != Phase.Playing) yield return null; yield return W(3); var c = PlayerCtl.I; var me = G.Me; foreach (var b in G.players.Values.Where(p => p.bot && p.team > 1).Take(2).ToList()) { b.team = 0; SendPlayer(b); Spawn(b); }
        List<PlayerInfo> Mates() => G.players.Values.Where(p => p != me && p.team == 0 && p.alive).OrderBy(p => p.id).ToList(); bool Inside(PlayerInfo p) => p != null && p.avatar && (c.cam.transform.position - p.avatar.Eye).magnitude < .05f && Quaternion.Angle(c.cam.transform.rotation, p.avatar.View) < 1; int Drawn(PlayerInfo p) => p.avatar.GetComponentsInChildren<Renderer>().Count(r => !r.forceRenderingOff && !(r is LineRenderer));
        yield return W(3.5f); yield return new WaitForEndOfFrame(); Say("three mates, nobody watched while alive", Mates().Count == 3 && c.watching == null); Kill(me, null, "test"); me.respawnAt = Time.time + 60; yield return W(.5f); yield return new WaitForEndOfFrame(); Say("a beat on your own death first", c.watching == null); yield return W(1.2f);
        yield return new WaitForEndOfFrame(); var first = c.watching; Say("then in a teammate's eyes", first != null && first.team == 0 && Inside(first) && Drawn(first) == 0 && first.avatar.GetComponentsInChildren<Collider>().Any(x => x.enabled)); Snap("mate"); yield return W(.3f);
        var seen = new List<int>(); for (int i = 0; i < 4; i++) { seen.Add(c.watching.id); c.Cycle(1); yield return W(.1f); } Say("left click goes round " + string.Join(",", seen), seen.Take(3).Distinct().Count() == 3 && seen[3] == seen[0]);
        int at = c.watching.id; c.Cycle(1); yield return W(.1f); c.Cycle(-1); yield return W(.1f); yield return new WaitForEndOfFrame(); Say("right click goes back", c.watching.id == at); Say("the others are drawn again", Mates().Where(p => p != c.watching).All(p => Drawn(p) > 5));
        c.watching.held = Item.Sniper; c.watching.scoped = true; yield return W(.4f); c.watching.scoped = true; Snap("scope"); yield return W(.3f); c.watching.scoped = false;
        for (int n = 0; n < 2; n++) { var w = c.watching; Kill(w, null, "test"); w.respawnAt = Time.time + 60; yield return W(.2f); yield return new WaitForEndOfFrame(); Say($"{w.name} dies, on to {c.watching?.name}", c.watching != null && c.watching != w && c.watching.alive && Inside(c.watching)); }
        { var w = c.watching; Kill(w, null, "test"); w.respawnAt = Time.time + 60; } yield return W(.2f); yield return new WaitForEndOfFrame(); Say("no mates left while waiting to respawn: no peeking at enemies", c.watching == null); Snap("none"); yield return W(.3f);
        me.eliminated = true; yield return W(.3f); yield return new WaitForEndOfFrame(); Say("knocked out with no team left: watch whoever is left", c.watching != null && c.watching.team != 0 && Inside(c.watching)); Snap("enemy"); yield return W(.3f);
        var last = c.watching; me.eliminated = false; me.respawnAt = Time.time; yield return W(.6f); yield return new WaitForEndOfFrame(); Say("respawn gives you your own eyes back", me.alive && c.watching == null && (c.cam.transform.position - c.transform.position - Vector3.up * 1.6f).magnitude < .4f && Drawn(last) > 5 && !c.scoped); Snap("back"); yield return W(.5f);
        var friend = G.players.Values.FirstOrDefault(p => !p.bot && p != me); if (friend != null) { // a joined player watches a sniper bot over the network
            foreach (var p in G.players.Values.Where(p => p.team == 0 && p != friend && p != me).ToList()) { p.team = 1; SendPlayer(p); } var sn = G.players.Values.First(p => p.bot && p.team == 1); sn.team = 0; me.team = 1; friend.team = 0; sn.items[(int)Item.Sniper] = 1; sn.scoped = true; Spawn(sn); SendPlayer(me); SendPlayer(friend);
            if (!friend.alive) Spawn(friend); yield return W(4); Kill(friend, null, "test"); friend.respawnAt = Time.time + 9; Debug.Log($"TEST friend {friend.id} should watch {sn.name}, holding a sniper"); for (float t = 0; t < 13; t += Time.unscaledDeltaTime) { sn.held = Item.Sniper; yield return null; } Say("friend respawned", friend.alive); }
        Debug.Log("TEST done");
    }
    System.Collections.IEnumerator TestMap(int map, string dir) { // -autolobby -testmap N dir, with two clients joining: checks geometry, team refit
        WaitForSecondsRealtime W(float t) => new WaitForSecondsRealtime(t); void Snap(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); void Say(string n, bool ok) => Debug.Log($"TEST {(ok ? "pass" : "FAIL")}  {n}");
        for (float t = 0; t < 25 && G.players.Count < 3; t += .5f) yield return W(.5f); string Teams() => string.Join(",", G.players.Values.OrderBy(p => p.id).Select(p => (p.bot ? "b" : "") + p.team)); string before = Teams();
        Net.ToServer(Msg.PickMap, map); yield return W(1); Say($"lobby teams {before} -> {Teams()}", G.players.Values.All(p => p.team < G.TeamCount)); Snap("lobby"); yield return W(.5f);
        Net.ToServer(Msg.Start, true); yield return W(1); var m = G.map; Say($"players per team {Teams()}", Enumerable.Range(0, G.TeamCount).All(t => G.players.Values.Count(p => p.team == t) == G.players.Count / G.TeamCount));
        const int mask = ~4; bool Ground(Vector3 p) => Physics.RaycastAll(p + Vector3.up * 1.6f, Vector3.down, 3, mask).Any(h => !h.collider.GetComponentInParent<SheepMob>() && !h.collider.GetComponentInParent<Avatar3D>() && Mathf.Abs(h.point.y - p.y) < .35f); bool Clear(Vector3 p) => !Physics.OverlapCapsule(p + Vector3.up * .8f, p + Vector3.up * 1.5f, .35f, mask).Any(c => c.name != "Block" && !c.GetComponentInParent<SheepMob>() && !c.GetComponentInParent<Avatar3D>()); /* bots may already be building there */
        for (int t = 0; t < m.spawn.Length; t++) Say($"team {t} spawn+gen ok", Ground(m.spawn[t]) && Clear(m.spawn[t]) && Ground(m.gen[t]) && Clear(m.gen[t])); int bad = m.nodes.Count(n => !Ground(n) || !Clear(n)); foreach (var n in m.nodes) if (!Ground(n) || !Clear(n)) Debug.Log($"TEST bad point {n} ground={Ground(n)} clear={Clear(n)} {string.Join(",", Physics.OverlapCapsule(n + Vector3.up * .8f, n + Vector3.up * 1.5f, .35f, mask).Select(c => c.transform.parent ? c.transform.parent.name : c.name))}"); Say($"{m.nodes.Count} bot points, {bad} bad", bad == 0); Say("diamonds ok", m.diamonds.All(d => Ground(d) && Clear(d)));
        int seen = 0, tries = 0; for (int a = -3; a <= 3; a++) for (int b = -3; b <= 3; b++) { tries++; if (!Physics.Linecast(m.spawn[0] + new Vector3(a, 1.6f, 0), m.bed[1] + new Vector3(b * .4f, .8f, 0), out var h, mask) || h.collider.GetComponentInParent<BedTag>()) seen++; } Say($"bed visible from enemy spawn: {seen}/{tries}", seen == 0);
        Say($"fair: diamond distances {string.Join(" ", m.spawn.Select(s => m.diamonds.Sum(d => (d - s).magnitude).ToString("0.0")))}", Mathf.Abs(m.diamonds.Sum(d => (d - m.spawn[0]).magnitude) - m.diamonds.Sum(d => (d - m.spawn[1]).magnitude)) < .5f);
        Snap("view"); yield return W(.5f); var cam = new GameObject("T").AddComponent<Camera>(); cam.depth = 50; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = m.sky; cam.farClipPlane = 600;
        cam.transform.position = new Vector3(52, 40, 52); cam.transform.LookAt(Vector3.up * 2); yield return W(.4f); Snap("over"); yield return W(.4f); cam.transform.position = new Vector3(0, 78, .1f); cam.transform.LookAt(Vector3.zero); yield return W(.4f); Snap("top"); yield return W(.4f); cam.transform.position = m.spawn[0] + new Vector3(5, 5, 9); cam.transform.LookAt(m.spawn[0] - Vector3.forward * 12); yield return W(.4f); Snap("base"); yield return W(.4f);
        string Cov() => string.Join(" ", Enumerable.Range(0, G.TeamCount).Select(t => (Bots.Cover(t) * 100).ToString("0") + "%")); cam.transform.position = m.bed[1] + new Vector3(7, 6, 9) ; cam.transform.LookAt(m.bed[1]);
        for (int i = 0; i < 4; i++) { yield return W(8); Debug.Log($"TEST t={Time.time - G.matchStart:0} bed cover {Cov()}"); } Say("bots covered every bed", Enumerable.Range(0, G.TeamCount).Where(t => G.players.Values.Any(p => p.bot && p.team == t)).All(t => Bots.Cover(t) > .9f)); Snap("cover"); yield return W(.4f);
        foreach (var kv in blockTeam.Where(kv => kv.Value == 1).Take(6).ToList()) SetBlock(kv.Key, -1); float hole = Bots.Cover(1); yield return W(14); Say($"guard repaired {hole * 100:0}% -> {Bots.Cover(1) * 100:0}%", Bots.Cover(1) > hole);
        { G.teams[1].bedHp = 100; int hits = 0; HitBed(1, 60, null); yield return W(2.4f); int a = G.teams[1].bedHp; yield return W(1.2f); int b = G.teams[1].bedHp; yield return W(3); int c = G.teams[1].bedHp; Say($"bed rests then heals: {a} -> {b} -> {c}", a == 40 && b > 40 && b < 100 && c == 100);
          var foe = G.players.Values.First(p => p.team != 1); var got = new List<int>(); // real hits through the real rule: 4 bats, pistol, smg, shotgun, rifle, sniper, frag, sheep bomb
          foreach (float d in new[] { 20f, 25, 34, 34, 8.4f, 5.95f, 37.8f, 11.55f, 38.5f, 35, 55 }) { G.teams[1].bed = true; G.teams[1].bedHp = 100; hits = 0; while (G.teams[1].bed && hits < 99) { HitBed(1, d, foe); hits++; } got.Add(hits); }
          G.teams[1].bed = true; G.teams[1].bedHp = 100; SendTeam(1); Say("hits per bed " + string.Join(",", got), got.SequenceEqual(new[] { 10, 8, 6, 6, 23, 34, 6, 17, 6, 6, 4 })); }
        var intruder = G.players[0]; Bots.Cover(1); var home = G.players.Values.Where(p => p.bot && p.team == 1).ToList(); PlayerCtl.I.Teleport(m.bed[1] + new Vector3(4, .2f, -4)); intruder.invulnUntil = 0; int hp = intruder.hp; for (float t = 0; t < 20 && intruder.hp >= hp && intruder.alive; t += .25f) { if (t % 2 == 0) Debug.Log($"TEST guards {string.Join(" ", home.Select(p => p.alive ? (p.pos - m.bed[1]).magnitude.ToString("0.0") + "m" : "dead"))}, intruder {(PlayerCtl.I.transform.position - m.bed[1]).ToString("0.0")}"); yield return W(.25f); } /* long enough for a dead guard to come back */ Say($"bed intruder gets attacked, hp {hp}->{intruder.hp}", intruder.hp < hp); Snap("defend"); yield return W(.4f); Destroy(cam.gameObject);
        foreach (var h in G.players.Values.Where(p => !p.bot).ToList()) { G.teams[h.team].bed = true; } for (int t = 0; t < G.TeamCount; t++) HitBed(t, 100, null); foreach (var h in G.players.Values.Where(p => !p.bot).ToList()) { if (!h.alive) { h.eliminated = true; continue; } Say("still going while a human is in", G.phase == Phase.Playing); Kill(h, null, "test"); } CheckWin();
        yield return W(1); Say($"only bots left ends it: phase {G.phase} winner {G.winner}, bots alive {G.players.Values.Count(p => p.bot && !p.eliminated)}", G.phase == Phase.Over); Snap("over_bots"); yield return W(1); Debug.Log("TEST done");
    }
    System.Collections.IEnumerator Shots(string dir) { for (int i = 0; i < 40; i++) { yield return new WaitForSecondsRealtime(4); ScreenCapture.CaptureScreenshot(dir + "/s" + i.ToString("00") + ".png"); Debug.Log($"SHOT {i} watching={PlayerCtl.I.watching?.name} held={PlayerCtl.I.watching?.held} scoped={PlayerCtl.I.scoped} fov={PlayerCtl.I.cam.fieldOfView:0} skins={string.Join(",", G.players.Values.Where(p => !p.bot).Select(p => p.id + ":" + p.skin))} v={Loader.Version} phase={G.phase} players={G.players.Count} alive={G.players.Values.Count(p => p.alive)} kills={G.players.Values.Sum(p => p.kills)} beds={G.teams.Count(t => t.bed)} fps={1 / Time.smoothDeltaTime:0}"); } }

    void OnApplicationQuit() { if (startedAt > 0) Loader.Healthy(); } // quitting fast is not a crash
    public void TestKill(PlayerInfo p) { p.invulnUntil = 0; Kill(p, null, "test"); }
    public static bool TestBotsOnly; public float TestPile(int id) => pileAmt[id];
    public void TestSitOut() { var me = G.Me; me.alive = false; me.eliminated = true; SendPlayer(me); }
    public bool IsBlockAt(Vector3Int c) => blocks.ContainsKey(c);
    public void ToMenu() { G.mode = Mode.Battle; BattleRules.Forget(); Bots.End(); ClearWorld(); G.startAt = 0; G.phase = Phase.Menu; G.shopOpen = false; foreach (var p in G.players.Values) if (p.avatar) Destroy(p.avatar.gameObject); G.players.Clear(); G.myId = -1; G.feed.Clear(); G.banner = ""; ResetTeams(); BuildMap(Random.Range(0, G.BATTLE_MAPS), true); }
    static void ResetTeams() { for (int i = 0; i < G.MAX_TEAMS; i++) G.teams[i] = new TeamInfo(); }
    void ClearWorld() {
        foreach (var b in blocks.Values) Destroy(b); blocks.Clear(); blockHp.Clear(); blockTeam.Clear(); foreach (var p in piles.Values) Destroy(p.gameObject); piles.Clear(); Ragdoll.Clear(); Royale.Clear(); Royale.ClearSky();
        if (RoyaleMap.Is(G.map)) RoyaleMap.Hide(); else if (G.map != null && G.map.root) { G.map.root.gameObject.SetActive(false); Destroy(G.map.root.gameObject); } G.map = null; builtMap = -1; System.Array.Clear(shownWool, 0, shownWool.Length);
    }
    void BuildMap(int idx, bool skyOnly = false) {
        ClearWorld(); G.mapIndex = idx; G.map = Maps.Build(idx, skyOnly); builtMap = idx; builtSky = skyOnly; G.map.gravity = BattleRules.Now.Gravity(G.map.gravity); Physics.gravity = new Vector3(0, G.map.gravity, 0); if (skyOnly || G.Royale) return;
        for (int t = 0; t < G.map.bed.Length; t++) { // none in the battle royale
            var face = Quaternion.LookRotation(Flat(G.map.spawn[t])); // headboard to the fence: whoever comes over sees the blanket and the pillow
            var b = Models.Bed(t, G.map.root); b.transform.SetPositionAndRotation(G.map.bed[t], face); b.AddComponent<BedTag>().team = t; beds[t] = b; Batch.Weld(b.transform); b.AddComponent<Own>();
            var s = Models.Shopkeeper(t, G.map.root); s.transform.SetPositionAndRotation(G.map.shop[t], Quaternion.LookRotation(Flat(G.map.spawn[t] - G.map.shop[t]))); s.AddComponent<ShopTag>().team = t;
        }
        Batch.Weld(G.map.root); Physics.SyncTransforms();
    }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < .01f ? Vector3.forward : v.normalized; }

    // A computer that can't keep up gets plainer pictures: first no smoothed edges, then shadows only close by, then none.
    int easy, slowFrames, slowTimes; float slowAt; public static bool AlwaysPretty;
    void Ease() {
        slowFrames++; float now = Time.unscaledTime; if (now < slowAt + 4) return; float fps = slowFrames / (now - slowAt); slowFrames = 0; slowAt = now;
        if (easy > 2 || AlwaysPretty || UI.HoldCaps || G.phase != Phase.Playing || !Application.isFocused || Time.time - G.matchStart < 12) { slowTimes = 0; return; } // the first seconds of a match don't count
        slowTimes = fps < 48 ? slowTimes + 1 : 0; if (slowTimes < 2) return; slowTimes = 0; easy++; if (easy == 1) QualitySettings.antiAliasing = 0; else if (easy == 2) { QualitySettings.shadowDistance = 35; QualitySettings.shadowCascades = 2; } else QualitySettings.shadows = ShadowQuality.Disable; Debug.Log($"Only {fps:0} fps: plainer pictures, step {easy}");
    }

    void Update() {
        Ease();
        Net.Poll(); if (G.Royale && G.phase == Phase.Lobby) RoyaleMap.Prepare();
        if (startedAt > 0 && !healthy && Time.realtimeSinceStartup > startedAt + 1) { healthy = true; Loader.Healthy(); }
        if (G.phase == Phase.Menu && Time.unscaledTime > nextUpdateCheck) { nextUpdateCheck = Time.unscaledTime + 2; if (Loader.NewerReady()) { Net.Shutdown(); Net.status = "Updating..."; Loader.Swap(); return; } }
        int make = G.Royale && G.phase == Phase.Playing ? 2 : 0; // sheep a frame, while everyone's still up in the air
        foreach (var p in G.players.Values) { if (!p.avatar && make > 0 && p.alive && p.id != G.myId) { make--; p.avatar = Avatar3D.Create(p); p.avatar.Refresh(p); } if (p.avatar) { p.avatar.SetTarget(p.pos, p.yaw, p.pitch); p.avatar.SetHeld(p.held); } }
        if (G.phase == Phase.Playing && Time.time > nextState) {
            nextState = Time.time + .033f; var c = PlayerCtl.I; var me = G.Me;
            if (me != null && me.alive) { me.pos = c.transform.position; me.yaw = c.BodyYaw; me.pitch = me.emote >= 0 ? 0 : c.pitch; me.held = c.held; me.grappling = c.grappling; me.hook = c.hook; me.scoped = c.scoped; me.crouch = c.Crouched; if (!Net.isHost) Sync.SendMine(me); }
            if (Net.isHost && Net.Friends > 0) Sync.SendAll();
        }
        if (G.Royale && G.phase == Phase.Playing) Royale.Tick();
        if (Net.isHost) { if (G.startAt > 0 && Time.time > G.startAt && G.phase == Phase.Lobby) { Debug.Log($"Countdown done at {Time.time:0.00}"); G.startAt = 0; StartMatch(); } ServerTick(); }
    }
    void LateUpdate() {
        Net.Flush();
        if ((G.phase == Phase.Lobby || G.phase == Phase.Menu || UI.Party) && PlayerCtl.I && UI.I.Yard && UI.I.Yard.gameObject.activeSelf) { UI.I.Yard.Shoot(PlayerCtl.I.cam); UI.I.Behind(PlayerCtl.I.cam); Keys.Grab(false); }
        else if (G.phase == Phase.Over && PlayerCtl.I) { // pull back from wherever you were looking
            var c = PlayerCtl.I.cam.transform; float k = Mathf.Clamp01((Time.time - G.overAt) / UI.SPLASH); k = 1 - (1 - k) * (1 - k); c.SetPositionAndRotation(endPos + (endRot * Vector3.back * 5 + Vector3.up * 3) * k, Quaternion.Slerp(endRot, Quaternion.Euler(24, endRot.eulerAngles.y, 0), k)); PlayerCtl.I.cam.fieldOfView = Mathf.Lerp(PlayerCtl.I.cam.fieldOfView, 60, Time.deltaTime * 3); Keys.Grab(false); }
        else if (G.phase != Phase.Playing && PlayerCtl.I && PlayerCtl.I.cam) { PlayerCtl.I.cam.fieldOfView = 65; float a = Time.time * .08f; var cam = PlayerCtl.I.cam.transform; cam.position = new Vector3(Mathf.Cos(a) * 62, 26, Mathf.Sin(a) * 62); cam.LookAt(Vector3.up * 2); Keys.Grab(false); }
    }

    Vector3 endPos; Quaternion endRot = Quaternion.identity;

    // ================= SERVER =================
    PlayerInfo P(int id) => G.players.TryGetValue(id, out var p) ? p : null;
    void SendPlayer(PlayerInfo p) {
        var a = new List<object> { p.id, p.name, p.skin, p.team, p.bot, p.hp, p.alive, p.eliminated, p.invulnUntil - Time.time, p.respawnAt - Time.time, p.kills, p.deaths, p.beds, p.shield, p.helmet, p.hat, p.knocked, p.gliding, p.usingItem, p.bleedAt - Time.time, p.dealt };
        foreach (var r in p.res) a.Add(r); foreach (var i in p.items) a.Add(i); Net.ToAll(Msg.Player, a.ToArray());
    }
    void SendTeam(int t) { var x = G.teams[t]; Net.ToAll(Msg.Team, t, x.playing, x.bed, x.bedHp, x.sharp, x.armor, x.forge, x.boots, x.wool); }
    /// After a map change: move anyone whose team doesn't exist on this map to the emptiest one.
    void FitTeams() { if (G.Royale) { FitRoyale(); return; } foreach (var p in G.players.Values.OrderBy(p => p.id).ToList()) if (p.team >= G.TeamCount) { p.team = -1; p.team = SmallestTeam(); SendPlayer(p); } }
    void SendRules() => Net.ToAll(Msg.Rules, BattleRules.Next.Code, BattleRules.Now.Code);
    int SmallestTeam() => Enumerable.Range(0, G.TeamCount).OrderBy(t => G.players.Values.Count(p => p.team == t && !p.bot)).First();
    public void ServerBegin(string n, Mode mode) { G.mode = mode; BuildMap(G.Royale ? G.ROYALE_MAP : 0, true); G.phase = Phase.Lobby; var p = new PlayerInfo { id = 0, name = n, skin = UI.MySkin }; G.players[0] = p; SendPlayer(p); BattleRules.Load(); SendRules(); SendPhase(); if (G.Royale) FitRoyale(); }
    void SendPhase() { var a = new List<object> { (int)G.mode, G.royaleTeams, (int)G.phase, G.mapIndex, G.winner, Time.time - G.matchStart, overUntil - Time.time }; for (int t = 0; t < G.TeamCount; t++) a.Add(placed[t]); Net.ToAll(Msg.PhaseSet, a.ToArray()); }
    /// Only from the lobby: Net makes people wait the rest of the time.
    public void ServerJoin(int id, string n) {
        if (n.Length > 16) n = n.Substring(0, 16); n = n.Replace("<", "").Replace(">", "");
        var p = new PlayerInfo { id = id, name = n, team = G.Royale ? 0 : SmallestTeam() };
        Net.ToOne(id, Msg.Welcome, id, G.mapIndex); SendRules(); // before the map: it needs to know the gravity
        G.players[id] = p; SendPhase(); foreach (var x in G.players.Values.ToList()) SendPlayer(x); for (int t = 0; t < G.TeamCount; t++) SendTeam(t); if (G.Royale) FitRoyale();
        Feed($"{n} wandered into the barn");
    }
    public void ServerLeft(int id) { var p = P(id); if (p != null) Remove(p, p.name + " ragequit"); }
    void Remove(PlayerInfo p, string why) { Feed(why); if (G.phase == Phase.Lobby) Net.ToAll(Msg.Notice, why); bool royale = G.Royale && G.phase == Phase.Playing; if (royale && p.alive) OutRoyale(p); G.players.Remove(p.id); if (p.avatar) Destroy(p.avatar.gameObject); Net.ToAll(Msg.Left, p.id); if (royale) WipeRoyale(p.team); if (G.phase == Phase.Playing) CheckWin(); else if (G.Royale && G.phase == Phase.Lobby) FitRoyale(); }
    /// Everyone back to the barnyard, from a finished match or in the middle of one.
    void ToLobby(bool nextMap) {
        Bots.End(); foreach (var b in G.players.Values.Where(p => p.bot).ToList()) { G.players.Remove(b.id); if (b.avatar) Destroy(b.avatar.gameObject); Net.ToAll(Msg.Left, b.id); }
        G.phase = Phase.Lobby; builtMap = -1; if (G.Royale) FitRoyale(); else if (nextMap) { G.mapIndex = (G.mapIndex + 1) % G.BATTLE_MAPS; FitTeams(); } SendPhase(); foreach (var p in G.players.Values.ToList()) { p.alive = false; SendPlayer(p); }
    }
    void Feed(string s) => Net.ToAll(Msg.Feed, s);
    static string Tag(PlayerInfo p) => $"<color=#{ColorUtility.ToHtmlStringRGB(G.TeamColors[p.team])}>{p.name}</color>";
    void Banner(string s, float dur = 3, int rain = 0) { int e = Mathf.Min(eventIdx, Events.Length - 1); Net.ToAll(Msg.Banner, s, dur, rain, EventAt(e) > 9999 ? "" : Events[e].name, EventAt(e) - (Time.time - G.matchStart)); }
    static float EventAt(int i) => G.Practice || BattleRules.Now.EventPace <= 0 ? 99999 : Events[i].t * BattleRules.Now.EventPace;
    /// Starting gear, and what's left after dying: one tier lost in melee and ranged, but the first upgrade of each is kept for good.
    static void Kit(PlayerInfo p) {
        int Drop(int t) => t <= 1 ? 1 : Mathf.Max(t - 1, 2); int melee = Drop(p.items[(int)Item.Bat]), gun = Drop(G.RangedLevel(p));
        for (int i = 0; i < G.Ranged.Length; i++) p.items[(int)G.Ranged[i]] = i < gun && BattleRules.Now.Guns ? 1 : 0; p.items[(int)Item.Bat] = melee; p.items[(int)Item.Grapple] = 1;
    }

    void StartMatch() {
        foreach (var b in G.players.Values.Where(p => p.bot).ToList()) { G.players.Remove(b.id); if (b.avatar) Destroy(b.avatar.gameObject); Net.ToAll(Msg.Left, b.id); }
        BattleRules.Now = G.mode != Mode.Campaign ? BattleRules.Parse(BattleRules.Next.Code) : new BattleRules(); int fill = BattleRules.Now.TeamFill;
        if (G.Royale) { FitRoyale(); fill = BattleRules.Now.Flock > 0 ? BattleRules.Now.SquadSize : 0; } ResetTeams(); BuildMap(G.mapIndex); lastHit.Clear(); System.Array.Clear(placed, 0, placed.Length); System.Array.Clear(pileAmt, 0, 32); for (int i = 0; i < 32; i++) pileSent[i] = 0; eventIdx = 0;
        int size = G.Royale ? fill : Mathf.Max(fill, Enumerable.Range(0, G.TeamCount).Max(t => G.players.Values.Count(p => p.team == t))); var names = BotNames.OrderBy(_ => Random.value).ToList(); int k = 0;
        int most = G.Royale ? Royale.TeamsFor(BattleRules.Now, G.players.Count) * size : 999, spare = G.Royale && G.TeamCount > Royale.TeamsFor(BattleRules.Now, G.players.Count) ? Enumerable.Range(0, G.TeamCount).Where(t => G.players.Values.All(p => p.team != t)).DefaultIfEmpty(-1).Last() : -1; // the one for swapping, if nobody went there
        if (G.mode != Mode.Campaign && fill > 0) for (int t = 0; t < G.TeamCount; t++) for (int n = G.players.Values.Count(p => p.team == t); n < size && G.players.Count < most && !(n == 0 && t == spare); n++) { var b = new PlayerInfo { id = botId++, bot = true, skin = Skin.Random(), team = t, name = names[k++ % names.Count] }; G.players[b.id] = b; }
        if (G.mode != Mode.Campaign && (fill == 0 || G.Royale)) for (int t = 0; t < G.TeamCount; t++) G.teams[t].playing = G.teams[t].bed = G.players.Values.Any(p => p.team == t); // no bots: empty teams aren't in it
        if (G.Royale) for (int t = 0; t < G.TeamCount; t++) G.teams[t].bed = false; // so nobody comes back
        SendRules(); G.winner = -1; G.matchStart = Time.time; G.startAt = 0; G.phase = Phase.Playing; SendPhase(); for (int t = 0; t < G.TeamCount; t++) SendTeam(t);
        foreach (var p in G.players.Values.ToList()) { p.kills = p.deaths = p.beds = 0; p.eliminated = false; p.res = new int[3]; p.items = new int[G.ITEMS]; if (G.Royale) { BattleRules.Now.RoyaleGear(p); continue; } Kit(p); if (G.mode == Mode.Battle) BattleRules.Now.StartGear(p); else p.items[(int)Item.Wool] = 12; Spawn(p); }
        if (G.Royale) { BeginRoyale(); return; }
        if (G.mode == Mode.Campaign) { Campaign.Begin(); return; } Bots.Begin(); Banner(G.Practice ? "PRACTICE. NOBODY HERE TO STOP YOU." : "PROTECT YOUR BED. BREAK THEIRS.", 4);
    }
    void Spawn(PlayerInfo p) {
        p.alive = true; p.hp = 100; p.invulnUntil = Time.time + SPAWN_INVULN; var r = Random.insideUnitCircle * 1.2f; p.pos = G.map.spawn[p.team] + new Vector3(r.x, .1f, r.y);
        p.yaw = Quaternion.LookRotation(Flat(-G.map.spawn[p.team])).eulerAngles.y; SendPlayer(p); Net.ToAll(Msg.Respawn, p.id, p.pos, p.yaw);
    }
    void Damage(PlayerInfo v, float dmg, PlayerInfo by, string how, bool head = false, Vector3? from = null) {
        if (G.phase != Phase.Playing || v == null || !v.alive || v.Invuln || float.IsNaN(dmg) || dmg <= 0) return; if (by != null && by != v && by.team == v.team) return;
        if (by != null) { dmg *= 1 + .15f * G.teams[by.team].sharp; if (by != v) lastHit[v.id] = (by.id, Time.time); }
        dmg *= 1 - .12f * G.teams[v.team].armor; if (!G.Royale) v.hp -= Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(dmg, 400))); if (from == null && by != null && by != v) from = by.pos; Net.ToAll(Msg.Hurt, v.id, dmg, from.HasValue, from ?? Vector3.zero); dirty.Add(v.id);
        if (G.Royale) HurtRoyale(v, dmg, by, how, head); else if (v.hp <= 0) Kill(v, by, how, head);
    }
    void Kill(PlayerInfo v, PlayerInfo by, string how, bool head = false) {
        if (!v.alive) return; if (G.Royale && v.knocked) by = KnockedBy(v) ?? by; if ((by == null || by == v) && lastHit.TryGetValue(v.id, out var lh) && Time.time - lh.Item2 < 8) by = P(lh.Item1) ?? by; lastHit.Remove(v.id);
        v.alive = false; v.hp = 0; v.deaths++; v.grappling = false; bool final = !G.teams[v.team].bed; v.eliminated = final; v.respawnAt = Time.time + BattleRules.Now.Respawn;
        if (by != null && by != v) { by.kills++; for (int i = 0; i < 3; i++) by.res[i] += v.res[i]; if (!G.Royale) by.hp = Mathf.Min(100, by.hp + 25); dirty.Add(by.id); Feed($"{Tag(by)} [{how}{(head ? " HEAD" : "")}] {Tag(v)}{(final && !G.Royale ? " <b>FINAL KILL</b>" : "")}"); }
        else Feed($"{Tag(v)} {(how == "void" || how == "gravity" ? "forgot how floors work" : how == "fog" ? "was taken by the Wolf Fog" : "was baad at living")}");
        v.res = new int[3]; if (G.Royale) OutRoyale(v); else Kit(v); SendPlayer(v); dirty.Remove(v.id); if (G.Royale) WipeRoyale(v.team); if (final) CheckWin();
    }
    public void TestBed(int t) => HitBed(t, 100, null);
    void HitBed(int t, float dmg, PlayerInfo by) {
        if (t < 0 || t >= G.TeamCount || !G.teams[t].bed || G.phase != Phase.Playing || (by != null && by.team == t)) return; var x = G.teams[t]; if (x.bedHp >= 100) bedOwed[t] = 0; bedOwed[t] += by == null ? dmg : Mathf.Ceil(Mathf.Min(dmg, 100)) * BED_TOUGH * BattleRules.Now.BedHurt; int whole = Mathf.FloorToInt(bedOwed[t]); bedOwed[t] -= whole; x.bedHp -= whole; bedHealAt[t] = Time.time + BED_REST; if (x.bedHp > 0) { SendTeam(t); return; }
        x.bed = false; x.bedHp = 0; SendTeam(t); if (by != null) { by.beds++; dirty.Add(by.id); for (int i = 0; i < 1; i++) by.res[(int)Res.Diamond] += 2; Feed($"{Tag(by)} DESTROYED the {G.TeamNames[t]} bed"); }
        Banner($"{G.TeamNames[t]} BED IS TOAST", 3); CheckWin();
    }
    void CheckWin() {
        if (G.phase != Phase.Playing || G.mode == Mode.Campaign) return; var left = Enumerable.Range(0, G.TeamCount).Where(t => G.players.Values.Any(p => p.team == t && !p.eliminated)).ToList();
        for (int t = 0; t < G.TeamCount; t++) if (G.teams[t].playing && placed[t] == 0 && !left.Contains(t)) placed[t] = left.Count + 1;
        bool humans = TestBotsOnly || G.players.Values.Any(p => !p.bot && !p.eliminated); if ((left.Count > 1 || G.Practice) && humans) return; // only bots left: nobody wants to watch that
        G.winner = left.Count == 1 ? left[0] : left.Count == 0 ? -1 : BOTS_WON; G.phase = Phase.Over; if (G.winner >= 0) placed[G.winner] = 1; else if (G.Royale) foreach (var p in G.players.Values) if (!p.bot && placed[p.team] == 0) placed[p.team] = Mathf.Max(1, left.Count); /* your bots fight on without you */ ready.Clear(); overUntil = Time.time + OVER_TIME; Bots.End(); SendPhase(); SendReady();
    }
    void SendReady() => Net.ToAll(Msg.Readies, ready.Count(id => G.players.ContainsKey(id)), G.players.Values.Count(p => !p.bot));
    void SetBlock(Vector3Int c, int team) { if (team < 0) blockHp.Remove(c); else blockHp[c] = 1; Net.ToAll(Msg.BlockSet, c, team); }

    public void Server(int from, Msg m, Pk k) {
        var p = P(from); if (p == null) return; bool play = G.phase == Phase.Playing;
        switch (m) {
            case Msg.PickTeam: if (G.phase == Phase.Lobby) { int t = Mathf.Clamp(k.I(), 0, G.TeamCount - 1); if (G.Royale && G.players.Values.Count(x => x != p && !x.bot && x.team == t) >= BattleRules.Next.SquadSize) break; p.team = t; SendPlayer(p); } break;
            case Msg.Skin: p.skin = Skin.Clean(k.S()); SendPlayer(p); break;
            case Msg.PickMap: if (from == 0 && G.phase == Phase.Lobby && !G.Royale) { G.mapIndex = Mathf.Clamp(k.I(), 0, G.BATTLE_MAPS - 1); FitTeams(); SendPhase(); } break;
            case Msg.SetRules: if (from == 0 && G.mode != Mode.Campaign) { BattleRules.Next = BattleRules.Parse(k.S()); BattleRules.Save(); SendRules(); if (G.Royale && G.phase == Phase.Lobby) FitRoyale(); } break; // any time, but a running match keeps the ones it started with
            case Msg.Start: if (from == 0 && G.phase == Phase.Lobby) { if (k.B()) StartMatch(); else if (G.startAt <= 0) Net.ToAll(Msg.Countdown, Barnyard.COUNT); else if (G.startAt - Time.time < Barnyard.COUNT - .7f) Net.ToAll(Msg.Countdown, 0f); } break; // again = never mind, but a double click is still a start
            case Msg.End: if (from == 0 && (play || G.phase == Phase.Over)) { bool again = k.B(); ToLobby(!again && !play); Net.ToAll(Msg.Notice, again ? "" : play ? "The host ended the match" : ""); if (again) StartMatch(); return; } break;
            case Msg.Ready: if (G.phase == Phase.Over) { if (from == 0) { ToLobby(true); return; } ready.Add(from); SendReady(); } break; // the host decides; otherwise more than half
            case Msg.Kick: { int id = k.I(); var v = P(id); if (from != 0 || id == 0 || v == null || v.bot) break; Net.Kick(id); Remove(v, v.name + " was sent to the butcher"); break; }
            case Msg.Emote: { int e = k.I(); if (e >= 0 && (Emotes.Get(e) == null || !(G.phase == Phase.Lobby || G.phase == Phase.Over || (play && p.alive)))) break; Net.ToAll(Msg.Emote, from, e); break; }
            case Msg.Teleported: p.pos = k.V(); break;
        }
        if (!play || !p.alive && m != Msg.Explode) return; if (G.Royale && m != Msg.Explode && ServerRoyale(p, m, k)) return;
        switch (m) {
            case Msg.Hit: { var v = P(k.I()); float d = k.F(); bool h = k.B(); var w = (Item)k.I(); var dir = k.V(); Pop(p); if (v != null && v.team != p.team && !v.Invuln) { Damage(v, d, p, UI.ItemNames[Mathf.Clamp((int)w, 0, UI.ItemNames.Length - 1)], h); Net.ToAll(Msg.Knock, v.id, dir.normalized * (w == Item.Bat ? G.MeleeOf(p).knock : w == Item.Shotgun ? 6 : .6f) + Vector3.up * (w == Item.Bat ? 5 : 0)); } break; }
            case Msg.HitBlock: { var c = k.C(); Pop(p); if (blockHp.TryGetValue(c, out var hp)) { hp -= 1f / G.WoolHits(p, blockTeam[c]); if (hp < .01f) SetBlock(c, -1); else blockHp[c] = hp; } break; } // melee only (hits = bat tier + the owner team's Tough Wool level); guns do nothing, explosives break it outright
            case Msg.HitBed: { int t = k.I(); Pop(p); HitBed(t, k.F(), p); break; }
            case Msg.Place: { var c = k.C(); int w = (int)Item.Wool; if (p.items[w] > 0 && !blockHp.ContainsKey(c) && blockHp.Count < 1500 && !G.map.spawn.Any(s => (G.CellCenter(c) - s - Vector3.up).magnitude < 2.2f) && (G.CellCenter(c) - p.pos).magnitude < 12 && !G.players.Values.Any(q => q.alive && q.crouch && PlayerCtl.InBody(c, q.pos, true))) { p.items[w]--; dirty.Add(from); SetBlock(c, p.team); } break; }
            case Msg.Fire: { int it = k.I(); if (it != (int)Item.Bat) Pop(p); Net.ToAll(Msg.Fire, from, it, k.V(), k.V()); break; }
            case Msg.Throw: { int it = k.I(); Pop(p); if (it >= (int)Item.Frag && it <= (int)Item.SheepBomb && p.items[it] > 0) { p.items[it]--; dirty.Add(from); Net.ToAll(Msg.Throw, from, it, k.V(), k.V()); } break; }
            case Msg.Explode: ServerExplode(p, (Item)k.I(), k.V()); break;
            case Msg.Shear: if (!shearAt.TryGetValue(from, out var sa) || Time.time > sa) { shearAt[from] = Time.time + .3f; p.items[(int)Item.Wool] += 2; dirty.Add(from); } break;
            case Msg.Fell: Kill(p, null, "void"); break;
            case Msg.Buy: ServerBuy(p, k.I()); break;
        }
    }
    void Pop(PlayerInfo p) { if (p.Invuln) { p.invulnUntil = 0; dirty.Add(p.id); } } // attacking ends spawn protection
    void ServerExplode(PlayerInfo by, Item it, Vector3 pos) {
        Net.ToAll(Msg.Explode, (int)it, pos); if (it != Item.Frag && it != Item.SheepBomb) return; bool sheep = it == Item.SheepBomb; float r = sheep ? 9 : 7, max = sheep ? 140 : 110;
        foreach (var v in G.players.Values.ToList()) {
            var d = v.pos + Vector3.up * (v.crouch ? .5f : 1) - pos; if (!v.alive || d.magnitude > r || (v.team == by.team && v != by)) continue; float f = 1 - d.magnitude / r;
            if (!v.Invuln) Net.ToAll(Msg.Knock, v.id, (d.normalized + Vector3.up * .6f) * (f * 20 + 3)); Damage(v, max * f * (v == by ? .4f : 1), by, sheep ? "Sheep Bomb" : "Frag", false, pos);
        }
        float br = sheep ? 4.5f : 3f; foreach (var c in blockHp.Keys.Where(c => (G.CellCenter(c) - pos).magnitude < br).ToList()) SetBlock(c, -1);
        for (int t = 0; t < G.map.bed.Length; t++) if ((G.map.bed[t] - pos).magnitude < 4.5f) HitBed(t, sheep ? 55 : 35, by);
    }
    void ServerBuy(PlayerInfo p, int i) {
        if (i < 0 || i >= G.Shop.Length || !G.map.shop.Any(s => (s - p.pos).magnitude < 14)) return; var e = G.Shop[i]; if (G.CanBuy(p, e) != BuyState.Ok) return;
        p.res[(int)e.cost] -= G.Price(p, e); dirty.Add(p.id);
        if (e.cat == Cat.Melee) p.items[(int)Item.Bat] = e.tier; else if (e.cat == Cat.Ranged) p.items[(int)e.item] = 1; else if (e.upgrade == null) p.items[(int)e.item] += e.count; else if (e.upgrade == "heal") p.hp = 100;
        else { var t = G.teams[p.team]; switch (e.upgrade) { case "sharp": t.sharp++; break; case "armor": t.armor++; break; case "forge": t.forge++; break; case "wool": t.wool++; break; default: t.boots++; break; } SendTeam(p.team); Feed($"{Tag(p)} upgraded team {e.label} to {G.TeamLevel(p.team, e.upgrade)}"); }
    }
    void ServerTick() {
        if (G.phase == Phase.Over && (Time.time > overUntil || ready.Count(id => G.players.ContainsKey(id)) * 2 > G.players.Values.Count(p => !p.bot))) ToLobby(true);
        if (G.phase == Phase.Playing) {
            foreach (var p in G.players.Values.ToList()) if (!p.alive && !p.eliminated && Time.time > p.respawnAt) Spawn(p);
            for (int t = 0; t < G.TeamCount; t++) { var x = G.teams[t]; if (x.bed && x.bedHp < 100 && Time.time > bedHealAt[t]) { bedHealAt[t] = Time.time + .5f; x.bedHp = Mathf.Min(100, x.bedHp + BED_HEAL); SendTeam(t); } }
            float el = Time.time - G.matchStart;
            if (G.mode == Mode.Campaign) Campaign.Tick(); else if (G.Royale) TickRoyale(); else if (el > EventAt(eventIdx)) { int e = eventIdx++; if (e == 0) Banner("DIAMOND RUSH! Double diamonds", 4); else if (e == 1) Banner("SHEEPOCALYPSE", 5, 70); else if (e == 2) { Banner("ALL BEDS EXPLODE. NO MORE RESPAWNS.", 5, 20); for (int t = 0; t < G.TeamCount; t++) HitBed(t, 999, null); for (int t = 0; t < G.TeamCount; t++) while (G.teams[t].bed && G.phase == Phase.Playing) HitBed(t, 100, null); } else Banner("WOLF HOUR: everyone is being eaten", 5, 40); }
            if (eventIdx >= 4 && Time.time > nextHunger) { nextHunger = Time.time + 2; foreach (var p in G.players.Values.ToList()) Damage(p, 5, null, "wolf"); }
            if (Time.time > nextPile && !G.Royale) {
                nextPile = Time.time + .25f;
                for (int t = 0; t < G.TeamCount; t++) { float f = (1 + .5f * G.teams[t].forge) * BattleRules.Now.Money; Pile(t * 2, .25f * 1.25f * f, 48, G.map.gen[t] + Vector3.right * .7f, 0); Pile(t * 2 + 1, .25f * .28f * f, 16, G.map.gen[t] - Vector3.right * .7f, 1); }
                for (int i = 0; i < G.map.diamonds.Count && i < 24; i++) Pile(8 + i, .25f * (eventIdx > 0 ? .1f : .05f) * BattleRules.Now.Money, 4, G.map.diamonds[i], 2);
            }
        }
        if (dirty.Count > 0) { foreach (var id in dirty.ToList()) { var p = P(id); if (p != null) SendPlayer(p); } dirty.Clear(); }
    }
    void Pile(int id, float add, int cap, Vector3 pos, int res) {
        pileAmt[id] = Mathf.Min(cap, pileAmt[id] + add); int n = (int)pileAmt[id];
        if (n > 0) foreach (var p in G.players.Values) if (p.alive && (p.pos - pos).sqrMagnitude < 5f) { p.res[res] += n; pileAmt[id] -= n; dirty.Add(p.id); Net.ToAll(Msg.DropGone, id, p.id); pileSent[id] = 0; n = 0; break; }
        if (n != pileSent[id]) { pileSent[id] = n; Net.ToAll(Msg.Drop, id, res, pos, n); }
    }

    // ================= CLIENT (also runs on the host) =================
    public void Client(Msg m, Pk k) {
        switch (m) {
            case Msg.Welcome: G.myId = k.I(); Net.ToServer(Msg.Skin, UI.MySkin); break;
            case Msg.PhaseSet: {
                G.mode = (Mode)k.I(); G.royaleTeams = k.I(); var ph = (Phase)k.I(); int mi = k.I(); G.mapIndex = mi; G.winner = k.I(); G.matchStart = Time.time - k.F(); G.overEnds = Time.time + k.F(); for (int i = 0; i < G.MAX_TEAMS; i++) G.places[i] = i < G.TeamCount ? k.I() : 0; var was = G.phase; bool fresh = ph == Phase.Playing && (was != Phase.Playing || Net.isHost);
                if (ph == Phase.Lobby && was == Phase.Playing) builtMap = -1; // ended early: clear up the half-played map
                if (mi != builtMap || (fresh && !Net.isHost) || builtSky != (ph == Phase.Lobby)) BuildMap(mi, ph == Phase.Lobby); G.phase = ph; G.shopOpen = false; G.startAt = 0; foreach (var x in G.players.Values) x.emote = -1;
                if (ph == Phase.Over) { Royale.ClearSky(); bool w = G.Me != null && G.Me.team == G.winner; Sfx.Play2D(w ? "win" : "lose"); G.overAt = Time.time; G.ready = 0; var c = PlayerCtl.I.cam.transform; endPos = c.position; endRot = c.rotation; PlayerCtl.I.SetAlive(false); c.SetPositionAndRotation(endPos, endRot); }
                if (ph == Phase.Lobby) { foreach (var p in G.players.Values) if (p.avatar) { Destroy(p.avatar.gameObject); p.avatar = null; } G.feed.Clear(); G.banner = ""; PlayerCtl.I.SetAlive(false); foreach (var x in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(x.gameObject); }
                if (ph == Phase.Playing) Net.status = ""; Debug.Log($"Phase {was} -> {ph}, map {mi}, places {string.Join(",", G.places)}, beds standing {beds.Count(b => b)}, blocks {blocks.Count}");
                break; }
            case Msg.Player: {
                int id = k.I(); if (!G.players.TryGetValue(id, out var p)) G.players[id] = p = new PlayerInfo { id = id }; bool wasAlive = p.alive || (Net.isHost && p.avatar && p.avatar.gameObject.activeSelf); int oldHp = p.hp;
                p.name = k.S(); p.skin = Skin.Clean(k.S()); p.team = k.I(); p.bot = k.B(); p.hp = k.I(); p.alive = k.B(); p.eliminated = k.B(); p.invulnUntil = Time.time + k.F(); p.respawnAt = Time.time + k.F(); p.kills = k.I(); p.deaths = k.I(); p.beds = k.I(); p.shield = k.I(); p.helmet = k.I(); p.hat = k.I(); p.knocked = k.B(); p.gliding = k.B(); p.usingItem = k.B(); p.bleedAt = Time.time + k.F(); p.dealt = k.F();
                for (int i = 0; i < 3; i++) p.res[i] = k.I(); for (int i = 0; i < G.ITEMS; i++) p.items[i] = k.I();
                if (id != G.myId && G.phase == Phase.Playing) { if (!p.avatar && !(G.Royale && Time.time - G.matchStart < 2)) p.avatar = Avatar3D.Create(p); if (p.avatar) p.avatar.Refresh(p); } // two dozen at once is a hiccup: see Update
                bool died = !p.alive && deadShown.Add(id); if (died) p.emote = -1; if (p.alive) deadShown.Remove(id);
                if (died && G.phase == Phase.Playing) { var fling = Vector3.up * 6 + Random.insideUnitSphere * 4; if (id == G.myId) PlayerCtl.I.Fall(p, fling); else if (p.avatar) p.avatar.Fall(fling); p.crouch = false; if (id == G.myId) { PlayerCtl.I.SetAlive(false); Sfx.Play2D("died"); } }
                break; }
            case Msg.Left: { int id = k.I(); if (G.players.TryGetValue(id, out var p)) { if (p.avatar) Destroy(p.avatar.gameObject); G.players.Remove(id); } break; }
            case Msg.Team: { int t = k.I(); var x = G.teams[t]; bool had = x.bed; int hp0 = x.bedHp; x.playing = k.B(); x.bed = k.B(); x.bedHp = k.I(); x.sharp = k.I(); x.armor = k.I(); x.forge = k.I(); x.boots = k.I(); x.wool = k.I();
                if (shownWool[t] != x.wool) { shownWool[t] = x.wool; foreach (var kv in blockTeam) if (kv.Value == t && blocks.TryGetValue(kv.Key, out var bo)) Models.SetBlockLevel(bo, x.wool); }
                if (x.bed && G.Me != null && t == G.Me.team && x.bedHp < lastBedHp) { G.banner = "YOUR BED IS UNDER ATTACK"; G.bannerUntil = Time.time + 1.5f; Sfx.Play2D("bedalarm"); } lastBedHp = G.Me != null && t == G.Me.team ? x.bedHp : lastBedHp;
                if (!x.playing && beds[t]) { Destroy(beds[t]); beds[t] = null; } // this team isn't in it
                if (!x.bed && beds[t]) { Fx.Puff(beds[t].transform.position + Vector3.up, G.TeamColors[t], 40); Sfx.Play2D("bedbreak", G.Me != null && t == G.Me.team ? 1 : .6f); Destroy(beds[t]); beds[t] = null; } break; }
            case Msg.BlockSet: { var c = k.C(); int t = k.I(); if (blocks.TryGetValue(c, out var o)) { Fx.Puff(G.CellCenter(c), Color.white, 6); Destroy(o); blocks.Remove(c); blockTeam.Remove(c); }
                if (t >= 0 && G.map != null) { o = Models.Block(t, G.map.root); Models.SetBlockLevel(o, G.teams[t].wool); o.transform.position = G.CellCenter(c); o.AddComponent<BlockTag>().cell = c; blocks[c] = o; blockTeam[c] = t; PlayerCtl.I.Duck(c); Sfx.Play("place", G.CellCenter(c)); } break; }
            case Msg.Countdown: { float s = k.F(); Debug.Log($"Countdown {s} at {Time.time:0.00}"); G.startAt = s > 0 ? Time.time + s : 0; Sfx.Play2D(s > 0 ? "ready" : "cancel"); break; }
            case Msg.Emote: { int id = k.I(), e = k.I(); if (id != G.myId && G.players.TryGetValue(id, out var p)) { p.emote = e; p.emoteAt = Time.time; } break; }
            case Msg.Kicked: { string why = k.S(); Net.Leave(); Net.status = why; Debug.Log("Kicked: " + why); break; }
            case Msg.Rules: BattleRules.Next = BattleRules.Parse(k.S()); BattleRules.Now = BattleRules.Parse(k.S()); Debug.Log($"Rules next [{BattleRules.Next.Code}] now [{BattleRules.Now.Code}]"); break;
            case Msg.Readies: G.ready = k.I(); G.readyOf = k.I(); break;
            case Msg.Notice: Net.status = k.S(); break;
            case Msg.Feed: G.feed.Add(k.S()); if (G.feed.Count > 30) G.feed.RemoveAt(0); break;
            case Msg.Knock: { int id = k.I(); if (id == G.myId) PlayerCtl.I.Knock(k.V()); break; }
            case Msg.Respawn: { int id = k.I(); var pos = k.V(); float yaw = k.F(); if (G.players.TryGetValue(id, out var p)) { p.pos = pos; p.crouch = false; p.net.Clear(); } if (id == G.myId) { PlayerCtl.I.Teleport(pos); PlayerCtl.I.SetAlive(true); PlayerCtl.I.yaw = yaw; PlayerCtl.I.pitch = 0; PlayerCtl.I.ResetAmmo(); } else if (p != null && p.avatar) p.avatar.transform.position = pos; break; }
            case Msg.Drop: { int id = k.I(); var r = (Res)k.I(); var pos = k.V(); int n = k.I(); if (G.map == null) break; if (!piles.TryGetValue(id, out var o)) { piles[id] = o = new GameObject("pile").AddComponent<Pile>(); o.transform.position = pos; } o.Set(r, n);
                int want = Mathf.Min(n, 9); while (o.transform.childCount < want) { int j = o.transform.childCount; var g = Models.ResPickup(r, o.transform); g.transform.localPosition = Models.PileSpot(j); } break; }
            case Msg.DropGone: { int id = k.I(), who = k.I(); if (piles.TryGetValue(id, out var o)) { if (who == G.myId) Sfx.Play2D("pickup"); Destroy(o.gameObject); piles.Remove(id); } break; }
            case Msg.Hurt: { int v = k.I(); float d = k.F(); bool dir = k.B(); var src = k.V(); if (v == G.myId) { Sfx.Play2D("hurt"); if (dir) UI.HurtFrom(src, d); } break; }
            case Msg.Fire: { int id = k.I(); var it = (Item)k.I(); var a = k.V(); var b = k.V(); if (id != G.myId) Fx.Shot(it, PlayerCtl.I.watching?.id != id && G.players.TryGetValue(id, out var p) && p.avatar ? p.avatar.Shot(it, a) : PlayerCtl.I.WatchedShot(id, it, a), b); break; }
            case Msg.Throw: { int id = k.I(); var it = (Item)k.I(); PlayerCtl.I.WatchedShot(id, it, default); Projectile.Spawn(it, k.V(), k.V(), id); break; }
            case Msg.Explode: { var it = (Item)k.I(); var pos = k.V(); if (it == Item.Smoke) Fx.SmokeCloud(pos); else Fx.Explosion(it, pos); break; }
            case Msg.LootAdd: case Msg.LootGone: case Msg.Chest: case Msg.Zone: case Msg.Crate: case Msg.Bonk: ClientRoyale(m, k); break;
            case Msg.Banner: { G.banner = k.S(); G.bannerUntil = Time.time + k.F(); int rain = k.I(); G.nextEvent = k.S(); G.nextEventAt = Time.time + k.F(); if (rain > 0) { SheepMob.Rain(rain); Sfx.Play2D("herd"); } break; }
        }
    }
    readonly HashSet<int> deadShown = new HashSet<int>(); int lastBedHp = 100;
}
