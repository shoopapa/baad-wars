// The settings of a Baad Wars match: what the host picks in the lobby. Only for this mode: Campaign gets normal ones and can bring its own class like this.
// A new setting: add it to Rule, a row to Opts (same order), a line to "what they do", and use that in the game. The screen, saving and sending take care of themselves.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public enum Rule { Bots, Skill, Respawn, Bed, Money, Gear, Events, Guns, Gravity }

public class BattleRules {
    public class Opt { public string id, name; public int normal; public (string label, string hint, string brief)[] picks; } // brief: how the lobby sums it up
    public static readonly Opt[] Opts = {
        new Opt { id = "bots", name = "Bots", normal = 2, picks = new[] {
            ("None", "Only people. Teams without any sit this one out", "no bots"), ("Teams of 1", "Bots join teams that have nobody", "teams of 1"), ("Teams of 2", "Bots fill every team up to 2. People count too", "teams of 2"),
            ("Teams of 3", "Bots fill every team up to 3. People count too", "teams of 3"), ("Teams of 4", "Bots fill every team up to 4. People count too", "teams of 4") } },
        new Opt { id = "skill", name = "Bot skill", normal = 1, picks = new[] {
            ("Easy", "Slow, clumsy and bad at aiming", "easy bots"), ("Normal", "As baad as always", "normal bots"), ("Hard", "Quick, sharp and after your bed", "hard bots"), ("Ewe're dead", "Not fair, on purpose", "unfair bots") } },
        new Opt { id = "respawn", name = "Respawn time", normal = 1, picks = new[] {
            ("2 seconds", "Blink and you're back", "2 s respawn"), ("5 seconds", "The usual wait", "5 s respawn"), ("10 seconds", "Dying hurts", "10 s respawn") } },
        new Opt { id = "bed", name = "Beds", normal = 1, picks = new[] {
            ("Soft", "5 hits with the first bat", "soft beds"), ("Normal", "10 hits with the first bat", "normal beds"), ("Tough", "20 hits with the first bat", "tough beds") } },
        new Opt { id = "money", name = "Money speed", normal = 1, picks = new[] {
            ("Slow", "Half as much iron, gold and diamonds", "slow money"), ("Normal", "Iron, gold and diamonds as usual", "normal money"), ("Fast", "Twice as much of everything", "fast money"), ("Silly", "Five times as much of everything", "silly money") } },
        new Opt { id = "gear", name = "Starting gear", normal = 0, picks = new[] {
            ("Normal", "Wooden bat, pistol, 12 wool", "normal gear"), ("Pocket money", "Plus 40 iron and 10 gold to spend", "pocket money"), ("Tooled up", "Nail bat, SMG, 32 wool, 2 frags", "tooled up"), ("Everything", "Best of everything, until you die", "start with everything") } },
        new Opt { id = "events", name = "Timed events", normal = 0, picks = new[] {
            ("Normal", "Diamonds 2:00, sheep 4:00, beds blow up 7:00, wolves 9:00", "normal events"), ("Fast", "Diamonds 1:00, sheep 2:00, beds blow up 3:30, wolves 4:30", "fast events"), ("Off", "Beds never blow up, so matches can run long", "no events") } },
        new Opt { id = "guns", name = "Weapons", normal = 0, picks = new[] { ("Everything", "Bats, guns and bombs", "guns on"), ("No guns", "Bats and bombs only", "no guns") } },
        new Opt { id = "gravity", name = "Gravity", normal = 0, picks = new[] { ("Normal", "What goes up comes down", "normal gravity"), ("Low", "Big floaty jumps", "low gravity") } },
    };
    /// Whatever a preset doesn't mention is normal.
    public static readonly (string name, string blurb, string code)[] Presets = {
        ("NORMAL", "The game as it comes", ""),
        ("CHILL", "Easy bots, tough beds", "skill=0,bed=2,money=2,gear=1"),
        ("CHAOS", "Everything, floating", "bots=3,respawn=0,money=3,gear=3,events=1,gravity=1"),
        ("SWEATY", "Hard bots, slow comebacks", "skill=2,respawn=2,bed=0,money=0"),
    };

    readonly int[] v = Opts.Select(o => o.normal).ToArray();
    public int this[Rule r] => v[(int)r];

