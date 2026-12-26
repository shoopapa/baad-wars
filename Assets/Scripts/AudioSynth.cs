// Every sound in the game, made from scratch in code. No samples, no Unity calls: Sfx (Audio.cs) runs this on a background thread.
// A recipe gets a random generator, so each "take" of a sound comes out a little different.
// Keep them warm: a soft start (never under 1 ms), most of the weight under 1.5 kHz, and hardly anything at 2-6 kHz, where ears hurt.
using System; using System.Collections.Generic;
using Rnd = System.Random;

public static class Synth {
    public const int SR = 24000; const float TAU = (float)(Math.PI * 2);
    static float Sin(float x) => (float)Math.Sin(x); static float Cos(float x) => (float)Math.Cos(x); static float Exp(float x) => (float)Math.Exp(x); static float Pow(float a, float b) => (float)Math.Pow(a, b);
    static float Clamp(float x) => x < 0 ? 0 : x > 1 ? 1 : x; static float Mid(float a, float b, float t) => a + (b - a) * Clamp(t); static float R(Rnd r, float a, float b) => a + (b - a) * (float)r.NextDouble();
    static float Bump(float t) => t <= 0 || t >= 1 ? 0 : .5f - .5f * Cos(t * TAU); // 0 up to 1 and back
    static float Hz(float note) => 440 * Pow(2, (note - 69) / 12);

    // ================= tools =================
    static float[] Buf(float dur) => new float[(int)(dur * SR)];
    static void Add(float[] d, float[] s, float at, float vol = 1) { int o = (int)(at * SR); for (int i = 0; i < s.Length && i + o < d.Length; i++) d[i + o] += s[i] * vol; }
    static float[] Noise(Rnd r, float dur) { var d = Buf(dur); for (int i = 0; i < d.Length; i++) d[i] = (float)r.NextDouble() * 2 - 1; return d; }
    /// Filter whose frequency slides from f0 to f1. kind: 0 low-pass, 1 band-pass, 2 high-pass
    static float[] Filter(float[] x, int kind, float f0, float f1, float slide, float q = .7f) {
        float s1 = 0, s2 = 0, g = 0, k = 1 / q, a1 = 0, a2 = 0, a3 = 0;
        for (int i = 0; i < x.Length; i++) {
            if ((i & 15) == 0) { float f = f1 + (f0 - f1) * Exp(-i / (slide * SR)); g = (float)Math.Tan(Math.PI * Math.Min(f, SR * .45f) / SR); a1 = 1 / (1 + g * (g + k)); a2 = g * a1; a3 = g * a2; }
            float v3 = x[i] - s2, v1 = a1 * s1 + a2 * v3, v2 = s2 + a2 * s1 + a3 * v3; s1 = 2 * v1 - s1; s2 = 2 * v2 - s2; x[i] = kind == 0 ? v2 : kind == 1 ? v1 * k : x[i] - k * v1 - v2;
        }
        return x;
    }
    /// Soft start, then die away. hold = seconds before the dying starts
    static float[] Env(float[] x, float attack, float decay, float hold = 0) {
        for (int i = 0; i < x.Length; i++) { float t = i / (float)SR; x[i] *= (t < attack ? .5f - .5f * Cos(t / attack * TAU * .5f) : 1) * (t > hold ? Exp(-(t - hold) / decay) : 1); }
        int e = Math.Min(x.Length / 4, SR / 80); for (int i = 0; i < e; i++) x[x.Length - 1 - i] *= i / (float)e; // no layer stops dead
        return x;
    }
    static float[] Shape(float[] x, Func<float, float> vol) { for (int i = 0; i < x.Length; i += 1) x[i] *= vol(i / (float)SR); return x; }
    static float[] Hiss(Rnd r, float dur, float f0, float f1, float slide, float q, float attack, float decay) => Env(Filter(Noise(r, dur), 1, f0, f1, slide, q), attack, decay);
    static float[] Rumble(Rnd r, float dur, float f0, float f1, float slide, float attack, float decay) => Env(Filter(Filter(Noise(r, dur), 0, f0, f1, slide), 0, f0, f1, slide), attack, decay);
    /// A round thud or blip: a sine that slides from f0 to f1
    static float[] Thump(float dur, float f0, float f1, float slide, float attack, float decay, float warm = .12f) {
        var d = Buf(dur); float ph = 0; for (int i = 0; i < d.Length; i++) { ph += (f1 + (f0 - f1) * Exp(-i / (slide * SR))) / SR; float a = ph * TAU; d[i] = Sin(a) + warm * Sin(a * 2); }
        return Env(d, attack, decay);
    }
    /// Something struck: a few ringing notes that die at their own speed
    static float[] Struck(float dur, float attack, params (float f, float vol, float decay)[] modes) {
        var d = Buf(dur); foreach (var (f, vol, decay) in modes) { float w = TAU * f / SR, c = 2 * Cos(w), y1 = 0, y2 = -Sin(w), k = Exp(-1 / (decay * SR)), e = vol; for (int i = 0; i < d.Length; i++) { d[i] += y1 * e; e *= k; float y = c * y1 - y2; y2 = y1; y1 = y; } }
        return Env(d, attack, 1e6f);
    }
    static float[] Fat(float dur, float f0, float f1, float slide, float attack, float decay) => Push(Thump(dur, f0, f1, slide, attack, decay, .2f), 2.6f); // a thump you can still hear on laptop speakers
    static float[] Snap(Rnd r, float f, float decay) => Hiss(r, decay * 7, f * 1.25f, f, decay, .75f, .001f, decay); // the front edge
    static float[] Wood(Rnd r, float f, float decay, float dur = .12f) => Struck(dur, .0012f, (f, 1, decay), (f * R(r, 1.55f, 1.65f), .45f, decay * .6f), (f * R(r, 2.3f, 2.5f), .14f, decay * .35f));
    static float[] Mallet(float f, float decay, float dur) => Struck(dur, .003f, (f, 1, decay), (f * 2, .13f, decay * .5f), (f * 3.9f, .07f, decay * .12f), (f * .5f, .15f, decay * .8f)); // marimba-ish
    static float[] Cowbell(float f, float decay, float dur) => Struck(dur, .0015f, (f, 1, decay), (f * 1.48f, .7f, decay * .8f), (f * 2.12f, .12f, decay * .3f), (f * .5f, .25f, decay * .5f));
    static float[] Pluck(Rnd r, float f, float dur, float bright, float ring) { // a string: a burst going round a loop, losing its edge
        var d = Buf(dur); float len = SR / f - .5f; int n = (int)len; float frac = len - n, lp = 0; var loop = new float[n + 1]; for (int i = 0; i <= n; i++) { lp += ((float)r.NextDouble() * 2 - 1 - lp) * bright; loop[i] = lp; }
        float mean = 0; foreach (var v in loop) mean += v / loop.Length; for (int i = 0; i <= n; i++) loop[i] -= mean; float k = Pow(.001f, 1 / (ring * f)), last = 0; int p = 0, N = n + 1;
        for (int i = 0; i < d.Length; i++) { float a = loop[p], b = loop[(p + 1) % N], y = a * (1 - frac) + b * frac; d[i] = y; float w = (y + last) * .5f * k; last = y; loop[p] = w; p = (p + 1) % N; }
        float m = 1e-6f; foreach (var y in d) m = Math.Max(m, Math.Abs(y)); for (int i = 0; i < d.Length; i++) d[i] *= .9f / m; return Env(d, .002f, 1e6f);
    }
    static float[] Push(float[] x, float drive) { // gentle saturation: thickens, and rounds off the peaks
        float m = 1e-6f; foreach (var v in x) m = Math.Max(m, Math.Abs(v)); float n = (float)Math.Tanh(drive); for (int i = 0; i < x.Length; i++) x[i] = (float)Math.Tanh(x[i] / m * drive) / n; return x;
    }
    static float[] Dull(float[] x, float f) => Filter(x, 0, f, f, 1, .6f);
    /// A voice: harmonics shaped by a throat. pitch in Hz, open 0 = "mmm" to 1 = "aaa", both over 0-1 of the length. shake = how much it goes eh-eh-eh
    static float[] Bleat(Rnd r, float dur, Func<float, float> pitch, Func<float, float> open, Func<float, float> vol, float rate = 7.5f, float shake = .5f, float size = 1, float rasp = .15f, float breath = .05f) {
        var d = Buf(dur); const int K = 28, STEP = 32; var amp = new float[K + 1]; var next = new float[K + 1]; float ph = 0, tr = R(r, 0, 1), drift = 0, f = pitch(0), wob = 0; var air = breath > 0 ? Filter(Noise(r, dur), 1, 1150 * size, 1150 * size, 1, .8f) : null;
        for (int i = 0; i < d.Length; i++) {
            if (i % STEP == 0) {
                float t = i / (float)d.Length; tr += rate * STEP / SR * (1 + .2f * drift); drift += R(r, -.16f, .16f) - drift * .04f; wob = .5f - .5f * Cos(tr * TAU); wob = (float)Math.Pow(wob, 1.4f) * shake;
                f = pitch(t) * (1 - .07f * wob + .008f * drift); float o = Clamp(open(t) - .22f * wob), v = Math.Max(0, vol(t)) * (1 - .82f * wob); Array.Copy(next, amp, K + 1); if (i == 0) Array.Clear(amp, 0, K + 1);
                for (int k = 1; k <= K; k++) { float h = k * f / size; next[k] = k * f > 6500 ? 0 : v * Throat(h, o) / Pow(k, 1.05f); }
                if (i == 0) Array.Clear(next, 0, K + 1);
            }
            ph += f / SR; if (ph >= 2) ph -= 2; float mix = i % STEP / (float)STEP, a = ph * TAU, c = 2 * Cos(a), s1 = Sin(a), s0 = 0, y = 0;
            for (int k = 1; k <= K; k++) { y += s1 * (amp[k] + (next[k] - amp[k]) * mix); float s = c * s1 - s0; s0 = s1; s1 = s; }
            y *= 1 + rasp * Cos(a * .5f); if (air != null) y += air[i] * breath * 6 * (next[1] + next[2] + next[3]); d[i] = y;
        }
        int e = Math.Min(d.Length, SR / 50); for (int i = 0; i < e; i++) d[d.Length - 1 - i] *= i / (float)e; return d;
    }
    static float Peak(float f, float at, float wide) { float x = (f - at) / wide; return 1 / (1 + x * x); }
    static float Throat(float f, float open) => Peak(f, Mid(260, 740, open), Mid(90, 130, open)) + .62f * open * Peak(f, Mid(850, 1180, open), 150) + .1f * open * Peak(f, 2350, 260) + .10f;
    static Func<float, float> Line(params (float t, float v)[] p) => t => { for (int i = 1; i < p.Length; i++) if (t <= p[i].t) { float k = Clamp((t - p[i - 1].t) / Math.Max(1e-4f, p[i].t - p[i - 1].t)); return p[i - 1].v + (p[i].v - p[i - 1].v) * (k * k * (3 - 2 * k)); } return p[p.Length - 1].v; };
    static readonly Func<float, float> Mouth = Line((0, .05f), (.16f, 1), (.8f, .95f), (1, .45f)), Swell = Line((0, 0), (.1f, 1), (.7f, .85f), (1, 0));
    static float[] Brass(Rnd r, float f, float dur, float bend = 0, float wah = 0) { // a slightly drunk farm trombone
        var d = Buf(dur); float ph = 0, tr = R(r, 0, 1); for (int i = 0; i < d.Length; i++) { float t = i / (float)SR, u = t / dur; ph += f * (1 + .006f * Sin((t * 5.5f + tr) * TAU) * Clamp(t * 4) - bend * u * u) / SR; float a = ph * TAU, b = (.35f + .65f * Bump(Math.Min(.5f, t * 5))) * (1 - wah * (.5f + .5f * Cos(t * 6 * TAU))); d[i] = (Sin(a) + .55f * b * Sin(a * 2) + .38f * b * b * Sin(a * 3) + .2f * b * b * Sin(a * 4) + .1f * b * b * Sin(a * 5)) * Clamp(t / .025f) * Clamp((dur - t) / .07f); }
        return d;
    }

