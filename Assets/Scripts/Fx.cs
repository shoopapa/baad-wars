using System.Collections.Generic;
using UnityEngine;

public class FxChunk : MonoBehaviour { // a bit flying about, shrinks and dies
    public Vector3 vel, spin; public float life = 1, gravity = -14; float t; Vector3 size;
    void Start() { size = transform.localScale; }
    void Update() {
        float dt = Time.deltaTime; t += dt; if (t >= life) { Destroy(gameObject); return; }
        vel.y += gravity * dt; transform.position += vel * dt; transform.Rotate(spin * dt); transform.localScale = size * Mathf.Clamp01((life - t) / (life * .4f));
    }
}
public class FxBlob : MonoBehaviour { // expanding fading sphere, or a fading line
    public Vector3 a, b, drift; public float grow = .2f, life = .4f, fade = .2f; public Material mat; public Color col; public bool line; float t;
    void Update() {
        t += Time.deltaTime; if (t >= life) { Destroy(gameObject); return; }
        var c = col; c.a *= Mathf.Clamp01((life - t) / fade); if (mat) mat.color = c; if (line) return;
        float k = 1 - Mathf.Clamp01(t / grow); transform.localScale = Vector3.Lerp(a, b, 1 - k * k * k); transform.position += drift * Time.deltaTime;
    }
    void OnDestroy() { if (mat) Destroy(mat); }
}

public static class Fx {
    static int shotFrame = -1; static Item shotItem; static Vector3 shotFrom;
    static readonly Color Smoke = new Color(.86f, .87f, .9f), Fire = new Color(1, .55f, .1f), Flash = new Color(1, .92f, .45f);

    static GameObject Blob(Vector3 pos, float from, float to, float grow, float life, float fade, Color c, Vector3 drift = default) {
        var o = Models.Ball(null, pos, Vector3.one * from, Color.white, false, Random.insideUnitSphere * 180); var f = o.AddComponent<FxBlob>();
        f.a = Vector3.one * from; f.b = Vector3.one * to; f.grow = grow; f.life = life; f.fade = fade; f.col = c; f.drift = drift;
        f.mat = G.FadeMat(c); o.GetComponent<Renderer>().sharedMaterial = f.mat; return o;
    }
    static void Chunk(GameObject o, Vector3 vel, float life, float gravity = -14) {
        var c = o.AddComponent<FxChunk>(); c.vel = vel; c.life = life; c.gravity = gravity; c.spin = Random.insideUnitSphere * 700;
    }

    public static void Shot(Item i, Vector3 from, Vector3 to) {
        // shotgun pellets arrive as several calls in one frame: only one bang and flash
        bool repeat = shotFrame == Time.frameCount && shotItem == i && (shotFrom - from).sqrMagnitude < .5f;
        shotFrame = Time.frameCount; shotItem = i; shotFrom = from;
        if (!repeat) Sfx.Play(i.ToString().ToLowerInvariant(), from, 1, Random.Range(.94f, 1.06f));
        if (G.Gun(i) == null) return;
        var o = new GameObject("Tracer"); var l = o.AddComponent<LineRenderer>(); var f = o.AddComponent<FxBlob>();
        f.line = true; f.life = f.fade = i == Item.Sniper ? .18f : .06f; f.col = new Color(1, .95f, .6f, .9f); f.mat = G.FadeMat(f.col);
        l.sharedMaterial = f.mat; l.useWorldSpace = true; l.positionCount = 2; l.SetPosition(0, from); l.SetPosition(1, to); l.startWidth = .02f; l.endWidth = i == Item.Sniper ? .09f : .05f;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (!repeat) Blob(from, .06f, i == Item.Shotgun || i == Item.Sniper ? .4f : .22f, .03f, .06f, .04f, Flash);
        Puff(to, Smoke, 2);
    }

    public static void Puff(Vector3 pos, Color c, int n) {
        for (int i = 0; i < n; i++)
            Chunk(G.Prim(PrimitiveType.Cube, null, pos, Vector3.one * Random.Range(.05f, .14f), c, false, Random.insideUnitSphere * 180), Random.insideUnitSphere * 3 + Vector3.up * 2.2f, Random.Range(.3f, .7f));
    }

