// The front of the game: main menu -> pick a mode -> that mode's page. Your sheep stands in the barnyard behind it.
// A new mode: add it to Mode in Core.cs, a card in Modes, and a page in Menu().
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public partial class UI {
    static readonly string[] Tags = { "Protect the bed. Trust no ewe.", "Now with 40% more wool", "Legally distinct farm violence", "Ewe are going to lose", "Shear skill required" };
    static readonly (Mode mode, string name, string blurb, string players, Color color)[] Modes = {
        (Mode.Battle, "BAAD WARS", "Guard your bed, break theirs, last flock standing.", "WITH FRIENDS OR BOTS", new Color(.85f, .3f, .35f)),
        (Mode.Royale, "BAAD ROYALE", "Loot the valley, mind the fog. Last flock gets the crown.", "SOLO, DUOS OR SQUADS", new Color(.5f, .35f, .7f)),
        (Mode.Campaign, "CAMPAIGN", "Something is wrong on the farm.", "STORY", new Color(.25f, .5f, .75f)),
    };
    string menu = "main"; float menuAt, waitAt; readonly RenderTexture[] art = new RenderTexture[3]; Mode hosting = Mode.Battle; // which mode the page with the HOST button is for
    void Go2(string p) { if (menu == "battle") SaveName(); menu = p; menuAt = Time.unscaledTime; Sfx.Play2D("click", .5f); }
    void MenuBack() { if (Net.Waiting) StopWaiting(); else if (menu != "main") Go2(menu == "modes" ? "main" : "modes"); }

    /// Pictures for the mode cards. From Update, because it uses a camera.
    void MenuUpdate() {
        if (G.phase != Phase.Menu || dressing) return; int n = System.Array.FindIndex(art, a => !Ok(a)); if (n < 0) return;
        string Wear(params (global::Slot s, string item)[] w) { string k = Skin.None; foreach (var (s, item) in w) k = Skin.With(k, (int)s, Mathf.Max(0, System.Array.FindIndex(Skin.Wear[(int)s], g => g.name == item)), 0); return k; }
        art[n] = n == 0 ? Snap(Wear((global::Slot.Hat, "Viking"), (global::Slot.Face, "Big Beard"), (global::Slot.Bottom, "Kilt"), (global::Slot.Shoes, "Moon Boots"), (global::Slot.Body, "Nacho")), G.TeamColors[0], new Vector3(0, 1.12f, 0), 1.2f, 18, 420, d => Emotes.Get(7).pose(d, .3f))
                        : n == 1 ? Snap(Wear((global::Slot.Hat, "Crown"), (global::Slot.Face, "Eye Patch"), (global::Slot.Back, "Giant Sword"), (global::Slot.Bottom, "Kilt"), (global::Slot.Body, "Fridge")), G.TeamColors[4], new Vector3(0, 1.12f, 0), 1.2f, -14, 420, d => Emotes.Get(4).pose(d, .4f))
                        : Snap(Wear((global::Slot.Hat, "Cowboy Hat"), (global::Slot.Top, "Poncho"), (global::Slot.Shoes, "Cowboy Boots"), (global::Slot.Back, "Backpack")), G.TeamColors[1], new Vector3(0, 1.12f, 0), 1.2f, -22, 420, d => Emotes.Get(6).pose(d, .5f));
    }

    void Menu() {
        float slide = 1 - Mathf.Pow(1 - Mathf.Clamp01((Time.unscaledTime - menuAt) / .3f), 3);
        if (menu != "main") Fill(new Rect(0, 0, W, H), new Color(.05f, .03f, .1f, .87f * slide));
        if (Net.Waiting) { WaitPage(); return; } waitAt = Time.unscaledTime;
        switch (menu) { case "modes": PickMode(slide); break; case "battle": BattlePage(); break; case "campaign": CampaignPage(); break; default: Front(slide); break; }
        if (menu != "main" && menu != "battle") Txt(new Rect(0, 600, W, 34), Net.status, 20, Color.yellow);
        Txt(new Rect(W - 412, 692, 400, 22), "v" + (Loader.Dev ? "dev" : Loader.Version.ToString()), 14, Color.white, TextAnchor.MiddleRight); UpdateLine();
    }
    void StopWaiting() { Net.Leave(); Net.status = ""; Sfx.Play2D("click", .5f); }
    /// Too late for this match. The host lets you in when it's over (see Net.Admit), so there's nothing to do here but give up.
    void WaitPage() {
        if (menu == "main") Fill(new Rect(0, 0, W, H), new Color(.05f, .03f, .1f, .87f));
        Title(100, "YOU'RE IN LINE", 60, Pink); var r = new Rect(W / 2 - 300, 180, 600, 370); Box(r, Panel);
        Txt(new Rect(r.x, r.y + 24, r.width, 40), Net.WAITING, 28, Color.yellow); Txt(new Rect(r.x + 50, r.y + 76, r.width - 100, 90), "You're let in automatically as soon as they're back in the lobby. " + (Web.On ? "Just keep this page open." : "Just keep the game open."), 21, Cream);
        int s = (int)(Time.unscaledTime - waitAt); Txt(new Rect(r.x, r.y + 180, r.width, 40), $"Waiting {s / 60}:{s % 60:00}, {s} sheep counted", 24, Color.white);
        if (Btn(new Rect(r.x + 150, r.y + 260, 300, 70), "STOP WAITING", Bad, 26)) StopWaiting();
    }
    static Texture2D fade;
    /// Solid on the left, clear on the right. One stretched picture: strips side by side leave gaps on sharp screens.
    void Shade(Rect r, Color c) {
        if (!fade) { fade = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; for (int i = 0; i < 256; i++) fade.SetPixel(i, 0, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, i / 255f))); fade.Apply(); }
        Img(r, fade, c);
    }
    void Front(float slide) {
        Shade(new Rect(0, 0, 620, H), new Color(.05f, .03f, .1f, .82f)); // a dark side for the buttons to sit on
        float t = Time.unscaledTime; Tilt(new Vector2(260, 110), -3 + Mathf.Sin(t * 1.6f) * 1.2f); Txt(new Rect(0, 50, 540, 120), "BAAD WARS", 74, Pink); GUI.matrix = baseM; Txt(new Rect(46, 178, 440, 30), Tags[tag], 20, Color.yellow, TextAnchor.MiddleLeft);
        float x = 46 - (1 - slide) * 60;
        if (Btn(new Rect(x, 236, 340, 88), "PLAY", Go, 46)) Go2("modes");
        if (Btn(new Rect(x, 342, 340, 58), "OUTFITS", Lilac, 26)) { OpenWardrobe(); return; }
        if (Btn(new Rect(x, 414, 340, 58), "SETTINGS", Lilac, 26)) OpenPause("settings");
        if (Btn(new Rect(x, 486, 340, 58), "CONTROLS", Lilac, 26)) OpenPause("controls");
        if (!Web.On && Btn(new Rect(x, 570, 340, 46), "QUIT (coward)", Bad, 20)) Application.Quit();
        Txt(new Rect(46, 630, 440, 50), Net.status, 19, Color.yellow, TextAnchor.UpperLeft);
    }
    void BackBtn() { if (Btn(new Rect(24, 24, 120, 44), "BACK", Lilac, 19)) MenuBack(); }
    void PickMode(float slide) {
        BackBtn(); Title(82, "PICK YOUR TROUBLE", 52, Pink); const float gap = 28; float w = Mathf.Min(420, (W - 80 - (Modes.Length - 1) * gap) / Modes.Length), x0 = W / 2 - (Modes.Length * w + (Modes.Length - 1) * gap) / 2;
        for (int i = 0; i < Modes.Length; i++) {
            var m = Modes[i]; bool soon = m.mode == Mode.Campaign && !Campaign.Ready; var r = new Rect(x0 + i * (w + gap), 160 + (1 - slide) * 40, w, 420); bool over = GUI.enabled && r.Contains(Event.current.mousePosition); if (over) { r.y -= 6; Fill(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), Color.yellow); }
            Box(r, m.color); Fill(new Rect(r.x + 4, r.y + 270, w - 8, 146), new Color(Dark.r, Dark.g, Dark.b, .82f)); if (Ok(art[i])) Img(new Rect(r.x + w / 2 - 135, r.y + 4, 270, 266), art[i], soon ? new Color(.1f, .1f, .18f, .85f) : Color.white, ScaleMode.ScaleToFit);
            Txt(new Rect(r.x, r.y + 280, w, 50), m.name, 38, Color.white); Txt(new Rect(r.x + 24, r.y + 330, w - 48, 46), m.blurb, 17, Cream); Txt(new Rect(r.x, r.y + 382, w, 24), m.players, 14, Color.yellow);
            if (soon) { Tilt(new Vector2(r.x + w / 2, r.y + 140), -9); Fill(new Rect(r.x + w / 2 - 130, r.y + 116, 260, 50), Color.yellow); Txt(new Rect(r.x + w / 2 - 130, r.y + 116, 260, 50), "COMING SOON", 28, Color.white); GUI.matrix = baseM; }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { if (m.mode != Mode.Campaign) hosting = m.mode; Go2(m.mode == Mode.Campaign ? "campaign" : "battle"); }
        }
    }
    void SaveName() {
        playerName = playerName.Trim(); if (playerName == "") playerName = "Sheep" + Random.Range(100, 999);
        PlayerPrefs.SetString("name", playerName); PlayerPrefs.SetString("ip", ip); PlayerPrefs.Save();
    }
    void BattlePage() {
        if (Web.On) { WebBattlePage(); return; }
        BackBtn(); Title(82, hosting == Mode.Royale ? "BAAD ROYALE" : "BAAD WARS", 60, Pink); float x = W / 2 - 410; const float y0 = 170;
        Box(new Rect(x, y0, 400, 350), Panel); Txt(new Rect(x + 24, y0 + 16, 350, 30), "YOUR SILLY NAME", 20, Color.white, TextAnchor.MiddleLeft);
        playerName = Field(new Rect(x + 24, y0 + 50, 352, 48), playerName, 16);
        if (Btn(new Rect(x + 24, y0 + 120, 352, 84), "HOST A GAME", Go, 34)) { SaveName(); Net.Host(playerName, hosting); return; }
        Txt(new Rect(x + 24, y0 + 226, 350, 30), "OR TYPE AN IP LIKE IT'S 1999", 18, Color.white, TextAnchor.MiddleLeft);
        ip = Field(new Rect(x + 24, y0 + 262, 232, 52), ip, 40); if (Btn(new Rect(x + 266, y0 + 262, 110, 52), "JOIN", Pink, 24, ip.Trim() != "")) { SaveName(); Net.Join(ip.Trim(), playerName); }
        x = W / 2 + 10; Box(new Rect(x, y0, 400, 350), Panel); Txt(new Rect(x, y0 + 10, 400, 34), "GAMES ON YOUR LAN", 24, Color.yellow); var found = new List<KeyValuePair<string, string>>(Net.found);
        if (found.Count == 0) Txt(new Rect(x + 20, y0 + 90, 360, 120), "Sniffing for sheep" + new string('.', 1 + (int)(Time.unscaledTime * 2) % 3) + "\nNobody yet. Host one!", 22, Cream);
        for (int i = 0; i < found.Count && i < 5; i++) {
            float y = y0 + 52 + i * 58; Box(new Rect(x + 16, y, 368, 52), new Color(.32f, .3f, .45f), 3);
            bool busy = Net.busy.Contains(found[i].Key); Txt(new Rect(x + 28, y + 4, 240, 26), found[i].Value, 19, Color.white, TextAnchor.MiddleLeft); Txt(new Rect(x + 28, y + 27, 240, 20), found[i].Key + (busy ? "   IN A MATCH" : ""), 14, busy ? Color.yellow : Cream, TextAnchor.MiddleLeft);
            if (Btn(new Rect(x + 280, y + 7, 94, 38), busy ? "WAIT" : "JOIN", Go, 20)) { SaveName(); Net.Join(found[i].Key, playerName); }
        }
        Txt(new Rect(0, 540, W, 40), Net.status, 22, Color.yellow);
    }
    void CampaignPage() {
        BackBtn(); Title(82, "CAMPAIGN", 60, new Color(.5f, .8f, 1f)); var r = new Rect(W / 2 - 330, 170, 660, 400); Box(r, Panel);
        if (!Campaign.Ready) { Txt(new Rect(r.x, r.y + 110, r.width, 60), "COMING SOON", 46, Color.yellow); Txt(new Rect(r.x + 60, r.y + 180, r.width - 120, 80), "The sheep are still writing it.\nThey don't have thumbs, so it's slow going.", 21, Cream); return; }
        for (int i = 0; i < Campaign.Levels.Count && i < 6; i++) {
            var l = Campaign.Levels[i]; bool open = i < Campaign.Unlocked; float y = r.y + 20 + i * 62; Fill(new Rect(r.x + 20, y, r.width - 40, 54), new Color(1, 1, 1, open ? .1f : .04f));
            Txt(new Rect(r.x + 34, y + 4, 420, 28), (i + 1) + ". " + (open ? l.name : "???"), 21, open ? Color.white : Grey, TextAnchor.MiddleLeft); if (open) Txt(new Rect(r.x + 34, y + 30, 440, 20), l.blurb, 14, Cream, TextAnchor.MiddleLeft);
            if (Btn(new Rect(r.xMax - 140, y + 8, 106, 38), open ? "PLAY" : "LOCKED", Go, 17, open)) { SaveName(); Campaign.Play(i, playerName); return; }
        }
    }

    class TestLevel : CampaignLevel { public int begun, ticks; public override void Begin() => begun++; public override void Tick() => ticks++; }
    /// -testfront dir: photographs every page, then plugs in pretend levels to prove the campaign socket works.
    public System.Collections.IEnumerator TestFront(string dir) {
        WaitForSecondsRealtime S(float t) => new WaitForSecondsRealtime(t); void Pic(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); void Say(string n, bool ok) => Debug.Log($"TEST {(ok ? "pass" : "FAIL")}  {n}");
        string name0 = playerName; playerName = "Baabara"; int errs = errors, had = PlayerPrefs.GetInt("campaign", 1); yield return S(4); Pic("front"); Say("sheep on the front page", yard.Label(Barnyard.MENU, out _)); yield return S(.3f);
        Go2("modes"); yield return S(.6f); Pic("modes"); yield return S(.3f); Go2("campaign"); yield return S(.5f); Pic("campaign"); yield return S(.3f); MenuBack(); Say("back to modes", menu == "modes"); menu = "battle"; yield return S(.5f); Pic("battle"); yield return S(.3f); OpenPause("settings"); yield return S(.4f); Pic("settings"); yield return S(.3f); GoBack();
        Net.Host("Baabara"); yield return S(.3f); Pic("to_lobby0"); yield return S(1.6f); Pic("to_lobby1"); Say("hosting works, battle mode", G.phase == Phase.Lobby && G.mode == Mode.Battle && yard.Label(0, out _) && !yard.Label(Barnyard.MENU, out _)); Net.ToServer(Msg.Start, true); yield return S(2); Say("battle has bots", G.phase == Phase.Playing && G.players.Values.Any(p => p.bot)); Net.Leave(); yield return S(1); Say("leave lands on the battle page, hands put away", G.phase == Phase.Menu && menu == "battle" && !PlayerCtl.I.HandsShown);
        var a = new TestLevel { name = "Pretend One", blurb = "Only here for a test", map = 1 }; var b = new TestLevel { name = "Pretend Two", map = 2 }; Campaign.Levels.Add(a); Campaign.Levels.Add(b); PlayerPrefs.SetInt("campaign", 1); menu = "campaign"; yield return S(.4f); Pic("campaign_levels"); yield return S(.3f);
        Campaign.Play(1, "Baabara"); yield return S(.3f); Say("locked level won't start", G.phase == Phase.Menu); Campaign.Play(0, "Baabara"); yield return S(2.5f); Say($"level runs: begun {a.begun}, ticks {a.ticks}, players {G.players.Count}", G.phase == Phase.Playing && G.mode == Mode.Campaign && G.mapIndex == 1 && a.begun == 1 && a.ticks > 20 && G.players.Count == 1 && G.Me.alive);
        Game.I.TestKill(G.Me); yield return S(6.5f); Say("dying doesn't end it", G.phase == Phase.Playing && G.Me.alive); Campaign.Win(); yield return S(.6f); Say("winning opens the next one", G.phase == Phase.Menu && Campaign.Unlocked == 2 && G.mode == Mode.Battle);
        Campaign.Levels.Clear(); PlayerPrefs.SetInt("campaign", had); PlayerPrefs.SetString("name", name0); PlayerPrefs.Save(); Say("no errors", errors == errs); Debug.Log("TEST front done");
    }
}
