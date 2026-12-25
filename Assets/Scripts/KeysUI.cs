// The CONTROLS page: click a box, press a key, a mouse button or roll the wheel. What the keys do is in Keys.cs.
using UnityEngine;

public partial class UI {
    static bool choosing; static Act chooseAct; static int chooseSlot, clicksFrom; static float wheelFrom, sureUntil; static string keyNote = "";
    static readonly Color Slate = new Color(.32f, .3f, .46f);

    static void Choose(Act a, int slot) { choosing = true; chooseAct = a; chooseSlot = slot; wheelFrom = Time.unscaledTime + .15f; keyNote = ""; sureUntil = 0; Sfx.Play2D("click", .5f); }
    /// From Update, before anything else looks at the keys. True while a key is being chosen: then nothing else may react to it.
    static bool ChooseUpdate() {
        if (choosing || clicksFrom > Time.frameCount - 1 && (Keys.Pressed(KeyCode.Mouse0) || Keys.Pressed(KeyCode.Mouse1))) clicksFrom = Time.frameCount + 2; // the click that was chosen shouldn't also press a button
        if (!choosing) return false;
        if (Keys.Tap(KeyCode.Escape)) { choosing = false; keyNote = "Nothing changed"; return true; }
        if (!Application.isFocused && !Keys.Testing) { choosing = false; return true; }
        var k = Keys.Any(); if (k == KeyCode.None || k <= Keys.WheelDown && Time.unscaledTime < wheelFrom) return true;
        string no = Keys.No(chooseAct, k); if (no != null) { keyNote = no; Sfx.Play2D("deny"); return true; }
        choosing = false; Sfx.Play2D("click"); if (Keys.Get(chooseAct, 1 - chooseSlot) == k) { keyNote = Keys.All[(int)chooseAct].name + " already has " + Keys.Name(k); return true; }
        Keys.Set(chooseAct, chooseSlot, k); keyNote = Keys.Note(chooseAct, k); if (keyNote == "") keyNote = Keys.All[(int)chooseAct].name + ": " + Keys.Name(k); return true;
    }

    void Controls() {
        const float cw = 440, rh = 33, hh = 30; const string help = "Click a box, then press a key or a mouse button, or roll the wheel. Keys can do more than one thing.";
        float k = Mathf.Min(1, (W - 16) / (cw * 2 + 40)); if (k < 1) Tilt(new Vector2(W / 2, H / 2), 0, k);
        var r = Sheet("CONTROLS", cw * 2 + 40, 672); bool ok = !choosing && Time.frameCount > clicksFrom; string over = null; GUI.enabled = !choosing;
        float x = r.x + 20, y = r.y + 56; string group = null; int n = 0;
        foreach (var i in Keys.All) {
            if (i.group != group) { if (i.group == "ITEMS") { x += cw; y = r.y + 56; } group = i.group; n = 0; Txt(new Rect(x + 12, y + 2, 300, hh), group, 15, Color.yellow, TextAnchor.MiddleLeft); y += hh; }
            if (n++ % 2 == 0) Fill(new Rect(x + 4, y, cw - 8, rh), new Color(1, 1, 1, .06f));
            Txt(new Rect(x + 12, y, 182, rh), i.name, 16, Color.white, TextAnchor.MiddleLeft);
            for (int s = 0; s < Keys.SLOTS; s++) {
                var b = new Rect(x + 194 + s * 119, y + 2, 115, rh - 4); var key = Keys.Get(i.act, s); bool has = key != KeyCode.None, shared = has && Keys.Shared(i.act, key), hover = ok && b.Contains(Event.current.mousePosition), this1 = choosing && chooseAct == i.act && chooseSlot == s;
                var cross = new Rect(b.xMax - 25, b.y, 25, b.height); bool hot = has && hover && cross.Contains(Event.current.mousePosition);
                Box(b, this1 ? Pink : hover && !hot ? Color.Lerp(Slate, Color.white, .25f) : has ? Slate : new Color(.15f, .14f, .23f), 2);
                if (has) { string nm = Keys.Name(key); Txt(new Rect(b.x + 5, b.y, b.width - 28, b.height), nm, nm.Length > 6 ? 13 : 15, shared ? Color.yellow : Color.white); Txt(cross, "\u00d7", 17, hot ? Bad : new Color(1, 1, 1, .6f)); }
                else Txt(b, "+", 16, new Color(1, 1, 1, .4f));
                if (hover && shared) over = Keys.Note(i.act, key);
                if (has && GUI.Button(cross, GUIContent.none, GUIStyle.none) && ok) { Keys.Set(i.act, s, KeyCode.None); keyNote = Keys.One(i.act) == "" ? i.name + " has no key now" : i.name + ": just " + Keys.One(i.act); Sfx.Play2D("click"); }
                else if (GUI.Button(b, GUIContent.none, GUIStyle.none) && ok) Choose(i.act, s);
            }
            y += rh;
        }
        string line = over ?? (keyNote != "" ? keyNote : help); Txt(new Rect(r.x + 20, r.yMax - 112, r.width - 40, 24), line, 16, over != null || keyNote != "" ? Color.yellow : Cream);
        Txt(new Rect(r.x + 20, r.yMax - 88, r.width - 40, 20), "Yellow keys do more than one thing. Esc is always the menu, F10 always leaves, and the shop always takes number keys.", 13, Cream);
        bool sure = Time.unscaledTime < sureUntil; if (Btn(new Rect(r.x + 30, r.yMax - 60, 250, 46), sure ? "SURE? CLICK AGAIN" : "RESET TO DEFAULTS", sure ? Bad : Orange, 17) && ok) { if (sure) { Keys.Reset(); sureUntil = 0; keyNote = "Everything is back to how it was"; } else sureUntil = Time.unscaledTime + 3; }
        if (Btn(new Rect(r.x + 300, r.yMax - 60, r.width - 330, 46), back == "" ? "DONE" : "BACK", Go, 21) && ok) { SaveSettings(); GoBack(); }
        GUI.enabled = true; if (!choosing) { GUI.matrix = baseM; return; }
        Fill(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), new Color(.05f, .03f, .1f, .6f)); var c = new Rect(W / 2 - 260, H / 2 - 95, 520, 190); Fill(new Rect(c.x - 4, c.y - 4, c.width + 8, c.height + 8), Color.yellow); Box(c, new Color(.2f, .18f, .3f));
        var info = Keys.All[(int)chooseAct]; Txt(new Rect(c.x + 10, c.y + 14, c.width - 20, 44), info.name.ToUpper(), 27, Color.yellow); Txt(new Rect(c.x + 20, c.y + 62, c.width - 40, 34), info.hold ? "Press a key or a mouse button" : "Press a key, click, or roll the wheel", 22, Color.white);
        if (keyNote != "") Txt(new Rect(c.x + 20, c.y + 100, c.width - 40, 30), keyNote, 16, Orange); Txt(new Rect(c.x + 20, c.y + 144, c.width - 40, 28), "Esc: never mind", 16, Cream); GUI.matrix = baseM;
    }
}
