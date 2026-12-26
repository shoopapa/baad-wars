// Every key, button and wheel notch the game reads comes through here, and players choose which one does what (the CONTROLS page, KeysUI.cs).
// A new action: add it to Act, give it a row in All with its default keys, and ask Keys.Down / Held / Up for it. Nothing else.
using System.Collections.Generic; using System.Text;
using UnityEngine;

/// These names are what gets saved, so don't rename them.
public enum Act { Forward, Left, Back, Right, Jump, Walk, Crouch, Fire, Grapple, Scope, Reload, Bat, Gun, Wool, Frag, Smoke, Pearl, SheepBomb, NextItem, PrevItem, Shop, Emotes, Scores }

public static class Keys {
    /// The wheel's two directions are ordinary keys here. KeyCode has nothing at 1 and 2.
    public const KeyCode WheelUp = (KeyCode)1, WheelDown = (KeyCode)2;
    public const int SLOTS = 2; const int CODES = 1024;
    public class Info { public Act act; public string group, usual, royale; public string name => G.Royale && royale != null ? royale : usual; public bool hold; public KeyCode a, b; }
    static Info I(Act act, string group, string name, KeyCode a, KeyCode b = KeyCode.None, bool hold = false) => new Info { act = act, group = group, usual = name, royale = InRoyale(act), a = a, b = b, hold = hold };
    /// What a key does in the battle royale, where that's something else
    static string InRoyale(Act a) { switch (a) { case Act.Crouch: return "Crouch, dive"; case Act.Fire: return "Shoot, bonk, drink"; case Act.Scope: return "Scope (snipers)"; case Act.Gun: return "First gun"; case Act.Wool: return "Second gun"; case Act.Frag: return "Bandages"; case Act.Smoke: return "Mini Shields"; case Act.Pearl: return "Big Shields"; case Act.SheepBomb: return "Things to throw"; case Act.Shop: return "Open, swap, help up"; default: return null; } }
    /// Crouch is C in a browser: Ctrl + W closes the page on Windows.
    /// In the order of Act. hold: it lasts as long as the key is down, so the wheel can't do it.
    public static readonly Info[] All = {
        I(Act.Forward, "MOVING", "Forward", KeyCode.W, hold: true), I(Act.Left, "MOVING", "Left", KeyCode.A, hold: true), I(Act.Back, "MOVING", "Backward", KeyCode.S, hold: true), I(Act.Right, "MOVING", "Right", KeyCode.D, hold: true),
        I(Act.Jump, "MOVING", "Jump", KeyCode.Space), I(Act.Walk, "MOVING", "Walk, steadier aim", KeyCode.LeftShift, hold: true), I(Act.Crouch, "MOVING", "Crouch (small gaps)", Web.On ? KeyCode.C : KeyCode.LeftControl, hold: true),
        I(Act.Fire, "FIGHTING", "Shoot, bonk, build", KeyCode.Mouse0, hold: true), I(Act.Grapple, "FIGHTING", "Grapple", KeyCode.Mouse1, KeyCode.Q, true), I(Act.Scope, "FIGHTING", "Scope (Sniper only)", KeyCode.Mouse1, hold: true), I(Act.Reload, "FIGHTING", "Reload", KeyCode.R),
        I(Act.Bat, "ITEMS", "Bat", KeyCode.Alpha1), I(Act.Gun, "ITEMS", "Gun, again to swap", KeyCode.Alpha2), I(Act.Wool, "ITEMS", "Wool", KeyCode.Alpha3), I(Act.Frag, "ITEMS", "Frag", KeyCode.Alpha4), I(Act.Smoke, "ITEMS", "Smoke", KeyCode.Alpha5), I(Act.Pearl, "ITEMS", "Pearl", KeyCode.Alpha6), I(Act.SheepBomb, "ITEMS", "Sheep Bomb", KeyCode.Alpha7),
        I(Act.NextItem, "ITEMS", "Next item", WheelDown), I(Act.PrevItem, "ITEMS", "Previous item", WheelUp),
        I(Act.Shop, "THE REST", "Shop, near its sheep", KeyCode.B, KeyCode.E), I(Act.Emotes, "THE REST", "Emotes", KeyCode.T, hold: true), I(Act.Scores, "THE REST", "Scores", KeyCode.Tab, hold: true),
    };
    static readonly KeyCode[] bound = new KeyCode[All.Length * SLOTS]; static readonly bool[] spent = new bool[CODES]; static bool anySpent;
    public static KeyCode Get(Act a, int slot) => bound[(int)a * SLOTS + slot];
    public static bool Has(Act a, KeyCode k) => k != KeyCode.None && (Get(a, 0) == k || Get(a, 1) == k);

