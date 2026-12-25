// The dress-up screen, the live sheep on the menu, and the little portraits in the lobby.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public partial class UI {
    static string mine; bool dressing; int tab, dollTeam; float spin, spinAt = -9, hopAt = -9;
    static readonly string[] SlotNames = { "HATS", "FACES", "TOPS", "BOTTOMS", "SHOES", "BACKS", "WOOL", "BODIES", "HAIR" }; static readonly int[] TabOrder = { 7, 8, 0, 1, 2, 3, 4, 5, 6 };
    static readonly string[] Praise = { "Gorgeous. Horrifying. Gorgeous.", "Your mother would weep.", "Slay the sheep. Be the sheep.", "Fashion is a war crime.", "Serving mutton.", "Baa-lenciaga.", "The farmer is concerned.", "Wool you look at that." }; int praise;
    /// This player's outfit. First launch gets a random one, so nobody is boring by default.
    public static string MySkin { get { if (mine == null) { var s = PlayerPrefs.GetString("skin", ""); mine = s == "" ? Skin.Random() : Skin.Clean(s); if (s == "") PlayerPrefs.SetString("skin", mine); } return mine; } set { mine = Skin.Clean(value); } }

    void SetSkin(string s) { if (s == mine) return; mine = s; PlayerPrefs.SetString("skin", s); hopAt = Time.unscaledTime; praise = Random.Range(0, Praise.Length); }
    public void OpenWardrobe(int t = 0) { dressing = true; tab = t; spin = 0; if (G.Me != null) dollTeam = T(G.Me); }
    void CloseWardrobe() { dressing = false; PlayerPrefs.Save(); if (G.phase != Phase.Menu && G.Me != null && G.Me.skin != mine) Net.ToServer(Msg.Skin, mine); }

    // ---------- photo booth: far below the map, on its own layer ----------
    const int BOOTH = 31; Transform stage; Doll doll; string dollKey; Camera booth; RenderTexture live;
    readonly Dictionary<(int, int), RenderTexture> thumbs = new Dictionary<(int, int), RenderTexture>(); readonly Dictionary<(string, int), RenderTexture> faces = new Dictionary<(string, int), RenderTexture>();
    static readonly Color Dummy = new Color(.56f, .54f, .6f);
    void Shoot(RenderTexture rt, Vector3 look, float half, float yaw, float pitch) {
        if (!booth) { booth = new GameObject("Booth").AddComponent<Camera>(); booth.transform.SetParent(transform, false); booth.enabled = false; booth.orthographic = true; booth.nearClipPlane = .01f; booth.farClipPlane = 20; booth.cullingMask = 1 << BOOTH; booth.clearFlags = CameraClearFlags.SolidColor; booth.backgroundColor = Color.clear; booth.allowHDR = false; }
        booth.orthographicSize = half; booth.transform.rotation = Quaternion.Euler(pitch, yaw, 0); booth.transform.position = look - booth.transform.forward * 8; booth.targetTexture = rt;
        bool fog = RenderSettings.fog; RenderSettings.fog = false; booth.Render(); RenderSettings.fog = fog; booth.targetTexture = null;
    }
    static float LitYaw() { foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) return l.transform.eulerAngles.y + 25; return 180; } // look the way the sun shines, so faces are lit
    static void Layer(Transform t) { foreach (var r in t.GetComponentsInChildren<Transform>(true)) r.gameObject.layer = BOOTH; }
    static RenderTexture NewRT(int w, int h) { var r = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; r.Create(); return r; }
    RenderTexture Snap(string skin, Color c, Vector3 look, float half, float turn, int size, System.Action<Doll> pose = null) { // turn: how far the sheep is turned away from the camera
        var o = new GameObject("Snap").transform; o.position = new Vector3(0, -950, 0); var body = Doll.Make(Models.Root("Vis", o).transform, c, 0, skin); pose?.Invoke(body); Layer(o); var rt = NewRT(size, size);
        o.rotation = Quaternion.Euler(0, LitYaw() + 180 + turn, 0); Shoot(rt, o.position + look, half, LitYaw(), 8); DestroyImmediate(o.gameObject); return rt;
    }
    static bool Ok(RenderTexture r) => r && r.IsCreated();
    static readonly (float y, float half, float turn)[] Frames = { (1.68f, .56f, 22), (1.48f, .42f, 18), (.92f, .58f, 22), (.48f, .5f, 22), (.13f, .32f, 38), (1.2f, 1.08f, 158), (.95f, .9f, 24), (.98f, 1.02f, 16), (1.5f, .64f, 30) };
    RenderTexture Thumb(int s, int i) => thumbs.TryGetValue((s, i), out var t) && Ok(t) ? t : null;
    RenderTexture Face(string skin, int team) => faces.TryGetValue((skin ?? Skin.None, team), out var t) && Ok(t) ? t : null;

    void BoothUpdate() { // called every frame
        if (dressing && G.phase != Phase.Menu && G.phase != Phase.Lobby) CloseWardrobe();
        if (dressing && Keys.Tap(KeyCode.Escape)) CloseWardrobe();
        bool show = dressing; if (PlayerCtl.I && PlayerCtl.I.cam) { var c = PlayerCtl.I.cam; if (show && c.cullingMask != 0) { worldMask = c.cullingMask; c.cullingMask = 0; } else if (!show && c.cullingMask == 0) { c.cullingMask = worldMask; if (behind) { behind.Release(); Destroy(behind); } } } // the wardrobe covers the whole screen, no need to draw the world behind it: Behind() does that now and then
        if (stage && stage.gameObject.activeSelf != show) stage.gameObject.SetActive(show);
        if (G.phase == Phase.Playing && PlayerCtl.I && PlayerCtl.I.watching is PlayerInfo w && !Face(w.skin, T(w))) { if (faces.Count > 40) { foreach (var f in faces.Values) if (f) { f.Release(); Destroy(f); } faces.Clear(); } faces[(w.skin ?? Skin.None, T(w))] = Snap(w.skin, G.TeamColors[T(w)], new Vector3(0, 1.55f, 0), .55f, 16, 96); }
        if (dressing) for (int n = 0; n < Skin.SLOTS * 32; n++) { int s = (tab + n / 32) % Skin.SLOTS, i = n % 32; if (i < Skin.Wear[s].Length && !Thumb(s, i)) { var f = Frames[s]; thumbs[(s, i)] = Snap(Skin.With(Skin.None, s, i, 0), Dummy, new Vector3(0, f.y, 0), f.half, f.turn, 160); break; } }
        if (!show) return;
        string key = MySkin + dollTeam;
        if (dollKey != key || !stage) { if (stage) DestroyImmediate(stage.gameObject); stage = new GameObject("Stage").transform; stage.SetParent(transform, false); stage.position = new Vector3(0, -900, 0); doll = Doll.Make(stage, G.TeamColors[dollTeam], 0, mine); Layer(stage); dollKey = key; }
        if (!Ok(live)) live = NewRT(560, 800);
        float t = Time.unscaledTime, hop = Mathf.Clamp01((t - hopAt) / .55f), up = Mathf.Sin(hop * Mathf.PI); if (t > spinAt + 3) spin = Mathf.LerpAngle(spin, 0, 1 - Mathf.Exp(-3 * Time.unscaledDeltaTime));
        float baseTurn = dressing && tab == (int)global::Slot.Back ? 155 : 0, lit = LitYaw(); turnNow = Mathf.LerpAngle(turnNow, baseTurn, 1 - Mathf.Exp(-7 * Time.unscaledDeltaTime));
        stage.SetPositionAndRotation(new Vector3(0, -900 + up * .28f, 0), Quaternion.Euler(0, lit + 180 + turnNow + spin + Mathf.Sin(t * .8f) * 24 + (hop < 1 ? hop * 360 : 0), 0));
        float b = Mathf.Sin(t * 3); doll.wob.localEulerAngles = new Vector3(0, 0, b * 3); doll.wob.localScale = new Vector3(1 + b * .012f, 1 - b * .018f, 1 + b * .012f); doll.head.localEulerAngles = new Vector3(0, 0, -b * 5);
        doll.armL.localEulerAngles = new Vector3(0, 0, -24 - up * 120 + b * 5); doll.armR.localEulerAngles = new Vector3(0, 0, 24 + up * 120 + Mathf.Max(0, Mathf.Sin(t * .45f) - .6f) * 270 + b * 5); // waves now and then
        for (int i = 0; i < 2; i++) doll.pupils[i].localPosition = doll.rest[i] + new Vector3(Mathf.Sin(t * 2.3f + i) * .03f, Mathf.Cos(t * 3.1f) * .025f - up * .03f, 0);
        Shoot(live, new Vector3(0, -900 + 1.17f, 0), 1.36f, lit, 7);
    }
    float turnNow; int worldMask = -1; RenderTexture behind; float behindAt;
    /// The barnyard behind the wardrobe. It's dim and mostly covered, so 30 times a second and not too sharp is plenty.
    public void Behind(Camera c) {
        if (!dressing || c.cullingMask != 0 || Time.unscaledTime < behindAt && Ok(behind)) return; behindAt = Time.unscaledTime + .032f; int h = Mathf.Min(Screen.height, 720), w = Mathf.RoundToInt(h * (float)Screen.width / Screen.height);
        if (!Ok(behind) || behind.width != w || behind.height != h) { if (behind) { behind.Release(); Destroy(behind); } behind = NewRT(w, h); } c.cullingMask = worldMask; c.targetTexture = behind; c.Render(); c.targetTexture = null; c.cullingMask = 0;
    }
    void LiveSheep(Rect r) { // drag it to spin it
        var e = Event.current; if (Ok(live)) Img(r, live, Color.white, ScaleMode.ScaleToFit);
        if (r.Contains(e.mousePosition) && e.type == EventType.MouseDrag) { spin -= e.delta.x * .8f; spinAt = Time.unscaledTime; e.Use(); }
    }

    // ---------- the screen ----------
    void Wardrobe() {
        if (Event.current.type == EventType.Repaint && Ok(behind)) GUI.DrawTexture(new Rect(0, 0, W, H), behind, ScaleMode.StretchToFill, false); Fill(new Rect(0, 0, W, H), new Color(.05f, .03f, .1f, .6f)); Title(48, "OUTFITS", 56, Pink); float x0 = W / 2 - 460; string s = MySkin;
        Box(new Rect(x0, 100, 326, 470), Panel); LiveSheep(new Rect(x0 + 6, 100, 314, 448)); Txt(new Rect(x0, 540, 326, 24), Praise[praise], 15, Cream);
        if (G.phase == Phase.Menu) for (int i = 0; i < 4; i++) { var d = new Rect(x0 + 14, 114 + i * 34, 28, 28); if (dollTeam == i) Fill(new Rect(d.x - 3, d.y - 3, 34, 34), Color.white); Box(d, G.TeamColors[i], 3); if (GUI.Button(d, GUIContent.none, GUIStyle.none)) dollTeam = i; }
        if (Btn(new Rect(x0, 584, 158, 44), "RANDOM", new Color(.6f, .4f, .9f), 21)) { SetSkin(Skin.Random()); spin = 0; }
        if (Btn(new Rect(x0 + 168, 584, 158, 44), "SHEAR IT ALL", Bad, 17)) SetSkin(Skin.None);
        if (Btn(new Rect(x0, 640, 326, 56), "LOOKING GOOD", Go, 28)) { CloseWardrobe(); return; }

        float x = x0 + 344; const float g = 7; int have = Skin.Wear[tab].Length, cols = have > 20 ? 6 : 5, rows = (have + cols - 1) / cols; float w = (574 - g * (cols - 1)) / cols, h = Mathf.Min(106, (486 - g * (rows - 1)) / rows), pic = h - 24; // fits up to 36, the most a slot can hold
        Box(new Rect(x - 10, 142, 594, 558), Panel);
        float tx = x - 8; for (int i = 0; i < Skin.SLOTS; i++) { int s1 = TabOrder[i]; var r = new Rect(tx, 100, 22 + SlotNames[s1].Length * 8, 38); tx += r.width + 4.8f; // as wide as its word
            if (tab == s1) Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Color.yellow); if (Btn(r, SlotNames[s1], tab == s1 ? Pink : new Color(.4f, .36f, .58f), 11)) { tab = s1; spin = 0; } }
        int cur = Skin.Item(s, tab), col = Skin.Col(s, tab); var list = Skin.Wear[tab];
        for (int i = 0; i < list.Length; i++) {
            var r = new Rect(x + i % cols * (w + g), 152 + i / cols * (h + g), w, h); bool on = i == cur, hover = r.Contains(Event.current.mousePosition);
            if (on) Fill(new Rect(r.x - 3, r.y - 3, w + 6, h + 6), Color.yellow); Box(r, on ? new Color(.62f, .4f, .72f) : hover ? new Color(.42f, .4f, .62f) : new Color(.3f, .28f, .44f), 3);
            var th = Thumb(tab, i); Img(new Rect(r.x + (w - pic) / 2, r.y + 3, pic, pic), th, Color.white, ScaleMode.ScaleToFit); Txt(new Rect(r.x, r.y + h - 22, w, 20), list[i].name, w < 100 ? 11 : 12, Color.white);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) SetSkin(Skin.With(s, tab, i, on ? col : 0));
        }
        if (tab == (int)global::Slot.Body) { Txt(new Rect(x, 652, 574, 30), "All bodies are the same size to shoot at", 17, Color.white, TextAnchor.MiddleLeft); return; }
        if (cur == 0) { Txt(new Rect(x, 652, 574, 30), "Pick something to paint it", 17, Color.white, TextAnchor.MiddleLeft); return; }
        for (int i = 0; i < Skin.Palette.Length; i++) {
            var r = new Rect(x + i * 48.5f, 646, 41, 41); if (col == i) Fill(new Rect(r.x - 4, r.y - 4, 49, 49), Color.yellow); Box(r, i == 0 ? new Color(.3f, .28f, .44f) : Skin.Palette[i], 3);
            if (i == 0) Txt(r, "AS IS", 11, Color.white); if (i == Skin.RAINBOW) for (int k = 0; k < 6; k++) Fill(new Rect(r.x + 3, r.y + 3 + k * 35 / 6f, 35, 35 / 6f + .3f), Skin.Hues[k]);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) SetSkin(Skin.With(s, tab, cur, i));
        }
    }

    /// -testskins dir: photographs every tab, some random outfits, and the screens.
    public System.Collections.IEnumerator TestSkins(string dir) {
        void Pic(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); var keep = MySkin; WaitForSecondsRealtime S(float t) => new WaitForSecondsRealtime(t); yield return S(1.5f); Pic("menu"); yield return S(.3f);
        for (int t = 0; t < Skin.SLOTS; t++) { OpenWardrobe(t); int pick = 1 + t % 3; mine = Skin.With(Skin.None, t, pick, 0); yield return S(1.6f); while (Enumerable.Range(0, Skin.Wear[t].Length).Any(i => !Thumb(t, i))) yield return null; Pic("tab" + t); yield return S(.3f); }
        for (int set = 0; set < 3; set++) { // every body in a row: bare, dressed, dressed up more
            var line = new GameObject("Line").transform; line.position = new Vector3(0, -950, 0); var rt = NewRT(3400, 560); string wear = set == 0 ? Skin.None : set == 1 ? "000010002000000000" : "001050305020000010";
            for (int i = 0; i < Shape.All.Length; i++) { var o = Models.Root("B", line).transform; o.localPosition = new Vector3((4.5f - i) * 1.35f, 0, 0); Doll.Make(o, G.TeamColors[i % 4], 0, Skin.With(wear, 7, i, 0)); }
            Layer(line); line.rotation = Quaternion.Euler(0, LitYaw() + 180, 0); Shoot(rt, line.position + Vector3.up * .98f, 1.12f, LitYaw(), 6); DestroyImmediate(line.gameObject); RenderTexture.active = rt; var tx = new Texture2D(3400, 560, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 3400, 560), 0, 0); RenderTexture.active = null; System.IO.File.WriteAllBytes(dir + "/bodies" + set + ".png", tx.EncodeToPNG()); }
        int bad = 0; for (int s = 0; s < Skin.SLOTS; s++) for (int i = 0; i < Skin.Wear[s].Length; i++) foreach (int c in new[] { 0, 5, Skin.RAINBOW }) { var o = new GameObject("t").transform; int before = errors; Doll.Make(o, Color.red, 0, Skin.With(Skin.None, s, i, c)); if (errors != before) { bad++; Debug.Log($"TEST broken {s}/{i}/{c}"); } int parts = o.GetComponentsInChildren<Renderer>().Length; if (parts > 40) Debug.Log($"TEST heavy {Skin.Wear[s][i].name} {parts}"); DestroyImmediate(o.gameObject); }
        Debug.Log($"TEST garments {Skin.Wear.Sum(w => w.Length - 1)} broken {bad}");
        Debug.Log("TEST clean " + (Skin.Clean(null) == Skin.None && Skin.Clean("zzzzzzzzzzzzzz") == Skin.None && Skin.Clean("<b>\n!!") == Skin.None && Skin.Clean("ABCDEFGHIJKLMN") == Skin.None && Skin.Clean("6000100020b000") == "6000100020b0000000" && Skin.Clean(keep) == keep ? "pass" : "FAIL"));
        for (int i = 0; i < 6; i++) { mine = Skin.Random(); dollTeam = i % 4; tab = i % 5; yield return S(1); Pic("random" + i); yield return S(.3f); }
        mine = keep; dressing = false; Debug.Log("TEST skins done");
    }
    static int errors; void OnEnable() => Application.logMessageReceived += Count; void OnDisable() => Application.logMessageReceived -= Count; static void Count(string a, string b, LogType t) { if (t == LogType.Exception || t == LogType.Error) errors++; }
}
