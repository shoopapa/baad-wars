// The emote wheels (hold the emote key, drag, let go) and the lobby's overlay.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public partial class UI {
    public static bool WheelOpen; bool wheelClick; int wheel, pick = -1; Vector2 drag; Barnyard yard;
    readonly Dictionary<int, RenderTexture> poses = new Dictionary<int, RenderTexture>(); string posesFor;
    public Barnyard Yard => yard;

    static bool CanEmote => G.Me != null && !Paused && ((G.phase == Phase.Lobby) || Party || (G.phase == Phase.Playing && G.Me.alive && !G.shopOpen && !G.Me.knocked && !G.Me.gliding));
    void OpenWheel(bool click) { WheelOpen = true; wheelClick = click; drag = Vector2.zero; pick = -1; }
    void EmoteUpdate() {
        bool lobby = G.phase == Phase.Lobby || G.phase == Phase.Menu || Party; if (!yard) yard = Barnyard.Create(transform); yard.Show(lobby); yard.Empty = dressing; Emotes.Tick();
        if (WheelOpen && (!CanEmote || dressing)) WheelOpen = false;
        if (!WheelOpen) { if (CanEmote && !dressing && Keys.Down(Act.Emotes)) OpenWheel(false); else return; }
        // pictures: you, in your outfit, mid-move. One a frame
        string key = MySkin + T(G.Me); if (posesFor != key) { foreach (var r in poses.Values) if (r) { r.Release(); Destroy(r); } poses.Clear(); posesFor = key; }
        for (int n = 0; n < Emotes.Count; n++) { int i = (wheel * 6 + n) % Emotes.Count; if (poses.TryGetValue(i, out var r) && Ok(r)) continue; var e = Emotes.Get(i); poses[i] = Snap(mine, G.TeamColors[T(G.Me)], new Vector3(0, 1.05f, 0), 1.2f, 20, 150, d => { e.pose(d, e.snap); Bounds b = default; foreach (var q in d.vis.GetComponentsInChildren<Renderer>()) if (b.size == Vector3.zero) b = q.bounds; else b.Encapsulate(q.bounds); float off = b.center.y + 950 - 1.05f; if (Mathf.Abs(off) > .35f) d.vis.position -= Vector3.up * off; }); /* some jump right out of the picture */ break; }

        bool Tap(KeyCode k) => Keys.Tap(k) && !Keys.Has(Act.Emotes, k); if (Keys.Tap(Keys.WheelDown)) Flip(1); if (Keys.Tap(Keys.WheelUp)) Flip(-1); if (Tap(KeyCode.Q)) Flip(-1); if (Tap(KeyCode.E)) Flip(1); // not the key that's holding the wheel open
        if (Keys.Grabbed) drag = Vector2.ClampMagnitude(drag + Keys.Look * 14, 150);
        else { float k = Screen.height / H; drag = (Keys.Pointer - new Vector2(Screen.width, Screen.height) / 2) / k; }
        int was = pick; pick = drag.magnitude < 45 ? -1 : Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(drag.x, drag.y) * Mathf.Rad2Deg + 30, 360) / 60); if (pick != was && pick >= 0) Sfx.Play2D("hover");
        if (Keys.Tap(KeyCode.Escape) || (wheelClick ? Keys.Tap(KeyCode.Mouse1) : Tap(KeyCode.Mouse1))) { CloseWheel(); return; }
        if (wheelClick ? Keys.Tap(KeyCode.Mouse0) : Keys.Up(Act.Emotes) || Tap(KeyCode.Mouse0)) { CloseWheel(); if (pick >= 0) Emotes.Play(wheel * 6 + pick); }
    }
    void CloseWheel() { WheelOpen = false; Keys.Spend(Act.Emotes); if (Keys.Pressed(KeyCode.Mouse0)) Keys.Spend(KeyCode.Mouse0); if (Keys.Pressed(KeyCode.Mouse1)) Keys.Spend(KeyCode.Mouse1); } // that click was for the wheel
    void Flip(int d) { wheel = (wheel + d + Emotes.Wheels.Length) % Emotes.Wheels.Length; Sfx.Play2D("swish"); }
    void DrawWheel() {
        if (!WheelOpen || Event.current.type != EventType.Repaint) return; float cx = W / 2, cy = H / 2; Fill(new Rect(0, 0, W, H), new Color(.05f, .03f, .1f, .72f)); var list = Emotes.Wheels[wheel];
        for (int i = 0; i < list.Length; i++) {
            float a = i * 60 * Mathf.Deg2Rad; bool on = i == pick; float s = on ? 152 : 130; var c = new Vector2(cx + Mathf.Sin(a) * 205, cy - Mathf.Cos(a) * 205); var r = new Rect(c.x - s / 2, c.y - s / 2, s, s);
            Round(new Rect(r.x - 4, r.y - 4, s + 8, s + 8), on ? Color.yellow : Dark, s); Round(r, on ? Pink : Panel, s); if (poses.TryGetValue(wheel * 6 + i, out var t) && Ok(t)) Img(new Rect(r.x + 10, r.y + 4, s - 20, s - 20), t, Color.white, ScaleMode.ScaleToFit); Txt(new Rect(r.x - 20, r.yMax - 32, s + 40, 26), list[i].name, on ? 19 : 16, on ? Color.yellow : Color.white);
        }
        Round(new Rect(cx - 72, cy - 72, 144, 144), Dark, 144); Round(new Rect(cx - 67, cy - 67, 134, 134), Panel, 134); Txt(new Rect(cx - 70, cy - 32, 140, 30), Emotes.WheelNames[wheel], 19, Color.yellow); Txt(new Rect(cx - 62, cy - 2, 124, 34), Keys.EmotePages, 12, Cream);
        for (int i = 0; i < Emotes.Wheels.Length; i++) Round(new Rect(cx - Emotes.Wheels.Length * 9 + i * 18 + 4, cy + 38, 10, 10), i == wheel ? Pink : Grey, 10);
        Txt(new Rect(0, H - 50, W, 30), wheelClick ? "Click one. Right click to close" : Keys.EmoteDrag, 18, Color.white);
    }

    // ---------- lobby: the sheep are the background ----------
    float copied; // until when the lobby says so
    void Lobby() {
        const float L = 226; var all = G.players.Values.Where(p => !p.bot).ToList(); int teams = G.TeamCount; var cam = PlayerCtl.I ? PlayerCtl.I.cam : null; bool rep = Event.current.type == EventType.Repaint;
        if (rep && cam && G.startAt <= 0) { float k = Screen.height / H; foreach (var p in all) if (yard.Label(p.id, out var at)) { var s = cam.WorldToScreenPoint(at); if (s.z < .5f) continue; float x = s.x / k, y = H - s.y / k; bool me = p.id == G.myId; Txt(new Rect(x - 120, y - 12, 240, 24), p.name + (p.id == 0 ? "  (host)" : ""), me ? 21 : 18, me ? Color.yellow : Color.Lerp(G.TeamColors[T(p)], Color.white, .4f)); } }
        if (G.Royale) RoyaleLobby(W - L - 16, L, all);
        // left: teams
        float h = teams == 2 ? 250 : 136;
        for (int t = 0; t < teams && !G.Royale; t++) {
            float y = 60 + t * (h + 8); bool mineTeam = G.Me != null && G.Me.team == t; var r = new Rect(16, y, L, h); if (mineTeam) Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Color.yellow); Box(r, Panel); Fill(new Rect(20, y + 4, L - 8, 30), G.TeamColors[t]);
            Txt(new Rect(28, y + 4, 120, 30), G.TeamNames[t], 19, Color.white, TextAnchor.MiddleLeft); if (mineTeam) Txt(new Rect(130, y + 4, L - 32 - 100, 30), "YOU", 14, Color.white, TextAnchor.MiddleRight); else if (Btn(new Rect(L - 66, y + 7, 72, 24), "JOIN", Go, 13)) Net.ToServer(Msg.PickTeam, t);
            int n = 0, rows = teams == 2 ? 10 : 5; foreach (var p in all) if (p.team == t && n < rows) Txt(new Rect(28, y + 36 + 19.5f * n++, L - 24, 20), p.name, 15, p.id == G.myId ? Color.yellow : Color.white, TextAnchor.MiddleLeft); if (n == 0) Txt(new Rect(28, y + 40, L - 24, 20), BattleRules.Next.TeamFill > 0 ? "just bots" : "empty, sits this one out", 14, Cream, TextAnchor.MiddleLeft);
        }
        if (!Web.On) Txt(new Rect(16, 8, L + 60, 24), "Your IP: " + Net.LocalIP, 17, Color.yellow, TextAnchor.MiddleLeft);