    // ---------- reading ----------
    /// Went down this frame. but: leaves out keys that also do that (right click with a Sniper scopes instead of grappling).
    public static bool Down(Act a) => Down(Get(a, 0), a) || Down(Get(a, 1), a);
    public static bool Down(Act a, Act but) { KeyCode x = Get(a, 0), y = Get(a, 1); return !Has(but, x) && Down(x, a) || !Has(but, y) && Down(y, a); }
    public static bool Held(Act a) => Held(Get(a, 0), a) || Held(Get(a, 1), a);
    public static bool Held(Act a, Act but) { KeyCode x = Get(a, 0), y = Get(a, 1); return !Has(but, x) && Held(x, a) || !Has(but, y) && Held(y, a); }
    /// Let go this frame, and no other key is still holding it.
    public static bool Up(Act a) => (RawUp(Get(a, 0)) || RawUp(Get(a, 1))) && !Held(a);
    /// A wheel notch did it. A notch is over within a frame, so jumping remembers it for a moment.
    public static bool Rolled(Act a) { Tick(); return notch != KeyCode.None && Has(a, notch) && !Busy(notch, a); }

    static bool Down(KeyCode k, Act a) => k != KeyCode.None && RawDown(k) && !Busy(k, a);
    static bool Held(KeyCode k, Act a) => k != KeyCode.None && RawHeld(k) && !Busy(k, a);
    /// Something on the screen is using this key right now.
    static bool Busy(KeyCode k, Act a) {
        if (anySpent && spent[(int)k]) return true;
        if (k == KeyCode.Mouse0 && (G.phase != Phase.Playing || G.shopOpen || UI.Paused)) return true; // the pointer is out: left click only clicks, whatever else it's set to
        return UI.WheelOpen && a != Act.Emotes && (k == WheelUp || k == WheelDown || k == KeyCode.Q || k == KeyCode.E || k == KeyCode.Mouse0 || k == KeyCode.Mouse1);
    }
    /// This key just closed something. It does nothing else until it's let go.
    public static void Spend(KeyCode k) { if (k == KeyCode.None) return; spent[(int)k] = anySpent = true; }
    public static void Spend(Act a) { for (int s = 0; s < SLOTS; s++) { var k = Get(a, s); if (k != KeyCode.None && (RawHeld(k) || RawDown(k))) Spend(k); } }

