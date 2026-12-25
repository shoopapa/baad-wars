// The match settings screen, its summary in the lobby, and their tests. What the settings are and do is in MatchRules.cs.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public partial class UI {
    static bool ShowScores; // tests: as if Tab were held
    static void SetRules(BattleRules r) { Net.ToServer(Msg.SetRules, r.Code); Sfx.Play2D("click", .5f); }
    /// Bots off, and everyone on one team (or alone).
    static bool WillBePractice => BattleRules.Next.TeamFill == 0 && G.players.Values.Where(p => !p.bot).Select(p => p.team).Distinct().Count() < 2;

    /// In the lobby, above the start button. Everyone sees it change as the host picks.
    void RulesStrip(float cx, float side) {
        float w = Mathf.Min(530, W - 2 * (side + 16) - 24); var r = new Rect(cx - w / 2, 568, w, 64); Box(r, Panel); var n = BattleRules.Next;
        Txt(new Rect(r.x + 14, r.y + 6, w - 130, 22), "MATCH SETTINGS:  " + n.PresetName, 16, Color.yellow, TextAnchor.MiddleLeft);
        Txt(new Rect(r.x + 14, r.y + 27, w - 130, 32), WillBePractice ? "No bots and only one team: this will be practice" : n.Summary, 13, WillBePractice ? Color.yellow : Color.white, TextAnchor.MiddleLeft);
        if (Btn(new Rect(r.xMax - 106, r.y + 11, 94, 42), Net.isHost ? "CHANGE" : "LOOK", Net.isHost ? Orange : Lilac, 17)) OpenPause("rules");
    }

    void RulesPage() { // fixed layout, scaled down as a whole on narrow windows
        const float PW = 920, PH = 684, ROW = 51; Tilt(new Vector2(W / 2, H / 2), 0, Mathf.Min(1, (W - 24) / PW)); var r = Sheet("MATCH SETTINGS", PW, PH); var n = BattleRules.Next; bool host = Net.isHost; float x = r.x + 24, w = PW - 48;
        string name = n.PresetName; float pw = (w - 30) / 4;
        for (int i = 0; i < BattleRules.Presets.Length; i++) {
            var p = BattleRules.Presets[i]; var b = new Rect(x + i * (pw + 10), r.y + 60, pw, 54); bool on = p.name == name; if (on) Fill(new Rect(b.x - 3, b.y - 3, b.width + 6, b.height + 6), Color.yellow);
            string label = i == 0 && !on && host ? "BACK TO NORMAL" : p.name; if (on) Box(b, i == 0 ? Go : Lilac); else if (Btn(b, "", i == 0 ? Go : Lilac, 17, host)) SetRules(BattleRules.Parse(p.code));
            Txt(new Rect(b.x, b.y + 6, pw, 24), label, 18, Color.white); Txt(new Rect(b.x, b.y + 30, pw, 18), p.blurb, 12, Cream);
        }
        for (int i = 0; i < BattleRules.Opts.Length; i++) {
            var o = BattleRules.Opts[i]; var k = (Rule)i; int at = n[k]; float y = r.y + 126 + i * ROW; bool idle = k == Rule.Skill && n.TeamFill == 0; if (i % 2 == 0) Fill(new Rect(r.x + 12, y, PW - 24, ROW), new Color(1, 1, 1, .05f));
            Txt(new Rect(x, y + 5, 330, 24), o.name, 18, n.IsNormal(k) ? Color.white : Color.yellow, TextAnchor.MiddleLeft); Txt(new Rect(x, y + 28, 372, 18), idle ? "There are no bots" : o.picks[at].hint, 12, Cream, TextAnchor.MiddleLeft);
            float sx = x + 382, sw = (r.xMax - 24 - sx) / o.picks.Length;
            for (int j = 0; j < o.picks.Length; j++) {
                var b = new Rect(sx + j * sw + 2, y + 8, sw - 4, ROW - 16); bool on = j == at, hot = host && !on && GUI.enabled && b.Contains(Event.current.mousePosition);
                Box(b, on ? idle ? Grey : Pink : hot ? new Color(.45f, .42f, .6f) : new Color(.3f, .28f, .42f), 3); Txt(b, o.picks[j].label, o.picks.Length > 4 ? 13 : 14, on ? Color.white : new Color(.85f, .84f, .92f, host ? 1 : .6f));
                if (host && GUI.Button(b, GUIContent.none, GUIStyle.none) && !on) SetRules(n.With(k, j));
            }
        }
        bool match = G.phase == Phase.Playing || G.phase == Phase.Over; float fy = r.y + 126 + 9 * ROW + 12;
        Txt(new Rect(x, fy, w - 230, 46), !host ? "Only the host can change these" : match ? "This match stays as it is. Changes start with the next one, or when you restart" : "Everyone in the lobby sees these. Yellow means not normal. Your picks are kept for next time", 14, Cream, TextAnchor.MiddleLeft);
        if (Btn(new Rect(r.xMax - 24 - 210, fy, 210, 46), back == "" ? "DONE" : "BACK", Go, 21)) GoBack(); GUI.matrix = baseM;
    }

    // ================= TESTS =================
    /// -autolobby -testsettings dir, with one joiner running -testsettingsjoin and another started when the log says "waiting for late joiner".
    public System.Collections.IEnumerator TestSettings(string dir) {
        WaitForSecondsRealtime S(float t) => new WaitForSecondsRealtime(t); void Pic(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); void Say(string n, bool ok) => Debug.Log($"TEST {(ok ? "pass" : "FAIL")}  {n}");
        int errs = errors; string users = PlayerPrefs.GetString("battle_rules", "(none)"); PlayerPrefs.DeleteKey(BattleRules.Key); Say("tests keep their own copy", BattleRules.Key != "battle_rules"); void Set(string code) => Net.ToServer(Msg.SetRules, code);
        IEnumerable<PlayerInfo> In(int t) => G.players.Values.Where(p => p.team == t); int Beds() => FindObjectsByType<BedTag>(FindObjectsSortMode.None).Select(b => b.team).Distinct().Count(); string Code() => BattleRules.Next.Code;
        void Wipeout(int team) { Game.I.TestBed(team); foreach (var p in In(team).ToList()) if (G.phase == Phase.Playing && !p.eliminated) Game.I.TestKill(p); }
        System.Collections.IEnumerator Go(string code, int map = -1, float wait = .8f) { Set(code); if (map >= 0) { if (G.phase == Phase.Over) Net.ToServer(Msg.Ready); else if (G.phase == Phase.Playing) Net.ToServer(Msg.End, false); yield return S(.3f); Net.ToServer(Msg.PickMap, map); Net.ToServer(Msg.Start, true); } else if (G.phase == Phase.Lobby) Net.ToServer(Msg.Start, true); else Net.ToServer(Msg.End, true); yield return S(wait); }
        Set(""); { float w = 0; while (Friends < 1 && w < 40) { w += Time.unscaledDeltaTime; yield return null; } } yield return S(4); Say("a friend joined, on another team", Friends == 1 && G.players[1].team != G.Me.team);

        // ---- normal is what the game always was
        var d = new BattleRules(); Say("defaults: 2 a team, 5 s respawn, usual beds, money, events, guns, gravity", Code() == "" && d.TeamFill == 2 && d.Respawn == 5 && d.BedHurt == 1 && d.Money == 1 && d.EventPace == 1 && d.Guns && d.Gravity(-22) == -22 && d.Gravity(-11) == -11 && d[Rule.Skill] == 1 && d[Rule.Gear] == 0);
        Pic("1_lobby_normal"); yield return S(.3f); OpenPause("rules"); yield return S(.4f); Pic("2_settings_normal"); yield return S(.3f); Set(BattleRules.Presets[2].code); yield return S(.4f); Pic("3_settings_chaos"); yield return S(.3f); Set("skill=0,respawn=0,gravity=1"); yield return S(.4f); Pic("4_settings_custom"); Say("custom is called custom", BattleRules.Next.PresetName == "CUSTOM"); yield return S(.3f); GoBack(); yield return S(.3f); Pic("5_lobby_custom"); Say("done closes it", !Paused); yield return S(.3f);
        foreach (var p in BattleRules.Presets) { Set(p.code); yield return S(.15f); Say($"preset {p.name}: {BattleRules.Next.Summary}", BattleRules.Next.PresetName == p.name && Code() == p.code); }
        Set(BattleRules.Presets[2].code); yield return S(.4f); Pic("6_lobby_chaos"); yield return S(.3f);
        Set("bots=99,skill=-1,bed=x,what=1,,=,money"); yield return S(.2f); Say("nonsense becomes normal", Code() == "");
        for (int i = 0; i < BattleRules.Opts.Length; i++) for (int j = 0; j < BattleRules.Opts[i].picks.Length; j++) { var x = new BattleRules().With((Rule)i, j); if (BattleRules.Parse(x.Code)[(Rule)i] != j || x.Summary.Length < 5) Say($"{BattleRules.Opts[i].name} {j} survives the trip", false); }

        // ---- only the host
        Set("bed=2"); yield return S(.3f); Net.ServerFrom(1, Msg.SetRules, "money=3"); yield return S(.3f); Say("a friend can't change them", Code() == "bed=2");
        Set("bed=2,respawn=2"); Debug.Log("TEST now the joiner tries for real"); yield return S(3); Say("nor over the network", Code() == "respawn=2,bed=2"); Set("");

        // ---- each one works
        yield return Go("", 0, 1.5f); var me = G.Me; string Gear(PlayerInfo p) => string.Join(",", p.items) + "|" + string.Join(",", p.res); const string plain = "1,1,0,0,0,0,12,0,0,0,0,1|0,0,0"; Bots.End();
        Say("normal: 2 a team, 4 teams, 4 beds", Enumerable.Range(0, 4).All(t => In(t).Count() == 2) && Beds() == 4 && G.TeamsIn == 4 && !G.Practice); Say($"normal gear {Gear(me)}", Gear(me) == plain && Gear(G.players[1]) == plain); Say($"normal gravity {Physics.gravity.y}, next event {G.nextEvent} at {G.nextEventAt - G.matchStart:0}", Physics.gravity.y == -22 && G.nextEvent == "Diamond Rush" && Mathf.Abs(G.nextEventAt - G.matchStart - 120) < .2f);
        for (int m = 0; m < 4; m++) { // money: nobody near the last team's generator for 4 seconds
            yield return Go(m == 1 ? "" : "money=" + m, -1, .5f); Bots.End(); foreach (var p in In(3)) p.pos += Vector3.up * 60; float a = Game.I.TestPile(6), b = Game.I.TestPile(7), g0 = Game.I.TestPile(8), t0 = Time.time; yield return S(4); float dt = Time.time - t0, want = new[] { .5f, 1, 2, 5 }[m], ir = (Game.I.TestPile(6) - a) / dt / 1.25f, go = (Game.I.TestPile(7) - b) / dt / .28f, di = (Game.I.TestPile(8) - g0) / dt / .05f; bool Near(float v) => Mathf.Abs(v / want - 1) < .15f; Say($"money {m}: iron x{ir:0.00} gold x{go:0.00} diamonds x{di:0.00}, want x{want}", Near(ir) && Near(go) && Near(di));
        }
        for (int m = 0; m < 3; m++) {
            yield return Go(m == 1 ? "" : "respawn=" + m, -1, 1); Bots.End(); me = G.Me; Game.I.TestKill(me); float t0 = Time.time, want = new[] { 2f, 5, 10 }[m]; Say($"respawn {m}: {me.respawnAt - t0:0.00}", Mathf.Abs(me.respawnAt - t0 - want) < .01f); while (!me.alive && Time.time < t0 + 14) yield return null; Say($"back after {Time.time - t0:0.0} s", Mathf.Abs(Time.time - t0 - want) < .3f);
            yield return Go(m == 1 ? "" : "bed=" + m, -1, .6f); Bots.End(); int hits = 0; while (G.teams[1].bed && hits < 60) { Net.ServerFrom(0, Msg.HitBed, 1, 20f); hits++; yield return null; yield return null; } Say($"bed {m}: {hits} hits with the first bat", hits == new[] { 5, 10, 20 }[m]);
        }
        var gears = new[] { plain, "1,1,0,0,0,0,12,0,0,0,0,1|40,10,0", "2,1,1,0,0,0,32,2,0,0,0,1|0,0,0", "4,1,1,1,1,1,64,3,3,3,3,1|0,0,0" };
        for (int m = 0; m < 4; m++) { yield return Go(m == 0 ? "" : "gear=" + m, -1, .3f); Bots.End(); Say($"gear {m}: {Gear(G.Me)}", G.players.Values.All(p => Gear(p) == gears[m] || p.res.Sum() > 50 || p.bot)); }
        yield return S(.5f); Pic("7_everything"); yield return S(.2f); Game.I.TestKill(G.Me); Say($"dying still costs a tier: {Gear(G.Me)}", G.MeleeLevel(G.Me) == 3 && G.RangedLevel(G.Me) == 4);
        // events: move the clock instead of waiting
        yield return Go("", -1, .5f); Bots.End(); G.matchStart -= 61; yield return S(.4f); Say("normal events: nothing at 1:01", G.nextEvent == "Diamond Rush"); G.matchStart -= 60; yield return S(.4f); Say("rush at 2:01", G.nextEvent == "SHEEPOCALYPSE"); G.matchStart -= 180; yield return S(.6f); Say("beds still up at 5:01", G.teams.All(t => t.bed)); G.matchStart -= 120; yield return S(.6f); Say("beds gone at 7:01", G.teams.All(t => !t.bed));
        yield return Go("events=1", -1, .5f); Bots.End(); Say($"fast events: first at {G.nextEventAt - G.matchStart:0}", Mathf.Abs(G.nextEventAt - G.matchStart - 60) < .2f); G.matchStart -= 61; yield return S(.4f); Say("rush at 1:01", G.nextEvent == "SHEEPOCALYPSE"); G.matchStart -= 60; yield return S(.6f); Say("beds still up at 2:02", G.teams.All(t => t.bed)); G.matchStart -= 89; yield return S(.6f); Say("beds gone at 3:31", G.teams.All(t => !t.bed));
        yield return Go("events=2", -1, .5f); Bots.End(); Say("no events: nothing announced", G.nextEvent == ""); G.matchStart -= 900; yield return S(2.5f); Say("beds up and no wolves after 15 minutes", G.teams.All(t => t.bed) && G.players.Values.All(p => !p.alive || p.hp == 100) && G.phase == Phase.Playing);
        // no guns
        yield return Go("guns=1,gear=3", -1, 1); me = G.Me; me.res = new[] { 300, 100, 60 }; Say($"no guns: {Gear(me)}, holding {PlayerCtl.I.held}", G.players.Values.All(p => G.Ranged.All(g => p.items[(int)g] == 0)) && PlayerCtl.I.held == Item.Bat && G.MeleeLevel(me) == 4); PlayerCtl.I.Teleport(G.map.shop[me.team] + (G.map.spawn[me.team] - G.map.shop[me.team]).normalized * 2.5f); yield return S(.5f); Net.ToServer(Msg.Buy, 3); yield return S(.3f); Say("and none for sale", me.items[(int)Item.Smg] == 0 && me.res[0] == 300); G.shopOpen = true; yield return S(.6f); Pic("8_no_guns_shop"); yield return S(.3f); G.shopOpen = false;
        Time.timeScale = 5; { float t0 = Time.time; while (Time.time < t0 + 70 && G.phase == Phase.Playing) { if (G.players.Values.Any(p => p.bot && G.Gun(p.held) != null)) { Say("a bot found a gun", false); break; } yield return null; } } Time.timeScale = 1; Say($"bots fight with bats: {G.players.Values.Sum(p => p.deaths)} deaths after a minute, everyone unarmed", G.players.Values.All(p => G.Ranged.All(g => p.items[(int)g] == 0)));
        for (int m = 0; m < G.MapNames.Length; m++) { yield return Go("gravity=1", m, 1); float want = m == 2 ? -7 : -11; Say($"low gravity on {G.MapNames[m]}: {Physics.gravity.y}", Physics.gravity.y == want && G.map.gravity == want); } Set(""); Net.ToServer(Msg.End, true); yield return S(.8f); Say("restart brings normal gravity back", Physics.gravity.y == -22 && BattleRules.Now.Code == "");

        // ---- not halfway, but from a restart
        Set("bots=4,bed=0"); yield return S(.5f); Say("a running match keeps its settings", BattleRules.Now.Code == "" && Code() == "bots=4,bed=0" && In(0).Count() == 2); OpenPause(); yield return S(.4f); Pic("9_esc_menu"); yield return S(.3f); Page("rules"); yield return S(.4f); Pic("10_settings_in_match"); yield return S(.3f); GoBack(); Say("back to the menu", page == "main"); ClosePause(); Net.ToServer(Msg.End, true); yield return S(1); Say("restart picks them up", BattleRules.Now.Code == "bots=4,bed=0" && In(0).Count() == 4); ShowScores = true; yield return S(.4f); Pic("11_scores"); yield return S(.3f); ShowScores = false;

        // ---- every number of bots, on both kinds of map: starts, keeps going, ends with a winner
        foreach (int map in new[] { 0, 3 }) for (int f = 0; f <= 4; f++) {
            yield return Go(f == 2 ? "" : "bots=" + f, map, 2.5f); int teams = f == 0 ? 2 : G.MapTeams[map]; string got = string.Join(",", Enumerable.Range(0, G.TeamCount).Select(t => In(t).Count())); Say($"{G.MapNames[map]}, bots {f}: {got}, beds {Beds()}", G.phase == Phase.Playing && G.TeamsIn == teams && Beds() == teams && Enumerable.Range(0, G.TeamCount).All(t => In(t).Count() == (f > 0 ? f : t < 2 ? 1 : 0)) && !G.Practice);
            if (f == 0) { Pic("12_no_bots_map" + map); yield return S(.3f); } for (int t = G.TeamCount - 1; t > 0; t--) { Say("not over yet", G.phase == Phase.Playing); Wipeout(t); } yield return S(.5f); Say($"we win, places {string.Join(",", G.places)}", G.phase == Phase.Over && G.winner == 0 && G.places[0] == 1 && G.places[1] == 2 && G.places.Max() == teams); if (f == 0) { yield return S(4.5f); Pic("13_end_no_bots_map" + map); yield return S(.3f); }
        }
        yield return Go("bots=0", 0, 1.5f); Wipeout(0); yield return S(.5f); Say($"no bots, we lose: winner {G.winner}, places {string.Join(",", G.places)}", G.phase == Phase.Over && G.winner == 1 && G.places.SequenceEqual(new[] { 2, 1, 0, 0 }));

        // ---- both on one team: bots even it out, or it's practice
        Net.ToServer(Msg.Ready); yield return S(.4f); Net.ServerFrom(1, Msg.PickTeam, 0); yield return S(.3f); yield return Go("bots=1", 0, 1); Say("two people on a team: everyone gets two", Enumerable.Range(0, 4).All(t => In(t).Count() == 2));
        Net.ToServer(Msg.End, false); Set("bots=0"); yield return S(1.2f); Say("the lobby says it'll be practice", WillBePractice); Pic("14_lobby_practice"); yield return S(.3f); yield return Go("bots=0", 0, 2); Say("practice starts and stays", G.phase == Phase.Playing && G.Practice && Beds() == 1 && G.nextEvent == ""); Pic("15_practice"); yield return S(.3f);
        G.matchStart -= 900; Game.I.TestKill(G.Me); yield return S(6); Say("no explosions, and you come back", G.Practice && G.teams[0].bed && G.Me.alive && G.phase == Phase.Playing); Net.ToServer(Msg.End, false); yield return S(.5f); Say("the host can end it", G.phase == Phase.Lobby); Net.ServerFrom(1, Msg.PickTeam, 2); yield return S(.3f);

        // ---- somebody arrives in the middle
        yield return Go("bots=0,gear=2,gravity=1,money=2", 0, 2); Say("red against green only", G.phase == Phase.Playing && G.TeamsIn == 2 && G.teams[2].playing && !G.teams[1].playing); Debug.Log("TEST waiting for late joiner"); { float w = 0; while (Friends < 2 && w < 60) { w += Time.unscaledDeltaTime; yield return null; } } yield return S(2); var late = G.players.Values.OrderBy(p => p.id).Last(); Say($"late joiner on team {late.team} with {Gear(late)}", Friends == 2 && G.teams[late.team].playing && late.alive && !late.eliminated && Gear(late).StartsWith("2,1,1,0,0,0,32,2") && G.TeamsIn == 2); yield return S(2);
        foreach (var p in In(2).ToList()) Net.Kick(p.id); yield return S(2.5f); Say($"rivals leave: winner {G.winner}, phase {G.phase}", G.phase == Phase.Over && G.winner == 0); Net.ToServer(Msg.Ready); yield return S(.5f); foreach (var p in G.players.Values.Where(p => p.id != 0).ToList()) Net.ToServer(Msg.Kick, p.id); yield return S(1.5f);
        Say("alone now", Friends == 0 && G.phase == Phase.Lobby); yield return Go("bots=0", 3, 2); Say("alone without bots: practice", G.Practice && G.phase == Phase.Playing); yield return Go("bots=1", 3, 2); Say("alone with teams of 1: one against one", !G.Practice && G.players.Count == 2 && G.phase == Phase.Playing); Wipeout(1); yield return S(.4f); Say("and it can be won", G.phase == Phase.Over && G.winner == 0);

        // ---- remembered
        Net.ToServer(Msg.Ready); yield return S(.3f); Set("skill=2,money=2"); yield return S(.3f); Net.Leave(); yield return S(.4f); Say("leaving clears them", Code() == "" && BattleRules.Now.Code == ""); Net.Host("Host"); yield return S(.5f); Say("hosting again brings them back: " + Code(), Code() == "skill=2,money=2" && G.phase == Phase.Lobby);
        OpenPause("rules"); yield return S(.2f); Set(BattleRules.Presets[0].code); yield return S(.3f); Say("back to normal", BattleRules.Next.PresetName == "NORMAL" && PlayerPrefs.GetString(BattleRules.Key, "x") == ""); ClosePause(); Set(BattleRules.Presets[2].code); yield return S(.3f); Net.Leave(); yield return S(.3f);
        // ---- campaign has nothing to do with them
        var lv = new TestLevel { name = "Pretend", map = 1 }; Campaign.Levels.Add(lv); Campaign.Play(0, "Host"); yield return S(2); Say($"campaign plays by normal rules: {Gear(G.Me)}", G.mode == Mode.Campaign && G.phase == Phase.Playing && BattleRules.Now.Code == "" && Physics.gravity.y == -22 && Gear(G.Me) == plain && G.players.Count == 1 && lv.ticks > 5 && !G.Practice); Campaign.Levels.Clear(); Net.Leave();
        PlayerPrefs.DeleteKey(BattleRules.Key); PlayerPrefs.Save(); Say("the player's own settings weren't touched", PlayerPrefs.GetString("battle_rules", "(none)") == users); Say($"no errors ({errors - errs})", errors == errs); Debug.Log("TEST settings done");
    }
    /// The other side of -testsettings: says what a joiner sees whenever it changes, and tries to change the settings.
    public System.Collections.IEnumerator TestSettingsJoin(string dir) {
        string was = ""; bool tried = false, pic = false; float next = 0;
        while (true) {
            if (!tried && G.phase == Phase.Lobby && BattleRules.Next.Code == "respawn=2,bed=2") { tried = true; OpenPause("rules"); yield return new WaitForSecondsRealtime(.5f); ScreenCapture.CaptureScreenshot(dir + "/join_settings.png"); yield return new WaitForSecondsRealtime(.4f); ClosePause(); Net.ToServer(Msg.SetRules, "money=3"); yield return new WaitForSecondsRealtime(.4f); ScreenCapture.CaptureScreenshot(dir + "/join_lobby.png"); }
            if (!pic && G.Practice) { pic = true; yield return new WaitForSecondsRealtime(1); ScreenCapture.CaptureScreenshot(dir + "/join_practice.png"); }
            if (Time.unscaledTime > next) { next = Time.unscaledTime + .3f; string s = $"{G.phase} map {G.mapIndex} next [{BattleRules.Next.Code}] now [{BattleRules.Now.Code}] gravity {Physics.gravity.y} teams {G.TeamsIn} beds {FindObjectsByType<BedTag>(FindObjectsSortMode.None).Select(b => b.team).Distinct().Count()} players {G.players.Count} practice {G.Practice}"; if (s != was) Debug.Log("TEST sees " + s); was = s; }
            yield return null;
        }
    }
    /// -autolobby -testskill N: bots of one skill against bots of the next one up, N matches each, as fast as the computer can.
    public System.Collections.IEnumerator TestSkill(int n) {
        void Say(string s, bool ok) => Debug.Log($"TEST {(ok ? "pass" : "FAIL")}  {s}"); string[] names = BattleRules.Opts[(int)Rule.Skill].picks.Select(p => p.label).ToArray();
        yield return new WaitForSecondsRealtime(1); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureDeltaTime = 1 / 30f; Game.TestBotsOnly = true; int errs = errors;
        foreach (int map in new[] { 3, 0 }) for (int hi = n > 0 ? 1 : 4; hi < 4; hi++) {
            int[] wins = new int[2], kills = new int[2], beds = new int[2]; int draws = 0; float time = 0;
            for (int i = 0; i < n; i++) {
                Net.ToServer(Msg.PickMap, map); Net.ToServer(Msg.SetRules, "bots=3"); int odd = i % 2; Bots.TestSkill = Enumerable.Range(0, 4).Select(t => t % 2 == odd ? hi : hi - 1).ToArray(); Net.ToServer(Msg.Start, true); while (G.phase != Phase.Playing) yield return null;
                Game.I.TestSitOut(); for (int t = 1; t < G.TeamCount; t++) Game.I.ServerLeft(G.players.Values.First(p => p.bot && p.team == t).id); // us aside, two bots a team
                while (G.phase == Phase.Playing && Time.time - G.matchStart < 900) yield return null; time += Time.time - G.matchStart; if (G.winner >= 0) wins[G.winner % 2 == odd ? 1 : 0]++; else draws++;
                foreach (var p in G.players.Values.Where(p => p.bot)) { int k = p.team % 2 == odd ? 1 : 0; kills[k] += p.kills; beds[k] += p.beds; } Net.ToServer(G.phase == Phase.Over ? Msg.Ready : Msg.End, false); while (G.phase != Phase.Lobby) yield return null;
            }
            Say($"{names[hi]} against {names[hi - 1]} on {G.MapNames[map]}: won {wins[1]} to {wins[0]} ({draws} undecided), kills {kills[1]} to {kills[0]}, beds {beds[1]} to {beds[0]}, {time / n:0} s a match", wins[1] > wins[0] && kills[1] > kills[0]);
        }
        // and whole matches with odd settings, played to the end by normal bots
        Bots.TestSkill = null; foreach (int map in new[] { 3, 0 }) foreach (string code in new[] { "bots=2", "bots=1", "bots=4", "bots=1,guns=1", "guns=1", "bots=3,respawn=0,money=3,gear=3,events=1,gravity=1", "skill=0,bed=2,money=2,gear=1", "skill=2,respawn=2,bed=0,money=0", "skill=3", "events=2" }) {
            Net.ToServer(Msg.PickMap, map); Net.ToServer(Msg.SetRules, code); Net.ToServer(Msg.Start, true); while (G.phase != Phase.Playing) yield return null; Game.I.TestSitOut();
            while (G.phase == Phase.Playing && Time.time - G.matchStart < 1500) yield return null; Say($"[{code}] on {G.MapNames[map]} ends after {Time.time - G.matchStart:0} s, winner {G.winner}, kills {G.players.Values.Sum(p => p.kills)}, beds broken by sheep {G.players.Values.Sum(p => p.beds)}, places {string.Join(",", G.places)}", G.phase == Phase.Over || code == "events=2");
            Net.ToServer(G.phase == Phase.Over ? Msg.Ready : Msg.End, false); while (G.phase != Phase.Lobby) yield return null;
        }
        Bots.TestSkill = null; Game.TestBotsOnly = false; Time.captureDeltaTime = 0; Say("no errors", errors == errs); Debug.Log("TEST skill done"); Application.Quit();
    }
}