    // ================= loudness =================
    /// How loud it sounds (K-weighted, loudest 0.2 s), in dB
    public static float Loudness(float[] x) {
        double f0 = 1681.97, G = 3.99984, Q = .7071752, K = Math.Tan(Math.PI * f0 / SR), Vh = Math.Pow(10, G / 20), Vb = Math.Pow(Vh, .49966677), a0 = 1 + K / Q + K * K, b0 = (Vh + Vb * K / Q + K * K) / a0, b1 = 2 * (K * K - Vh) / a0, b2 = (Vh - Vb * K / Q + K * K) / a0, a1 = 2 * (K * K - 1) / a0, a2 = (1 - K / Q + K * K) / a0;
        double K2 = Math.Tan(Math.PI * 38.1355 / SR), q2 = .5003270, c0 = 1 + K2 / q2 + K2 * K2, c1 = 2 * (K2 * K2 - 1) / c0, c2 = (1 - K2 / q2 + K2 * K2) / c0, s1 = 0, s2 = 0, u1 = 0, u2 = 0, sum = 0, best = 0; int n = SR / 5; var sq = new float[n];
        for (int i = 0; i < x.Length; i++) { double v = x[i], y = b0 * v + s1; s1 = b1 * v - a1 * y + s2; s2 = b2 * v - a2 * y; double z = y + u1; u1 = -2 * y - c1 * z + u2; u2 = y - c2 * z; float p = (float)(z * z); sum += p - sq[i % n]; sq[i % n] = p; if (sum > best) best = sum; }
        return (float)(10 * Math.Log10(best / n + 1e-12) - .69);
    }
    /// Set the loudness, keep peaks in bounds, trim the silent end, and leave no click at either end
    public static short[] Finish(float[] x, float loud, bool loop = false) {
        if (!loop) { float m = 0; foreach (var v in x) m = Math.Max(m, Math.Abs(v)); int end = x.Length; while (end > 64 && Math.Abs(x[end - 1]) < m * .0012f) end--; if (end < x.Length) Array.Resize(ref x, end); int fade = Math.Min(end / 4, SR / 60); for (int i = 0; i < fade; i++) x[end - 1 - i] *= i / (float)fade; x[0] = 0; }
        float g = Pow(10, (loud - Loudness(x)) / 20), pk = 0; foreach (var v in x) pk = Math.Max(pk, Math.Abs(v) * g); const float TOP = .9f, KNEE = .6f; var o = new short[x.Length]; // over the knee, peaks are squeezed instead of cut
        for (int i = 0; i < x.Length; i++) { float v = x[i] * g, a = Math.Abs(v); if (pk > TOP && a > KNEE) v = Math.Sign(v) * (KNEE + (TOP - KNEE) * (float)Math.Tanh((a - KNEE) / (TOP - KNEE))); o[i] = (short)(v * 32767); }
        return o;
    }

