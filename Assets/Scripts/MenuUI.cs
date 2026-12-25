// The Esc menu: settings, controls, leaving, and the host's buttons. The match keeps running behind it.
using System.Linq;
using UnityEngine;

public partial class UI {
    static readonly Color Lilac = new Color(.6f, .4f, .9f), Orange = new Color(.95f, .6f, .2f);
    public static bool Paused; string page = "main", back = "", slide; bool leaving;
    (string title, string detail, string yes, System.Action go) ask;
    static float vol = .8f;

    static void LoadSettings() { Sfx.Begin(); PlayerCtl.sens = PlayerPrefs.GetFloat("sens", 2); PlayerCtl.FOV = PlayerPrefs.GetFloat("fov", 85); AudioListener.volume = vol = PlayerPrefs.GetFloat("vol", 1); }
    static void SaveSettings() { PlayerPrefs.SetFloat("sens", PlayerCtl.sens); PlayerPrefs.SetFloat("fov", PlayerCtl.FOV); PlayerPrefs.SetFloat("vol", vol); Sfx.Save(); PlayerPrefs.Save(); }

    void OpenPause(string p = "main") { Paused = true; page = p; back = ""; G.shopOpen = false; WheelOpen = false; Sfx.Play2D("click", .5f); }
    void ClosePause() { if (!Paused) return; Paused = false; leaving = false; slide = null; SaveSettings(); }
    void GoBack() { leaving = false; slide = null; if (page == "main" || back == "") ClosePause(); else { page = back; back = page == "main" ? "" : "main"; } }
    void Page(string p) { back = page; page = p; }
    /// Are you sure? No goes back to where you were.
    void Ask(string title, string detail, string yes, System.Action go) { back = Paused ? page : ""; Paused = true; page = "ask"; G.shopOpen = false; WheelOpen = false; ask = (title, detail, yes, go); }
    static int Friends => G.players.Values.Count(p => !p.bot && p.id != G.myId);
    void AskLeave() {
        string d = Net.isHost ? Friends == 0 ? "The game closes when the host leaves." : $"You're the host, so this ends the game for {Friends} other{(Friends == 1 ? "" : "s")} too." : G.phase == Phase.Lobby ? "You can join again until the match starts." : "You can't rejoin until they're back in the lobby.";
        Ask("LEAVE THE GAME?", d, "LEAVE", Net.Leave); leaving = true;
    }

    void PauseUpdate() { // runs before the shop, wheel and wardrobe look at Esc
        if (G.phase != lastPhase) ClosePause();
        if (Input.GetKeyDown(KeyCode.F10) && G.phase != Phase.Menu && !dressing) { if (Paused && leaving) { ClosePause(); Net.Leave(); return; } if (!Paused || page != "ask") AskLeave(); }
        if (!Input.GetKeyDown(KeyCode.Escape) || dressing) return;
        if (Paused) GoBack(); else if (G.phase == Phase.Menu) MenuBack(); else if (!G.shopOpen && !WheelOpen) OpenPause();
    }

    void DrawPause() {
        Fill(new Rect(0, 0, W, H), new Color(.05f, .03f, .1f, .72f));
        switch (page) { case "settings": Settings(); break; case "controls": Controls(); break; case "players": Players(); break; case "ask": AskPage(); break; case "rules": RulesPage(); break; default: PauseMain(); break; }
    }
    Rect Sheet(string title, float w, float h) { var r = new Rect(W / 2 - w / 2, H / 2 - h / 2, w, h); Box(r, new Color(.2f, .18f, .3f)); Txt(new Rect(r.x, r.y + 14, w, 40), title, 30, Color.yellow); return r; }
    void Back(Rect r) { if (Btn(new Rect(r.x + 30, r.yMax - 66, r.width - 60, 46), back == "" ? "DONE" : "BACK", Go, 21)) { SaveSettings(); GoBack(); } }

