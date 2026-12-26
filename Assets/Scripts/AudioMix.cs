// The mixer: decides which sounds get to play, how loud, and keeps the total comfortable. Plain C#, no Unity calls.
// Play / Listen / Song are called by the game; Render is called by the audio thread and never allocates.
using System; using System.Collections.Generic; using System.Threading;

public enum Bus { Ui, Own, World, Alert } // Ui: menus. Own: what you do. World: everybody else, a soft bed. Alert: always gets through

public class Sound {
    public string name, group; public Bus bus; public int takes = 1, max = 2, prio = 3, last = -1; // prio 0-9: who may push out whom
    public float loud = -26, gap, near = 4, far = 45, duck, wet = .1f, vary = .03f;                // loud = dB as heard up close; near / far in metres; duck = dB everything else steps back
    public bool gun; public volatile short[][] pcm;                                                 // gun: a new shot from the same gun cuts the old one short, so fast fire stays one gun
}

public class Mixer {
    // ---------- the balance sheet: change levels here ----------
    static Sound S(string name, Bus bus, float loud, int takes = 1, int max = 2, int prio = 3, float gap = .05f, float near = 4, float far = 45, float duck = 0, float wet = .1f, float vary = .03f, string group = null, bool gun = false) =>
        new Sound { name = name, bus = bus, loud = loud, takes = takes, max = max, prio = prio, gap = gap, near = near, far = far, duck = duck, wet = wet, vary = vary, group = group ?? name, gun = gun };
    public static readonly Sound[] Table = {
        S("click", Bus.Ui, -30, 3, 1, 2, .05f, wet: 0), S("hover", Bus.Ui, -38, 3, 1, 1, .04f, wet: 0), S("swish", Bus.Ui, -34, 2, 1, 2, .08f, wet: .03f), S("deny", Bus.Ui, -28, 1, 1, 3, .2f, wet: 0), S("buy", Bus.Ui, -25, 2, 2, 4, .08f, wet: .12f), S("shop", Bus.Ui, -29, 3, 1, 3, .6f),
        S("ready", Bus.Alert, -24, 1, 1, 6, .2f, wet: .2f), S("cancel", Bus.Alert, -26, 1, 1, 6, .2f, wet: .2f), S("tick", Bus.Alert, -26, 1, 1, 6, .3f, wet: .15f), S("go", Bus.Alert, -21, 1, 1, 8, .5f, duck: 4, wet: .25f),
        S("win", Bus.Alert, -19, 1, 1, 9, 1, duck: 9, wet: .25f, vary: 0), S("lose", Bus.Alert, -20, 1, 1, 9, 1, duck: 9, wet: .25f, vary: 0), S("herd", Bus.Alert, -20, 1, 1, 8, 2, duck: 5, wet: .3f), S("bedalarm", Bus.Alert, -19.5f, 2, 1, 9, 1.6f, duck: 7, wet: .12f), S("bedbreak", Bus.Alert, -18.5f, 2, 2, 9, .25f, duck: 8, wet: .25f), S("died", Bus.Alert, -21, 2, 1, 8, .5f, duck: 5, wet: .2f), S("respawn", Bus.Alert, -26, 1, 1, 5, .5f, wet: .25f),
        S("hurt", Bus.Alert, -21, 4, 1, 8, .14f, duck: 3, vary: .05f), S("headshot", Bus.Alert, -22, 3, 1, 7, .06f, wet: .12f, vary: .02f), S("hit", Bus.Own, -27, 5, 1, 5, .05f, wet: .04f, group: "hits"), S("hitbed", Bus.Own, -25, 4, 1, 5, .07f, group: "hits"), S("hitwool", Bus.Own, -28, 5, 2, 3, .07f, near: 4, far: 22),
        // guns: as loud as this in your own hands; other people's go through the World bus and fall off with distance
        S("pistol", Bus.World, -21.5f, 5, 4, 5, .03f, 5, 65, 0, .16f, .035f, "shots", true), S("smg", Bus.World, -23.5f, 6, 4, 5, .02f, 5, 60, 0, .1f, .03f, "shots", true), S("rifle", Bus.World, -21.5f, 6, 4, 5, .02f, 5, 75, 0, .14f, .03f, "shots", true), S("shotgun", Bus.World, -18.5f, 4, 3, 6, .03f, 6, 75, 0, .2f, .035f, "shots", true), S("sniper", Bus.World, -18, 3, 2, 6, .03f, 8, 110, 2, .28f, .03f, "shots", true),
        S("boom", Bus.World, -16, 4, 3, 8, .07f, 9, 120, 7, .3f, .05f, "booms"), S("boombaa", Bus.World, -15.5f, 3, 2, 8, .07f, 9, 120, 7, .3f, .04f, "booms"), S("smoke", Bus.World, -26, 2, 2, 4, .1f, 5, 40), S("pearl", Bus.World, -26, 3, 2, 4, .12f, 5, 40, wet: .25f),
        S("bat", Bus.World, -28, 4, 2, 3, .08f, 3, 18, vary: .05f), S("grapple", Bus.World, -28, 3, 2, 3, .1f, 4, 26, vary: .05f), S("nope", Bus.Own, -31, 2, 1, 2, .15f), S("throw", Bus.Own, -30, 2, 1, 3, .15f),
        S("place", Bus.World, -30, 5, 2, 2, .09f, 3, 18, vary: .05f), S("jump", Bus.Own, -36, 4, 1, 1, .15f, wet: .05f, vary: .04f), S("land", Bus.Own, -32, 4, 1, 2, .15f, wet: .08f), S("step", Bus.Own, -41, 6, 1, 0, .12f, wet: .04f, vary: .06f),
        S("reload", Bus.Own, -30, 3, 1, 4, .2f), S("reloaded", Bus.Own, -29, 3, 1, 4, .2f), S("dry", Bus.Own, -31, 3, 1, 4, .12f), S("equip", Bus.Own, -34, 4, 1, 2, .08f), S("charge", Bus.Own, -33, 2, 1, 2, .2f), S("pickup", Bus.Own, -32, 4, 1, 2, .22f, wet: .12f, vary: 0), S("shieldend", Bus.Own, -30, 1, 1, 4, .5f),
        S("baa", Bus.World, -29, 14, 2, 1, .5f, 3, 24, wet: .16f, vary: .05f, group: "sheep"), S("yelp", Bus.World, -25, 4, 2, 4, .15f, 4, 32, wet: .14f, vary: .06f, group: "sheep"), S("fuse", Bus.World, -25, 4, 3, 6, .06f, 5, 34, vary: .02f),
        S("laugh", Bus.World, -26, 2, 1, 3, .5f, 4, 26, wet: .14f, group: "emote"), S("cry", Bus.World, -27, 2, 1, 3, .5f, 4, 26, wet: .14f, group: "emote"), S("snore", Bus.World, -29, 2, 1, 2, .5f, 4, 20, group: "emote"), S("timber", Bus.World, -26, 1, 1, 3, .5f, 4, 26, group: "emote"), S("flip", Bus.World, -29, 2, 1, 2, .3f, 4, 24, group: "emote"), S("cluck", Bus.World, -28, 3, 1, 2, .5f, 4, 24, group: "emote"),
        // ---- battle royale only, so they're made last
        S("cannon", Bus.World, -19.5f, 4, 3, 5, .03f, 6, 85, 0, .2f, .035f, "shots", true), S("ewezi", Bus.World, -24, 6, 4, 5, .02f, 5, 55, 0, .08f, .03f, "shots", true), S("ram", Bus.World, -20.5f, 5, 4, 5, .02f, 6, 85, 0, .16f, .03f, "shots", true), S("shears", Bus.World, -19.5f, 4, 3, 6, .03f, 7, 105, 1, .24f, .03f, "shots", true),
        S("shieldhit", Bus.Own, -26, 4, 1, 5, .05f, wet: .1f, group: "hits"), S("shieldbreak", Bus.World, -22, 2, 2, 6, .1f, 5, 40, 2, .2f), S("clang", Bus.World, -20, 3, 2, 7, .08f, 6, 50, 3, .2f), S("helmetbreak", Bus.World, -20.5f, 2, 2, 7, .1f, 6, 45, 3, .18f),
        S("loot", Bus.Own, -30, 3, 1, 3, .08f, wet: .12f), S("chest", Bus.World, -25, 2, 2, 4, .2f, 5, 32, wet: .22f), S("drink", Bus.World, -28, 3, 2, 3, .3f, 3, 18), S("bandage", Bus.World, -30, 3, 2, 3, .3f, 3, 16), S("healed", Bus.World, -27, 2, 1, 4, .3f, 3, 18, wet: .18f),
        S("knocked", Bus.World, -22, 2, 2, 7, .2f, 5, 40, 3, .18f), S("revive", Bus.World, -24, 2, 1, 6, .3f, 5, 30, wet: .22f), S("fog", Bus.Alert, -27, 4, 1, 6, .3f, vary: .05f), S("glide", Bus.World, -29, 3, 2, 3, .2f, 4, 28), S("hardland", Bus.World, -23, 3, 2, 6, .15f, 4, 28),
        S("crate", Bus.Alert, -22, 1, 1, 7, 1, duck: 3, wet: .25f, vary: 0), S("howl", Bus.Alert, -22.5f, 2, 1, 8, 2, duck: 4, wet: .4f), S("area", Bus.Alert, -31, 1, 1, 4, 1, wet: .35f, vary: 0) };
    static int GroupMax(string g) => g == "shots" ? 5 : g == "booms" ? 3 : g == "sheep" ? 3 : g == "emote" ? 2 : 99;
    public const int BUDGET = 14;                                   // sounds at once, all kinds together
    const float WORLD_BED = -23, WORLD_SQUEEZE = .4f;               // above this level the World bus is pressed down to this share of the overshoot
    const float BUSY = -20;                                         // average level where the whole mix starts to lean back
    const float SONG_LOUD = -27, SONG_NEAR = 4, SONG_FAR = 32, CEILING = .8f;

