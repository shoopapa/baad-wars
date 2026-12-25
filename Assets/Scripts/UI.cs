using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// Everything 2D. IMGUI, virtual height 720.
public partial class UI : MonoBehaviour { // the shop and hurt arrows are in ShopUI.cs
    const float H = 720;
    static readonly Color Dark = new Color(.08f, .07f, .12f), Panel = new Color(.2f, .18f, .3f, .94f), Pink = new Color(1f, .45f, .7f), Cream = new Color(1f, .96f, .85f), Go = new Color(.35f, .8f, .3f), Bad = new Color(.9f, .3f, .3f), Grey = new Color(.4f, .4f, .46f);
    static readonly string[] ItemNames = { "Bat", "Pistol", "Smg", "Shotgun", "Rifle", "Sniper", "Wool", "Frag", "Smoke", "Pearl", "Sheep Bomb", "Grapple" };
    static readonly string[] ResNames = { "IRON", "GOLD", "DIAMOND" };
    static readonly Color[] MapCols = { new Color(.3f, .65f, .9f), new Color(.75f, .5f, .3f), new Color(.5f, .35f, .8f), new Color(.35f, .5f, .72f) };
    static readonly string[] MapBlurbs = { "Moist. Very moist.", "Health and safety left.", "The eggs are load-bearing.", "Red vs Blue. Snow mercy." };

    GUIStyle st, field; Matrix4x4 baseM; float W;
    string playerName, ip = ""; int tag, lastHp = 100; float flashUntil; Phase lastPhase = Phase.Menu; bool lastShop;

    public static UI I;
    void Awake() {
        I = this;         playerName = PlayerPrefs.GetString("name", ""); if (playerName == "") playerName = "Sheep" + Random.Range(100, 999);
        LoadSettings(); ip = PlayerPrefs.GetString("ip", ""); tag = Random.Range(0, Tags.Length);
    }