#if !UNITY_WEBGL
        if (Net.isHost && WebHost.Line != "") { var web = new Rect(16, 31, L + 90, 22); Txt(web, Time.unscaledTime < copied ? "Copied. Send it to a friend!" : (WebHost.Link ? "In a browser: " : "") + WebHost.Line, 14, Cream, TextAnchor.MiddleLeft); if (WebHost.Link && GUI.Button(web, GUIContent.none, GUIStyle.none)) { GUIUtility.systemCopyBuffer = WebHost.Address; copied = Time.unscaledTime + 2; } }
#endif
        // right: maps, how to
        float x0 = W - L - 16;
        for (int i = 0; i < G.BATTLE_MAPS && !G.Royale; i++) {
            var r = new Rect(x0, 60 + i * 76, L, 68); bool sel = G.mapIndex == i; if (sel) Fill(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Color.yellow); Box(r, MapCols[i % MapCols.Length]);
            Txt(new Rect(r.x + 6, r.y + 5, L - 12, 24), G.MapNames[i], 17, Color.white); Txt(new Rect(r.x + 6, r.y + 27, L - 12, 18), MapBlurbs[i % MapBlurbs.Length], 12, Cream); Txt(new Rect(r.x + 6, r.y + 45, L - 12, 18), G.MapTeams[i] + " TEAMS", 12, Color.yellow); if (Net.isHost && GUI.Button(r, GUIContent.none, GUIStyle.none)) Net.ToServer(Msg.PickMap, i);
        }
        var c = new Rect(x0, 372, L, 246); if (!G.Royale) { Box(c, Panel); Txt(new Rect(c.x, c.y + 6, L, 24), "HOW TO BAA", 17, Color.yellow); Txt(new Rect(c.x + 14, c.y + 34, L - 22, 210), Keys.HowTo, Keys.HowTo.Length < 210 ? 14 : 12, Color.white, TextAnchor.UpperLeft); }
        // bottom: buttons
        float cx = W / 2, bx = Mathf.Max(cx - 265, 16), count = G.startAt - Time.time; bool going = G.startAt > 0;
        if (Net.isHost) { if (Btn(new Rect(bx, 640, 300, 64), going ? "WAIT, STOP" : "START THE VIOLENCE", going ? Bad : Go, 22)) Net.ToServer(Msg.Start, false); } else { Box(new Rect(bx, 640, 300, 64), Panel); Txt(new Rect(bx, 640, 300, 64), going ? "HERE WE GO" : "Waiting for the host", 19, Cream); }
        if (Btn(new Rect(bx + 310, 640, 110, 64), "OUTFITS", new Color(.6f, .4f, .9f), 17)) { OpenWardrobe(); return; }
        if (Btn(new Rect(bx + 430, 640, 100, 64), Keys.EmoteButton, new Color(.95f, .6f, .2f), 16)) OpenWheel(true);
        if (Btn(new Rect(W - 212, 664, 90, 40), "MENU", Lilac, 17)) OpenPause(); if (Btn(new Rect(W - 116, 664, 100, 40), "LEAVE", Bad, 17)) { AskLeave(); return; }
        RulesStrip(cx, L); Txt(new Rect(0, 544, W, 26), Net.status, 16, Color.yellow); if (going) { Title(210, count > .5f ? Mathf.CeilToInt(count - .5f).ToString() : "BAA!", 150, Color.yellow); }
    }

    /// -autolobby -testemotes dir: photographs the lobby, every wheel and every emote; then a match, seen from outside and from your own body.
    public System.Collections.IEnumerator TestEmotes(string dir) {
        WaitForSecondsRealtime S(float t) => new WaitForSecondsRealtime(t); void Pic(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); void Say(string n, bool ok) => Debug.Log($"TEST {(ok ? "pass" : "FAIL")}  {n}");
        yield return S(.9f); Pic("swoop"); { float w = 0; while (Friends < 2 && w < 30) { w += Time.unscaledDeltaTime; yield return null; } } yield return S(2); Say("two friends joined", Friends == 2); int errs = errors; foreach (var p in G.players.Values.Where(p => p.id > 0)) { Net.ServerFrom(p.id, Msg.Emote, p.id * 5 % Emotes.Count); } yield return S(.5f); Say("others emote in the lobby", G.players.Values.Where(p => p.id > 0).All(p => p.emote >= 0)); Pic("lobby"); yield return S(.3f); Net.ToServer(Msg.PickMap, 3); yield return S(1.2f); Pic("lobby2"); yield return S(.2f); Net.ToServer(Msg.PickMap, 0); yield return S(.8f); mine = Skin.With(Skin.None, 2, 18, 0); Net.ToServer(Msg.Skin, mine); yield return S(1); Pic("suit"); yield return S(.2f);
        for (int w = 0; w < 3; w++) { wheel = w; OpenWheel(true); yield return S(.7f); Pic("wheel" + w); yield return S(.2f); } WheelOpen = false;
        for (int i = 0; i < Emotes.Count; i++) { Emotes.Play(i); var e = Emotes.Get(i); yield return S(e.snap + (e.len > 0 ? 0 : .5f)); Pic("e" + i.ToString("00")); yield return S(.15f); } Emotes.Play(8); yield return S(1.7f); Say("one-shots end by themselves", G.Me.emote < 0);
        Net.ToServer(Msg.Start, false); yield return S(.2f); Net.ToServer(Msg.Start, false); yield return S(.8f); Pic("count"); Say("countdown runs", G.startAt > 0 && G.phase == Phase.Lobby); Net.ToServer(Msg.Start, false); yield return S(.3f); Say("and can be stopped", G.startAt <= 0 && G.phase == Phase.Lobby);
        Net.ToServer(Msg.Start, false); { float w = 0; while (G.phase == Phase.Lobby && w < 12) { w += Time.unscaledDeltaTime; yield return null; } yield return S(.5f); Debug.Log($"TEST waited {w:0.0}s, phase {G.phase}, emotes {string.Join(",", G.players.Values.Select(p => p.emote))}, yard {yard.gameObject.activeSelf}, focus {Application.isFocused}"); } Say("then the match starts", G.phase == Phase.Playing && G.players.Values.All(p => p.emote < 0) && !yard.gameObject.activeSelf); yield return S(3);
        var c = PlayerCtl.I; Emotes.Play(0); yield return S(1); yield return new WaitForEndOfFrame(); Say("third person while emoting", (c.cam.transform.position - c.transform.position).magnitude > 2.2f && c.BodyShown); Pic("self"); yield return S(.3f);
        foreach (var p in G.players.Values.Where(p => p.id != 0)) Net.ServerFrom(p.id, Msg.Emote, 12 + p.id % 6); yield return S(.6f); Say("everyone else can emote mid-match", G.players.Values.Where(p => p.id != 0 && p.alive).All(p => p.emote >= 0));
        Emotes.Stop(); yield return S(.3f); yield return new WaitForEndOfFrame(); Say("back in first person", (c.cam.transform.position - c.transform.position - Vector3.up * 1.6f).magnitude < .4f && !c.BodyShown); var b = G.players.Values.FirstOrDefault(p => p.id != 0 && p.avatar); if (b != null) { Say("avatars stand up straight afterwards", true); }
        Emotes.Play(12); yield return S(.4f); Game.I.TestKill(G.Me); yield return S(.3f); Say("dying ends it", G.Me.emote < 0 && !c.BodyShown); Say("no errors", errors == errs); Debug.Log("TEST emotes done");
    }
}