    // Keys nobody can change: Esc, the menus' clicks, the numbers in the shop, turning the emote wheel's pages.
    public static bool Tap(KeyCode k) => RawDown(k);
    public static bool Pressed(KeyCode k) => RawHeld(k);
    public static Vector2 Look => Testing ? Vector2.zero : new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
    public static Vector2 Pointer => Input.mousePosition;
    /// The match holds on to the mouse. Copies started with -updates are for testing: those never touch the real one, somebody may be using it.
    public static bool Grabbed { get; private set; } static readonly bool handsOff = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-updates") >= 0;
    public static void Grab(bool on) {
        Grabbed = on; if (handsOff) return; var m = on ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState != m) Cursor.lockState = m; if (Cursor.visible == on) Cursor.visible = !on;
    }

    /// For tests: a key that is held down, and what the wheel says, instead of the real ones.
    public static bool Testing; public static KeyCode TestKey; public static float TestScroll; static KeyCode testNow, testWas;
    static bool RawDown(KeyCode k) { Tick(); return k == WheelUp || k == WheelDown ? notch == k : Testing ? k == testNow && testWas != k && k != KeyCode.None : Input.GetKeyDown(k); }
    static bool RawHeld(KeyCode k) { Tick(); return k > WheelDown && (Testing ? k == testNow : Input.GetKey(k)); }
    static bool RawUp(KeyCode k) { Tick(); return k > WheelDown && (Testing ? k == testWas && testNow != k : Input.GetKeyUp(k)); }

    // ---------- the wheel ----------
    // A wheel with clicks sends one number per notch: 1 on Windows, on a Mac anything from .1 (slow) to 10 (fast). Trackpads and smooth wheels send
    // a number every single frame and keep going after you let go. So: the first thing after a pause is a notch. In a steady stream it takes a good
    // bit of scrolling for another one, not too quickly after the last, and nothing once the stream is dying down.
    const float QUIET = .03f, FAR = 5, GAP = .12f, DYING = .35f;
    static KeyCode notch; static int frame = -1; static float scrollAt = -9, notchAt = -9, far, peak; static bool scrollUp;
    /// Once a frame, whoever asks first.
    public static void Tick() {
        if (frame == Time.frameCount) return; frame = Time.frameCount; testWas = testNow; testNow = TestKey;
        notch = Notch(Testing ? TestScroll : Input.mouseScrollDelta.y, Time.unscaledTime, Time.unscaledDeltaTime);
        if (anySpent) { anySpent = false; for (int i = 0; i < CODES; i++) if (spent[i]) { var k = (KeyCode)i; if (k <= WheelDown || !(Testing ? k == testNow : Input.GetKey(k) || Input.GetKeyDown(k))) spent[i] = false; else anySpent = true; } }
    }
    static KeyCode Notch(float s, float now, float dt) {
        float size = Mathf.Abs(s); if (size < .01f) return KeyCode.None;
        bool up = s > 0, fresh = up != scrollUp || now - scrollAt > Mathf.Max(QUIET, dt * 1.5f); scrollUp = up; scrollAt = now;
        if (fresh) { peak = size; far = 0; } else {
            peak = Mathf.Max(peak, size); far += size; bool click = Mathf.Abs(size - Mathf.Round(size)) < .001f && !OnMac; // a whole number on Windows is a real notch, however quickly they come
            if (!click && (far < FAR || now - notchAt < GAP || size < peak * DYING)) return KeyCode.None;
        }
        far = 0; notchAt = now; return up ? WheelUp : WheelDown;
    }
    public static bool OnMac = Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor;

    // ---------- choosing ----------
    /// Why a key can't be used for this, or null when it can.
    public static string No(Act a, KeyCode k) {
        if (k == KeyCode.Escape) return "Esc always opens the menu";
        if (k == KeyCode.F10) return "F10 always leaves the game";
        if (k == KeyCode.LeftMeta || k == KeyCode.RightMeta || k == KeyCode.LeftWindows || k == KeyCode.RightWindows) return "Your computer wants that key for itself";
        if (k == KeyCode.CapsLock && OnMac) return "Caps Lock doesn't work as a game key on a Mac";
        if ((k == WheelUp || k == WheelDown) && All[(int)a].hold) return "This one is held down, and a wheel can't be";
        return Choice(k) ? null : "That one can't be used";
    }
    static bool Choice(KeyCode k) => k == WheelUp || k == WheelDown || k >= KeyCode.Backspace && (int)k < CODES && !(k >= KeyCode.JoystickButton0 && k <= KeyCode.Joystick8Button19) && System.Enum.IsDefined(typeof(KeyCode), k);
    static KeyCode[] choices;
    /// Whatever was pressed this frame, for the CONTROLS page. Only looks through all the keys while someone is choosing one.
    public static KeyCode Any() {
        Tick(); if (notch != KeyCode.None) return notch;
        if (choices == null) { var l = new List<KeyCode> { KeyCode.AltGr, KeyCode.RightAlt }; foreach (KeyCode k in System.Enum.GetValues(typeof(KeyCode))) if (Choice(k) && !l.Contains(k)) l.Add(k); choices = l.ToArray(); } // Windows says left Ctrl as well when it means Alt Gr, so that goes first
        foreach (var k in choices) if (RawDown(k)) return k; return KeyCode.None;
    }
    /// Other keys and other actions stay as they are: one key can do several things.
    public static void Set(Act a, int slot, KeyCode k) { bound[(int)a * SLOTS + slot] = k; Changed(); Save(); }
    public static void Reset() { foreach (var i in All) Default(i); Changed(); Save(); }
    static void Default(Info i) { bound[(int)i.act * SLOTS] = i.a; bound[(int)i.act * SLOTS + 1] = i.b; }
    public static bool Shared(Act a, KeyCode k) { if (k == KeyCode.None) return false; foreach (var i in All) if (i.act != a && Has(i.act, k)) return true; return false; }
    /// "Wheel up also does Previous item. Both will happen."
    public static string Note(Act a, KeyCode k) {
        if (!Shared(a, k)) return ""; if (a == Act.Grapple && Has(Act.Scope, k) || a == Act.Scope && Has(Act.Grapple, k)) return Name(k) + " scopes with the Sniper out, and grapples with anything else.";
        var b = new StringBuilder(); int n = 0; foreach (var i in All) if (i.act != a && Has(i.act, k)) { if (n++ > 0) b.Append(" + "); b.Append(i.name); }
        return Name(k) + " also does: " + b + ". That's fine, " + (n == 1 ? "both" : "they all") + " happen.";
    }

    // ---------- saving: "Jump=Space,WheelUp;Reload=F". Only what differs from the defaults, so a new action or a new default just works ----------
    public static string Pref = "keys";
    static string Word(KeyCode k) => k == WheelUp ? "WheelUp" : k == WheelDown ? "WheelDown" : k.ToString();
    static bool Word(string s, out KeyCode k) {
        k = s == "WheelUp" ? WheelUp : s == "WheelDown" ? WheelDown : KeyCode.None; if (k != KeyCode.None || s == "None") return true;
        return s.Length > 0 && char.IsLetter(s[0]) && System.Enum.TryParse(s, out k) && Choice(k);
    }
    public static string Written() { var b = new StringBuilder(); foreach (var i in All) if (Get(i.act, 0) != i.a || Get(i.act, 1) != i.b) b.Append(i.act).Append('=').Append(Word(Get(i.act, 0))).Append(',').Append(Word(Get(i.act, 1))).Append(';'); return b.ToString(); }
    static void Save() { string s = Written(); if (s == "") PlayerPrefs.DeleteKey(Pref); else PlayerPrefs.SetString(Pref, s); PlayerPrefs.Save(); }
    public static void Load() { Read(PlayerPrefs.GetString(Pref, "")); }
    /// Anything that makes no sense leaves that action on its default.
    public static void Read(string s) {
        foreach (var i in All) Default(i);
        if (s != null && s.Length < 4000) foreach (var part in s.Split(';')) {
            int eq = part.IndexOf('='); if (eq < 1) continue; var two = part.Substring(eq + 1).Split(','); if (two.Length != SLOTS) continue;
            foreach (var i in All) if (i.act.ToString() == part.Substring(0, eq)) {
                if (Word(two[0], out var x) && Word(two[1], out var y) && (x == KeyCode.None || No(i.act, x) == null) && (y == KeyCode.None || No(i.act, y) == null)) { bound[(int)i.act * SLOTS] = x; bound[(int)i.act * SLOTS + 1] = x == y ? KeyCode.None : y; } break;
            }
        }
        Changed();
    }

    // ---------- names, and every hint on the screen that mentions a key. Made once when something changes, not every frame ----------
    static readonly Dictionary<KeyCode, string> names = new Dictionary<KeyCode, string> {
        { KeyCode.None, "" }, { WheelUp, "Wheel up" }, { WheelDown, "Wheel down" }, { KeyCode.Mouse0, "Left click" }, { KeyCode.Mouse1, "Right click" }, { KeyCode.Mouse2, "Middle click" }, { KeyCode.Return, "Enter" }, { KeyCode.Escape, "Esc" }, { KeyCode.Backspace, "Backspace" },
        { KeyCode.UpArrow, "Up" }, { KeyCode.DownArrow, "Down" }, { KeyCode.LeftArrow, "Left" }, { KeyCode.RightArrow, "Right" }, { KeyCode.LeftControl, "Left Ctrl" }, { KeyCode.RightControl, "Right Ctrl" }, { KeyCode.LeftShift, "Left Shift" }, { KeyCode.RightShift, "Right Shift" },
        { KeyCode.BackQuote, "`" }, { KeyCode.Minus, "-" }, { KeyCode.Equals, "=" }, { KeyCode.LeftBracket, "[" }, { KeyCode.RightBracket, "]" }, { KeyCode.Backslash, "\\" }, { KeyCode.Semicolon, ";" }, { KeyCode.Quote, "'" }, { KeyCode.Comma, "," }, { KeyCode.Period, "." }, { KeyCode.Slash, "/" },
        { KeyCode.KeypadPeriod, "Pad ." }, { KeyCode.KeypadDivide, "Pad /" }, { KeyCode.KeypadMultiply, "Pad *" }, { KeyCode.KeypadMinus, "Pad -" }, { KeyCode.KeypadPlus, "Pad +" }, { KeyCode.KeypadEnter, "Pad Enter" }, { KeyCode.KeypadEquals, "Pad =" },
    };
    public static string Name(KeyCode k) {
        if (names.TryGetValue(k, out var s)) return s; s = k.ToString();
        if (OnMac && (k == KeyCode.LeftAlt || k == KeyCode.RightAlt)) s = k == KeyCode.LeftAlt ? "Left Option" : "Right Option";
        else if (s.StartsWith("Alpha")) s = s.Substring(5); else if (s.StartsWith("Keypad")) s = "Pad " + s.Substring(6); else if (s.StartsWith("Mouse")) s = "Mouse " + (k - KeyCode.Mouse0 + 1);
        else { var b = new StringBuilder(); for (int i = 0; i < s.Length; i++) { if (i > 0 && char.IsUpper(s[i]) && char.IsLower(s[i - 1])) b.Append(' '); b.Append(s[i]); } s = b.ToString(); }
        return names[k] = s;
    }
    /// The first key for something, or "" when it has none.
    public static string One(Act a) => Name(Get(a, 0) != KeyCode.None ? Get(a, 0) : Get(a, 1));
    static string Both(Act a) { string x = Name(Get(a, 0)), y = Name(Get(a, 1)); return x == "" ? y : y == "" ? x : x + " or " + y; }

    public static string ShopHint, ShopClose, EmoteButton, EmoteDrag, EmotePages, HowTo; public static readonly string[] Hotbar = new string[7];
    static void Changed() {
        string shop = One(Act.Shop), emote = One(Act.Emotes);
        ShopHint = shop == "" ? "Pick a key for the shop: Esc, CONTROLS" : "[" + shop + "]  Shop"; ShopClose = shop == "" ? "Close  [Esc]" : "Close  [" + shop + "]";
        EmoteButton = emote == "" ? "EMOTE" : "EMOTE\n(hold " + emote + ")"; EmoteDrag = "Drag to one and let go of " + Both(Act.Emotes);
        bool q = Has(Act.Emotes, KeyCode.Q), e = Has(Act.Emotes, KeyCode.E); EmotePages = "scroll" + (q && e ? "" : q ? " or E" : e ? " or Q" : " or Q / E") + "\nfor more";
        for (int i = 0; i < 7; i++) Hotbar[i] = One(Act.Bat + i);
        var b = new StringBuilder(); void Line(string keys, string what) { if (keys == "") return; if (b.Length > 0 && b[b.Length - 1] != '\n') b.Append(", "); b.Append(keys).Append(' ').Append(what); }
        void End() { if (b.Length > 0 && b[b.Length - 1] != '\n') b.Append('\n'); }
        Line(Row(Act.Forward, 4), "run"); Line(Both(Act.Jump), "jump"); End(); Line(Both(Act.Crouch), "crouch"); End(); Line(Both(Act.Fire), "shoot, bonk, build"); End(); Line(Both(Act.Grapple), "grapple"); End();
        if (Shared(Act.Scope, Get(Act.Scope, 0)) && Has(Act.Grapple, Get(Act.Scope, 0))) b.Append("(or scope, with a Sniper)"); else Line(Both(Act.Scope), "scope, with a Sniper"); End();
        Line(Both(Act.Reload), "reload"); End(); Line(One(Act.Bat), "bat"); Line(One(Act.Gun), "gun"); Line(Row(Act.Wool, 5), "items"); End(); Line(One(Act.Shop), "shop"); Line(One(Act.Emotes), "emotes"); End(); Line(One(Act.Scores), "scores"); Line("Esc", "menu");
        HowTo = b.Append("\n\nBreak beds. Protect yours.").ToString();
    }
    /// Keys for a few actions in a row: "WASD", "3-7", or one by one.
    static string Row(Act first, int n) {
        bool letters = true, count = true; string all = "", spaced = "";
        for (int i = 0; i < n; i++) { string s = One(first + i); if (s == "") { letters = count = false; continue; } if (s.Length != 1 || !char.IsLetter(s[0])) letters = false; if (Get(first + i, 0) != Get(first, 0) + i || Get(first, 0) < KeyCode.Alpha0 || Get(first + i, 0) > KeyCode.Alpha9) count = false; all += s; spaced += (spaced == "" ? "" : " ") + s; }
        return count ? One(first) + "-" + One(first + n - 1) : letters ? all : spaced;
    }
}