    // ---------- what they do ----------
    public int TeamFill => this[Rule.Bots]; // bots bring every team up to this many, or to the biggest team of people
    public float Respawn => this[Rule.Respawn] == 0 ? 2f : this[Rule.Respawn] == 1 ? 5f : 10f;
    public float BedHurt => this[Rule.Bed] == 0 ? 2f : this[Rule.Bed] == 1 ? 1f : .5f; // times BED_TOUGH in Game.cs
    public float Money => this[Rule.Money] == 0 ? .5f : this[Rule.Money] == 1 ? 1f : this[Rule.Money] == 2 ? 2f : 5f;
    public float EventPace => this[Rule.Events] == 0 ? 1f : this[Rule.Events] == 1 ? .5f : 0f; // 0 = off
    public bool Guns => this[Rule.Guns] == 0;
    public float Gravity(float map) => this[Rule.Gravity] == 0 ? map : Mathf.Min(map * .5f, -7f);
    public void StartGear(PlayerInfo p) { // on top of Kit
        var i = p.items; i[(int)Item.Wool] = 12; int g = this[Rule.Gear]; if (g == 1) { p.res[(int)Res.Iron] += 40; p.res[(int)Res.Gold] += 10; }
        if (g == 2) { i[(int)Item.Bat] = 2; i[(int)Item.Wool] = 32; i[(int)Item.Frag] = 2; if (Guns) i[(int)Item.Smg] = 1; }
        if (g == 3) { i[(int)Item.Bat] = 4; i[(int)Item.Wool] = 64; for (var k = Item.Frag; k <= Item.SheepBomb; k++) i[(int)k] = 3; if (Guns) foreach (var k in G.Ranged) i[(int)k] = 1; }
    }

    // ---------- as text, for sending and saving: only what isn't normal, by name, so old saves survive new settings ----------
    public string Code => string.Join(",", Opts.Select((o, i) => (o, i)).Where(x => v[x.i] != x.o.normal).Select(x => x.o.id + "=" + v[x.i]));
    public static BattleRules Parse(string s) {
        var r = new BattleRules(); foreach (var part in (s ?? "").Split(',')) { var kv = part.Split('='); int i = System.Array.FindIndex(Opts, o => o.id == kv[0]); if (i >= 0 && kv.Length == 2 && int.TryParse(kv[1], out var n) && n >= 0 && n < Opts[i].picks.Length) r.v[i] = n; }
        return r;
    }
    public BattleRules With(Rule r, int pick) { var c = Parse(Code); c.v[(int)r] = pick; return c; }
    public bool IsNormal(Rule r) => v[(int)r] == Opts[(int)r].normal;
    public string PresetName { get { string c = Code; foreach (var p in Presets) if (Parse(p.code).Code == c) return p.name; return "CUSTOM"; } }
    /// One line: how many and how good the bots are, then whatever else is different.
    public string Summary { get {
        var l = new List<string>(); for (int i = 0; i < Opts.Length; i++) if ((Rule)i == Rule.Bots || (Rule)i == Rule.Skill && TeamFill > 0 || (Rule)i != Rule.Skill && v[i] != Opts[i].normal) l.Add(Opts[i].picks[v[i]].brief);
        if (l.Count == (TeamFill > 0 ? 2 : 1)) l.Add("everything else as usual"); string s = string.Join(", ", l); return char.ToUpper(s[0]) + s.Substring(1);
    } }

    // ---------- the match being played, and what the host has picked for the next one. The host decides, everyone has a copy ----------
    public static BattleRules Now = new BattleRules(), Next = new BattleRules();
    /// Where the host's picks are kept. The settings test has its own place, and the other test hooks keep nothing: they always start from normal, even side by side.
    public static readonly string Key = System.Environment.GetCommandLineArgs() is var a && a.Contains("-testsettings") ? "battle_rules_test" : a.Any(x => x.StartsWith("-test") || x.StartsWith("-auto")) ? "" : "battle_rules";
    public static void Forget() { Now = new BattleRules(); Next = new BattleRules(); }
    public static void Load() => Next = Parse(Key == "" ? "" : PlayerPrefs.GetString(Key, ""));
    public static void Save() { if (Key == "") return; PlayerPrefs.SetString(Key, Next.Code); PlayerPrefs.Save(); }
}