    // ---------- from the game ----------
    readonly Dictionary<string, Sound> byName = new Dictionary<string, Sound>(); readonly Random rnd = new Random();
    public volatile float effects = 1, music = 1; public readonly float rate;
    struct Cmd { public Sound s; public int take; public float vol, pitch, x, y, z; public bool flat; public double at; }
    struct Ear { public float x, y, z, rx, ry, rz, fx, fy, fz; }
    Cmd[] inbox = new Cmd[64], work = new Cmd[64]; int inCount; readonly object door = new object(); Ear earIn, ear;
    short[] songIn, songNow, songOld; double songInAt; float songX, songY, songZ, sx, sy, sz; bool songFlat;

    public Mixer(float sampleRate) { rate = sampleRate; foreach (var s in Table) { s.last = -1; byName[s.name] = s; } for (int i = 0; i < voices.Length; i++) voices[i] = new Voice(); SetUpRoom(); SetUpLimiter(); }
    public Sound Get(string name) => byName.TryGetValue(name, out var s) ? s : null;
    /// flat: not in the world, plays in the middle. at: the caller's clock in seconds
    public void Play(Sound s, double at, float vol, float pitch, bool flat, float x, float y, float z) {
        var p = s?.pcm; if (p == null || vol <= 0) return; int t = p.Length == 1 ? 0 : rnd.Next(p.Length - (s.last >= 0 ? 1 : 0)); if (p.Length > 1 && s.last >= 0 && t >= s.last) t++; s.last = t; // never the same take twice running
        pitch *= 1 + s.vary * ((float)rnd.NextDouble() * 2 - 1); vol *= 1 - .12f * (float)rnd.NextDouble();
        lock (door) if (inCount < inbox.Length) inbox[inCount++] = new Cmd { s = s, take = t, vol = vol, pitch = pitch, flat = flat, x = x, y = y, z = z, at = at };
    }
    public void Listen(float x, float y, float z, float rx, float ry, float rz, float fx, float fy, float fz) { lock (door) earIn = new Ear { x = x, y = y, z = z, rx = rx, ry = ry, rz = rz, fx = fx, fy = fy, fz = fz }; }
    /// The one song that may play now (null = none). since: seconds into it, so it lines up with the dance
    public void Song(short[] pcm, double since, bool flat, float x, float y, float z) { lock (door) { if (pcm != songIn) songInAt = since; songIn = pcm; songFlat = flat; songX = x; songY = y; songZ = z; } }