    // ---------- input ----------
    void Update() {
        PauseUpdate();
        var me = G.Me; var pc = PlayerCtl.I;
        bool canShop = G.phase == Phase.Playing && me != null && me.alive && pc != null && pc.nearShop && !Paused;
        if (!canShop) G.shopOpen = false;
        else if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.E)) G.shopOpen = !G.shopOpen;
        else if (Input.GetKeyDown(KeyCode.Escape)) G.shopOpen = false;
        if (G.phase == Phase.Playing) BuildIcons();
        BoothUpdate(); EmoteUpdate(); MenuUpdate();
        if (G.shopOpen) ShopKeys();

        // the cursor is only touched when something changes, so PlayerCtl can manage it in between
        if (G.phase != lastPhase || G.shopOpen != lastShop) {
            bool play = G.phase == Phase.Playing && !G.shopOpen && !Paused;
            Cursor.lockState = play ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !play;
            lastPhase = G.phase; lastShop = G.shopOpen;
        }
        if (me != null) { if (me.alive && me.hp < lastHp) flashUntil = Time.time + .5f; lastHp = me.hp; }
    }

    // ---------- drawing helpers ----------
    void Fill(Rect r, Color c) {
        if (GUI.matrix == baseM) { float k = Screen.height / H; r = Rect.MinMaxRect(Mathf.Round(r.xMin * k) / k, Mathf.Round(r.yMin * k) / k, Mathf.Round(r.xMax * k) / k, Mathf.Round(r.yMax * k) / k); } // whole pixels, so neighbours always touch
        var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }
    void Box(Rect r, Color c, float b = 4) { Fill(r, Dark); Fill(new Rect(r.x + b, r.y + b, r.width - b * 2, r.height - b * 2), c); }
    void Txt(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool rich = false) {
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(s)) return;
        st.fontSize = size; st.alignment = a; st.richText = rich;
        string plain = rich && s.IndexOf('<') >= 0 ? Regex.Replace(s, "<[^>]*>", "") : s;
        float o = Mathf.Max(1.2f, size * .06f);
        st.normal.textColor = new Color(0, 0, 0, c.a);
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) if (x != 0 || y != 0) GUI.Label(new Rect(r.x + x * o, r.y + y * o, r.width, r.height), plain, st);
        st.normal.textColor = c; GUI.Label(r, s, st);
    }
    bool Btn(Rect r, string s, Color c, int size = 24, bool on = true) {
        bool hover = on && GUI.enabled && r.Contains(Event.current.mousePosition);
        if (!on) c = Color.Lerp(c, Grey, .75f);
        if (hover) { c = Color.Lerp(c, Color.white, .3f); r = new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4); }
        Fill(new Rect(r.x + 4, r.y + 5, r.width, r.height), new Color(0, 0, 0, .4f)); Box(r, c); Txt(r, s, size, on ? Color.white : new Color(.75f, .75f, .75f));
        return GUI.Button(r, GUIContent.none, GUIStyle.none) && on;
    }
    string Field(Rect r, string s, int max) { Box(r, Cream); return GUI.TextField(r, s ?? "", max, field); }
    void Tilt(Vector2 p, float deg, float scale = 1) {
        GUI.matrix = baseM * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, deg), new Vector3(scale, scale, 1)) * Matrix4x4.Translate(-p);
    }
    void Title(float y, string s, int size, Color c) {
        float t = Time.unscaledTime; Tilt(new Vector2(W / 2, y), -3 + Mathf.Sin(t * 2) * 2.5f, 1 + Mathf.Sin(t * 3.1f) * .03f);
        Txt(new Rect(0, y - size, W, size * 2), s, size, c); GUI.matrix = baseM;
    }
    void Edge(Color c, float depth) {
        const int n = 8; float s = depth / n;
        for (int i = 0; i < n; i++) {
            var k = c; k.a *= 1 - i / (float)n; float d = i * s;
            Fill(new Rect(d, d, W - 2 * d, s), k); Fill(new Rect(d, H - d - s, W - 2 * d, s), k);
            Fill(new Rect(d, d + s, s, H - 2 * d - 2 * s), k); Fill(new Rect(W - d - s, d + s, s, H - 2 * d - 2 * s), k);
        }
    }
    static string Clock(float s) { int i = Mathf.Max(0, Mathf.CeilToInt(s)); return (i / 60) + ":" + (i % 60).ToString("00"); }
    static int T(PlayerInfo p) => Mathf.Clamp(p.team, 0, 3);

    void OnGUI() {
        if (st == null) {
            st = new GUIStyle { fontStyle = FontStyle.Bold, wordWrap = true, clipping = TextClipping.Overflow };
            field = new GUIStyle { fontStyle = FontStyle.Bold, fontSize = 24, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12, 12, 4, 4), clipping = TextClipping.Clip };
            field.normal.textColor = field.focused.textColor = field.hover.textColor = field.active.textColor = Dark;
        }
        GUI.skin.settings.cursorColor = Dark;
        float k = Screen.height / H; W = Screen.width / k;
        baseM = Matrix4x4.Scale(new Vector3(k, k, 1)); GUI.matrix = baseM;
        bool ui = !Paused; GUI.enabled = ui;
        switch (G.phase) {
            case Phase.Menu: if (dressing) Wardrobe(); else if (!Paused) Menu(); break;
            case Phase.Lobby: if (dressing) Wardrobe(); else { GUI.enabled = ui && !WheelOpen; Lobby(); GUI.enabled = true; DrawWheel(); } break;
            case Phase.Playing:
                if (Event.current.type == EventType.Repaint) { Hud(); DrawWheel(); }
                if (G.shopOpen) Shop();
                break;
            case Phase.Over: GUI.enabled = ui && !WheelOpen; Over(); GUI.enabled = true; DrawWheel(); break;
        }
        GUI.enabled = true; if (Paused) DrawPause();
    }

    // ---------- the wardrobe's wallpaper; the menu itself is in MainMenuUI.cs ----------
    void Backdrop() {
        Fill(new Rect(0, 0, W, H), new Color(.36f, .7f, .95f)); Fill(new Rect(0, H * .72f, W, H), new Color(.42f, .78f, .35f));
        for (int i = 0; i < 7; i++) { // drifting box sheep
            float x = Mathf.Repeat(i * 260 + Time.unscaledTime * (20 + i * 6), W + 160) - 120, y = H * .74f + (i % 3) * 55 - Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4 + i)) * 14;
            Fill(new Rect(x + 12, y + 40, 8, 18), Dark); Fill(new Rect(x + 50, y + 40, 8, 18), Dark);
            Box(new Rect(x, y, 70, 44), Color.white); Box(new Rect(x + 58, y - 6, 28, 28), Dark); Fill(new Rect(x + 74, y + 2, 6, 6), Color.white);
        }
    }

    // ---------- HUD ----------
    void Hud() {
        var me = G.Me; var pc = PlayerCtl.I; float cx = W / 2, cy = H / 2;
        if (me != null && me.alive) {
            if (pc != null && me.emote < 0) Aim(pc, cx, cy); else if (me.emote >= 0) Txt(new Rect(0, 560, W, 28), "Move or attack to stop", 17, Cream);
            HurtArrows(pc, cx, cy);
            if (me.Invuln) { Edge(new Color(.2f, .95f, 1f, .4f), 70); Txt(new Rect(0, 470, W, 40), "INVINCIBLE " + (me.invulnUntil - Time.time).ToString("0.0"), 30, new Color(.3f, 1f, 1f)); }
            if (Time.time < flashUntil) Edge(new Color(1f, .05f, .05f, .7f * (flashUntil - Time.time) / .5f), 110);
            if (!G.shopOpen) Vitals(me, pc);
            if (pc != null && pc.nearShop && !G.shopOpen) Txt(new Rect(0, 520, W, 36), "[B]  Shop", 26, Color.yellow);
        } else if (me != null && pc != null && pc.watching != null) Spectating(me, pc, cx, cy);
        else if (me != null) {
            Fill(new Rect(0, 0, W, H), new Color(.25f, 0, .05f, me.eliminated ? .15f : .45f));
            if (me.eliminated) Txt(new Rect(0, 560, W, 60), "BED GONE. SPECTATING", 40, Bad);
            else { Title(270, "YOU GOT BAA'D", 84, Bad); Txt(new Rect(0, 365, W, 50), "Respawning in " + Mathf.Max(0, me.respawnAt - Time.time).ToString("0.0"), 34, Color.white); }
        }
        if (G.shopOpen) return;
        TopStrip();
        for (int n = 0, i = G.feed.Count - 1; i >= 0 && n < 5; i--, n++) Txt(new Rect(W - 440, 14 + n * 26, 424, 26), G.feed[i], 17, Color.white, TextAnchor.MiddleRight, true);
        if (Time.time < G.bannerUntil && !string.IsNullOrEmpty(G.banner)) {
            Tilt(new Vector2(cx, 190), Mathf.Sin(Time.time * 5) * 2, 1 + Mathf.Abs(Mathf.Sin(Time.time * 6)) * .05f);
            Txt(new Rect(40, 120, W - 80, 140), G.banner, 50, Color.yellow, TextAnchor.MiddleCenter, true); GUI.matrix = baseM;
        }
        if (Input.GetKey(KeyCode.Tab) && !G.shopOpen) Scores(150);
    }
    void Spectating(PlayerInfo me, PlayerCtl pc, float cx, float cy) { // seeing through someone else's eyes
        var p = pc.watching; Aim(pc, cx, cy); if (p.Invuln) Edge(new Color(.2f, .95f, 1f, .4f), 70);
        if (me.eliminated) Txt(new Rect(0, 116, W, 34), "BED GONE. YOU'RE OUT", 24, Bad); else Txt(new Rect(0, 116, W, 34), "Respawning in " + Mathf.Max(0, me.respawnAt - Time.time).ToString("0.0"), 24, Color.white);
        float w = 440, x = cx - w / 2, hp = Mathf.Clamp01(p.hp / 100f); Box(new Rect(x, 604, w, 92), Panel); Fill(new Rect(x + 4, 608, 10, 84), G.TeamColors[T(p)]);
        var f = Face(p.skin, T(p)); if (f) GUI.DrawTexture(new Rect(x + 20, 612, 76, 76), f);
        Txt(new Rect(x + 104, 608, 320, 18), p.team == me.team ? "SPECTATING" : "SPECTATING (your team is out)", 12, Cream, TextAnchor.MiddleLeft); Txt(new Rect(x + 104, 624, 200, 32), p.name, 24, Color.Lerp(G.TeamColors[T(p)], Color.white, .35f), TextAnchor.MiddleLeft);
        Txt(new Rect(x + 290, 626, 136, 28), p.held == Item.Bat ? G.MeleeOf(p).name : ItemNames[(int)p.held], 16, Cream, TextAnchor.MiddleRight);
        Fill(new Rect(x + 104, 662, 322, 24), new Color(.25f, .1f, .12f)); Fill(new Rect(x + 104, 662, 322 * hp, 24), Color.Lerp(Bad, Go, hp)); Txt(new Rect(x + 104, 662, 322, 24), Mathf.Max(0, p.hp) + " HP", 16, Color.white);
        if (PlayerCtl.Watchable().Count > 1) Txt(new Rect(0, 574, W, 26), "Left click: next    Right click: previous", 16, Color.white);
    }
    void Aim(PlayerCtl pc, float cx, float cy) {
        if (pc.scoped) {
            float r = 330; Fill(new Rect(0, 0, cx - r, H), Color.black); Fill(new Rect(cx + r, 0, W - cx - r, H), Color.black);
            Fill(new Rect(cx - r, 0, r * 2, cy - r), Color.black); Fill(new Rect(cx - r, cy + r, r * 2, H - cy - r), Color.black);
            Fill(new Rect(cx - r, cy - .75f, r * 2, 1.5f), Color.black); Fill(new Rect(cx - .75f, cy - r, 1.5f, r * 2), Color.black); Fill(new Rect(cx - 1.5f, cy - 1.5f, 3, 3), Color.red);
        } else if (!G.shopOpen) {
            float fov = pc.cam != null ? pc.cam.fieldOfView : 80;
            float g = 4 + Mathf.Min(200, Mathf.Tan(Mathf.Clamp(pc.spreadNow, 0, 40) * Mathf.Deg2Rad) / Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * H / 2);
            for (int p = 0; p < 2; p++) {
                float e = p == 0 ? 1.5f : 0, l = 10 + e * 2, w = 3 + e * 2; var c = p == 0 ? Color.black : Color.white;
                Fill(new Rect(cx - g - 10 - e, cy - w / 2, l, w), c); Fill(new Rect(cx + g - e, cy - w / 2, l, w), c);
                Fill(new Rect(cx - w / 2, cy - g - 10 - e, w, l), c); Fill(new Rect(cx - w / 2, cy + g - e, w, l), c);
            }
        }
        if (Time.time < pc.hitmarkerUntil) {
            var c = pc.hitmarkerHead ? Color.red : Color.white; float s = pc.hitmarkerHead ? 16 : 12;
            for (int i = 0; i < 4; i++) { Tilt(new Vector2(cx, cy), 45 + i * 90); Fill(new Rect(cx + 7, cy - 2.5f, s + 2, 5), Color.black); Fill(new Rect(cx + 8, cy - 1.5f, s, 3), c); }
            GUI.matrix = baseM;
        }
    }
    void Vitals(PlayerInfo me, PlayerCtl pc) {
        float hp = Mathf.Clamp01(me.hp / 100f);
        Box(new Rect(20, 654, 290, 46), new Color(.25f, .1f, .12f)); Fill(new Rect(24, 658, 282 * hp, 38), Color.Lerp(Bad, Go, hp));
        Txt(new Rect(20, 654, 290, 46), Mathf.Max(0, me.hp) + " HP", 26, Color.white);
        for (int i = 0; i < 3; i++) { Box(new Rect(20 + i * 98, 606, 92, 40), Panel, 3); Fill(new Rect(28 + i * 98, 618, 16, 16), G.ResColors[i]); Txt(new Rect(48 + i * 98, 606, 60, 40), me.res[i].ToString(), 22, G.ResColors[i]); }

        const float sw = 66; float x = Mathf.Max(W / 2 - 7 * sw / 2, 320); var gunItem = pc != null ? pc.GunSlot : Item.Pistol; // fixed slots, same numbers as the shop
        for (int n = 0; n < 7; n++, x += sw) {
            var it = n == 0 ? Item.Bat : n == 1 ? gunItem : Item.Wool + (n - 2); int have = me.items[(int)it]; bool sel = pc != null && pc.held == it, off = have <= 0;
            var r = new Rect(x, sel ? 632 : 642, sw - 5, 60); Round(r, sel ? Pink : new Color(.1f, .1f, .16f, off ? .35f : .85f), 8);
            Txt(new Rect(r.x + 6, r.y + 3, 24, 18), (n + 1).ToString(), 13, off ? new Color(1, 1, 1, .35f) : Color.yellow, TextAnchor.UpperLeft); if (off) continue;
            var ic = Icon(it, G.LookTier(me, it)); if (ic) GUI.DrawTexture(new Rect(r.x + 8, r.y + 8, r.width - 16, 44), ic, ScaleMode.ScaleToFit); else Txt(new Rect(r.x, r.y + 14, r.width, 34), ItemNames[(int)it], 12, Color.white);
            if (n >= 2) Txt(new Rect(r.x, r.y + 40, r.width - 5, 18), have.ToString(), 15, Color.white, TextAnchor.LowerRight);
        }
        if (pc == null) return;
        var gun = G.Gun(pc.held); int h = (int)pc.held;
        string big = gun != null ? pc.ammo + " / " + gun.mag : pc.held == Item.Bat ? "BONK" : h < me.items.Length ? "x" + me.items[h] : "";
        Txt(new Rect(W - 260, 640, 240, 60), big, 44, gun != null && pc.ammo == 0 ? Bad : Color.white, TextAnchor.MiddleRight);
        Txt(new Rect(W - 260, 612, 240, 30), pc.held == Item.Bat ? G.MeleeOf(me).name : h < ItemNames.Length ? ItemNames[h] : "", 20, Cream, TextAnchor.MiddleRight);
        if (pc.reloading) {
            var r = new Rect(W / 2 - 110, 410, 220, 28); Box(r, Panel); Fill(new Rect(r.x + 4, r.y + 4, (r.width - 8) * Mathf.Clamp01(pc.reloadFrac), r.height - 8), Pink); Txt(r, "RELOADING", 17, Color.white);
        }
    }
    void TopStrip() {
        float x = W / 2 - G.TeamCount * 51.5f + 2;
        for (int t = 0; t < G.TeamCount; t++) {
            int living = 0; foreach (var p in G.players.Values) if (p.team == t && !p.eliminated) living++;
            bool bed = G.teams[t].bed, gone = living == 0; var r = new Rect(x + t * 103, 10, 98, 46);
            if (G.Me != null && G.Me.team == t) Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Color.white);
            Box(r, gone ? Grey : G.TeamColors[t]); Txt(new Rect(r.x + 6, r.y, 62, 46), G.TeamNames[t], 13, Color.white);
            Txt(new Rect(r.x + 64, r.y, 30, 46), gone ? "X" : bed ? "\u2713" : living.ToString(), 25, gone ? Bad : bed ? new Color(.6f, 1f, .6f) : Color.white);
        }
        Txt(new Rect(0, 60, W, 28), Clock(Time.time - G.matchStart), 22, Color.white);
        if (!string.IsNullOrEmpty(G.nextEvent)) Txt(new Rect(0, 86, W, 24), G.nextEvent + " in " + Clock(G.nextEventAt - Time.time), 17, Color.yellow);
    }
    void Scores(float y) {
        var list = G.players.Values.OrderBy(p => p.team).ThenByDescending(p => p.kills).Take(16).ToList();
        float x = W / 2 - 320; Box(new Rect(x, y, 640, 58 + list.Count * 26), Panel);
        Row(x, y + 10, "SHEEP", "KILLS", "DEATHS", "BEDS", Color.yellow);
        for (int i = 0; i < list.Count; i++) {
            var p = list[i]; float ry = y + 44 + i * 26; if (p.id == G.myId) Fill(new Rect(x + 6, ry, 628, 26), new Color(1, 1, 1, .15f));
            Row(x, ry, p.name + (p.bot ? " [bot]" : "") + (p.eliminated ? " (mutton)" : ""), p.kills.ToString(), p.deaths.ToString(), p.beds.ToString(), G.TeamColors[T(p)]);
        }
    }
    void Row(float x, float y, string a, string b, string c, string d, Color col) {
        Txt(new Rect(x + 20, y, 320, 26), a, 18, col, TextAnchor.MiddleLeft); Txt(new Rect(x + 340, y, 90, 26), b, 18, col); Txt(new Rect(x + 435, y, 90, 26), c, 18, col); Txt(new Rect(x + 530, y, 90, 26), d, 18, col);
    }
}
