// The battle royale's screens: what you see while playing (map, fog clock, shield, squad), the big map with the scores, and its side of the lobby.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public partial class UI {
    static readonly Color ShieldBlue = new Color(.25f, .62f, 1f), FogPurple = new Color(.72f, .5f, 1f);
    static RenderTexture ground; static Texture2D ring, arrow; Transform groundOf; // the map from above, photographed once per match

    static string UseName => Keys.Has(Act.Shop, KeyCode.E) ? "E" : Keys.One(Act.Shop); // B opens shops, but everybody's finger is on E
    // ---------- pictures ----------
    void RoyaleUpdate() {
        if (!G.Royale || G.phase != Phase.Playing || G.map == null || Royale.stage < 0) return; if (!ring) Shapes(); if (Ok(ground) && groundOf == G.map.root) return; groundOf = G.map.root;
        if (!Ok(ground)) { ground = new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32) { useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear }; ground.Create(); }
        var cam = new GameObject("MapCam").AddComponent<Camera>(); cam.enabled = false; cam.orthographic = true; cam.orthographicSize = MapHalf; cam.transform.SetPositionAndRotation(Vector3.up * 220, Quaternion.Euler(90, 0, 0)); cam.farClipPlane = 320; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = G.map.sky; cam.targetTexture = ground;
        bool fog = RenderSettings.fog; float far = QualitySettings.shadowDistance; RenderSettings.fog = false; QualitySettings.shadowDistance = 0; Royale.HideWall(true); cam.Render(); Royale.HideWall(false); RenderSettings.fog = fog; QualitySettings.shadowDistance = far; cam.targetTexture = null; DestroyImmediate(cam.gameObject);
    }
    static float MapHalf => G.map.radius + 8;
    static void Shapes() {
        const int N = 512; ring = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float d = new Vector2(x + .5f - N / 2f, y + .5f - N / 2f).magnitude; px[y * N + x] = new Color(1, 1, 1, Mathf.Clamp01(5 - Mathf.Abs(d - (N / 2f - 7)))); } ring.SetPixels32(px); ring.Apply();
        const int M = 64; arrow = new Texture2D(M, M, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; px = new Color32[M * M]; for (int y = 0; y < M; y++) for (int x = 0; x < M; x++) { float u = Mathf.Abs(x + .5f - M / 2f), v = y / (float)M, s = Mathf.Min((1 - v) * 24 - u, u * .7f + (v - .22f) * M); px[y * M + x] = Color.Lerp(new Color(.05f, .04f, .1f, 1), Color.white, s / 3 - 1); if (s < 0) px[y * M + x].a = 0; } arrow.SetPixels32(px); arrow.Apply();
    }
    static Vector2 OnMap(Vector3 p, Rect r) => new Vector2(r.x + r.width * (.5f + p.x / MapHalf / 2), r.y + r.height * (.5f - p.z / MapHalf / 2));
    void Circle(Vector3 c, float rad, Rect r, Color col) { var o = OnMap(c, r); float s = rad / MapHalf * r.width / 2 * 1.028f; if (s > 1) Img(new Rect(o.x - s, o.y - s, s * 2, s * 2), ring, col); }
    /// The valley from above with the fog's edge (purple), where it's going (white), your squad and supply drops.
    void Chart(Rect r, bool big) {
        Box(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Dark); if (Ok(ground)) Img(r, ground, Color.white); if (Royale.stage < 0) return; Royale.Fog(out var c, out float rad); Circle(c, rad, r, FogPurple); if (Royale.r1 > 0) Circle(Royale.c1, Royale.r1, r, Color.white);
        if (big) foreach (var a in G.map.areas) { var o = OnMap(a.pos, r); Txt(new Rect(o.x - 70, o.y - 10, 140, 20), a.name, 11, Color.white); }
        float d = big ? 12 : 8; foreach (var b in Royale.boxes.Values) if (b.crate && !b.open) { var o = OnMap(b.pos, r); Fill(new Rect(o.x - d / 2 - 1.5f, o.y - d / 2 - 1.5f, d + 3, d + 3), Dark); Fill(new Rect(o.x - d / 2, o.y - d / 2, d, d), Royale.RareColors[4]); }
        var eye = G.Me != null && G.Me.alive ? G.Me : PlayerCtl.I.watching ?? G.Me; if (eye == null) return; foreach (var p in G.players.Values) if (p.team == eye.team && p.alive && p != eye) { var o = OnMap(p.pos, r); Round(new Rect(o.x - d / 2 - 2, o.y - d / 2 - 2, d + 4, d + 4), Dark, 9); Round(new Rect(o.x - d / 2, o.y - d / 2, d, d), p.knocked ? Bad : Color.Lerp(G.TeamColors[T(p)], Color.white, .3f), 8); }
        { var o = OnMap(eye == G.Me ? PlayerCtl.I.transform.position : eye.pos, r); float s = big ? 24 : 18; Tilt(o, eye == G.Me ? PlayerCtl.I.yaw : eye.yaw); Img(new Rect(o.x - s / 2, o.y - s / 2, s, s), arrow, Color.yellow); GUI.matrix = baseM; }
    }

    // ---------- while playing ----------
    readonly List<(string s, Color c, float at)> got = new List<(string, Color, float)>(); Area area; float areaAt = -99;
    /// You picked something up
    public void Got(Item i, int n) { got.Add(((n > 1 ? "+" + n + " " : "+ ") + ItemNames[(int)i], Royale.RareColors[Royale.Rarity(i)], Time.time)); if (got.Count > 5) got.RemoveAt(0); }
    void RoyaleHud(PlayerInfo me, PlayerCtl pc, float cx) {
        var map = new Rect(W - 200, 14, 186, 186); bool tab = (Keys.Held(Act.Scores) || lookScores || ShowScores) && !G.shopOpen; if (!tab) Chart(map, false); if (!tab) FogClock(new Rect(W - 204, 208, 194, 44)); Count_(cx);
        if (pc == null || me == null) return; var at = me.alive ? pc.transform.position : pc.watching != null ? pc.watching.pos : Vector3.zero;
        // walked in somewhere
        Area now = null; float best = 1; foreach (var a in G.map.areas) { var d = a.pos - at; d.y = 0; float f = d.magnitude / a.radius; if (f < best && !me.gliding) { best = f; now = a; } } if (now != null && now != area) { area = now; if (Time.time > areaAt + 4) { areaAt = Time.time; if (me.alive) Sfx.Play2D("area"); } }
        float t = Time.time - areaAt; if (area != null && me.alive && t < 5 && Time.time > G.bannerUntil && !tab) { float al = Mathf.Clamp01(t * 3) * Mathf.Clamp01(5 - t); Txt(new Rect(0, 96, W, 44), area.name, 34, new Color(1, .93f, .7f, al)); Txt(new Rect(0, 136, W, 26), area.tagline, 17, new Color(1, 1, 1, al * .95f)); }
        if (Royale.InFog(at) && !me.gliding && (me.alive || pc.watching != null)) { Edge(new Color(.55f, .25f, .9f, .4f + .15f * Mathf.Sin(Time.time * 5)), 120); if (me.alive) { Txt(new Rect(0, 176, W, 40), "THE WOLF FOG HAS YOU", 30, FogPurple); Txt(new Rect(0, 212, W, 26), $"-{Royale.Hurt:0} health a second. Safe ground: {Mathf.CeilToInt(Royale.FogDepth(at))} m", 18, Color.white); } }
        if (!Royale.Solo) Squad(me);
        for (int i = 0; i < got.Count; i++) { float age = Time.time - got[i].at; if (age > 2.5f) { got.RemoveAt(i--); continue; } var c = got[i].c; c.a = Mathf.Clamp01((2.5f - age) * 2); Txt(new Rect(cx + 60, 420 + i * 22, 260, 24), got[i].s, 17, c, TextAnchor.MiddleLeft); }
        if (tab) { Chart(new Rect(cx - 510, 96, 500, 500), true); RoyaleScores(cx + 10, 92); }
    }
    void FogClock(Rect r) {
        if (Royale.stage < 0) return; bool on = Royale.Closing, last = Royale.stage == Royale.Stages.Length - 1; float left = (on ? Royale.to : Royale.from) - Time.time; bool soon = !on && left < 15;
        Round(r, new Color(.08f, .07f, .12f, .8f), 10); Txt(new Rect(r.x, r.y + 2, r.width, 20), left <= 0 ? "NOWHERE IS SAFE" : on ? "THE FOG IS CLOSING" : last ? "FINAL CIRCLE CLOSES IN" : "FOG MOVES IN", 12, on || soon ? FogPurple : Cream); if (left > 0) Txt(new Rect(r.x, r.y + 18, r.width, 26), Clock(left), 21, on || soon ? new Color(1, .6f, 1) : Color.white);
    }
    /// How many are left, and how you're doing
    void Count_(float cx) {
        bool solo = Royale.Solo; string a = Royale.SheepLeft.ToString(), b = Royale.TeamsLeft.ToString(), k = (G.Me?.kills ?? 0).ToString(); float w = solo ? 190 : 285, x = cx - w / 2; Round(new Rect(x, 12, w, 48), new Color(.08f, .07f, .12f, .8f), 12); int n = solo ? 2 : 3;
        for (int i = 0; i < n; i++) { float px = x + i * w / n; Txt(new Rect(px, 13, w / n, 30), i == 0 ? a : i == n - 1 ? k : b, 24, i == 0 ? Color.white : i == n - 1 ? Color.yellow : Cream); Txt(new Rect(px, 39, w / n, 16), i == 0 ? "SHEEP LEFT" : i == n - 1 ? "YOUR KILLS" : "FLOCKS LEFT", 10, Cream); }
        if (G.Practice) Txt(new Rect(0, 62, W, 24), Net.isHost ? "Practice. End it from the Esc menu" : "Practice. The host can end it", 16, Color.yellow);
    }
    void Squad(PlayerInfo me) {
        int n = 0; foreach (var p in G.players.Values) { if (p.team != me.team || p == me) continue; float y = 16 + n++ * 46; var c = Color.Lerp(G.TeamColors[T(p)], Color.white, .4f); Round(new Rect(14, y, 196, 40), new Color(.08f, .07f, .12f, .72f), 8); Txt(new Rect(24, y + 2, 176, 20), p.name, 14, p.alive ? c : Grey, TextAnchor.MiddleLeft);
            if (!p.alive) { Txt(new Rect(24, y + 2, 176, 20), "MUTTON", 12, Bad, TextAnchor.MiddleRight); continue; } if (p.knocked) Txt(new Rect(24, y + 2, 176, 20), Mathf.CeilToInt(Mathf.Max(0, p.bleedAt - Time.time)) + " s  HELP!", 13, Bad, TextAnchor.MiddleRight); else if (p.gliding) Txt(new Rect(24, y + 2, 176, 20), "gliding", 12, Cream, TextAnchor.MiddleRight);
            Fill(new Rect(24, y + 23, 176, 5), new Color(0, 0, 0, .6f)); Fill(new Rect(24, y + 23, 176 * p.shield / 100f, 5), ShieldBlue); Fill(new Rect(24, y + 29, 176, 6), new Color(0, 0, 0, .6f)); Fill(new Rect(24, y + 29, 176 * Mathf.Clamp01(p.hp / 100f), 6), p.knocked ? Bad : HpColor(p.hp / 100f)); }
        // where they are when you need to find them
        var cam = PlayerCtl.I.cam; float k = Screen.height / H; foreach (var p in G.players.Values) if (p.team == me.team && p != me && p.alive && p.knocked && me.alive) { var s = cam.WorldToScreenPoint(p.pos + Vector3.up * 1.4f); if (s.z < .5f) continue; float x = Mathf.Clamp(s.x / k, 40, W - 40), y = Mathf.Clamp(H - s.y / k, 90, 560); Round(new Rect(x - 44, y - 13, 88, 26), Bad, 8); Txt(new Rect(x - 44, y - 13, 88, 26), $"HELP {(p.pos - me.pos).magnitude:0} m", 13, Color.white); }
    }
    /// Health, shield, hat, seven slots, the grapple and whatever your hooves could do right now. In place of Vitals.
    void RoyaleVitals(PlayerInfo me, PlayerCtl pc, float cx) {
        float hp = Mathf.Clamp01(me.hp / 100f); if (pc == null) return; string use = UseName;
        if (me.gliding) { Txt(new Rect(0, 500, W, 34), "Steer to a good spot", 26, Color.white); Txt(new Rect(0, 534, W, 26), "Hold " + Keys.One(Act.Crouch) + " to dive. First come, first loot", 17, Cream); }
        if (me.knocked) { Edge(new Color(.8f, .05f, .1f, .5f), 130); Title(250, "KNOCKED OVER", 60, Bad); Txt(new Rect(0, 310, W, 30), "Crawl to a squadmate. They can help you up", 20, Color.white); Txt(new Rect(0, 342, W, 40), Mathf.CeilToInt(Mathf.Max(0, me.bleedAt - Time.time)).ToString(), 34, Color.yellow); }
        Box(new Rect(20, 660, 290, 40), new Color(.25f, .1f, .12f)); Fill(new Rect(24, 664, 282 * hp, 32), me.knocked ? Bad : HpColor(hp)); Txt(new Rect(20, 660, 290, 40), Mathf.Max(0, me.hp) + " HP", 23, Color.white);
        Box(new Rect(20, 622, 290, 34), new Color(.08f, .13f, .25f)); Fill(new Rect(24, 626, 282 * me.shield / 100f, 26), ShieldBlue); Txt(new Rect(20, 622, 290, 34), me.shield > 0 ? me.shield + " SHIELD" : "NO SHIELD", me.shield > 0 ? 19 : 14, me.shield > 0 ? Color.white : new Color(1, 1, 1, .5f));
        if (me.helmet > 0) { Round(new Rect(20, 568, 128, 48), new Color(.08f, .07f, .12f, .8f), 10); var ic = Icon(me.hat == 1 ? Item.Bucket : Item.Helm, 1); if (ic) Img(new Rect(24, 570, 44, 44), ic, Color.white, ScaleMode.ScaleToFit); for (int i = 0; i < Royale.HatHits(me.hat); i++) Round(new Rect(74 + i * 23, 584, 18, 16), i < me.helmet ? new Color(.8f, .85f, .92f) : new Color(1, 1, 1, .15f), 4); }

        const float sw = 66; float x = Mathf.Max(cx - 7 * sw / 2, 320);
        for (int n = 0; n < 7; n++, x += sw) {
            var it = n == 0 ? Item.Bat : n < 3 ? pc.Slot(n - 1) : n < 6 ? Item.Bandage + (n - 3) : pc.Throwable; bool off = n > 0 && it == Item.Bat || me.items[(int)it] <= 0, sel = !off && pc.held == it; var rare = Royale.RareColors[Royale.Rarity(it)]; var r = new Rect(x, sel ? 632 : 642, sw - 5, 60);
            if (sel) Round(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Color.white, 10); Round(r, new Color(.1f, .1f, .16f, off ? .5f : 1), 8); if (!off && n > 0) { Round(r, new Color(rare.r, rare.g, rare.b, .45f), 8); Fill(new Rect(r.x + 6, r.yMax - 5, r.width - 12, 3), rare); }
            string key = Keys.Hotbar[n]; Txt(new Rect(r.x + 6, r.y + 3, r.width - 8, 18), key, key.Length < 3 ? 13 : key.Length < 8 ? 11 : 9, off ? new Color(1, 1, 1, .55f) : Color.yellow, TextAnchor.UpperLeft); if (off && (n < 3 || n == 6)) continue;
            var ic = Icon(it, 1); var tint = off ? new Color(1, 1, 1, .22f) : Color.white; if (ic) Img(new Rect(r.x + 8, r.y + 8, r.width - 16, 44), ic, tint, ScaleMode.ScaleToFit); else Txt(new Rect(r.x, r.y + 14, r.width, 34), ItemNames[(int)it], 11, tint); if (n >= 3 && !off) Txt(new Rect(r.x, r.y + 38, r.width - 5, 18), me.items[(int)it].ToString(), 15, Color.white, TextAnchor.LowerRight);
        }
        if (me.gliding || me.knocked) return;
        // right: the gun, and the grapple's wait
        var gun = G.Gun(pc.held); int h = (int)pc.held; Txt(new Rect(W - 260, 648, 240, 54), gun != null ? pc.ammo + " / " + gun.mag : pc.held == Item.Bat ? "BONK" : "x" + me.items[h], 40, gun != null && pc.ammo == 0 ? Bad : Color.white, TextAnchor.MiddleRight); Txt(new Rect(W - 260, 622, 240, 28), pc.held == Item.Bat ? G.MeleeOf(me).name : ItemNames[h], 19, gun != null ? Color.Lerp(Royale.RareColors[Royale.Rarity(pc.held)], Color.white, .25f) : Cream, TextAnchor.MiddleRight);
        if (me.items[(int)Item.Grapple] > 0) { var r = new Rect(W - 176, 578, 156, 36); float wait = pc.HookLeft; Round(r, new Color(.08f, .07f, .12f, .8f), 9); if (wait > 0) Round(new Rect(r.x, r.y, r.width * (1 - wait / Royale.HOOK_WAIT), r.height), new Color(.5f, .35f, .2f, .8f), 9); Txt(r, wait > 0 ? "GRAPPLE  " + Mathf.CeilToInt(wait) : "GRAPPLE  READY", 14, wait > 0 ? Cream : Color.yellow); }
        // middle: what's going on, or what you could do
        void Bar(string s, float f, Color c) { var r = new Rect(cx - 120, 410, 240, 30); Box(r, Panel); Fill(new Rect(r.x + 4, r.y + 4, (r.width - 8) * f, r.height - 8), c); Txt(r, s, 16, Color.white); }
        void Hint(string s, Color c) { float w = Mathf.Max(200, s.Length * 11 + 80); Round(new Rect(cx - w / 2, 456, w, 38), new Color(.08f, .07f, .12f, .85f), 10); Txt(new Rect(cx - w / 2, 456, w, 38), $"[{use}]  {s}", 19, c); }
        if (pc.useAt >= 0) Bar(pc.held == Item.Bandage ? "BANDAGING" : "GLUG GLUG", pc.UseFrac, pc.held == Item.Bandage ? Go : ShieldBlue); else if (pc.helpAt >= 0) Bar("HELPING THEM UP", pc.HelpFrac, Go); else if (pc.reloading) Bar("RELOADING", pc.reloadFrac, Pink); else if (Royale.Heals(pc.held) && pc.canHelp == null && pc.canOpen == null && pc.canSwap == null) Txt(new Rect(0, 456, W, 30), Royale.CanUse(me, pc.held) ? "Hold " + Keys.One(Act.Fire).ToLowerInvariant() : pc.held == Item.Bandage ? "You're in one piece already" : pc.held == Item.Mini && me.shield < 100 ? "Mini shields only go up to 50" : "Your shield is full", 18, Cream);
        if (pc.helpAt < 0 && use != "") { if (pc.canHelp != null) Hint("Hold: help " + pc.canHelp.name + " up", Go); else if (pc.canOpen != null) Hint(pc.canOpen.crate ? "Open the supply drop" : "Open", Color.yellow); else if (pc.canSwap != null) { var i = pc.canSwap.item; Hint("Swap for " + ItemNames[(int)i], Color.Lerp(Royale.RareColors[Royale.Rarity(i)], Color.white, .2f)); } }
    }
    void RoyaleScores(float x, float y) {
        var list = G.players.Values.OrderBy(p => p.eliminated ? 1 : 0).ThenByDescending(p => p.kills).ThenByDescending(p => p.dealt).Take(24).ToList(); float rh = list.Count > 17 ? 18 : 25; Box(new Rect(x, y, 500, 82 + list.Count * rh), Panel); void Line(float ry, string a, string b, string c, Color col) { Txt(new Rect(x + 18, ry, 300, 25), a, 16, col, TextAnchor.MiddleLeft); Txt(new Rect(x + 320, ry, 70, 25), b, 16, col); Txt(new Rect(x + 392, ry, 90, 25), c, 16, col); }
        Line(y + 8, "SHEEP", "KILLS", "DAMAGE", Color.yellow); for (int i = 0; i < list.Count; i++) { var p = list[i]; float ry = y + 36 + i * rh; if (p.id == G.myId) Fill(new Rect(x + 6, ry + 12.5f - rh / 2, 488, rh), new Color(1, 1, 1, .15f)); Line(ry, p.name + (p.bot ? " [bot]" : "") + (p.eliminated ? " (mutton)" : p.knocked ? " (down)" : ""), p.kills.ToString(), p.dealt.ToString("0"), p.eliminated ? Grey : Color.Lerp(G.TeamColors[T(p)], Color.white, .35f)); }
        Txt(new Rect(x + 14, y + 40 + list.Count * rh, 472, 36), BattleRules.Now.Summary, 13, Color.yellow);
    }

    // ---------- the lobby: teams on the left, what this is on the right ----------
    void RoyaleLobby(float x0, float L, List<PlayerInfo> all) {
        int size = BattleRules.Next.SquadSize, teams = G.TeamCount, total = Mathf.Max(BattleRules.Next.Flock, all.Count);
        if (size == 1) {
            Box(new Rect(16, 60, L, 60 + Mathf.Max(3, all.Count) * 21), Panel); Fill(new Rect(20, 64, L - 8, 30), Pink); Txt(new Rect(16, 64, L, 30), "EVERY SHEEP FOR ITSELF", 14, Color.white); for (int i = 0; i < all.Count && i < 24; i++) Txt(new Rect(28, 98 + i * 21, L - 24, 20), all[i].name, 15, all[i].id == G.myId ? Color.yellow : Color.white, TextAnchor.MiddleLeft);
        } else {
            const float TOP = 60, ROOM = 500; float h = Mathf.Min(120, (ROOM - (teams - 1) * 5) / teams); bool tight = h < 34 + size * 19;
            for (int t = 0; t < teams; t++) {
                float y = TOP + t * (h + 5); bool mineTeam = G.Me != null && G.Me.team == t; var r = new Rect(16, y, L, h); var there = all.Where(p => p.team == t).ToList(); if (mineTeam) Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Color.yellow); Box(r, Panel); float bar = tight ? h < 40 ? 16 : 20 : 28; Fill(new Rect(20, y + 4, L - 8, bar), G.TeamColors[t]);
                Txt(new Rect(28, y + 4, 120, bar), G.TeamNames[t], tight ? 13 : 18, Color.white, TextAnchor.MiddleLeft); if (mineTeam) Txt(new Rect(130, y + 4, L - 132, bar), "YOU", 13, Color.white, TextAnchor.MiddleRight); else if (there.Count >= size) Txt(new Rect(130, y + 4, L - 132, bar), "FULL", 12, Color.white, TextAnchor.MiddleRight); else if (Btn(new Rect(L - 56, y + 5, 64, bar - 2), "JOIN", Go, tight ? 11 : 13)) Net.ToServer(Msg.PickTeam, t);
                string who = there.Count == 0 ? BattleRules.Next.Flock > all.Count ? "just bots" : "empty" : null; if (tight) { if (h > 28) Txt(new Rect(28, y + bar + 3, L - 24, h - bar - 4), who ?? string.Join(", ", there.Select(p => p.name)), h < 40 ? 11 : 12, who != null ? Cream : Color.white, TextAnchor.MiddleLeft); } else if (who != null) Txt(new Rect(28, y + 36, L - 24, 20), who, 14, Cream, TextAnchor.MiddleLeft); else for (int i = 0; i < there.Count; i++) Txt(new Rect(28, y + 34 + 19.5f * i, L - 24, 20), there[i].name, 15, there[i].id == G.myId ? Color.yellow : Color.white, TextAnchor.MiddleLeft);
            }
        }
        var m = new Rect(x0, 60, L, 92); Fill(new Rect(m.x - 4, m.y - 4, m.width + 8, m.height + 8), Color.yellow); Box(m, new Color(.45f, .35f, .65f)); Txt(new Rect(x0 + 6, 66, L - 12, 26), G.MapNames[G.ROYALE_MAP], 19, Color.white); Txt(new Rect(x0 + 10, 92, L - 20, 34), "A castle, a dragon (some of it), and fog full of wolves.", 12, Cream); Txt(new Rect(x0 + 6, 128, L - 12, 18), total + " SHEEP, " + (size == 1 ? "NO FRIENDS" : teams + (size == 2 ? " PAIRS" : " FLOCKS")), 12, Color.yellow);
        string use = UseName, tips = "Glide in. Walk over things to take them, " + use + " opens chests and swaps guns.\n\nBlue is shield, it goes first. Drink it. Bandages mend the rest.\n\nA helmet stops a headshot. A bucket stops one, a knight's helm three.\n\nThe grapple is one big yank, then a long wait. Falling hurts.\n\n" + (size > 1 ? "Squadmate down? Hold " + use + " next to them.\n\n" : "") + "Stay inside the circle. The fog bites harder every time.";
        var c = new Rect(x0, 164, L, 454); Box(c, Panel); Txt(new Rect(x0, 170, L, 26), "HOW TO BE LAST", 17, Color.yellow); Txt(new Rect(x0 + 14, 202, L - 26, 410), tips, 14, Color.white, TextAnchor.UpperLeft);
    }
}