    // ================= the sounds =================
    public static float[] Make(string name, int take, Rnd r) {
        float v = R(r, .94f, 1.06f);
        switch (name) {
            // ---- guns: a soft crack, a round body and a short tail, each in its own voice
            case "pistol": { // a cork out of a very big bottle
                var d = Buf(.34f); Add(d, Thump(.2f, 1150 * v, 430, .014f, .0012f, .024f), 0, .8f); Add(d, Fat(.3f, 270 * v, 120, .03f, .002f, .044f), 0, .5f); Add(d, Snap(r, 1500 * v, .013f), 0, .95f); Add(d, Rumble(r, .2f, 3600, 700, .03f, .001f, .028f), 0, .9f); Add(d, Hiss(r, .34f, 900, 480, .1f, .8f, .01f, .07f), .008f, .55f); return Dull(Push(d, 1.6f), 6500); }
            case "smg": { // a wooden rattle: short, so that thirty of them stay one gun
                var d = Buf(.15f); Add(d, Thump(.1f, 760 * v, 380, .01f, .0014f, .016f), 0, .8f); Add(d, Fat(.14f, 240 * v, 140, .02f, .002f, .026f), 0, .75f); Add(d, Snap(r, 1450 * v, .011f), 0, 1.2f); Add(d, Rumble(r, .1f, 2800, 800, .02f, .0012f, .016f), 0, .7f); Add(d, Wood(r, 560 * v, .014f, .08f), .001f, .45f); return Dull(Push(d, 1.4f), 5200); }
            case "rifle": { // a firm thwack with a bit of tin bucket in it
                var d = Buf(.36f); Add(d, Thump(.12f, 900 * v, 330, .012f, .0012f, .022f), 0, .75f); Add(d, Fat(.3f, 235 * v, 105, .035f, .002f, .045f), 0, .5f); Add(d, Snap(r, 1500 * v, .018f), 0, 1.5f); Add(d, Rumble(r, .2f, 4000, 650, .03f, .001f, .036f), 0, 1); Add(d, Struck(.2f, .002f, (492 * v, .8f, .05f), (767 * v, .6f, .036f), (1136 * v, .3f, .022f)), .002f, .5f); Add(d, Hiss(r, .36f, 850, 400, .1f, .7f, .012f, .08f), .01f, .45f); return Dull(Push(d, 1.7f), 6500); }
            case "shotgun": { // BOOMPH, then chk-chk
                var d = Buf(.72f); Add(d, Fat(.5f, 190 * v, 66, .05f, .002f, .095f), 0, .5f); Add(d, Rumble(r, .45f, 4200, 420, .05f, .0015f, .08f), 0, 1.9f); Add(d, Snap(r, 950 * v, .034f), 0, 2.1f); Add(d, Thump(.2f, 640, 230, .016f, .0015f, .032f), .004f, .6f); Add(d, Hiss(r, .6f, 700, 260, .15f, .7f, .02f, .13f), .02f, .6f); d = Dull(Push(d, 1.9f), 5600);
                Add(d, Clack(r, 420 * v), .37f, .2f); Add(d, Clack(r, 560 * v), .49f, .24f); return d; }
            case "sniper": { // one big round crack that rolls away over the hills
                var d = Buf(1.5f); Add(d, Thump(.12f, 1300 * v, 300, .013f, .0012f, .026f), 0, .75f); Add(d, Fat(.6f, 175 * v, 58, .05f, .002f, .115f), 0, .5f); Add(d, Snap(r, 1300 * v, .034f), 0, 2.2f); Add(d, Rumble(r, .5f, 4600, 450, .045f, .001f, .065f), 0, 1.5f); d = Push(d, 1.9f);
                foreach (var (at, vol, f) in new[] { (.1f, .3f, 1300f), (.24f, .2f, 1000f), (.42f, .13f, 800f), (.66f, .075f, 600f) }) Add(d, Rumble(r, .7f, f, f * .5f, .2f, .035f, .13f), at * v, vol * 2.6f); Add(d, Clack(r, 420), .62f, .1f); Add(d, Clack(r, 560), .78f, .12f); return Dull(d, 5600); }
            case "boom": case "boombaa": {
                bool baa = name == "boombaa"; float k = (baa ? .85f : 1) * v; var d = Buf(baa ? 1.9f : 1.5f); Add(d, Fat(1.2f, 165 * k, 46 * k, .09f, .003f, .2f), 0, .72f); Add(d, Rumble(r, 1.3f, 3600 * k, 260, .13f, .003f, .22f), 0, 2.7f); Add(d, Snap(r, 620 * k, .07f), 0, 2.2f); Add(d, Rumble(r, .4f, 1500, 500, .05f, .002f, .06f), .035f, 1.3f); d = Push(d, 2.1f);
                Add(d, Shape(Rumble(r, 1.45f, 800, 260, .5f, .08f, .36f), t => .7f + .3f * Sin(t * 47) * Sin(t * 13)), .04f, 1.1f); for (int i = 0; i < 9; i++) Add(d, Wood(r, R(r, 280, 760), .02f, .09f), R(r, .22f, 1.05f), R(r, .04f, .11f)); // bits landing
                d = Dull(d, 4600); if (baa) Add(d, Bleat(r, 1.35f, Line((0, 520), (.2f, 560), (1, 210)), Mouth, Line((0, 0), (.08f, 1), (.4f, .7f), (1, 0)), 9, .55f, 1.05f), .16f, .6f); return d; } // off it flies
            case "smoke": { // tonk, pffffff
                var d = Buf(1.7f); Add(d, Filter(Shape(Filter(Noise(r, 1.7f), 1, 1250, 420, .5f, .55f), t => Clamp(t / .09f) * Exp(-t / .5f) * (.85f + .15f * Sin(t * 60)) * Clamp((1.7f - t) / .5f)), 0, 2400, 900, .5f), 0, 1); Add(d, Cowbell(250 * v, .05f, .25f), 0, .3f); return d; }
            case "pearl": { // bwoOOP
                var d = Buf(.6f); for (int k = 0; k < 3; k++) { float ph = 0; var x = Buf(.34f); float up = k == 0 ? 1 : k == 1 ? 1.5f : 2; for (int i = 0; i < x.Length; i++) { float t = i / (float)x.Length; ph += Mid(170, 560, t * t * (3 - 2 * t)) * up * v * (1 + .07f * Sin(t * 5.5f * TAU)) / SR; x[i] = Sin(ph * TAU) * (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(t, .7f)), 1.3f); } Add(d, x, k * .055f, k == 0 ? 1 : k == 1 ? .4f : .16f); }
                Add(d, Thump(.12f, 320, 620, .03f, .004f, .025f), .4f, .5f); Add(d, Shape(Hiss(r, .4f, 400, 1100, .2f, .8f, .15f, .2f), t => 1), 0, .15f); return Dull(d, 5000); }

            // ---- your bed
            case "bedalarm": { // the farm bell, and somebody who has noticed
                var d = Buf(.95f); for (int i = 0; i < 4; i++) Add(d, Cowbell((i % 2 == 0 ? 540 : 430) * (1 + .01f * i), .1f, .35f), i * .125f, i == 3 ? .9f : .75f); Add(d, Bleat(r, .24f, Line((0, 330), (.4f, 410 * v), (1, 360)), Mouth, Swell, 11, .25f, 1.05f), .5f, .8f); Add(d, Bleat(r, .24f, Line((0, 340), (.4f, 450 * v), (1, 370)), Mouth, Swell, 11, .25f, 1.05f), .7f, .8f); return Dull(d, 5000); }
            case "bedbreak": { // crack, crunch, DOYOYOING, and a sad trombone going down with it
                var d = Buf(1.7f); foreach (var (at, vol) in new[] { (0f, 1f), (.055f, .7f), (.12f, .85f), (.2f, .4f) }) { Add(d, Wood(r, R(r, 260, 480), .05f, .3f), at, vol); Add(d, Rumble(r, .25f, 2000, 350, .04f, .0015f, .045f), at, vol * 1.4f); Add(d, Snap(r, 1000, .02f), at, vol * 1.1f); } Add(d, Fat(.5f, 130, 55, .06f, .003f, .1f), 0, .5f); d = Push(d, 1.7f);
                float ph = 0; var x = Buf(.95f); for (int i = 0; i < x.Length; i++) { float t = i / (float)SR; ph += 290 * (1 + .42f * Exp(-t * 3.2f) * Sin(TAU * (15 * t - 4 * t * t))) / SR; x[i] = (Sin(ph * TAU) + .5f * Sin(ph * TAU * 2) + .3f * Sin(ph * TAU * 3)) * Clamp(t / .01f) * Exp(-t * 3.6f); } Add(d, x, .14f, .62f);
                Add(d, Brass(r, Hz(69), .28f), .5f, .3f); Add(d, Brass(r, Hz(65), .28f), .76f, .3f); Add(d, Brass(r, Hz(62), .62f, .1f, .3f), 1.02f, .36f); return Dull(d, 4800); }

            // ---- hitting and being hit
            case "hit": { var d = Buf(.1f); Add(d, Thump(.1f, 640 * v, 430 * v, .012f, .0015f, .02f), 0, 1); Add(d, Rumble(r, .05f, 1500, 700, .01f, .001f, .007f), 0, .5f); return Dull(d, 4500); } // tok
            case "headshot": { // coconut, then two happy notes
                var d = Buf(.5f); Add(d, Thump(.12f, 700 * v, 480, .014f, .0015f, .03f), 0, 1); Add(d, Wood(r, 760 * v, .018f), 0, .3f); Add(d, Mallet(Hz(79), .1f, .35f), .045f, .7f); Add(d, Mallet(Hz(84), .12f, .4f), .1f, .75f); return Dull(d, 5000); }
            case "hitbed": { var d = Buf(.32f); Add(d, Thump(.2f, 170 * v, 80, .03f, .003f, .05f), 0, 1); Add(d, Rumble(r, .15f, 1600, 600, .03f, .003f, .03f), 0, 1.6f); float ph = 0; var x = Buf(.3f); for (int i = 0; i < x.Length; i++) { float t = i / (float)SR; ph += 380 * v * (1 + .3f * Exp(-t * 9) * Sin(TAU * 22 * t)) / SR; x[i] = Sin(ph * TAU) * Clamp(t / .006f) * Exp(-t * 14); } Add(d, x, .015f, .5f); return d; } // springs
            case "hitwool": { var d = Buf(.16f); Add(d, Thump(.14f, 230 * v, 130, .02f, .003f, .03f), 0, 1); Add(d, Rumble(r, .14f, 2000, 650, .02f, .003f, .022f), 0, 2); return d; }
            case "bat": case "throw": { // whup
                var d = Buf(.24f); var n = Noise(r, .24f); float s1 = 0, s2 = 0; for (int i = 0; i < n.Length; i++) { float t = i / (float)n.Length, f = 330 + 760 * v * Bump(t * .9f + .05f), g = (float)Math.Tan(Math.PI * f / SR), a = 1 / (1 + g * (g + .9f)), v3 = n[i] - s2, v1 = a * s1 + g * a * v3, v2 = s2 + g * v1; s1 = 2 * v1 - s1; s2 = 2 * v2 - s2; d[i] = v1 * (float)Math.Pow(Bump(t), 1.3f); }
                Add(d, Shape(Thump(.2f, 150, 260 * v, .06f, .02f, 1), t => Bump(t / .2f)), .02f, .22f); return Dull(d, 5000); }
            case "hurt": { // oof
                var d = Buf(.36f); float p = new[] { 300f, 265, 335, 240 }[take % 4]; Add(d, Bleat(r, .26f, Line((0, p * 1.15f), (.25f, p * 1.25f), (1, p * .72f)), Line((0, .5f), (.2f, .95f), (1, .25f)), Line((0, 0), (.07f, 1), (.45f, .8f), (1, 0)), 9, .15f, .95f, .3f, .1f), .01f, 1); Add(d, Thump(.2f, 150, 62, .03f, .003f, .05f), 0, .9f); Add(d, Rumble(r, .1f, 1200, 300, .02f, .002f, .02f), 0, .7f); return Dull(d, 5000); }
            case "died": { // the air goes out of you
                var d = Buf(1.35f); Add(d, Thump(.4f, 130, 45, .05f, .003f, .1f), 0, .9f); Add(d, Bleat(r, 1.05f, Line((0, 330), (.12f, 370), (.5f, 240), (1, 105)), Line((0, .4f), (.1f, 1), (.6f, .7f), (1, .1f)), Line((0, 0), (.06f, 1), (.5f, .7f), (1, 0)), 8, .6f, .95f, .3f, .1f), .04f, 1); Add(d, Shape(Filter(Noise(r, .4f), 1, 600, 250, .15f, 1), t => Bump(t / .4f)), .9f, .22f); return d; }

            // ---- getting about
            case "jump": { var d = Buf(.16f); Add(d, Shape(Thump(.15f, 190 * v, 350 * v, .07f, .01f, 1, .05f), t => Bump(t / .15f)), 0, 1); Add(d, Shape(Filter(Noise(r, .12f), 1, 700, 900, .1f, .8f), t => Bump(t / .12f)), 0, .25f); return d; }
            case "land": { var d = Buf(.2f); Add(d, Fat(.2f, 170 * v, 90, .025f, .003f, .035f), 0, .6f); Add(d, Rumble(r, .12f, 1500, 420, .03f, .003f, .025f), 0, 1.4f); Add(d, Thump(.1f, 170, 90, .02f, .003f, .02f), .028f, .5f); return d; }
            case "step": { float f = R(r, 250, 360); var d = Buf(.07f); Add(d, Wood(r, f, .008f, .06f), 0, .6f); Add(d, Rumble(r, .06f, 1300, 500, .01f, .002f, .009f), 0, 1); return Dull(d, 3200); }
            case "grapple": { // thwip-doing
                var d = Buf(.5f); Add(d, Shape(Filter(Noise(r, .15f), 1, 500, 1300, .06f, 1), t => Bump((float)Math.Sqrt(Clamp(t / .15f)) * .98f + .01f)), 0, .7f); float ph = 0; var x = Buf(.42f); for (int i = 0; i < x.Length; i++) { float t = i / (float)SR; ph += (150 + 130 * Exp(-t * 14)) * v * (1 + .1f * Exp(-t * 7) * Sin(TAU * 19 * t)) / SR; float a = ph * TAU; x[i] = (Sin(a) + .4f * Sin(2 * a) + .2f * Sin(3 * a)) * Clamp(t / .006f) * Exp(-t * 9); } Add(d, x, .06f, .8f); Add(d, Clack(r, 300), .07f, .2f); return Dull(d, 4500); }
            case "nope": { var d = Buf(.22f); Add(d, Shape(Filter(Noise(r, .14f), 1, 700, 350, .06f, .9f), t => Bump(t / .14f)), 0, .6f); Add(d, Thump(.14f, 250 * v, 140, .04f, .006f, .035f), .05f, .8f); return d; }
            case "respawn": { var d = Buf(.8f); int k = 0; foreach (var n in new[] { 60, 67, 72 }) Add(d, Mallet(Hz(n), .16f, .55f), k++ * .075f, .6f); Add(d, Shape(Filter(Noise(r, .5f), 1, 350, 900, .2f, .9f), t => Bump(t / .5f)), 0, .25f); Add(d, Bleat(r, .22f, Line((0, 330), (1, 430)), Mouth, Swell, 9, .2f, 1.15f), .3f, .5f); return Dull(d, 5000); }
            case "shieldend": { var d = Buf(.2f); Add(d, Thump(.18f, 520, 230, .035f, .004f, .035f), 0, 1); Add(d, Thump(.1f, 300, 180, .02f, .003f, .02f), .055f, .4f); return d; } // plop

            // ---- hands
            case "place": { var d = Buf(.17f); Add(d, Thump(.15f, 250 * v, 155 * v, .02f, .004f, .032f), 0, 1); Add(d, Rumble(r, .13f, 1700, 650, .03f, .004f, .024f), 0, 2); Add(d, Shape(Thump(.07f, 330 * v, 470 * v, .03f, .006f, 1, 0), t => Bump(t / .07f)), .05f, .14f); return d; } // pomf
            case "reload": { var d = Buf(.3f); Add(d, Clack(r, 520 * v), 0, .9f); Add(d, Shape(Filter(Noise(r, .13f), 1, 550, 1000, .05f, 1), t => Bump(t / .13f)), .05f, .35f); Add(d, Thump(.1f, 240, 160, .02f, .003f, .025f), .16f, .45f); return Dull(d, 4500); }
            case "reloaded": { var d = Buf(.24f); Add(d, Clack(r, 440 * v), 0, .7f); Add(d, Clack(r, 640 * v), .085f, 1); Add(d, Thump(.1f, 210, 140, .02f, .003f, .025f), .085f, .4f); return Dull(d, 4500); }
            case "equip": { var d = Buf(.16f); Add(d, Shape(Filter(Noise(r, .1f), 1, 450, 800, .05f, .9f), t => Bump(t / .1f)), 0, .6f); Add(d, Wood(r, 340 * v, .012f, .08f), .055f, .45f); return Dull(d, 4200); }
            case "dry": { var d = Buf(.09f); Add(d, Wood(r, 560 * v, .009f, .08f), 0, 1); Add(d, Wood(r, 300, .008f, .05f), .03f, .5f); return Dull(d, 4200); }
            case "charge": { var d = Buf(.42f); float ph = 0, q = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)d.Length; q += Mid(26, 48, t) / SR; ph += Mid(125, 250, t) * v * (1 + .05f * Sin(q * TAU)) / SR; d[i] = (Sin(ph * TAU) + .35f * Sin(ph * TAU * 2)) * (.55f + .45f * Sin(q * TAU)) * Bump(Clamp(t * .8f + .1f)) * Clamp(t / .05f) * Clamp((1 - t) / .2f); } return Dull(d, 3000); } // rubber band
            case "pickup": { var d = Buf(.3f); int n = new[] { 72, 74, 76, 79 }[take % 4]; Add(d, Mallet(Hz(n), .06f, .25f), 0, .8f); Add(d, Mallet(Hz(n + (take % 2 == 0 ? 7 : 5)), .07f, .24f), .06f, .7f); return Dull(d, 4500); }

            // ---- menus and the shop
            case "click": { var d = Buf(.07f); Add(d, Wood(r, 540 * v, .009f, .06f), 0, 1); Add(d, Thump(.05f, 260, 170, .01f, .002f, .012f), 0, .6f); return Dull(d, 4000); }
            case "hover": return Dull(Wood(r, 720 * v, .006f, .04f), 4000);
            case "swish": return Dull(Shape(Filter(Noise(r, .13f), 1, 420, 850, .06f, 1.1f), t => Bump(t / .13f)), 2600);
            case "deny": { var d = Buf(.3f); Add(d, Brass(r, 220, .1f), 0, 1); Add(d, Brass(r, 185, .15f), .12f, 1); return Dull(d, 1800); } // mm-mm
            case "buy": { // coins into a wooden till
                var d = Buf(.6f); Add(d, Wood(r, 300, .02f, .1f), 0, .5f); int k = 0; foreach (var n in new[] { 67, 72, 76 }) Add(d, Mallet(Hz(n), .1f, .4f), .03f + k++ * .06f, .6f); Add(d, Struck(.3f, .003f, (1318, .5f, .07f), (1760, .25f, .05f)), .16f, .22f); return Dull(d, 4500); }
            case "shop": { var d = Buf(.5f); Add(d, Cowbell(470, .07f, .3f), 0, .35f); Add(d, Bleat(r, .3f, Line((0, 240), (.5f, 250 * v), (1, 330)), Line((0, 0), (.35f, .8f), (1, .7f)), Swell, 8, .2f), .1f, .9f); return Dull(d, 4500); } // yeees?

            // ---- match moments
            case "ready": { var d = Buf(.6f); Add(d, Mallet(Hz(60), .12f, .4f), 0, .8f); Add(d, Mallet(Hz(67), .16f, .45f), .13f, .9f); Add(d, Thump(.2f, 120, 65, .03f, .003f, .06f), .13f, .5f); return d; }
            case "cancel": { var d = Buf(.55f); Add(d, Mallet(Hz(64), .1f, .4f), 0, .8f); Add(d, Mallet(Hz(57), .14f, .42f), .13f, .9f); return d; }
            case "tick": { var d = Buf(.3f); Add(d, Mallet(Hz(72), .06f, .28f), 0, 1); Add(d, Wood(r, 520, .012f), 0, .35f); return d; }
            case "go": { var d = Buf(1); foreach (var n in new[] { 60, 67, 72, 76 }) Add(d, Mallet(Hz(n), .24f, .9f), 0, .45f); Add(d, Cowbell(540, .08f, .3f), 0, .3f); Add(d, Thump(.4f, 140, 50, .04f, .003f, .1f), 0, .8f); Add(d, Bleat(r, .45f, Line((0, 280), (.3f, 400), (1, 340)), Mouth, Swell, 8, .4f), .08f, .6f); return Dull(d, 4800); }
            case "win": return Win(r);
            case "lose": { // everyone sits down slowly
                var d = Buf(2.7f); Add(d, Thump(.6f, 110, 42, .05f, .003f, .16f), 0, .8f); float t = 0; foreach (var (n, len) in new[] { (62, .3f), (58, .3f), (55, .3f), (51, 1.05f) }) { bool end = len > 1; Add(d, Brass(r, Hz(n), len, end ? .1f : 0, end ? .35f : 0), t, .55f); Add(d, Brass(r, Hz(n - 12), len, end ? .1f : 0), t, .3f); t += len + .06f; }
                Add(d, Bleat(r, .95f, Line((0, 215), (.3f, 235), (1, 120)), Mouth, Swell, 6, .6f, .88f, .3f), 1.5f, .65f); return Dull(d, 4500); }
            case "herd": { // here they come
                var d = Buf(3f); Add(d, Shape(Rumble(r, 3, 160, 100, 1, .3f, 1.2f), t => .7f + .3f * Sin(t * 31)), 0, 1.6f); Add(d, Brass(r, Hz(38), 1.5f), .05f, .35f); Add(d, Brass(r, Hz(45), 1.4f), .12f, .25f); for (int i = 0; i < 11; i++) Add(d, Baa(r, i % 7), i < 3 ? i * .11f : R(r, .3f, 1.9f), R(r, .3f, .6f)); return Dull(d, 5000); }

            // ---- sheep
            case "baa": return Baa(r, take);
            case "yelp": { // whacked, and offended
                float p = new[] { 330f, 270, 410, 230 }[take % 4], len = R(r, .5f, .75f); return Bleat(r, len, Line((0, p), (.12f, p * 1.75f), (.4f, p * 1.25f), (1, p * .8f)), Line((0, .3f), (.1f, 1), (1, .5f)), Line((0, 0), (.05f, 1), (.4f, .75f), (1, 0)), 10, .5f, take == 2 ? 1.2f : 1, .25f); }
            case "fuse": { float p = 300 * v; return Bleat(r, .17f, Line((0, p), (.4f, p * 1.25f), (1, p * 1.05f)), Mouth, Line((0, 0), (.12f, 1), (.7f, .8f), (1, 0)), 12, .1f, 1.1f, .1f); } // meh! meh! meh!
            case "cluck": { var d = Buf(1.3f); float t = 0; foreach (var (len, p) in new[] { (.09f, 300f), (.09f, 290f), (.1f, 310f), (.45f, 420f) }) { Add(d, Bleat(r, len, Line((0, p), (.3f, p * 1.35f), (1, p * .9f)), Line((0, 0), (.4f, 1), (1, .2f)), Line((0, 0), (.2f, 1), (1, 0)), 9, len > .3f ? .5f : 0, 1.1f), t, len > .3f ? 1 : .7f); t += len + .1f; } return d; } // a sheep's idea of a chicken
            case "laugh": { // baa-ha-ha-ha-ha
                var d = Buf(3.1f); float t = 0; for (int i = 0; i < 12; i++) { float k = i / 11f, p = (i % 4 == 3 ? 1.22f : 1) * Mid(330, 225, k) * R(r, .95f, 1.05f), len = i == 0 ? .42f : R(r, .13f, .16f); Add(d, Bleat(r, len, Line((0, p * .95f), (.25f, p * 1.12f), (1, p * .85f)), Line((0, i == 0 ? 0 : .7f), (.3f, 1), (1, .6f)), Line((0, 0), (.18f, 1), (.5f, .8f), (1, 0)), 8, i == 0 ? .35f : 0, 1, .2f, .1f), t, Mid(1, .55f, k)); t += len + (i % 4 == 3 ? .17f : .055f); } return d; }
            case "cry": { var d = Buf(4.1f); foreach (var (at, len, p, vol) in new[] { (0f, .95f, 300f, 1f), (1.08f, .16f, 360f, .5f), (1.3f, .16f, 380f, .5f), (1.62f, 1.25f, 330f, 1f), (3f, .14f, 350f, .4f), (3.2f, .14f, 330f, .4f), (3.45f, .55f, 250f, .6f) }) Add(d, Bleat(r, len, len > .4f ? Line((0, p * .9f), (.2f, p * 1.3f), (.5f, p * 1.1f), (1, p * .65f)) : Line((0, p), (1, p * 1.25f)), Mouth, Swell, 6.5f, len > .4f ? .65f : 0, 1, .2f, .1f), at, vol); return d; }
            case "snore": { // honk ... shoo
                var d = Buf(2.6f); d = Shape(Filter(Noise(r, 2.6f), 0, 520, 520, 1, 1.4f), t => { if (t > 1.05f) return 0; float u = t / 1.05f, fl = (t * Mid(24, 33, u)) % 1; return (float)Math.Sin(Math.PI * Math.Pow(u, 1.4f)) * Exp(-fl * 3.5f) * 2.2f; }); Add(d, Bleat(r, .95f, Line((0, 85), (.7f, 120), (1, 100)), t => .25f, Line((0, 0), (.6f, 1), (1, 0)), 14, .3f, .8f, .5f, .2f), .05f, .5f);
                float ph = 0; var w = Buf(1.1f); for (int i = 0; i < w.Length; i++) { float t = i / (float)w.Length; ph += Mid(620, 400, t) * (1 + .015f * Sin(t * 40)) / SR; w[i] = Sin(ph * TAU) * (float)Math.Pow(Math.Sin(Math.PI * t), 1.5f); } Add(d, w, 1.35f, .16f); Add(d, Shape(Filter(Noise(r, 1.1f), 1, 700, 450, .5f, 1), t => Bump(t / 1.1f)), 1.35f, .35f); return Dull(d, 3000); }
            case "timber": { // a slide whistle, then the ground
                var d = Buf(1.75f); float ph = 0; for (int i = 0; i < .88f * SR; i++) { float t = i / (.88f * SR); ph += Mid(760, 210, t * t) * (1 + .025f * Sin(t * 6 * TAU)) / SR; d[i] = (Sin(ph * TAU) + .1f * Sin(ph * TAU * 3)) * Clamp(t / .06f) * Clamp((1 - t) / .08f) * .55f; } Add(d, Thump(.5f, 135, 45, .05f, .003f, .11f), .9f, 1.3f); Add(d, Rumble(r, .4f, 1300, 220, .05f, .003f, .06f), .9f, 1.6f); Add(d, Thump(.2f, 110, 55, .03f, .004f, .05f), 1.12f, .5f); Add(d, Bleat(r, .3f, Line((0, 230), (1, 160)), Line((0, .3f), (1, .5f)), Swell, 8, .2f, .9f, .3f), 1.25f, .35f); return Dull(d, 4500); }
            case "flip": { var d = Buf(.95f); float ph = 0; int n = (int)(.8f * SR); for (int i = 0; i < n; i++) { float t = i / (float)n; ph += (240 + 420 * (float)Math.Sin(Math.PI * t)) * (1 + .02f * Sin(t * 7 * TAU)) / SR; d[i] = Sin(ph * TAU) * Bump(Clamp(t * .9f + .05f)) * .6f; } Add(d, Thump(.15f, 160, 80, .03f, .003f, .04f), .8f, .9f); return d; } // wheeeOOoo-tup

            // ---- battle royale: four more guns
            case "cannon": { // somebody drops a church
                var d = Buf(.62f); Add(d, Fat(.5f, 230 * v, 74, .045f, .002f, .085f), 0, .55f); Add(d, Thump(.16f, 980 * v, 300, .014f, .0012f, .028f), 0, .8f); Add(d, Snap(r, 1200 * v, .024f), 0, 1.7f); Add(d, Rumble(r, .35f, 3800, 480, .04f, .0012f, .055f), 0, 1.5f); Add(d, Cowbell(262 * v, .09f, .4f), .003f, .3f); Add(d, Hiss(r, .6f, 750, 300, .14f, .7f, .018f, .11f), .015f, .5f); d = Dull(Push(d, 1.8f), 5800);
                Add(d, Clack(r, 640 * v), .2f, .13f); return d; } // and cocks it again
            case "ewezi": { // a sewing machine with a grudge
                var d = Buf(.11f); Add(d, Thump(.08f, 980 * v, 520, .008f, .0012f, .011f), 0, .8f); Add(d, Fat(.1f, 300 * v, 180, .015f, .0015f, .018f), 0, .7f); Add(d, Snap(r, 1600 * v, .008f), 0, 1.1f); Add(d, Rumble(r, .07f, 2600, 900, .015f, .001f, .011f), 0, .6f); Add(d, Wood(r, 820 * v, .01f, .06f), .002f, .5f); Add(d, Struck(.09f, .0015f, (655 * v, .4f, .02f), (1010 * v, .25f, .014f)), .003f, .4f); return Dull(Push(d, 1.4f), 5000); }
            case "ram": { // a log against a castle gate, over and over
                var d = Buf(.42f); Add(d, Fat(.34f, 205 * v, 84, .04f, .002f, .06f), 0, .6f); Add(d, Thump(.14f, 760 * v, 270, .013f, .0013f, .026f), 0, .75f); Add(d, Snap(r, 1250 * v, .022f), 0, 1.6f); Add(d, Rumble(r, .25f, 3500, 520, .035f, .001f, .045f), 0, 1.2f); Add(d, Wood(r, 290 * v, .045f, .25f), .003f, .7f); Add(d, Hiss(r, .4f, 750, 340, .1f, .7f, .012f, .085f), .012f, .45f); return Dull(Push(d, 1.75f), 5800); }
            case "shears": { // a clean crack, and the blades go snip
                var d = Buf(.95f); Add(d, Thump(.12f, 1250 * v, 360, .012f, .0012f, .024f), 0, .8f); Add(d, Fat(.4f, 205 * v, 82, .04f, .002f, .07f), 0, .5f); Add(d, Snap(r, 1450 * v, .026f), 0, 1.9f); Add(d, Rumble(r, .35f, 4400, 520, .04f, .001f, .048f), 0, 1.2f); d = Push(d, 1.8f); foreach (var (at, vol, f) in new[] { (.09f, .24f, 1200f), (.22f, .13f, 900f), (.38f, .07f, 700f) }) Add(d, Rumble(r, .5f, f, f * .5f, .18f, .03f, .1f), at * v, vol * 2.4f);
                Add(d, Shape(Hiss(r, .07f, 1500, 2100, .03f, 1.2f, .02f, .03f), t => 1), .075f, .3f); Add(d, Struck(.14f, .0015f, (930 * v, .6f, .03f), (1480 * v, .4f, .022f)), .125f, .24f); return Dull(d, 5800); }

            // ---- battle royale: patching yourself up
            case "drink": { // glug glug glug, ahh
                var d = Buf(1.35f); float t = .02f; for (int i = 0; i < 4; i++) { float f = Mid(190, 285, i / 3f) * v; Add(d, Thump(.17f, f * .8f, f * 1.9f, .06f, .012f, .04f, .06f), t, 1); Add(d, Thump(.08f, f * 2.1f, f * 3.1f, .025f, .006f, .016f), t + .075f, .28f); Add(d, Rumble(r, .1f, 700, 350, .04f, .012f, .025f), t, .4f); t += .215f * R(r, .94f, 1.06f); }
                Add(d, Bleat(r, .36f, Line((0, 250 * v), (.3f, 265 * v), (1, 170 * v)), Line((0, .5f), (.3f, 1), (1, .5f)), Swell, 7, .1f, 1, .1f, .22f), .93f, .3f); return Dull(d, 4200); }
            case "bandage": { // round, and round, and tuck it in
                var d = Buf(1.15f); for (int i = 0; i < 3; i++) { float len = .24f; int k = i; Add(d, Shape(Filter(Noise(r, len), 1, 520 + 90 * i, 1250 + 120 * i, .12f, .8f), t => (float)Math.Pow(Bump(t / len), .8f) * (.72f + .28f * Sin(t * (210 + k * 20)))), i * .29f * v, .9f); Add(d, Thump(.09f, 190, 120, .02f, .004f, .02f), i * .29f * v + .2f, .35f); } Add(d, Rumble(r, .1f, 1500, 500, .02f, .003f, .018f), .92f, 1.2f); Add(d, Thump(.14f, 230, 135, .02f, .003f, .035f), .92f, .8f); return Dull(d, 3600); }
            case "healed": { var d = Buf(.85f); int k = 0; foreach (var n in new[] { 65, 69, 72, 77 }) Add(d, Mallet(Hz(n), .13f, .45f), k++ * .07f, .6f); Add(d, Bleat(r, .3f, Line((0, 300 * v), (.5f, 330 * v), (1, 430 * v)), Mouth, Swell, 9, .25f, 1.1f, .1f), .25f, .45f); return Dull(d, 4500); } // better!

            // ---- battle royale: potion, tin and ice
            case "shieldhit": { var d = Buf(.24f); float f = 1; Add(d, Struck(.22f, .0015f, (880 * v * f, 1, .045f), (1390 * v, .5f, .032f), (2080 * v, .16f, .018f)), 0, .6f); Add(d, Thump(.09f, 520 * v, 330, .012f, .0015f, .02f), 0, .7f); return Dull(d, 4600); } // tink
            case "shieldbreak": { // a big jam jar
                var d = Buf(1.05f); Add(d, Fat(.25f, 240, 100, .03f, .002f, .045f), 0, .45f); Add(d, Rumble(r, .2f, 3000, 700, .04f, .0015f, .035f), 0, 1); Add(d, Struck(.35f, .0015f, (740 * v, 1, .07f), (1180 * v, .7f, .05f), (1760 * v, .25f, .03f)), 0, .65f);
                for (int i = 0; i < 15; i++) { float at = .03f + .75f * (float)Math.Pow(i / 14f, 1.5f) * R(r, .85f, 1.1f), f = R(r, 780, 1900) * (1 - .25f * i / 15); Add(d, Struck(.16f, .0015f, (f, 1, .032f), (f * 1.52f, .3f, .018f)), at, R(r, .12f, .3f) * (1 - i * .04f)); } return Dull(d, 4400); }
            case "clang": { // your head's inside
                var d = Buf(1.25f); float f = 318 * v; var x = Struck(1.2f, .0014f, (f, 1, .3f), (f * 1.52f, .8f, .24f), (f * 2.37f, .55f, .17f), (f * 3.18f, .32f, .1f), (f * 4.6f, .14f, .045f), (f * 1.006f, .7f, .3f)); Add(d, Shape(x, t => 1 + .25f * Sin(t * 9 * TAU) * Exp(-t * 2)), 0, .5f); Add(d, Thump(.12f, 620 * v, 260, .015f, .0012f, .026f), 0, .8f); Add(d, Snap(r, 1300, .012f), 0, .8f); Add(d, Fat(.2f, 190, 110, .03f, .002f, .04f), 0, .3f); return Dull(d, 4600); }
            case "helmetbreak": { // clang, clatter, and the lid goes round and round on the floor
                var d = Buf(1.7f); float f = 285 * v; Add(d, Struck(.5f, .0014f, (f, 1, .1f), (f * 1.52f, .8f, .08f), (f * 2.37f, .5f, .06f), (f * 3.18f, .25f, .04f)), 0, .7f); Add(d, Fat(.3f, 170, 70, .04f, .002f, .06f), 0, .5f); Add(d, Rumble(r, .3f, 2600, 500, .04f, .0015f, .05f), 0, 1.2f);
                float t = .24f, gap = .2f; for (int i = 0; i < 13; i++) { float q = R(r, .95f, 1.05f) * (i % 2 == 0 ? 430 : 495) * v; Add(d, Struck(.2f, .0015f, (q, 1, .05f), (q * 1.53f, .6f, .04f), (q * 2.4f, .25f, .025f)), t, .4f * (float)Math.Pow(.9f, i)); t += gap; gap *= .84f; } return Dull(d, 4400); }

            // ---- battle royale: finding things
            case "loot": { var d = Buf(.34f); Add(d, Thump(.09f, 260 * v, 520 * v, .03f, .004f, .022f), 0, .8f); Add(d, Rumble(r, .07f, 1300, 600, .02f, .003f, .014f), 0, .6f); int n = new[] { 72, 74, 69 }[take % 3]; Add(d, Mallet(Hz(n), .07f, .25f), .045f, .5f); Add(d, Mallet(Hz(n + 5), .09f, .27f), .1f, .5f); return Dull(d, 4500); }
            case "chest": { // eeeerk, and then the good part
                var d = Buf(1.55f); float ph = 0, tooth = 0; var x = Buf(.5f); for (int i = 0; i < x.Length; i++) { float u = i / (float)x.Length, f = Mid(38, 74, u) * v * (1 + .2f * Sin(u * 21)); ph += f / SR; if (ph >= 1) { ph -= 1; tooth = R(r, .6f, 1); } x[i] = tooth * Exp(-ph * 9) * Sin(ph * TAU * 6) * Bump(.08f + u * .84f); } Add(d, Struck(.02f, .001f, (500, 0, .01f)), 0); Add(d, Filter((float[])x.Clone(), 1, 480, 880, .3f, 2.4f), 0, 1.1f); Add(d, Filter(x, 1, 1050, 1500, .3f, 3), 0, .35f); Add(d, Wood(r, 260, .04f, .2f), .47f, .5f); Add(d, Thump(.15f, 150, 80, .03f, .003f, .04f), .47f, .5f);
                int k = 0; foreach (var n in new[] { 72, 76, 79, 84, 88, 91 }) Add(d, Mallet(Hz(n), .15f, .6f), .42f + k++ * .062f, .42f - k * .035f); foreach (var n in new[] { 60, 67, 72 }) Add(d, Mallet(Hz(n), .3f, .9f), .45f, .28f); return Dull(d, 5000); }
            case "crate": { // ta-ta-ta-taaa! Something's falling out of the sky
                var d = Buf(1.75f); float t = 0; foreach (var (n, len) in new[] { (67, .12f), (67, .12f), (67, .12f), (72, .24f), (69, .12f), (74, .62f) }) { bool end = len > .5f; foreach (int k in new[] { 0, -5, -12 }) Add(d, Brass(r, Hz(n + (k == -5 ? n == 74 ? -5 : -4 : k)), len, 0, end ? .25f : 0), t, k == 0 ? .5f : .28f); Add(d, Thump(.14f, 150, 75, .02f, .003f, .035f), t, .45f); t += len + .028f; }
                Add(d, Cowbell(540, .08f, .3f), 1.0f - .24f, .22f); return Dull(d, 4600); }
            case "area": { var d = Buf(1.7f); Add(d, Mallet(Hz(67), .32f, 1.2f), 0, .7f); Add(d, Mallet(Hz(55), .3f, 1.1f), 0, .25f); Add(d, Mallet(Hz(72), .42f, 1.4f), .24f, .75f); Add(d, Mallet(Hz(64), .4f, 1.3f), .24f, .25f); return Dull(d, 3600); } // you are here

            // ---- battle royale: things that are bad for you
            case "howl": { // three wolves, not quite in tune
                var d = Buf(3.7f); foreach (var (at, len, p, vol) in new[] { (0f, 2.7f, 330f, 1f), (.55f, 2.6f, 262f, .6f), (1.05f, 2.4f, 415f, .45f) }) { float q = p * v; var x = Bleat(r, len, Line((0, q * .55f), (.18f, q * 1.02f), (.3f, q), (.62f, q * 1.04f), (.72f, q * .94f), (1, q * .5f)), Line((0, .02f), (.2f, .3f), (.6f, .24f), (1, .0f)), Line((0, 0), (.16f, .9f), (.6f, 1), (1, 0)), 4.6f, .09f, .92f, .04f, .06f); Add(d, x, at, vol); }
                Add(d, Shape(Filter(Noise(r, 3.6f), 1, 340, 520, 1.6f, 1.1f), t => (float)Math.Pow(Bump(t / 3.6f), 1.2f)), 0, .5f); return Dull(d, 3200); } // and the wind that comes with them
            case "fog": { // it's in your nose
                var d = Buf(.62f); Add(d, Shape(Filter(Noise(r, .55f), 1, 900 * v, 380, .16f, .9f), t => Clamp(t / .03f) * Exp(-t / .16f) * (.8f + .2f * Sin(t * 95))), 0, .7f); float p = new[] { 250f, 290, 225, 270 }[take % 4]; for (int i = 0; i < 2; i++) Add(d, Bleat(r, .13f, Line((0, p * 1.1f), (1, p * .75f)), Line((0, .6f), (.3f, .8f), (1, .3f)), Line((0, 0), (.1f, 1), (.4f, .6f), (1, 0)), 14, .1f, .95f, .5f, .3f), .05f + i * .19f * v, i == 0 ? .8f : .6f); Add(d, Thump(.25f, 120, 62, .05f, .006f, .06f), 0, .6f); return Dull(d, 3800); } // cough cough
            case "knocked": { // down you go, and here come the little birds
                var d = Buf(1.75f); Add(d, Thump(.12f, 720 * v, 420, .014f, .0015f, .03f), 0, .9f); Add(d, Wood(r, 430 * v, .03f, .15f), 0, .4f); float ph = 0; int n = (int)(.42f * SR); var x = Buf(.44f); for (int i = 0; i < n; i++) { float t = i / (float)n; ph += Mid(640, 190, t) * (1 + .03f * Sin(t * 5 * TAU)) / SR; x[i] = Sin(ph * TAU) * Clamp(t / .08f) * Clamp((1 - t) / .1f); } Add(d, x, .06f, .4f); Add(d, Thump(.35f, 135, 48, .045f, .003f, .085f), .5f, 1.2f); Add(d, Rumble(r, .25f, 1300, 260, .04f, .003f, .05f), .5f, 1.4f);
                for (int i = 0; i < 6; i++) { float f = (i % 3 == 0 ? 1050 : i % 3 == 1 ? 1320 : 1180) * v; Add(d, Shape(Thump(.09f, f, f * 1.35f, .03f, .012f, 1, .03f), t => Bump(t / .09f)), .72f + i * .15f, .17f * (1 - i * .1f)); } return Dull(d, 4400); }
            case "revive": { // up, up, and baa
                var d = Buf(1.25f); int k = 0; foreach (var n in new[] { 60, 64, 67, 72, 76 }) { Add(d, Mallet(Hz(n), .16f, .5f), k * .085f, .6f); k++; } Add(d, Brass(r, Hz(60), .5f), .42f, .2f); Add(d, Brass(r, Hz(67), .5f), .42f, .18f); Add(d, Bleat(r, .55f, Line((0, 260 * v), (.3f, 390 * v), (1, 350 * v)), Mouth, Swell, 8.5f, .4f, 1.05f), .45f, .6f); return Dull(d, 4600); }
            case "glide": { // fwoomp, like a duvet
                var d = Buf(.62f); Add(d, Shape(Filter(Noise(r, .6f), 1, 300, 950 * v, .2f, .8f), t => (float)Math.Pow(Bump(Clamp(t / .6f)), 1.4f)), 0, 1); for (int i = 0; i < 3; i++) Add(d, Rumble(r, .1f, 900, 350, .03f, .008f, .022f), .24f + i * .085f, .7f - i * .18f); Add(d, Thump(.18f, 105, 165, .05f, .02f, .05f), .2f, .5f); return Dull(d, 3600); }
            case "hardland": { // knees: crunch. Sheep: hnngh
                var d = Buf(.75f); Add(d, Fat(.35f, 150 * v, 52, .045f, .002f, .075f), 0, .6f); foreach (var (at, vol) in new[] { (0f, 1f), (.035f, .7f), (.075f, .8f), (.13f, .35f) }) { Add(d, Wood(r, R(r, 330, 620), .022f, .12f), at, vol * .6f); Add(d, Rumble(r, .1f, 2200, 500, .025f, .0015f, .022f), at, vol * 1.1f); } float p = new[] { 235f, 275, 205 }[take % 3]; Add(d, Bleat(r, .38f, Line((0, p * 1.3f), (.2f, p * 1.45f), (1, p * .7f)), Line((0, .2f), (.2f, .55f), (1, .1f)), Line((0, 0), (.08f, 1), (.5f, .7f), (1, 0)), 11, .25f, .95f, .4f, .1f), .12f, .65f); return Dull(d, 4400); }
        }
        return null;
    }
    static float[] Clack(Rnd r, float f) { var d = Buf(.12f); Add(d, Wood(r, f, .016f), 0, .8f); Add(d, Wood(r, f * 1.32f, .011f), .012f, .5f); Add(d, Rumble(r, .06f, 1700, 700, .02f, .0015f, .009f), 0, .8f); return d; }
    static float[] Baa(Rnd r, int who) {
        float v = R(r, .95f, 1.05f);
        switch (who % 7) {
            case 0: return Bleat(r, .85f, Line((0, 235 * v), (.2f, 275 * v), (1, 225 * v)), Mouth, Swell, 7.5f, .6f); // the classic
            case 1: return Bleat(r, .62f, Line((0, 240 * v), (.5f, 235 * v), (1, 380 * v)), Mouth, Swell, 8, .45f); // baa?
            case 2: return Bleat(r, .9f, Line((0, 220 * v), (.38f, 245 * v), (.42f, 470 * v), (.56f, 455 * v), (.6f, 240 * v), (1, 205 * v)), Mouth, Swell, 7, .5f); // his voice is breaking
            case 3: return Bleat(r, 1.05f, Line((0, 135 * v), (.3f, 150 * v), (1, 112 * v)), Mouth, Swell, 5.6f, .6f, .82f, .45f, .08f); // uncle
            case 4: return Bleat(r, .4f, Line((0, 400 * v), (.3f, 470 * v), (1, 390 * v)), Mouth, Swell, 9, .4f, 1.25f, .08f); // lamb
            case 5: return Bleat(r, .3f, Line((0, 205 * v), (1, 165 * v)), Line((0, .2f), (.3f, .75f), (1, .4f)), Swell, 9, .15f, .95f, .35f); // meh
            default: return Bleat(r, 1.3f, Line((0, 260 * v), (.15f, 335 * v), (1, 170 * v)), Mouth, Line((0, 0), (.08f, 1), (.5f, .8f), (1, 0)), 6.4f, .7f, 1, .2f); // drama
        }
    }
    static float[] Win(Rnd r) { // our own little fanfare: jug, banjo, trombones, and the sheep join in
        var d = Buf(3.1f); float b = .145f; void P(int n, float at, float vol) => Add(d, Pluck(r, Hz(n), .7f, .32f, .5f), at * b, vol); void B(int n, float at, float len, float vol) => Add(d, Brass(r, Hz(n), len * b), at * b, vol);
        int[] tune = { 67, 69, 72, -1, 69, 72, 76 }; for (int i = 0; i < tune.Length; i++) if (tune[i] > 0) { B(tune[i] - 12, i, i == 2 ? 1.7f : .9f, .34f); P(tune[i], i, .5f); }
        Add(d, Thump(.3f, 130, 60, .03f, .003f, .09f), 0, .8f); Add(d, Thump(.3f, 130, 60, .03f, .003f, .09f), 4 * b, .8f); Add(d, Thump(.6f, 140, 48, .05f, .003f, .16f), 7.5f * b, 1.1f);
        foreach (var n in new[] { 48, 55, 60, 64 }) B(n, 7.5f, 7, .24f); foreach (var n in new[] { 60, 64, 67, 72, 76 }) { P(n, 7.5f + (n - 60) * .02f, .4f); P(n, 9.5f + (n - 60) * .02f, .28f); } Add(d, Cowbell(540, .08f, .3f), 7.5f * b, .3f);
        for (int i = 0; i < 3; i++) { float p = Hz(60 + new[] { 0, 4, 7 }[i]); Add(d, Bleat(r, 1.25f, Line((0, p * .92f), (.12f, p), (.8f, p), (1, p * .9f)), Mouth, Swell, 7 + i * .4f, .4f, 1 + i * .05f), 7.8f * b + i * .03f, .42f); } return Dull(d, 5200);
    }

    // ================= emote songs: eight little barn tunes of our own. Each loops over 16 beats without a seam =================
    public const int SONGS = 8; enum Lead { Banjo, Marimba, Organ, Kazoo, Flute, Robot, Fiddle, Choir }
    static readonly (float bpm, int root, string kick, string hat, int[] bass, int[] hook, int[] turn, Lead lead, int[] chord)[] Tunes = {
        (132, 45, "x..x..x.x..x.xx.", "..x...x...x...xx", new[] { 0, 0, 7, 0, 5, 5, 3, 7 }, new[] { 12, -1, 15, 12, -1, 19, 17, -1, 12, 15, -1, 22, 19, 17, 15, -1 }, new[] { 19, 17, 15, -1, 12, 10, 12, -1 }, Lead.Banjo, new[] { 0, 3, 7 }),
        (120, 43, "x...x...x...x...", ".xx..xx..xx..xx.", new[] { 0, 3, 0, 5, 0, 3, 7, 5 }, new[] { 12, 12, -1, 15, -1, 12, -1, 10, 12, 12, -1, 17, -1, 15, 12, -1 }, new[] { 12, 15, 17, -1, 19, -1, 12, -1 }, Lead.Kazoo, new[] { 0, 3, 7 }),
        (102, 48, "x.....x.x.......", "....x.......x...", new[] { 0, 0, 4, 4, 5, 5, 7, 7 }, new[] { 16, -1, 19, -1, 21, 19, 16, -1, 14, -1, 16, -1, 19, 16, 14, 12 }, new[] { 14, 16, 19, 16, 14, -1, 12, -1 }, Lead.Marimba, new[] { 0, 4, 7 }),
        (138, 43, "x.x.x.x.x.x.x.x.", "..x...x...x...x.", new[] { 0, 7, 0, 7, 5, 0, 7, 0 }, new[] { 12, 14, 16, 12, 19, -1, 16, -1, 17, 16, 14, 17, 16, -1, 12, -1 }, new[] { 19, 16, 14, 11, 12, -1, 12, -1 }, Lead.Fiddle, new[] { 0, 4, 7 }),
        (120, 45, "x...x...x...x...", "..x...x...x...x.", new[] { 0, 12, 0, 12, 5, 17, 7, 19 }, new[] { -1, 15, -1, 15, 17, -1, 19, -1, -1, 22, -1, 19, 17, -1, 15, -1 }, new[] { 19, -1, 17, 15, -1, 12, -1, -1 }, Lead.Organ, new[] { 0, 3, 7 }),
        (120, 40, "x......xx.......", "x.x.x.x.x.x.xxxx", new[] { 0, 0, 0, 1, 0, 0, 0, 6 }, new[] { 12, -1, -1, 24, -1, 12, -1, 13, 12, -1, 24, -1, 18, -1, 13, -1 }, new[] { 12, 12, -1, 13, -1, 18, 12, -1 }, Lead.Robot, new[] { 0, 7, 12 }),
        (138, 43, "x..xx.x.x..xx.x.", "..x...x...x...x.", new[] { 0, 7, 0, 7, 5, 12, 7, 2 }, new[] { 12, 16, 19, 16, 21, 19, 16, 14, 12, 16, 19, 24, 21, 19, 16, 12 }, new[] { 14, 16, 19, 21, 24, 19, 12, -1 }, Lead.Banjo, new[] { 0, 4, 7 }),
        (150, 45, "x...x...x...x...", "x.x.x.x.x.x.x.x.", new[] { 0, 0, 3, 3, 5, 5, 6, 7 }, new[] { 12, 15, 17, 18, 19, 18, 17, 15, 12, 15, 17, 18, 19, 22, 24, 22 }, new[] { 19, 18, 17, 15, 12, -1, 12, -1 }, Lead.Choir, new[] { 0, 3, 7 }) };
    public static float[] Song(int k) {
        var s = Tunes[k]; var r = new Rnd(77 + k); float step = 30 / s.bpm; int unit = (int)Math.Round(step * SR), n = unit * 32; var d = new float[n]; float swing = k == 4 || k == 5 ? 0 : .06f;
        void Put(float[] x, int at, float vol, float late = 0) { int o = at * unit + (int)(((at & 1) * swing + late) * unit); for (int i = 0; i < x.Length; i++) d[(o + i) % n] += x[i] * vol; } // tails wrap round, so there is no seam
        for (int i = 0; i < 32; i++) {
            int j = i & 15; bool fill = i >= 28; float hum = R(r, .85f, 1.05f);
            if (s.kick[j] == 'x' && !fill || i == 28) Put(Fat(.25f, 150, 62, .025f, .003f, .055f), i, .36f);
            if (i % 4 == 2 || i == 31) { Put(Rumble(r, .18f, 1900, 650, .05f, .003f, .035f), i, .8f * hum); Put(Thump(.12f, 230, 160, .02f, .003f, .03f), i, .35f); } // brushed snare
            if (s.hat[j] == 'x') Put(Hiss(r, .09f, 2100, 1700, .05f, .7f, .012f, .018f), i, .22f * hum); // shaker, kept dull on purpose
            if (i % 2 == 0) { int bn = s.root - 12 + s.bass[j / 2]; while (bn < 38) bn += 12; float f = Hz(bn); var x = Thump(step * 1.8f, f * 1.04f, f, .02f, .006f, step * .7f, .5f); Put(x, i, .4f); } // jug bass
            if (i % 4 == 2 || i % 8 == 7) foreach (var c in s.chord) Put(Pluck(r, Hz(s.root + 12 + c), step * 1.3f, .22f, .22f), i, .28f, (c > 0 ? .03f : 0) + (c > 5 ? .03f : 0)); // strum
            int h = i < 24 ? s.hook[j] : s.turn[i - 24]; if (h < 0) continue; int len = 1; while (len < 4 && i + len < 32 && (i + len < 24 ? s.hook[(i + len) & 15] : s.turn[i + len - 24]) < 0) len++; Put(Play(r, s.lead, Hz(s.root + 12 + h), step * len), i, .55f * hum);
        }
        Push(d, 1.15f); var twice = new float[n * 2]; Array.Copy(d, twice, n); Array.Copy(d, 0, twice, n, n); Dull(twice, 5000); Array.Copy(twice, n, d, 0, n); return d; // second time round, so the filter has no seam either
    }
    static float[] Play(Rnd r, Lead lead, float f, float len) {
        while (f > 900) f /= 2; float on = len * .92f;
        switch (lead) {
            case Lead.Banjo: { var d = Pluck(r, f, len + .25f, .45f, .8f); for (int i = 0; i < d.Length; i++) d[i] *= 2.4f; Add(d, Wood(r, 420, .008f, .05f), 0, .1f); return d; }
            case Lead.Marimba: return Mallet(f, .16f, len + .35f);
            case Lead.Fiddle: { var d = Buf(on + .05f); float ph = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; ph += f * (1 + .007f * Sin(t * 5.8f * TAU) * Clamp(t * 6)) / SR; float a = ph * TAU; d[i] = (Sin(a) + .5f * Sin(2 * a) + .3f * Sin(3 * a) + .13f * Sin(4 * a)) * .6f * Clamp(t / .035f) * Clamp((on + .05f - t) / .06f); } return d; }
            case Lead.Organ: { var d = Buf(on + .04f); for (int i = 0; i < d.Length; i++) { float t = i / (float)SR, a = t * f * TAU; d[i] = (Sin(a) + .45f * Sin(a * 2.004f) + .3f * Sin(a * .5f) + .12f * Sin(a * 3)) * .55f * (1 + .12f * Sin(t * 6.2f * TAU)) * Clamp(t / .012f) * Clamp((on + .04f - t) / .04f); } return d; }
            case Lead.Kazoo: return Brass(r, f, on + .04f);
            case Lead.Robot: { var d = Buf(Math.Min(on, .22f)); for (int i = 0; i < d.Length; i++) { float t = i / (float)SR, a = t * f * TAU; d[i] = (Sin(a) + .33f * Sin(3 * a) + .14f * Sin(5 * a)) * .6f * Clamp(t / .005f) * Clamp((d.Length - i) / (.03f * SR)); } return Filter(d, 0, 2200, 700, .06f, 1.2f); }
            case Lead.Choir: { float p = f; return Bleat(r, Math.Max(.12f, on), Line((0, p * .95f), (.15f, p), (1, p * .98f)), Line((0, .2f), (.25f, 1), (1, .6f)), Line((0, 0), (.1f, 1), (.7f, .8f), (1, 0)), 8, .15f, 1.1f, .05f, .03f); }
            default: return Mallet(f, .12f, len + .2f);
        }
    }
}