    // ---------- on the audio thread ----------
    class Voice { public Sound s; public short[] d; public double pos, step, start, cmdAt; public float vol, x, y, z, l, r, lp, z1, z2, fade, fadeBy, level, pop; public bool flat, own, on, fresh; public int wait; }
    readonly Voice[] voices = new Voice[BUDGET + 16]; const int B = 128; readonly float[] mono = new float[B], fxL = new float[B], fxR = new float[B], wL = new float[B], wR = new float[B], send = new float[B], muL = new float[B], muR = new float[B];
    double clock; int quiet; float duck = 1, worldEnv, worldGain = 1, longEnv, lean = 1, songPosFade = 0, songL, songR, songLp, songZ1; double songPos, songOldPos; float songOldFade;
    // for tests and tuning
    public int playing, dropped, stolen, started; public float peakIn, peakOut, duckNow = 1, bedNow = 1, leanNow = 1;

    /// Fills interleaved frames, replacing what was there.
    public void Render(float[] o, int channels) {
        int frames = o.Length / channels, n; lock (door) { n = inCount; inCount = 0; var t = inbox; inbox = work; work = t; ear = earIn; sx = songX; sy = songY; sz = songZ; if (songIn != songNow) { if (songNow != null) { songOld = songNow; songOldPos = songPos; songOldFade = songPosFade; } songNow = songIn; songPosFade = 0; if (songNow != null) songPos = songInAt * Synth.SR % songNow.Length; } }
        for (int i = 0; i < n; i++) { Begin(ref work[i]); work[i].s = null; }
        bool idle = songNow == null && songOld == null && roomTail < 1e-6f; if (idle) foreach (var v in voices) if (v.on) { idle = false; break; } quiet = idle ? quiet + 1 : 0; if (quiet > 40) { Array.Clear(o, 0, o.Length); clock += frames; playing = 0; return; } // nothing going on: cost nothing
        for (int at = 0; at < frames; at += B) Block(o, at, Math.Min(B, frames - at), channels);
    }
    static float Db(float db) => (float)Math.Pow(10, db / 20); static float Level(float g) => 20 * (float)Math.Log10(g + 1e-6f);
    /// 1 up close, gentle at first, silent at far
    static float Falloff(Sound s, float d) { if (d <= s.near) return 1; if (d >= s.far) return 0; float k = 1 - (d - s.near) / (s.far - s.near); return s.near / d * (k * (2 - k)); }
    float Dist(float x, float y, float z) { x -= ear.x; y -= ear.y; z -= ear.z; return (float)Math.Sqrt(x * x + y * y + z * z); }
    float Score(Voice v) => v.s.prio * 9 + Level(v.level) + v.s.loud * .5f - (float)((clock - v.start) / rate) * 5; // important, loud and new wins