    public static void Explosion(Item i, Vector3 pos) {
        if (i == Item.Smoke) { SmokeCloud(pos); return; }
        if (i == Item.Pearl) { Sfx.Play("pearl", pos); Puff(pos, new Color(.1f, .6f, .68f), 14); return; }
        bool sheep = i == Item.SheepBomb; float s = sheep ? 1.4f : 1; Sfx.Play("boom", pos, 1, sheep ? .8f : 1);
        for (int k = 0; k < 7; k++) {
            var off = Random.insideUnitSphere * 1.5f * s;
            Blob(pos + off, .3f, Random.Range(1.8f, 3.6f) * s, .18f, Random.Range(.25f, .5f), .2f, Color.Lerp(Fire, Flash, Random.value), off);
        }
        for (int k = 0; k < 6; k++) Blob(pos + Random.insideUnitSphere * s, .2f, Random.Range(1f, 2f) * s, .6f, Random.Range(.9f, 1.6f), .7f, new Color(.3f, .29f, .32f, .7f), Random.insideUnitSphere + Vector3.up * 1.8f);
        for (int k = 0; k < 14; k++) Chunk(G.Prim(PrimitiveType.Cube, null, pos, Vector3.one * Random.Range(.1f, .28f), k % 2 == 0 ? Fire : new Color(.25f, .24f, .27f), false), (Random.onUnitSphere + Vector3.up * .6f) * Random.Range(5f, 12f), Random.Range(.6f, 1.3f));
        var lo = new GameObject("BoomLight"); lo.transform.position = pos + Vector3.up; var l = lo.AddComponent<Light>(); l.type = LightType.Point; l.color = Fire; l.range = 16 * s; l.intensity = 5; Object.Destroy(lo, .13f);
        if (!sheep) return;
        Sfx.Play("baa", pos, 1, 1.4f);
        for (int k = 0; k < 6; k++) {
            var m = Models.Sheep(null); m.GetComponent<Collider>().enabled = false; m.transform.position = pos; m.transform.localScale = Vector3.one * Random.Range(.25f, .5f);
            Chunk(m, (Random.onUnitSphere + Vector3.up * 1.2f) * Random.Range(5f, 10f), Random.Range(1.4f, 2.2f));
        }
        for (int k = 0; k < 14; k++) Chunk(Models.Ball(null, pos, Vector3.one * Random.Range(.2f, .45f), Color.white), (Random.onUnitSphere + Vector3.up * .5f) * Random.Range(3f, 8f), Random.Range(1f, 2f), -5);
    }

    public static void SmokeCloud(Vector3 pos) {
        Sfx.Play("smoke", pos);
        for (int k = 0; k < 16; k++) { // golden-angle dome so the cover is even and the same for everybody
            float h = k / 15f, a = k * 2.4f, r = Mathf.Sqrt(1 - h * h * .8f) * (k % 3 == 0 ? 1.4f : 2.9f); float g = .8f + (k * 7 % 5) * .025f;
            var o = Blob(pos + Vector3.up * .4f, .3f, 4.2f + (k * 5 % 4) * .3f, .9f, 15.5f, 1.5f, new Color(g, g, g + .02f, .93f)); o.name = "Smoke";
            o.AddComponent<FxSlide>().to = pos + new Vector3(Mathf.Cos(a) * r, .6f + h * 2.8f, Mathf.Sin(a) * r);
        }
    }

    public static void Ragdoll(Vector3 pos, float yaw, int team, Vector3 vel) {
        var c = G.TeamColors[Mathf.Clamp(team, 0, 3)]; var d = Color.Lerp(c, Color.black, .35f); var rot = Quaternion.Euler(0, yaw, 0);
        GameObject Part(PrimitiveType t, Vector3 off, Vector3 size, Color col, float mass) {
            var o = G.Prim(t, null, pos + rot * off, size, col); o.name = "Ragdoll"; o.layer = 2; o.transform.rotation = rot; // layer 2: never blocks shots
            var rb = o.AddComponent<Rigidbody>(); rb.mass = mass; rb.linearVelocity = vel + Random.insideUnitSphere * 2.5f + Vector3.up * 2; rb.angularVelocity = Random.insideUnitSphere * 14; Object.Destroy(o, 6); return o;
        }
        var body = Part(PrimitiveType.Capsule, new Vector3(0, 1, 0), new Vector3(.7f, .75f, .65f), c, 3);
        // eyes live on an unscaled holder so they stay round
        var e = new GameObject("Eyes").transform; e.SetParent(body.transform, false); e.localScale = new Vector3(1 / .7f, 1 / .75f, 1 / .65f); Models.Eyes(e, new Vector3(0, .42f, .26f), .16f, .36f, .25f, .2f);
        for (int s = -1; s <= 1; s += 2) {
            Part(PrimitiveType.Capsule, new Vector3(.5f * s, 1, 0), new Vector3(.15f, .27f, .15f), c, .4f);
            Part(PrimitiveType.Capsule, new Vector3(.18f * s, .2f, 0), new Vector3(.18f, .2f, .18f), d, .5f);
        }
        Puff(pos + Vector3.up, Color.white, 10); // stuffing
    }
}
public class FxSlide : MonoBehaviour { public Vector3 to; void Update() { transform.position = Vector3.Lerp(transform.position, to, 1 - Mathf.Exp(-4 * Time.deltaTime)); } }