    void PauseMain() {
        bool host = Net.isHost, match = G.phase == Phase.Playing || G.phase == Phase.Over; var r = Sheet("HOLD YOUR SHEEP", 440, 338 + (host ? match ? 148 : 88 : 0) + (G.phase == Phase.Playing ? 20 : 0)); float x = r.x + 30, y = r.y + 66, w = r.width - 60, half = w / 2 - 5;
        if (G.phase == Phase.Playing) { Txt(new Rect(r.x, y - 10, r.width, 20), "The match keeps going while this is open", 14, Cream); y += 20; }
        if (Btn(new Rect(x, y, w, 56), "BACK TO IT", Go, 25)) { ClosePause(); return; } y += 70;
        if (Btn(new Rect(x, y, half, 50), "SETTINGS", Lilac, 19)) Page("settings"); if (Btn(new Rect(x + half + 10, y, half, 50), "CONTROLS", Lilac, 19)) Page("controls"); y += 64;
        if (host) {
            Txt(new Rect(x, y, w, 22), "YOU'RE THE HOST", 14, Color.yellow, TextAnchor.MiddleLeft); y += 26;
            if (match) {
                if (Btn(new Rect(x, y, half, 50), "RESTART MATCH", Orange, 17)) Ask("RESTART THE MATCH?", "Same map and teams. Everyone loses their gear and kills." + (BattleRules.Next.Code != BattleRules.Now.Code ? " Your new match settings start too." : ""), "RESTART", () => Net.ToServer(Msg.End, true));
                if (G.phase == Phase.Over) { if (Btn(new Rect(x + half + 10, y, half, 50), "TO THE LOBBY", Orange, 17)) { ClosePause(); Net.ToServer(Msg.Ready); return; } }
                else if (Btn(new Rect(x + half + 10, y, half, 50), "END MATCH", Orange, 17)) Ask("END THE MATCH?", "Nobody wins, and everyone goes back to the lobby.", "END IT", () => Net.ToServer(Msg.End, false)); y += 60;
            }
            if (Btn(new Rect(x, y, half, 50), "MATCH SETTINGS", Orange, 17)) Page("rules"); if (Btn(new Rect(x + half + 10, y, half, 50), Friends == 0 ? "PLAYERS" : $"PLAYERS ({Friends + 1})", Orange, 17)) Page("players"); y += 62;
        }
        y += 8; if (Btn(new Rect(x, y, w, 50), "LEAVE GAME", Bad, 20)) AskLeave(); y += 60;
        if (Btn(new Rect(x, y, w, 40), "QUIT TO DESKTOP", Grey, 16)) Ask("QUIT TO DESKTOP?", Net.isHost && Friends > 0 ? "You're the host, so this ends the game for everyone." : "The sheep will remember this.", "QUIT", Application.Quit);
    }
    void AskPage() {
        var r = Sheet(ask.title, 520, 230); Txt(new Rect(r.x + 30, r.y + 62, r.width - 60, 70), ask.detail, 19, Color.white); float half = (r.width - 70) / 2;
        if (Btn(new Rect(r.x + 30, r.yMax - 76, half, 52), "NO", Lilac, 22)) { GoBack(); return; }
        if (Btn(new Rect(r.x + 40 + half, r.yMax - 76, half, 52), ask.yes, Bad, 22)) { var go = ask.go; if (back == "players") GoBack(); else ClosePause(); go(); }
    }
    void Settings() {
        var r = Sheet("SETTINGS", 520, 564); float y = r.y + 72;
        PlayerCtl.sens = Slider(r, ref y, "Mouse speed", PlayerCtl.sens, .2f, 8, .1f, v => v.ToString("0.0"));
        PlayerCtl.FOV = Slider(r, ref y, "How wide you see", PlayerCtl.FOV, 65, 110, 1, v => v.ToString("0") + "\u00b0");
        AudioListener.volume = vol = Slider(r, ref y, "Volume", vol, 0, 1, .05f, v => v < .01f ? "off" : Mathf.RoundToInt(v * 100) + "%");
        Sfx.Effects = Slider(r, ref y, "Sound effects", Sfx.Effects, 0, 1, .05f, v => v < .01f ? "off" : Mathf.RoundToInt(v * 100) + "%"); Sfx.Music = Slider(r, ref y, "Dance music", Sfx.Music, 0, 1, .05f, v => v < .01f ? "off" : Mathf.RoundToInt(v * 100) + "%");
        Txt(new Rect(r.x + 30, y, 200, 44), "Full screen", 19, Color.white, TextAnchor.MiddleLeft);
        if (Btn(new Rect(r.xMax - 130, y, 100, 44), Screen.fullScreen ? "ON" : "OFF", Screen.fullScreen ? Go : Grey, 19)) { if (Screen.fullScreen) Screen.SetResolution(1280, 720, FullScreenMode.Windowed); else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow); }
        Back(r);
    }
    float Slider(Rect r, ref float y, string name, float v, float min, float max, float step, System.Func<float, string> show) {
        Txt(new Rect(r.x + 30, y, 300, 26), name, 19, Color.white, TextAnchor.MiddleLeft); Txt(new Rect(r.xMax - 130, y, 100, 26), show(v), 19, Color.yellow, TextAnchor.MiddleRight);
        var bar = new Rect(r.x + 30, y + 32, r.width - 60, 16); var e = Event.current; if (!Input.GetMouseButton(0)) slide = null;
        if (e.type == EventType.MouseDown && e.button == 0 && new Rect(bar.x - 12, bar.y - 10, bar.width + 24, 36).Contains(e.mousePosition)) slide = name;
        if (slide == name && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag)) { v = Mathf.Clamp(Mathf.Round(Mathf.Lerp(min, max, (e.mousePosition.x - bar.x) / bar.width) / step) * step, min, max); e.Use(); }
        float at = Mathf.InverseLerp(min, max, v); Box(bar, new Color(.12f, .1f, .2f), 3); Fill(new Rect(bar.x + 3, bar.y + 3, (bar.width - 6) * at, bar.height - 6), Pink); Box(new Rect(bar.x + bar.width * at - 9, bar.y - 6, 18, 28), slide == name ? Color.yellow : Color.white, 3);
        y += 72; return v;
    }
    static readonly string[,] Keys = { { "W A S D", "Run" }, { "Space", "Jump" }, { "Shift", "Walk (steadier aim)" }, { "Ctrl", "Crouch (fits one-block gaps)" }, { "Left click", "Shoot, bonk, build, throw" }, { "Right click / Q", "Grapple (hold)" }, { "Right click on Sniper", "Scope" }, { "1   2   3-7", "Bat, gun, items" }, { "R", "Reload" }, { "B", "Shop, next to the shop sheep" }, { "T", "Emotes (hold)" }, { "Tab", "Scores" }, { "Esc / F10", "Menu / leave" } };
    void Controls() {
        int n = Keys.GetLength(0); var r = Sheet("CONTROLS", 560, 148 + n * 32); 
        for (int i = 0; i < n; i++) { float y = r.y + 64 + i * 32; if (i % 2 == 0) Fill(new Rect(r.x + 20, y, r.width - 40, 32), new Color(1, 1, 1, .06f)); Txt(new Rect(r.x + 34, y, 220, 32), Keys[i, 0], 18, Color.yellow, TextAnchor.MiddleLeft); Txt(new Rect(r.x + 250, y, 290, 32), Keys[i, 1], 18, Color.white, TextAnchor.MiddleLeft); }
        Back(r);
    }
    Vector2 playersAt;
    void Players() {
        var all = G.players.Values.Where(p => !p.bot).OrderBy(p => p.id).ToList(); int rows = Mathf.Min(all.Count, 9); var r = Sheet("PLAYERS", 520, 150 + rows * 48 + (all.Count == 1 ? 34 : 0));
        int top = Mathf.Max(0, all.Count - rows), from = top == 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(playersAt.y), 0, top); if (Event.current.type == EventType.ScrollWheel) playersAt.y = Mathf.Clamp(from + Mathf.Sign(Event.current.delta.y), 0, top);
        for (int i = 0; i < rows; i++) {
            var p = all[from + i]; float y = r.y + 64 + i * 48; Fill(new Rect(r.x + 30, y, r.width - 60, 42), new Color(1, 1, 1, .07f)); Fill(new Rect(r.x + 30, y, 8, 42), G.TeamColors[T(p)]);
            Txt(new Rect(r.x + 50, y, 290, 42), p.name + (p.id == 0 ? "  (you)" : ""), 20, Color.white, TextAnchor.MiddleLeft);
            if (p.id != 0 && Btn(new Rect(r.xMax - 126, y + 4, 88, 34), "KICK", Bad, 16)) { int id = p.id; Ask("KICK " + p.name.ToUpper() + "?", G.phase == Phase.Lobby ? "They can join again if they want to." : "They can join again once you're back in the lobby.", "KICK", () => Net.ToServer(Msg.Kick, id)); }
        }
        if (all.Count == 1) Txt(new Rect(r.x, r.y + 114, r.width, 30), "Nobody else is here yet", 17, Cream);
        Back(r);
    }

    /// -autolobby -testmenu dir, with two joiners: photographs every page, then kicks, ends and restarts for real.
    public System.Collections.IEnumerator TestMenu(string dir) {
        WaitForSecondsRealtime S(float t) => new WaitForSecondsRealtime(t); void Pic(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); void Say(string n, bool ok) => Debug.Log($"TEST {(ok ? "pass" : "FAIL")}  {n}");
        int errs = errors; int Beds() => FindObjectsByType<BedTag>(FindObjectsSortMode.None).Select(b => b.team).Distinct().Count(); float s0 = PlayerCtl.sens, f0 = PlayerCtl.FOV;
        { float w = 0; while (Friends < 2 && w < 30) { w += Time.unscaledDeltaTime; yield return null; } } yield return S(4); Say("two friends joined", Friends == 2);
        OpenPause(); yield return S(.4f); Pic("lobby_menu"); yield return S(.3f); Page("players"); yield return S(.3f); Pic("players"); yield return S(.3f); GoBack(); Say("back goes to the first page", Paused && page == "main"); GoBack(); Say("and then closes", !Paused);
        AskLeave(); yield return S(.3f); Pic("leave_host"); yield return S(.3f); GoBack(); Say("no keeps you in", !Paused && G.phase == Phase.Lobby);
        Net.ToServer(Msg.Start, true); yield return S(4); var c = PlayerCtl.I; Say("match on, mouse grabbed", G.phase == Phase.Playing && Cursor.lockState == CursorLockMode.Locked || !Application.isFocused);
        OpenPause(); yield return S(.4f); Pic("match_menu"); Say("mouse free in the menu", Cursor.lockState == CursorLockMode.None); yield return S(.3f); Page("settings"); yield return S(.3f); Pic("settings"); yield return S(.3f); PlayerCtl.FOV = 110; GoBack(); Page("controls"); yield return S(.3f); Pic("controls"); yield return S(.3f); GoBack(); GoBack(); yield return S(.8f); Say($"wider view works ({c.cam.fieldOfView:0})", c.cam.fieldOfView > 105); PlayerCtl.FOV = f0; PlayerCtl.sens = s0; SaveSettings();
        Net.ServerFrom(1, Msg.End, false); Net.ServerFrom(1, Msg.Kick, 2); yield return S(.5f); Say("friends can't end it or kick", G.phase == Phase.Playing && Friends == 2);
        G.Me.kills = 5; Game.I.TestBed(1); yield return S(.5f); int broke = Beds(); Net.ToServer(Msg.End, true); yield return S(1.5f); Say($"restart: beds {broke} -> {Beds()}, kills {G.Me.kills}", G.phase == Phase.Playing && broke == G.TeamCount - 1 && Beds() == G.TeamCount && G.teams[1].bed && G.Me.kills == 0 && G.Me.alive && Friends == 2 && G.players.Values.Count(p => p.bot) > 0 && Time.time - G.matchStart < 4);
        yield return S(2); int map = G.mapIndex; Net.ToServer(Msg.End, false); yield return S(1.5f); Say("end goes to the lobby, same map, nobody lost", G.phase == Phase.Lobby && G.mapIndex == map && Friends == 2 && G.players.Values.All(p => !p.bot) && yard.gameObject.activeSelf); Pic("ended"); yield return S(.3f);
        Net.ToServer(Msg.Kick, 2); yield return S(2); Say("kicked one, kept one", Friends == 1 && G.players.ContainsKey(1)); Net.ToServer(Msg.Kick, 0); yield return S(.3f); Say("host can't kick themself", G.Me != null);
        Net.ToServer(Msg.Start, true); yield return S(2.5f); Say("next match starts fine", G.phase == Phase.Playing && G.Me.alive && Beds() == G.TeamCount && Friends == 1); Net.ToServer(Msg.Kick, 1); yield return S(1.5f); Say("kick mid-match", Friends == 0 && G.phase == Phase.Playing);
        map = G.mapIndex; Game.I.TestBed(0); Game.I.TestKill(G.Me); yield return S(1); Say("match over", G.phase == Phase.Over); Net.ToServer(Msg.Ready); yield return S(1); Say("lobby now: next map", G.phase == Phase.Lobby && G.mapIndex == (map + 1) % G.MapNames.Length);
        AskLeave(); yield return S(.2f); var go = ask.go; ClosePause(); go(); yield return S(1); Say("leave goes to the main menu", G.phase == Phase.Menu && !Paused && !Net.isHost); OpenPause("settings"); yield return S(.4f); Pic("menu_settings"); yield return S(.3f); GoBack(); yield return S(.3f); Pic("menu"); yield return S(.3f);
        Say("no errors", errors == errs); Debug.Log("TEST menu done");
    }
}