    void Begin(ref Cmd c) {
        var s = c.s; float dist = c.flat ? 0 : Dist(c.x, c.y, c.z), fall = Falloff(s, dist), level = c.vol * fall; if (level < .02f) { dropped++; return; }
        bool own = c.flat || dist < 1.7f; Voice same = null, weakest = null, rival = null; int mine = 0, group = 0, all = 0; double wish = clock;
        foreach (var v in voices) {
            if (!v.on || v.fadeBy > 0) continue; all++; float sc = Score(v); if (weakest == null || sc < Score(weakest)) weakest = v;
            if (v.s.group == s.group) { group++; if (rival == null || sc < Score(rival)) rival = v; }
            if (v.s != s) continue; mine++; if (rival == null || rival.s != s || sc < Score(rival)) rival = v;
            if (s.gun && v.flat == c.flat && Near(v, ref c)) { if (same == null || v.start > same.start) same = v; }
            else if (c.at - v.cmdAt < s.gap && (!s.gun || dist > 20)) { dropped++; return; }
        }
        if (same != null) { // the same gun again: start on its own beat, whatever the frame rate did, and let the last shot go quickly
            double gap = c.at - same.cmdAt; if (gap < s.gap) { dropped++; return; } if (gap < .3) wish = Math.Min(clock + rate * .03, Math.Max(clock, same.start + gap * rate)); Fade(same, .05f, (int)(wish - clock)); mine--; group--; all--;
        }
        float score = s.prio * 9 + Level(level) + s.loud * .5f;
        if (mine >= s.max || group >= GroupMax(s.group)) { if (rival == null || rival == same || Score(rival) > score) { dropped++; return; } Fade(rival, .03f, 0); stolen++; all--; if (weakest == rival) weakest = null; }
        if (all >= BUDGET) { if (weakest == null) { foreach (var v in voices) if (v.on && v.fadeBy <= 0 && (weakest == null || Score(v) < Score(weakest))) weakest = v; } if (weakest == null || Score(weakest) > score) { dropped++; return; } Fade(weakest, .03f, 0); stolen++; }
        Voice free = null; foreach (var v in voices) { if (!v.on) { free = v; break; } if (v.fadeBy > 0 && (free == null || v.fade < free.fade)) free = v; } if (free == null || (free.on && free.fade > .1f)) { dropped++; return; }
        started++; free.s = s; free.d = s.pcm[c.take]; free.pos = 0; free.step = Synth.SR / (double)rate * Math.Max(.4f, Math.Min(2.5f, c.pitch)); free.vol = c.vol; free.x = c.x; free.y = c.y; free.z = c.z; free.flat = c.flat; free.own = own; free.on = free.fresh = true; free.fade = 1; free.fadeBy = 0; free.z1 = free.z2 = 0; free.level = level; free.start = wish; free.cmdAt = c.at; free.wait = (int)(wish - clock); free.pop = 0;
    }
    static bool Near(Voice v, ref Cmd c) { float x = v.x - c.x, y = v.y - c.y, z = v.z - c.z; return c.flat || x * x + y * y + z * z < 6; }
    void Fade(Voice v, float sec, int wait) { v.fadeBy = 1 / (sec * rate); v.pop = wait; } // pop: samples to wait before fading