public static class Sfx {
    const int SR = 22050; static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static readonly AudioSource[] pool = new AudioSource[32]; static int next;

    public static void Play(string name, Vector3 pos, float vol = 1, float pitch = 1) => Go(name, pos, vol, pitch, 1);
    public static void Play2D(string name, float vol = 1, float pitch = 1) => Go(name, Vector3.zero, vol, pitch, 0);
    static void Go(string name, Vector3 pos, float vol, float pitch, float blend) {
        if (name == null) return;
        if (!clips.TryGetValue(name, out var clip) || (clip is object && !clip)) {
            var d = Synth(name); clip = null;
            if (d != null) { Finish(d); clip = AudioClip.Create(name, d.Length, 1, SR, false); clip.SetData(d, 0); }
            clips[name] = clip;
        }
        if (!clip) return;
        int slot = next; for (int i = 0; i < pool.Length; i++) { int j = (next + i) % pool.Length; if (!pool[j] || !pool[j].isPlaying) { slot = j; break; } }
        next = (slot + 1) % pool.Length; var s = pool[slot];
        if (!s) { var o = new GameObject("Sfx"); Object.DontDestroyOnLoad(o); s = pool[slot] = o.AddComponent<AudioSource>(); s.playOnAwake = false; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 2; s.maxDistance = 90; s.dopplerLevel = 0; }
        s.Stop(); s.transform.position = pos; s.spatialBlend = blend; s.clip = clip; s.volume = vol; s.pitch = pitch; s.Play();
    }

    public static AudioClip Clip(string name) { if (!clips.TryGetValue(name, out var c) || !c) { var d = Synth(name); if (d == null) return null; Finish(d); c = AudioClip.Create(name, d.Length, 1, SR, false); c.SetData(d, 0); clips[name] = c; } return c; }
    // Emote tunes, made up on the spot: a drum pattern, a bass line and a little pentatonic hook per song. Each loops over 8 beats.
    static readonly (float bpm, int root, string kick, string hat, int[] bass, int[] hook, float buzz)[] Songs = {
        (132, 45, "x..x..x.x..x.xx.", "..x...x...x...xx", new[] { 0, 0, 7, 0, 5, 5, 3, 7 }, new[] { 12, -1, 15, 12, -1, 19, 17, -1, 12, 15, -1, 22, 19, 17, 15, -1 }, .5f),
        (120, 43, "x...x...x...x...", ".xx..xx..xx..xx.", new[] { 0, 3, 0, 5, 0, 3, 7, 5 }, new[] { 12, 12, -1, 15, -1, 12, -1, 10, 12, 12, -1, 17, -1, 15, 12, -1 }, .7f),
        (102, 48, "x.....x.x.......", "....x.......x...", new[] { 0, 0, 4, 4, 5, 5, 7, 7 }, new[] { 16, -1, 19, -1, 21, 19, 16, -1, 14, -1, 16, -1, 19, 16, 14, 12 }, .2f),
        (138, 43, "x.x.x.x.x.x.x.x.", "..x...x...x...x.", new[] { 0, 7, 0, 7, 5, 0, 7, 0 }, new[] { 12, 14, 16, 12, 19, -1, 16, -1, 17, 16, 14, 17, 16, -1, 12, -1 }, .3f),
        (120, 45, "x...x...x...x...", "..x...x...x...x.", new[] { 0, 12, 0, 12, 5, 17, 7, 19 }, new[] { -1, 15, -1, 15, 17, -1, 19, -1, -1, 22, -1, 19, 17, -1, 15, -1 }, .6f),
        (120, 40, "x......xx.......", "x.x.x.x.x.x.xxxx", new[] { 0, 0, 0, 1, 0, 0, 0, 6 }, new[] { 12, -1, -1, 24, -1, 12, -1, 13, 12, -1, 24, -1, 18, -1, 13, -1 }, .9f),
        (138, 43, "x..xx.x.x..xx.x.", "..x...x...x...x.", new[] { 0, 7, 0, 7, 5, 12, 7, 2 }, new[] { 12, 16, 19, 16, 21, 19, 16, 14, 12, 16, 19, 24, 21, 19, 16, 12 }, .4f),
        (150, 45, "x...x...x...x...", "x.x.x.x.x.x.x.x.", new[] { 0, 0, 3, 3, 5, 5, 6, 7 }, new[] { 12, 15, 17, 18, 19, 18, 17, 15, 12, 15, 17, 18, 19, 22, 24, 22 }, .5f) };
    static float[] Song(int k) {
        var s = Songs[k]; float step = 60 / s.bpm / 2; int n = (int)(SR * step * 16); var d = new float[n]; float Hz(int semis) => 440 * Mathf.Pow(2, (s.root + semis - 69) / 12f); void Put(float[] x, float at, float vol) { int o = (int)(at * SR); for (int i = 0; i < x.Length; i++) d[(o + i) % n] += x[i] * vol; } // tails wrap round, so the loop has no seam
        for (int i = 0; i < 16; i++) {
            if (s.kick[i] == 'x') Put(Bang(.2f, 18, .06f, 58, 1.6f), i * step, .9f); if (s.hat[i] == 'x') Put(Bang(.06f, 70, .95f, 900, 0), i * step, .16f); if (i % 4 == 2) Put(Bang(.14f, 26, .6f, 190, .3f), i * step, .32f);
            if (i % 2 == 0) Put(Tone(step * 1.7f, Hz(s.bass[i / 2]), Hz(s.bass[i / 2]), 4, 0, 0), i * step, .5f); int h = s.hook[i]; if (h >= 0) { var t = Tone(step * 1.5f, Hz(h + 12), Hz(h + 12), 6, .012f, 7); for (int j = 0; j < t.Length; j++) t[j] = Mathf.Lerp(t[j], Mathf.Sign(t[j]) * Mathf.Exp(-j * 6f / SR) * .6f, s.buzz); Put(t, i * step, .3f); }
        }
        return d;
    }
    static float[] Say(float dur, params (float at, float pitch, float vol)[] v) { var d = new float[(int)(SR * dur)]; var b = Baa(); foreach (var (at, pitch, vol) in v) { var x = new float[(int)(b.Length / pitch)]; for (int i = 0; i < x.Length; i++) x[i] = b[Mathf.Min(b.Length - 1, (int)(i * pitch))] * vol; Add(d, x, at); } return d; }

