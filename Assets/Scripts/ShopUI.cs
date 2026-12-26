using System.Collections.Generic; using UnityEngine;

/// Buy menu (melee ladder, ranged ladder, utility, team upgrades), item icons, and the arrows showing where damage came from.
public partial class UI {
    static readonly Color Ink = new Color(.09f, .09f, .14f, .97f), Card = new Color(.16f, .16f, .24f), CardHi = new Color(.23f, .23f, .34f), Soft = new Color(.66f, .67f, .78f), Good = new Color(.3f, .78f, .42f);
    static readonly Color[] CatCol = { new Color(1f, .58f, .25f), new Color(1f, .45f, .7f), new Color(.3f, .82f, .85f), new Color(1f, .82f, .3f) };
    static readonly string[] UtilKeys = { "3", "4", "5", "6", "7", "8" }; const int FirstMelee = 0, FirstRanged = 3, FirstUtil = 7, FirstTeam = 13;
    int boughtIdx = -1; float boughtAt, deniedAt; int deniedIdx = -1; GUIStyle flat;

    // ---------- drawing ----------
    void Round(Rect r, Color c, float rad) { if (Event.current.type == EventType.Repaint && !Note(Draw.Round, r, c, size: (int)(rad * 4))) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, rad); }
    void Lbl(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool bold = true, bool wrap = false) {
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(s)) return; if (!Note(Draw.Flat, r, c, s, size, a, bold, null, wrap ? (ScaleMode)1 : 0)) DrawFlat(r, s, size, c, a, bold, wrap);
    }
    void DrawFlat(Rect r, string s, int size, Color c, TextAnchor a, bool bold, bool wrap) {
        if (flat == null) flat = new GUIStyle { wordWrap = false, clipping = TextClipping.Overflow };
        flat.wordWrap = wrap; flat.fontSize = size; flat.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; flat.alignment = a; flat.normal.textColor = c; GUI.Label(r, s, flat);
    }
    /// The little picture of a kind of money, a bit bigger than the space it's given.
    void Coin(Rect r, Res k, float a = 1) { var t = coins[(int)k]; if (t && t.IsCreated()) Pic(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), t, a); else Round(r, G.ResColors[(int)k], 3); }
    void Pic(Rect r, Texture t, float a) => Img(r, t, new Color(1, 1, 1, a), ScaleMode.ScaleToFit);

    // ---------- buying ----------
    void ShopKeys() { // always the number keys, whatever the hotbar uses
        var me = G.Me; if (me == null) return;
        if (Keys.Tap(KeyCode.Alpha1)) TryBuy(FirstMelee + Mathf.Min(G.MeleeLevel(me) - 1, 2)); if (Keys.Tap(KeyCode.Alpha2)) TryBuy(FirstRanged + Mathf.Min(G.RangedLevel(me) - 1, 3));
        for (int i = 0; i < 6; i++) if (Keys.Tap(KeyCode.Alpha3 + i)) TryBuy(FirstUtil + i);
    }
    void TryBuy(int i) {
        if (G.CanBuy(G.Me, G.Shop[i]) == BuyState.Ok) { Net.ToServer(Msg.Buy, i); boughtIdx = i; boughtAt = Time.time; Sfx.Play2D("buy"); }
        else { deniedIdx = i; deniedAt = Time.time; Sfx.Play2D("deny"); }
    }
    /// Card background + click handling. Returns the (possibly shaking) rect to draw in.
    Rect Slot(Rect r, int i, BuyState s) {
        bool hover = r.Contains(Event.current.mousePosition) && s != BuyState.Owned && s != BuyState.Locked;
        if (GUI.Button(r, GUIContent.none, GUIStyle.none)) TryBuy(i);
        if (deniedIdx == i && Time.time < deniedAt + .25f) r.x += Mathf.Sin((Time.time - deniedAt) * 70) * 4;
        var c = s == BuyState.Locked ? new Color(.12f, .12f, .18f) : hover ? CardHi : Card; if (boughtIdx == i) c = Color.Lerp(Good, c, (Time.time - boughtAt) / .4f);
        Round(r, c, 10); return r;
    }
    void PriceTag(Rect r, ShopEntry e, BuyState s, PlayerInfo me) { // green = can buy, red = what's missing
        int price = G.Price(me, e), have = me.res[(int)e.cost];
        if (s == BuyState.Owned) { Lbl(r, e.cat == Cat.Team ? "MAX" : "Owned", 14, Good, TextAnchor.MiddleCenter); return; }
        if (s == BuyState.Full) { Lbl(r, "Full HP", 14, Soft, TextAnchor.MiddleCenter); return; }
        Round(r, s == BuyState.Ok ? Good : new Color(1, 1, 1, .07f), 7); var tc = s == BuyState.Ok ? Color.white : s == BuyState.Poor ? new Color(1f, .5f, .5f) : new Color(1, 1, 1, .35f);
        Coin(new Rect(r.x + 9, r.y + r.height / 2 - 6, 12, 12), e.cost); Lbl(new Rect(r.x + 23, r.y, r.width - 27, r.height), s == BuyState.Poor ? have + "/" + price : price.ToString(), s == BuyState.Poor ? 13 : 16, tc, TextAnchor.MiddleCenter);
    }

    void Shop() { // fixed layout, scaled down as a whole on narrow windows
        if (G.Me == null) return; Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, .5f));
        Tilt(new Vector2(W / 2, H / 2), 0, Mathf.Min(1, (W - 24) / 1080)); ShopPanel(G.Me); GUI.matrix = baseM;
    }
    void ShopPanel(PlayerInfo me) {
        float pw = 1080, x = W / 2 - pw / 2, y = 56, pad = 20; Round(new Rect(x, y, pw, 612), Ink, 18);
        Lbl(new Rect(x + pad, y + 12, 200, 40), "Shop", 30, Color.white);
        for (int i = 0; i < 3; i++) { var r = new Rect(x + pw - 540 + i * 132, y + 15, 124, 34); Round(r, Card, 9); Coin(new Rect(r.x + 11, r.y + 10, 14, 14), (Res)i); Lbl(new Rect(r.x + 32, r.y, 50, 34), me.res[i].ToString(), 19, Color.white); Lbl(new Rect(r.x, r.y, r.width - 10, 34), ((Res)i).ToString(), 12, Soft, TextAnchor.MiddleRight, false); }
        var cl = new Rect(x + pw - pad - 110, y + 15, 110, 34); Round(cl, cl.Contains(Event.current.mousePosition) ? Bad : Card, 9); Lbl(cl, Keys.ShopClose, Keys.ShopClose.Length < 13 ? 15 : 11, Color.white, TextAnchor.MiddleCenter); if (GUI.Button(cl, GUIContent.none, GUIStyle.none)) { G.shopOpen = false; return; }

        float gap = 16, inner = pw - pad * 2 - gap * 2, cw = inner * .29f, uw = inner * .42f, top = y + 66;
        Ladder(new Rect(x + pad, top, cw, 0), Cat.Melee, "Melee", "1", G.MeleeLevel(me), G.Melee.Length, me);
        if (!BattleRules.Now.Guns) { var no = new Rect(x + pad + cw + gap, top + 38, cw, 322); Head(new Rect(no.x, top, cw, 0), Cat.Ranged, "Ranged", null, ""); Round(no, new Color(.12f, .12f, .18f), 10); Lbl(new Rect(no.x, no.y + 125, cw, 30), "No guns this match", 19, Color.white, TextAnchor.MiddleCenter); Lbl(new Rect(no.x, no.y + 155, cw, 24), "The host switched them off", 13, Soft, TextAnchor.MiddleCenter, false); }
        else Ladder(new Rect(x + pad + cw + gap, top, cw, 0), Cat.Ranged, "Ranged", "2", G.RangedLevel(me), G.Ranged.Length, me);
        Utility(new Rect(x + pad + (cw + gap) * 2, top, uw, 0), me);
        Team(new Rect(x + pad, y + 462, pw - pad * 2, 0), me);
        Lbl(new Rect(x + pad, y + 584, pw - pad * 2, 22), "Number keys buy too. Dying drops you one tier in Melee and Ranged, but you always keep your first upgrade.", 13, Soft, TextAnchor.MiddleCenter, false);
    }
    void Head(Rect r, Cat c, string name, string key, string right) {
        Round(new Rect(r.x, r.y + 5, 5, 20), CatCol[(int)c], 2); Lbl(new Rect(r.x + 14, r.y, 200, 30), name, 19, Color.white); Lbl(new Rect(r.x, r.y, r.width, 30), right, 13, Soft, TextAnchor.MiddleRight, false);
        if (key != null && flat != null) { flat.fontSize = 19; flat.fontStyle = FontStyle.Bold; flat.wordWrap = false; }
        if (key != null) Key(new Rect(r.x + 14 + (flat != null ? flat.CalcSize(new GUIContent(name)).x : 60) + 10, r.y + 5, 22, 20), key);
    }
    void Key(Rect r, string k) { Round(r, new Color(1, 1, 1, .12f), 5); Lbl(r, k, 13, Color.white, TextAnchor.MiddleCenter); }
    void Ladder(Rect a, Cat cat, string name, string key, int level, int max, PlayerInfo me) {
        Head(a, cat, name, key, "Tier " + level + " of " + max); float rh = 66, y = a.y + 38; var col = CatCol[(int)cat];
        Round(new Rect(a.x + 7, y + 24, 4, (max - 1) * rh + 4), new Color(1, 1, 1, .12f), 2); if (level > 1) Round(new Rect(a.x + 7, y + 24, 4, (level - 1) * rh), col, 2); // the track
        for (int t = 1; t <= max; t++, y += rh) {
            int idx = (cat == Cat.Melee ? FirstMelee : FirstRanged) + t - 2; var e = t > 1 ? G.Shop[idx] : null; var s = e == null ? BuyState.Owned : G.CanBuy(me, e);
            var full = new Rect(a.x + 26, y, a.width - 26, rh - 8); var r = e != null ? Slot(full, idx, s) : full; if (e == null) Round(r, Card, 10);
            bool cur = t == level, dim = s == BuyState.Locked || t < level; float al = dim ? .45f : 1; Round(new Rect(a.x + 1, y + 21, 16, 16), t <= level ? col : new Color(.3f, .3f, .4f), 8);
            Pic(new Rect(r.x + 4, r.y + 4, 62, r.height - 8), Icon(cat == Cat.Melee ? Item.Bat : G.Ranged[t - 1], t), al);
            string nm, info; if (cat == Cat.Melee) { var m = G.Melee[t - 1]; nm = m.name; info = m.dmg + " dmg, " + m.woolHits + (m.woolHits == 1 ? " hit" : " hits") + "/wool"; } else { var it = G.Ranged[t - 1]; var g = G.Gun(it); nm = e != null ? e.label : "Pistol"; info = g.dmg + (g.pellets > 1 ? "x" + g.pellets : "") + " dmg, " + (g.auto ? "auto" : g.zoom > 1 ? "scoped" : g.pellets > 1 ? "up close" : "semi"); }
            Lbl(new Rect(r.x + 72, r.y + 9, 150, 20), nm, 16, new Color(1, 1, 1, al)); Lbl(new Rect(r.x + 72, r.y + 30, 160, 18), info, 12, new Color(Soft.r, Soft.g, Soft.b, dim ? .6f : 1), TextAnchor.MiddleLeft, false);
            var pr = new Rect(r.xMax - 70, r.y + 14, 62, r.height - 28); if (cur) Lbl(pr, "Current", 13, col, TextAnchor.MiddleCenter); else if (e == null || s == BuyState.Owned) Lbl(pr, "\u2713", 20, new Color(col.r, col.g, col.b, .7f), TextAnchor.MiddleCenter); else PriceTag(pr, e, s, me);
        }
        if (cat == Cat.Ranged) return; // the melee ladder is one row shorter: use the space
        Lbl(new Rect(a.x + 26, y + 6, a.width - 26, 44), "Better bats break wool\nand beds faster.", 13, Soft, TextAnchor.MiddleLeft, false);
    }
    void Utility(Rect a, PlayerInfo me) {
        Head(a, Cat.Utility, "Utility", null, "Yours until you use them"); float g = 10, w = (a.width - g) / 2, h = 103, y0 = a.y + 38;
        for (int i = 0; i < 6; i++) {
            var e = G.Shop[FirstUtil + i]; var s = G.CanBuy(me, e); var r = Slot(new Rect(a.x + i % 2 * (w + g), y0 + i / 2 * (h + g), w, h), FirstUtil + i, s); bool heal = e.upgrade == "heal";
            Pic(new Rect(r.x + 6, r.y + 6, 58, 56), heal ? milk : Icon(e.item, G.LookTier(me, e.item)), 1); Lbl(new Rect(r.x + 70, r.y + 10, w - 74, 20), e.label, 16, Color.white); Lbl(new Rect(r.x + 70, r.y + 31, w - 100, 20), heal ? me.hp + " / 100 HP" : "You have " + me.items[(int)e.item], 12, Soft, TextAnchor.MiddleLeft, false);
            Key(new Rect(r.xMax - 28, r.y + 8, 20, 20), UtilKeys[i]); Lbl(new Rect(r.x + 12, r.y + 65, w - 96, 32), e.blurb, 11, Soft, TextAnchor.MiddleLeft, false, true); PriceTag(new Rect(r.xMax - 70, r.y + 66, 62, 28), e, s, me);
        }
    }
    void Team(Rect a, PlayerInfo me) {
        Head(a, Cat.Team, "Team upgrades", null, "Permanent for your whole team, adds up each level"); float g = 12, w = (a.width - g * 4) / 5, h = 76;
        for (int i = 0; i < 5; i++) {
            var e = G.Shop[FirstTeam + i]; var s = G.CanBuy(me, e); int lv = G.TeamLevel(me.team, e.upgrade); var r = Slot(new Rect(a.x + i * (w + g), a.y + 36, w, h), FirstTeam + i, s);
            Lbl(new Rect(r.x + 14, r.y + 8, w, 20), e.label, 16, Color.white); Lbl(new Rect(r.x + 14, r.y + 29, w, 16), e.blurb, 11, Soft, TextAnchor.MiddleLeft, false);
            for (int k = 0; k < 3; k++) Round(new Rect(r.x + 14 + k * 30, r.y + 55, 25, 7), k < lv ? CatCol[3] : new Color(1, 1, 1, .14f), 3);
            PriceTag(new Rect(r.xMax - 68, r.y + 44, 60, 26), e, s, me);
        }
    }

    // ---------- icons: the real 3D models, photographed once ----------
    static readonly Dictionary<(Item, int), RenderTexture> icons = new Dictionary<(Item, int), RenderTexture>(); static RenderTexture milk; static readonly RenderTexture[] coins = new RenderTexture[3], bedPics = new RenderTexture[4];
    static Texture Icon(Item i, int tier) => icons.TryGetValue((i, i == Item.Bat || i == Item.Wool ? tier : 1), out var t) && t && t.IsCreated() ? t : null;
    static int moreIcons;
    static void BuildIcons() {
        if (milk && milk.IsCreated()) { if (moreIcons < G.ITEMS) { var it = (Item)moreIcons++; bool gun = G.Gun(it) != null; icons[(it, 1)] = Photo(p => Models.Weapon(it, p), gun || it == Item.Grapple ? (Vector3?)null : new Vector3(16, 205, 0), it == Item.Cannon ? 1.35f : gun ? 2.1f : 1.1f); } return; } // the battle royale's things: one a frame, so nobody notices
        moreIcons = (int)Item.Grapple; // also starts over after the graphics device was lost
        for (int t = 1; t <= G.Melee.Length; t++) { int k = t; icons[(Item.Bat, t)] = Photo(p => Models.Weapon(Item.Bat, p, k)); }
        for (int t = 2; t <= 4; t++) { int k = t; icons[(Item.Wool, t)] = Photo(p => Models.Weapon(Item.Wool, p, k)); }
        for (var i = Item.Pistol; i < Item.Grapple; i++) { var it = i; icons[(i, 1)] = Photo(p => Models.Weapon(it, p), null, G.Gun(it) != null ? 2.1f : 1); /* guns are dark, and so is what they're shown on */ }
        for (int i = 0; i < 3; i++) { var r = (Res)i; coins[i] = Photo(p => Models.Money(r, p), r == Res.Diamond ? new Vector3(14, 11, 0) : r == Res.Gold ? new Vector3(8, 28, 0) : new Vector3(32, 32, 0)); }
        for (int i = 0; i < 4; i++) { int team = i; bedPics[i] = Photo(p => Models.Bed(team, p), new Vector3(22, -68, 0)); }
        milk = Photo(p => { G.Prim(PrimitiveType.Cube, p, Vector3.zero, new Vector3(.5f, .75f, .5f), Color.white, false); G.Prim(PrimitiveType.Cube, p, new Vector3(0, .02f, 0), new Vector3(.52f, .25f, .52f), new Color(.3f, .6f, 1f), false); G.Prim(PrimitiveType.Cube, p, new Vector3(0, .4f, 0), new Vector3(.36f, .36f, .49f), Color.white, false, new Vector3(0, 0, 45)); });
    }
    static readonly List<Vector3> shape = new List<Vector3>();
    /// Fills the picture edge to edge, in plain white light, so icons look the same on every map.
    static RenderTexture Photo(System.Action<Transform> build, Vector3? angle = null, float light = 1) {
        const int LAYER = 31; var root = new GameObject("Photo").transform; root.position = new Vector3(0, -900, 0); Batch.Raw = true; build(root); Batch.Raw = false;
        var parts = root.GetComponentsInChildren<MeshFilter>(); foreach (var f in parts) f.gameObject.layer = LAYER;
        Bounds Fit(Quaternion q) { // how much of the picture it takes up, seen from there
            var back = Quaternion.Inverse(q); var r = new Bounds(); bool any = false;
            foreach (var f in parts) {
                var k = f.sharedMesh; if (k.isReadable) k.GetVertices(shape); else { shape.Clear(); for (int i = 0; i < 8; i++) shape.Add(k.bounds.center + Vector3.Scale(k.bounds.extents, new Vector3(i % 2 * 2 - 1, i / 2 % 2 * 2 - 1, i / 4 * 2 - 1))); }
                var m = f.transform.localToWorldMatrix; foreach (var v in shape) { var p = back * (m.MultiplyPoint3x4(v) - root.position); if (any) r.Encapsulate(p); else { r = new Bounds(p, Vector3.zero); any = true; } }
            }
            return r;
        }
        var look = Quaternion.Euler(angle ?? new Vector3(12, -72, 0)); var b = Fit(look); // side-on, barrel to the right
        if (angle == null && b.size.x > b.size.y * 2.2f) { look *= Quaternion.Euler(0, 0, -32); b = Fit(look); } // long things go corner to corner
        var rt = new RenderTexture(160, 160, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear }; rt.Create();
        var co = new GameObject("PhotoCam"); var cam = co.AddComponent<Camera>(); cam.enabled = false; cam.orthographic = true; cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y) * 1.05f; cam.nearClipPlane = .01f; cam.farClipPlane = 20; cam.cullingMask = 1 << LAYER; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.allowHDR = false;
        co.transform.rotation = look; co.transform.position = root.position + look * b.center - co.transform.forward * 8; cam.targetTexture = rt;
        bool fog = RenderSettings.fog; var amb = RenderSettings.ambientLight; var sun = RenderSettings.sun; Color sc = default; float si = 0; var sr = Quaternion.identity; RenderSettings.fog = false; RenderSettings.ambientLight = new Color(.62f, .62f, .66f) * light;
        if (sun) { sc = sun.color; si = sun.intensity; sr = sun.transform.rotation; sun.color = Color.white; sun.intensity = light; sun.transform.rotation = look * Quaternion.Euler(38, 28, 0); }
        cam.Render(); RenderSettings.fog = fog; RenderSettings.ambientLight = amb; if (sun) { sun.color = sc; sun.intensity = si; sun.transform.rotation = sr; }
        cam.targetTexture = null; DestroyImmediate(co); foreach (var f in parts) if (f.sharedMesh && f.sharedMesh.name == "wear") DestroyImmediate(f.sharedMesh); DestroyImmediate(root.gameObject); return rt;
    }

    // ---------- where did that come from ----------
    class Hurt { public Vector3 from; public float at, dmg; } static readonly List<Hurt> hurts = new List<Hurt>(); static Texture2D arc; const float HURT_TIME = 1.6f;
    /// Called when the local player is damaged from a point in the world.
    public static void HurtFrom(Vector3 from, float dmg) {
        foreach (var h in hurts) if ((h.from - from).sqrMagnitude < 9 && Time.time < h.at + HURT_TIME) { h.from = from; h.at = Time.time; h.dmg = Mathf.Max(h.dmg, dmg); return; }
        hurts.Add(new Hurt { from = from, at = Time.time, dmg = dmg }); if (hurts.Count > 8) hurts.RemoveAt(0);
    }
    void HurtArrows(PlayerCtl pc, float cx, float cy) {
        hurts.RemoveAll(h => Time.time > h.at + HURT_TIME); if (hurts.Count == 0 || pc == null || pc.cam == null) return; if (!arc) arc = Arc();
        var f = Quaternion.Euler(0, pc.yaw, 0) * Vector3.forward;
        foreach (var h in hurts) { // recomputed every frame, so it keeps pointing at the shooter as you turn
            var d = h.from - pc.transform.position; d.y = 0; if (d.sqrMagnitude < .01f) continue; float t = (Time.time - h.at) / HURT_TIME, size = 330 + 30 * Mathf.Max(0, 1 - t * 10);
            Tilt(new Vector2(cx, cy), Vector3.SignedAngle(f, d, Vector3.up)); Img(new Rect(cx - size / 2, cy - size / 2, size, size), arc, new Color(1, 1, 1, Mathf.Clamp01((1 - t) * 1.6f) * Mathf.Lerp(.65f, 1, h.dmg / 50)));
        }
        GUI.matrix = baseM;
    }
    static Texture2D Arc() { // red arc at 12 o'clock with a small arrowhead, dark outline
        const int N = 512; var px = new Color32[N * N]; var red = new Color(1f, .16f, .12f);
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
            float dx = (x + .5f - N / 2f) / (N / 2f), dy = (y + .5f - N / 2f) / (N / 2f), r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Abs(Mathf.Atan2(dx, dy)) * Mathf.Rad2Deg;
            float half = .032f * Mathf.Clamp01((27 - a) / 14), band = half - Mathf.Abs(r - .82f); // thins toward the ends
            float tip = dy > .83f ? (.945f - dy) * .75f - Mathf.Abs(dx) : -1; float s = Mathf.Max(a < 27 ? band : -1, tip);
            float fill = Mathf.Clamp01(s / .006f), edge = Mathf.Clamp01((s + .012f) / .006f); if (edge <= 0) continue;
            var c = Color.Lerp(new Color(.15f, 0, 0), red, fill); c.a = Mathf.Max(fill, edge * .7f); px[y * N + x] = c;
        }
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(px); t.Apply(); return t;
    }
}