    void Block(float[] o, int at, int n, int channels) {
        Array.Clear(fxL, 0, n); Array.Clear(fxR, 0, n); Array.Clear(wL, 0, n); Array.Clear(wR, 0, n); Array.Clear(send, 0, n); Array.Clear(muL, 0, n); Array.Clear(muR, 0, n); int count = 0;
        // how far everything else steps back right now
        float want = 0; foreach (var v in voices) if (v.on && v.fadeBy <= 0 && v.s.duck > 0 && clock - v.start < rate * (v.s.prio == 9 ? 2.2f : .3f)) want = Math.Max(want, v.s.duck * Math.Min(1, v.level * 1.3f)); float aim = Db(-want); duck += (aim - duck) * (aim < duck ? .22f : .0075f); duckNow = duck;
        foreach (var v in voices) if (v.on) { count++; Voicing(v, n); } playing = count;
        // World bus: a fight across the map stays a bed, however many join in
        float sum = 0; for (int i = 0; i < n; i++) sum += wL[i] * wL[i] + wR[i] * wR[i]; sum /= n; worldEnv += (sum - worldEnv) * (sum > worldEnv ? .12f : .012f); float over = 10 * (float)Math.Log10(worldEnv + 1e-9f) - WORLD_BED, bed = over > 0 ? Db(-over * (1 - WORLD_SQUEEZE)) : 1, g0 = worldGain, dg = (bed - g0) / n; worldGain = bedNow = bed;
        for (int i = 0; i < n; i++) { float g = g0 + dg * i; fxL[i] += wL[i] * g; fxR[i] += wR[i] * g; }
        Music(n); Room(n); float e = effects; for (int i = 0; i < n; i++) { fxL[i] = fxL[i] * e + muL[i]; fxR[i] = fxR[i] * e + muR[i]; }
        // when it stays busy for a second or so, the whole mix leans back a little, like turning the knob down by hand
        sum = 0; for (int i = 0; i < n; i++) sum += fxL[i] * fxL[i] + fxR[i] * fxR[i]; longEnv += (sum / n - longEnv) * n / (rate * .9f); over = 10 * (float)Math.Log10(longEnv + 1e-9f) - BUSY; g0 = lean; lean = leanNow = over > 0 ? Db(-Math.Min(8, over * .6f)) : 1; dg = (lean - g0) / n; for (int i = 0; i < n; i++) { float g = g0 + dg * i; fxL[i] *= g; fxR[i] *= g; }
        Limit(o, at, n, channels); clock += n;
    }
    void Voicing(Voice v, int n) {
        float dist = v.flat || v.own ? 0 : Dist(v.x, v.y, v.z), fall = v.flat || v.own ? 1 : Falloff(v.s, dist), pan = 0, back = 0, lp = 1;
        if (dist > .01f) { float ix = (v.x - ear.x) / dist, iy = (v.y - ear.y) / dist, iz = (v.z - ear.z) / dist, close = Math.Min(1, dist / 4); pan = (ix * ear.rx + iy * ear.ry + iz * ear.rz) * .7f * close; back = Math.Max(0, -(ix * ear.fx + iy * ear.fy + iz * ear.fz)) * close; }
        if (dist > 3) { float f = 9000 * (float)Math.Exp(-(dist - 3) / 26) + 420; f *= 1 - .35f * back; lp = 1 - (float)Math.Exp(-2 * Math.PI * f / rate); } // far away and behind you: duller
        float step = v.s.duck > 0 && v.s.prio >= 8 ? 1 : v.s.bus == Bus.World && !v.own ? duck : v.s.bus == Bus.Own || v.s.bus == Bus.World ? .5f + .5f * duck : 1; v.level = v.vol * fall;
        float g = v.vol * fall * step / 32768, ang = (pan + 1) * .25f * (float)Math.PI, tl = g * (float)Math.Cos(ang) * 1.4142f, tr = g * (float)Math.Sin(ang) * 1.4142f; if (v.fresh) { v.l = tl; v.r = tr; v.lp = lp; v.fresh = false; }
        float l = v.l, r = v.r, dl = (tl - l) / n, dr = (tr - r) / n, z1 = v.z1, z2 = v.z2, k = v.lp = v.lp + (lp - v.lp) * .2f, fade = v.fade, by = v.fadeBy, wet = v.s.wet * (1 + dist * .04f); v.l = tl; v.r = tr;
        var d = v.d; double pos = v.pos, stp = v.step; int last = d.Length - 1; bool bedBus = v.s.bus == Bus.World && !v.own; float[] L = bedBus ? wL : fxL, Rr = bedBus ? wR : fxR; int i = 0; if (v.wait > 0) { i = Math.Min(n, v.wait); v.wait -= i; l += dl * i; r += dr * i; }
        for (; i < n; i++) {
            int p = (int)pos; if (p >= last) { v.on = false; break; } float t = (float)(pos - p), a = d[p], b = d[p + 1], m = p > 0 ? d[p - 1] : 0, c = p + 2 <= last ? d[p + 2] : 0; pos += stp;
            float y = a + .5f * t * (b - m + t * (2 * m - 5 * a + 4 * b - c + t * (3 * (a - b) + c - m))); z1 += (y - z1) * k; z2 += (z1 - z2) * k; y = z2;
            if (by > 0) { if (v.pop > 0) v.pop--; else { fade -= by; if (fade <= 0) { v.on = false; break; } } y *= fade; }
            l += dl; r += dr; float yl = y * l, yr = y * r; L[i] += yl; Rr[i] += yr; send[i] += (yl + yr) * wet;
        }
        v.pos = pos; v.z1 = z1; v.z2 = z2; v.fade = fade; if (!v.on) { v.s = null; v.d = null; }
    }
    void Music(int n) {
        float vol = Db(0) * music * (.25f + .75f * duck); if (songNow == null && songOld == null && songL < 1e-5f) return; float dist = songFlat ? 0 : Dist(sx, sy, sz), k = dist <= SONG_NEAR ? 1 : dist >= SONG_FAR ? 0 : 1 - (dist - SONG_NEAR) / (SONG_FAR - SONG_NEAR), pan = 0; k *= k;
        if (dist > .01f) pan = ((sx - ear.x) * ear.rx + (sy - ear.y) * ear.ry + (sz - ear.z) * ear.rz) / dist * .55f * Math.Min(1, dist / 5); float ang = (pan + 1) * .25f * (float)Math.PI, tl = vol * k * (float)Math.Cos(ang) * 1.4142f / 32768, tr = vol * k * (float)Math.Sin(ang) * 1.4142f / 32768, f = 7000 * (float)Math.Exp(-Math.Max(0, dist - 4) / 14) + 600, lp = 1 - (float)Math.Exp(-2 * Math.PI * f / rate);
        double step = Synth.SR / (double)rate; float up = 1 / (rate * .25f), dl = (tl - songL) / n, dr = (tr - songR) / n;
        for (int i = 0; i < n; i++) { // a new song fades in while the old one fades out
            float y = 0; if (songNow != null) { songPosFade = Math.Min(1, songPosFade + up); y += Tape(songNow, ref songPos, step) * songPosFade; } if (songOld != null) { songOldFade -= up; if (songOldFade <= 0) songOld = null; else y += Tape(songOld, ref songOldPos, step) * songOldFade; }
            songL += dl; songR += dr; songZ1 += (y - songZ1) * lp; muL[i] = songZ1 * songL; muR[i] = songZ1 * songR;
        }
    }
    static float Tape(short[] d, ref double pos, double step) { int p = (int)pos, q = p + 1; if (q >= d.Length) q = 0; float t = (float)(pos - p), y = d[p] + (d[q] - d[p]) * t; pos += step; if (pos >= d.Length) pos -= d.Length; return y; }
    public static float SongLoud => SONG_LOUD;

