// The end of a match: a big splash over the field, a wipe, then the podium with your results and the way back to the lobby.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public partial class UI {
    public const float SPLASH = 3.2f; const float WIPE = .4f; float votedFor = -1;
    /// The podium part of the end is showing.
    public static bool Party => G.phase == Phase.Over && Time.time >= G.overAt + SPLASH;
    static bool Won => G.Me != null && G.winner >= 0 && G.Me.team == G.winner;
    static int MyPlace => G.Me == null ? 0 : G.places[T(G.Me)];
    static string EndTitle => G.winner >= 0 ? Royale.TeamName(G.winner) + " WINS!" : G.winner == Game.BOTS_WON ? "THE BOTS WIN!" : "NOBODY WINS!";
    static Color EndColor => G.winner >= 0 ? Color.Lerp(G.TeamColors[G.winner], Color.white, .15f) : Color.white;

    void Over() { float t = Time.time - G.overAt; if (t < SPLASH) Splash(t); else Results(t - SPLASH); Wipe(t - SPLASH); }

    void Splash(float t) {
        float cx = W / 2, cy = 300, k = Mathf.Clamp01(t / .28f), slam = Mathf.Lerp(3.4f, 1, k * k), shake = t > .28f ? Mathf.Exp(-(t - .28f) * 7) * 14 : 0; var c = new Vector2(cx + Mathf.Sin(t * 90) * shake, cy + Mathf.Cos(t * 77) * shake);
        Fill(new Rect(0, 0, W, H), new Color(.05f, .03f, .1f, .5f * k)); if (Won) for (int i = 0; i < 12; i++) { Tilt(new Vector2(cx, cy), i * 30 + t * 14); Fill(new Rect(cx, cy - 26, W, 52), new Color(1, .85f, .3f, .1f * k)); } GUI.matrix = baseM;
        string big = Won ? "TOP OF THE FLOCK!" : MyPlace > 1 ? "YOU CAME #" + MyPlace : EndTitle, small = Won ? G.Royale ? "The crown is yours. It's a bit big" : G.TeamNames[G.winner] + " TEAM WINS" : MyPlace > 1 ? "out of " + G.TeamsIn + " teams" : G.winner == Game.BOTS_WON ? "Every human got baa'd" : "Everyone is a kebab";
        Tilt(c, -4, slam); Fill(new Rect(cx - W, cy - 78, W * 2, 156), new Color(Dark.r, Dark.g, Dark.b, .85f * k)); Fill(new Rect(cx - W, cy - 84, W * 2, 6), Won ? Color.yellow : Pink); Fill(new Rect(cx - W, cy + 78, W * 2, 6), Won ? Color.yellow : Pink); Txt(new Rect(cx - W / 2, cy - 78, W, 156), big, 92, Won ? Color.yellow : Color.white); GUI.matrix = baseM;
        float s = Mathf.Clamp01((t - .5f) / .3f); if (s > 0) Txt(new Rect((1 - s) * (1 - s) * -W, 420, W, 50), small, 34, Won ? EndColor : Cream);
        if (!Won && G.winner >= 0 && t > 1) Txt(new Rect(0, 470, W, 36), EndTitle, 24, EndColor);
    }
    /// Pink bars slam shut over the cut to the barnyard, then open again.
    void Wipe(float u) {
        if (Mathf.Abs(u) > WIPE) return; const int n = 9; float h = H / n;
        for (int i = 0; i < n; i++) { float late = i / (float)n * .35f, k = Mathf.Clamp01((WIPE - Mathf.Abs(u)) / WIPE * 1.45f - late); if (Mathf.Abs(u) < .06f) k = 1; float w = W * Mathf.SmoothStep(0, 1, k); Fill(new Rect(u < 0 ? 0 : W - w, i * h, w, h + 1), i % 2 == 0 ? Pink : Lilac); }
    }

    static int Count(int n, float t, float from) => Mathf.RoundToInt(n * Mathf.Clamp01((t - from) / .7f)); // numbers tick up
    void Results(float t) {
        var me = G.Me; float cx = W / 2, slide = 1 - Mathf.Pow(1 - Mathf.Clamp01((t - .2f) / .5f), 3); bool rep = Event.current.type == EventType.Repaint; var cam = PlayerCtl.I ? PlayerCtl.I.cam : null;
        var stars = Barnyard.Winners();
        if (rep && cam && yard && !WheelOpen) foreach (var p in G.players.Values) if (yard.Label(p.id, out var at)) { // names over heads
            var s = cam.WorldToScreenPoint(at); if (s.z < .5f) continue; float k = Screen.height / H, x = s.x / k, y = H - s.y / k; int i = stars.IndexOf(p), fs = i == 0 ? 22 : i > 0 ? 18 : 14; float half = p.name.Length * fs * .31f + 4; if (x - half < 16 + 236 || x + half > W - 16 - 296) continue; // never half under a panel
            if (i == 0) { half = Mathf.Max(half, 50) + 8; Round(new Rect(x - half, y - 31, half * 2, 46), new Color(Dark.r, Dark.g, Dark.b, .8f), 14); Txt(new Rect(x - 110, y - 31, 220, 20), "TOP SHEEP", 13, Color.yellow); } Txt(new Rect(x - 110, y - 14, 220, 26), p.name, fs, p.id == G.myId ? Color.yellow : i >= 0 ? Color.white : Cream);
        }
        Title(52, EndTitle, 60, EndColor); Round(new Rect(cx - 160, 98, 320, 32), new Color(Dark.r, Dark.g, Dark.b, .88f), 16); Txt(new Rect(0, 100, W, 28), Won ? "You are the least bad sheep" : MyPlace > 1 ? $"You came #{MyPlace} of {G.TeamsIn}" : G.winner == Game.BOTS_WON ? "Every human got baa'd" : "Everyone is a kebab", 20, Cream);
        // left: your match, then the awards
        const float L = 236; float lx = 16 - (1 - slide) * (L + 40);
        if (me != null) {
            Box(new Rect(lx, 150, L, 206), Panel); Fill(new Rect(lx + 4, 154, L - 8, 32), G.TeamColors[T(me)]); Txt(new Rect(lx, 154, L, 32), "YOUR MATCH", 18, Color.white);
            Txt(new Rect(lx + 14, 192, 92, 62), MyPlace > 0 ? "#" + MyPlace : "OUT", MyPlace > 0 ? 50 : 32, MyPlace == 1 ? Color.yellow : Color.white); Txt(new Rect(lx + 108, 192, L - 120, 62), $"of {G.TeamsIn} teams\n{Clock(G.overAt - G.matchStart)} long", 15, Cream, TextAnchor.MiddleLeft);
            Stat(lx, 258, "KILLS", Count(me.kills, t, .5f)); if (G.Royale) Stat(lx, 288, "DAMAGE", Count((int)me.dealt, t, .8f)); else { Stat(lx, 288, "BEDS BROKEN", Count(me.beds, t, .8f)); Stat(lx, 318, "DEATHS", Count(me.deaths, t, 1.1f)); }
        }
        var awards = new List<(string, string)>(); void Award(string n, System.Func<PlayerInfo, int> by) { var b = G.players.Values.OrderByDescending(by).ThenBy(p => p.bot).ThenBy(p => p.id).FirstOrDefault(); if (b != null && by(b) > 0) awards.Add((n, b.name + "  x" + by(b))); }
        Award("MOST BONKS", p => p.kills); if (G.Royale) Award("MOST DAMAGE", p => (int)p.dealt); else { Award("BED BULLY", p => p.beds); Award("MOST BAA'D", p => p.deaths); }
        if (awards.Count > 0 && t > 1.2f) { Box(new Rect(lx, 368, L, 16 + awards.Count * 46), Panel); for (int i = 0; i < awards.Count; i++) if (t > 1.2f + i * .25f) { Txt(new Rect(lx + 16, 374 + i * 46, L - 30, 20), awards[i].Item1, 13, Color.yellow, TextAnchor.MiddleLeft); Txt(new Rect(lx + 16, 392 + i * 46, L - 30, 24), awards[i].Item2, 18, Color.white, TextAnchor.MiddleLeft); } }
        // right: everyone
        const float R = 296; float rx = W - 16 - R + (1 - slide) * (R + 40); var list = G.players.Values.OrderBy(p => G.places[T(p)]).ThenBy(p => p.team).ThenByDescending(p => p.kills).Take(24).ToList(); float rh = list.Count > 16 ? 17 : 25;
        Box(new Rect(rx, 150, R, 44 + list.Count * rh), Panel); Mini(rx, 156, "SHEEP", "K", G.Royale ? "#" : "D", G.Royale ? "DMG" : "BED", Color.yellow);
        for (int i = 0; i < list.Count; i++) { var p = list[i]; float y = 184 + i * rh; if (p.id == G.myId) Fill(new Rect(rx + 6, y + 12.5f - rh / 2, R - 12, rh), new Color(1, 1, 1, .15f)); Mini(rx, y, p.name, p.kills.ToString(), G.Royale ? (G.places[T(p)] > 0 ? G.places[T(p)].ToString() : "-") : p.deaths.ToString(), G.Royale ? p.dealt.ToString("0") : p.beds.ToString(), Color.Lerp(G.TeamColors[T(p)], Color.white, .35f)); }
        // bottom: go now, or it goes by itself
        float left = Mathf.Max(0, G.overEnds - Time.time), full = Mathf.Max(1, G.overEnds - G.overAt - SPLASH); bool voted = votedFor == G.overAt; var b0 = new Rect(cx - 170, 626, 340, 58);
        Txt(new Rect(cx - 220, 592, 440, 28), "Lobby in " + Mathf.CeilToInt(left), left < 5.5f ? 24 : 19, left < 5.5f ? Color.yellow : Color.white);
        if (voted) { Box(b0, Panel); Txt(b0, $"READY  {G.ready} / {G.readyOf}", 22, Color.white); } else if (Btn(b0, "BACK TO LOBBY", Go, 28)) { votedFor = G.overAt; Sfx.Play2D("click"); Net.ToServer(Msg.Ready); }
        Fill(new Rect(cx - 170, 694, 340, 10), Dark); Fill(new Rect(cx - 168, 696, 336 * Mathf.Clamp01(left / full), 6), left < 5.5f ? Color.yellow : Pink);
        if (!voted && G.ready > 0) Txt(new Rect(cx + 180, 640, 130, 30), $"{G.ready} / {G.readyOf} ready", 15, Cream, TextAnchor.MiddleLeft);
        if (Btn(new Rect(16, 640, 100, 44), "EMOTE (T)", Orange, 14)) OpenWheel(true); if (Btn(new Rect(W - 212, 640, 90, 44), "MENU", Lilac, 17)) OpenPause(); if (Btn(new Rect(W - 116, 640, 100, 44), "LEAVE", Bad, 17)) AskLeave();
    }
    void Stat(float x, float y, string n, int v) { Txt(new Rect(x + 16, y, 150, 28), n, 16, Cream, TextAnchor.MiddleLeft); Txt(new Rect(x + 150, y, 70, 28), v.ToString(), 21, Color.white, TextAnchor.MiddleRight); }
    void Mini(float x, float y, string a, string b, string c, string d, Color col) { Txt(new Rect(x + 14, y, 160, 25), a, 15, col, TextAnchor.MiddleLeft); Txt(new Rect(x + 172, y, 34, 25), b, 15, col); Txt(new Rect(x + 208, y, 34, 25), c, 15, col); Txt(new Rect(x + 244, y, 44, 25), d, 15, col); }

    /// -autolobby -testend dir, with two joiners: a win, a loss and a bots' win, and every way back to the lobby.
    public System.Collections.IEnumerator TestEnd(string dir) {
        WaitForSecondsRealtime S(float t) => new WaitForSecondsRealtime(t); void Pic(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); void Say(string n, bool ok) => Debug.Log($"TEST {(ok ? "pass" : "FAIL")}  {n}");
        void Wipeout(int team) { Game.I.TestBed(team); foreach (var p in G.players.Values.Where(p => p.team == team).ToList()) if (G.phase == Phase.Playing && !p.eliminated) Game.I.TestKill(p); }
        int errs = errors; { float w = 0; while (Friends < 2 && w < 30) { w += Time.unscaledDeltaTime; yield return null; } } yield return S(1); Say("two friends joined", Friends == 2);
        // 1: we win. Two friends vote, which is more than half
        Net.ToServer(Msg.Start, true); yield return S(2.5f); G.Me.kills = 7; G.Me.beds = 2; Wipeout(3); Wipeout(1); Wipeout(2); yield return S(.15f); Pic("win0"); yield return S(1); Say("we won: places " + string.Join(",", G.places.Take(4)), G.phase == Phase.Over && G.winner == 0 && G.places.Take(4).SequenceEqual(new[] { 1, 3, 2, 4 })); Pic("win1"); yield return S(1.75f); Pic("wipe"); yield return S(.9f); Pic("win2"); yield return S(1.9f); Pic("win3"); yield return S(.3f);
        Say("on the podium", Party && yard.gameObject.activeSelf && yard.Label(0, out _)); Emotes.Play(8); yield return S(.5f); Say("can emote up there", G.Me.emote == 8); Pic("win_emote"); yield return S(.3f);
        Net.ServerFrom(1, Msg.Ready); yield return S(.5f); Say($"one vote waits: {G.ready}/{G.readyOf}", G.phase == Phase.Over && G.ready == 1 && G.readyOf == 3); int map = G.mapIndex; Net.ServerFrom(2, Msg.Ready); yield return S(.4f); Say("two of three goes", G.phase == Phase.Lobby && G.mapIndex == (map + 1) % G.BATTLE_MAPS && Friends == 2); Pic("to_lobby0"); yield return S(1.6f); Pic("to_lobby1"); yield return S(.3f);
        // 2: we lose, first out. The host's button goes at once
        Net.ToServer(Msg.Start, true); yield return S(2.5f); Wipeout(0); yield return S(1.5f); Say("still going without us", G.phase == Phase.Playing); Wipeout(3); G.players[2].kills = 4; Wipeout(1); yield return S(1.3f); Say("we came last: places " + string.Join(",", G.places.Take(4)), G.phase == Phase.Over && G.winner == 2 && G.places.Take(4).SequenceEqual(new[] { 4, 2, 1, 3 })); Pic("lose1"); yield return S(5); Pic("lose2"); yield return S(.3f);
        Net.ToServer(Msg.Ready); yield return S(.4f); Say("host's button goes at once", G.phase == Phase.Lobby);
        // 3: only bots left, and nobody presses anything
        Net.ToServer(Msg.Start, true); yield return S(2.5f); for (int t = 0; t < 3; t++) Wipeout(t); yield return S(1); Say("winner " + G.winner, G.phase == Phase.Over); Pic("bots1"); float at = Time.time; yield return S(5); Pic("bots2"); while (G.phase == Phase.Over && Time.time < at + 40) yield return null; Say($"goes by itself after {Time.time - G.overAt:0}s", G.phase == Phase.Lobby && Time.time - G.overAt < 24);
        Say("no errors", errors == errs); Debug.Log("TEST end done");
    }
}