    static float[] Synth(string n) {
        if (n.StartsWith("song")) return Song(int.Parse(n.Substring(4)) % Songs.Length);
        switch (n) {
            case "laugh": return Say(3, (0, 2.6f, 1), (.33f, 2.8f, 1), (.64f, 2.5f, 1), (.95f, 2.9f, 1), (1.25f, 2.4f, 1), (1.6f, 2.7f, .9f), (1.95f, 2.2f, .8f), (2.4f, 1.8f, .6f));
            case "cry": return Say(4, (0, .8f, 1), (1.2f, 1.5f, .5f), (1.5f, 1.6f, .5f), (1.8f, .72f, 1), (3.1f, 1.5f, .4f), (3.4f, 1.6f, .4f));
            case "snore": return Mix(Tone(1.8f, 95, 70, 1.2f, .3f, 24), Bang(1.8f, 2, .1f, 50, 0));
            case "timber": { var r = new float[(int)(SR * 1.7f)]; Add(r, Tone(.8f, 900, 260, 1.5f, .03f, 8), 0); Add(r, Bang(.6f, 9, .2f, 70, 1), .86f); return r; }
            case "pistol": return Bang(.22f, 22, .55f, 190, .5f);
            case "smg": return Bang(.13f, 34, .7f, 240, .35f);
            case "shotgun": return Bang(.55f, 9, .3f, 85, .9f);
            case "rifle": return Bang(.3f, 17, .5f, 130, .7f);
            case "sniper": return Bang(1.1f, 5, .4f, 65, .8f);
            case "boom": return Bang(1.5f, 3.6f, .09f, 48, .8f);
            case "smoke": return Bang(1.3f, 2.5f, .8f, 60, 0);
            case "bedbreak": return Mix(Bang(.7f, 7, .25f, 100, .6f), Tone(.7f, 700, 90, 3, .1f, 14));
            case "bat": return Mix(Bang(.2f, 16, .15f, 140, .5f), Tone(.2f, 260, 620, 10, 0, 0)); // wet slap
            case "pearl": return Tone(.4f, 300, 1500, 5, .15f, 18);
            case "pickup": return Notes(.07f, 880, 1320);
            case "buy": return Notes(.09f, 660, 880, 1320);
            case "hurt": return Tone(.28f, 420, 170, 7, .12f, 22);
            case "hit": return Tone(.07f, 1100, 800, 30, 0, 0);
            case "headshot": return Mix(Tone(.3f, 1900, 1850, 12, 0, 0), Tone(.3f, 2850, 2800, 16, 0, 0));
            case "place": return Mix(Bang(.12f, 35, .12f, 170, .8f), Tone(.12f, 200, 330, 25, 0, 0));
            case "jump": return Tone(.2f, 260, 700, 8, 0, 0);
            case "reload": { var r = new float[(int)(SR * .45f)]; Add(r, Bang(.06f, 70, .8f, 500, .4f), 0); Add(r, Bang(.08f, 55, .6f, 320, .5f), .3f); return r; }
            case "click": return Bang(.04f, 110, .9f, 900, .5f);
            case "grapple": return Mix(Bang(.35f, 12, .7f, 200, .2f), Tone(.35f, 1400, 350, 6, .05f, 40));
            case "win": return Notes(.15f, 523, 659, 784, 1047, 784, 1047);
            case "lose": return Mix(Notes(.32f, 311, 294, 277, 262), Tone(1.28f, 150, 90, 1, .06f, 6));
            case "baa": return Baa();
            default: return null;
        }
    }
    static float[] Bang(float dur, float decay, float lp, float thump, float mix) {
        var d = new float[(int)(SR * dur)]; var rnd = new System.Random(d.Length); float y = 0, ph = 0;
        for (int i = 0; i < d.Length; i++) {
            float t = i / (float)SR; y += ((float)rnd.NextDouble() * 2 - 1 - y) * lp; ph += thump * (1 + 2 * Mathf.Exp(-t * 40)) / SR;
            d[i] = (y / Mathf.Sqrt(lp) + Mathf.Sin(ph * Mathf.PI * 2) * mix) * Mathf.Exp(-t * decay);
        }
        return d;
    }
    static float[] Tone(float dur, float f0, float f1, float decay, float vib, float vibHz) {
        var d = new float[(int)(SR * dur)]; float ph = 0;
        for (int i = 0; i < d.Length; i++) {
            float t = i / (float)SR; ph += Mathf.Lerp(f0, f1, t / dur) * (1 + vib * Mathf.Sin(t * vibHz * Mathf.PI * 2)) / SR;
            float s = Mathf.Sin(ph * Mathf.PI * 2); d[i] = (s + .3f * Mathf.Sin(ph * Mathf.PI * 6)) * Mathf.Exp(-t * decay);
        }
        return d;
    }
    static float[] Notes(float len, params float[] fs) {
        var d = new float[(int)(SR * len * (fs.Length + 1))];
        for (int i = 0; i < fs.Length; i++) Add(d, Tone(len * 1.8f, fs[i], fs[i], 2.5f / len * .6f, .01f, 6), i * len);
        return d;
    }
    static float[] Baa() { // buzzy glottis through "a" formants with a silly wobble
        const float dur = .95f; var d = new float[(int)(SR * dur)]; float ph = 0; float[] fr = { 750, 1250, 2600 }, g = { 1, .7f, .3f }, y1 = new float[3], y2 = new float[3];
        for (int i = 0; i < d.Length; i++) {
            float t = i / (float)SR, w = Mathf.Sin(t * 8.5f * Mathf.PI * 2); ph += (330 - 70 * t) * (1 + .07f * w) / SR; ph -= Mathf.Floor(ph);
            float src = ph * 2 - 1, o = 0;
            for (int k = 0; k < 3; k++) { // the mouth opens over the first .12s: mmm -> aaa
                float f = fr[k] * Mathf.Lerp(.45f, 1, t / .12f), r = .965f, y = src * (1 - r) * g[k] + 2 * r * Mathf.Cos(2 * Mathf.PI * f / SR) * y1[k] - r * r * y2[k];
                y2[k] = y1[k]; y1[k] = y; o += y;
            }
            d[i] = o * (.6f + .4f * w) * Mathf.Clamp01(t / .05f) * Mathf.Clamp01((dur - t) / .3f);
        }
        return d;
    }
    static void Add(float[] d, float[] s, float at) { int o = (int)(at * SR); for (int i = 0; i < s.Length && i + o < d.Length; i++) d[i + o] += s[i]; }
    static float[] Mix(float[] a, float[] b) { Add(a, b, 0); return a; }
    static void Finish(float[] d) { // normalise, and fade the tail so it never clicks
        float m = .001f; foreach (var x in d) m = Mathf.Max(m, Mathf.Abs(x)); int tail = Mathf.Min(300, d.Length);
        for (int i = 0; i < d.Length; i++) d[i] *= .8f / m * Mathf.Min(1, (d.Length - i) / (float)tail);
    }
}