    // ---------- one small shared room, so sounds sit together and need no long tails of their own ----------
    readonly float[][] line = new float[4][]; readonly int[] tap = new int[4]; readonly float[] damp = new float[4]; readonly float[][] smear = new float[3][]; readonly int[] smearAt = new int[3]; float roomIn, roomLp, roomTail;
    void SetUpRoom() { int[] ms = { 23, 31, 37, 47 }; for (int i = 0; i < 4; i++) line[i] = new float[(int)(ms[i] * .001f * rate) | 1]; float[] sm = { 4.3f, 7.1f, 11.3f }; for (int i = 0; i < 3; i++) smear[i] = new float[(int)(sm[i] * .001f * rate) | 1]; roomLp = 1 - (float)Math.Exp(-2 * Math.PI * 2300 / rate); }
    void Room(int n) {
        float a = line[0][tap[0]], b, c, d; bool quiet = roomTail < 1e-7f; if (quiet) { bool any = false; for (int i = 0; i < n; i++) if (send[i] != 0) { any = true; break; } if (!any) return; } float most = 0;
        for (int i = 0; i < n; i++) {
            roomIn += (send[i] - roomIn) * roomLp; float x = roomIn; for (int k = 0; k < 3; k++) { var q = smear[k]; int p = smearAt[k]; float w = q[p], u = x + w * .6f; q[p] = u; x = w - u * .6f; smearAt[k] = ++p >= q.Length ? 0 : p; } a = damp[0] += (line[0][tap[0]] - damp[0]) * roomLp; b = damp[1] += (line[1][tap[1]] - damp[1]) * roomLp; c = damp[2] += (line[2][tap[2]] - damp[2]) * roomLp; d = damp[3] += (line[3][tap[3]] - damp[3]) * roomLp;
            float h = (a + b + c + d) * .5f; line[0][tap[0]] = x + (h - a) * .6f; line[1][tap[1]] = x + (h - b) * .6f; line[2][tap[2]] = x + (h - c) * .6f; line[3][tap[3]] = x + (h - d) * .6f; for (int k = 0; k < 4; k++) if (++tap[k] >= line[k].Length) tap[k] = 0;
            float l = (a - c) * .7f + b * .3f, r = (b - d) * .7f + a * .3f; fxL[i] += l; fxR[i] += r; most = Math.Max(most, Math.Abs(a) + Math.Abs(b) + Math.Abs(c) + Math.Abs(d));
        }
        roomTail = most;
    }
    // ---------- the last word: looks 3 ms ahead and turns down in time, so nothing can spike or crackle ----------
    float[] aheadL, aheadR, need, soft; int lim, limLen; float held = 1, softSum, lowL, lowR, hp;
    void SetUpLimiter() { limLen = Math.Max(16, (int)(rate * .003f)); aheadL = new float[limLen]; aheadR = new float[limLen]; need = new float[limLen]; soft = new float[limLen]; for (int i = 0; i < limLen; i++) need[i] = soft[i] = 1; softSum = limLen; hp = (float)(2 * Math.PI * 28 / rate); }
    void Limit(float[] o, int at, int n, int channels) {
        float back = 1 - (float)Math.Exp(-1 / (.18f * rate)), min = 1; int since = 0; for (int i = 0; i < limLen; i++) min = Math.Min(min, need[i]); bool dirty = false; peakIn *= .9995f; peakOut *= .9995f;
        for (int i = 0; i < n; i++) {
            float l = fxL[i], r = fxR[i]; lowL += (l - lowL) * hp; lowR += (r - lowR) * hp; l -= lowL; r -= lowR; float pk = Math.Max(Math.Abs(l), Math.Abs(r)); if (pk > peakIn) peakIn = pk; float w = pk > CEILING ? CEILING / pk : 1, old = need[lim]; need[lim] = w;
            if (w <= min) min = w; else if (min < 1 && old <= min) dirty = true; if (dirty) { min = 1; for (int k = 0; k < limLen; k++) if (need[k] < min) min = need[k]; dirty = false; }
            held = min < held ? min : held + (min - held) * back; softSum += held - soft[lim]; soft[lim] = held; float g = softSum / limLen, yl = aheadL[lim] * g, yr = aheadR[lim] * g; aheadL[lim] = l; aheadR[lim] = r; if (++lim >= limLen) { lim = 0; if (++since > 0) { softSum = 0; for (int k = 0; k < limLen; k++) softSum += soft[k]; } }
            pk = Math.Max(Math.Abs(yl), Math.Abs(yr)); if (pk > peakOut) peakOut = pk; int f = (at + i) * channels; if (channels == 1) o[f] = (yl + yr) * .5f; else { o[f] = yl; o[f + 1] = yr; for (int k = 2; k < channels; k++) o[f + k] = 0; }
        }
    }

    // ---------- making the sounds: the ones you need first come first. Runs on a background thread ----------
    public static void MakeAll(Func<bool> stop) {
        foreach (var s in Table) { var p = new short[s.takes][]; for (int t = 0; t < s.takes; t++) { if (stop()) return; p[t] = Synth.Finish(Synth.Make(s.name, t, new Random(s.name.Length * 7919 + s.name[0] * 131 + s.name[s.name.Length - 1] * 17 + t * 1013)), s.loud); } s.pcm = p; }
    }
    public static short[] MakeSong(int k) => Synth.Finish(Synth.Song(k), SONG_LOUD, true);
}
