// Emotes: silly loops and one-shots. Each one is a function that poses a Doll at time t. All moves and tunes are our own.
// To add one: add a line to a wheel in Emotes.Wheels (six per wheel; add wheels freely). Ids are wheel * 6 + place.
using System; using System.Collections.Generic; using System.Linq;
using UnityEngine;

public class Emote { public string name, sfx, prop; public float len; public int song = -1; public float snap = .4f; public Action<Doll, float> pose; } // len 0 = loops until you move; snap = the moment on the wheel's picture

public static class Emotes {
    const float PI = Mathf.PI;
    static float S(float beats) => Mathf.Sin(beats * PI); static float C(float beats) => Mathf.Cos(beats * PI); static float Hop(float beats) => Mathf.Abs(S(beats));
    static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    // arms hang down at rest: x -90 is straight ahead, x -180 is straight up, z -90 / +90 is out to the left / right
    static void Arms(Doll d, Vector3 l, Vector3 r) { d.armL.localEulerAngles = l; d.armR.localEulerAngles = r; }
    static void Legs(Doll d, float l, float r, float spread = 0) { d.legL.localEulerAngles = V(l, 0, -spread); d.legR.localEulerAngles = V(r, 0, spread); }
    static void Body(Doll d, Vector3 pos, Vector3 rot) { d.wob.localPosition = pos; d.wob.localEulerAngles = rot; d.head.localPosition = V(0, d.headY, 0) + pos + V(-rot.z * .018f, 0, rot.x * .018f); } // the head rides along
    static void Head(Doll d, float x, float y, float z) => d.head.localEulerAngles = V(x, y, z);
    static void Squash(Doll d, float y) { d.wob.localScale = V(2 - y, y, 2 - y); d.head.localPosition += Vector3.up * (y - 1) * 1.1f; }
    static void Turn(Doll d, float yaw, float up = 0) { d.vis.localEulerAngles = V(0, yaw, 0); d.vis.localPosition = V(0, up, 0); }
    static void Flip(Doll d, float pitch, float up, float mid = .85f) { var q = Quaternion.Euler(pitch, 0, 0); d.vis.localRotation = q; d.vis.localPosition = V(0, mid + up, 0) - q * V(0, mid, 0); } // turn head over heels around the belly

    public static readonly string[] WheelNames = { "DANCES", "MOVES", "NONSENSE" };
    public static readonly Emote[][] Wheels = {
        new[] {
            new Emote { name = "Udder Chaos", song = 0, snap = .27f, pose = (d, t) => { // milking an invisible giant cow, with belly bumps and a full spin every eighth beat
                float b = t * 2.2f, a = S(b), m = Mathf.Repeat(b, 8), pop = m > 5 && m < 6 ? S(m - 5) : 0; Arms(d, V(-128 + 48 * a, 0, -14), V(-128 - 48 * a, 0, 14)); Legs(d, 38 * a, -38 * a, 8);
                Body(d, V(.09f * a, Hop(b) * .12f, pop * .3f), V(-pop * 26, 0, 13 * a)); Head(d, -14 + 12 * C(b * 2), 18 * a, -16 * a); Turn(d, Ease(6, 7.8f, m) * 360, m > 6 ? S((m - 6) / 2) * .35f : 0); } },
            new Emote { name = "The Shear", song = 1, snap = .35f, pose = (d, t) => { // arms are the clippers
                float b = t * 2, snip = S(b * 2), side = S(b / 2); Arms(d, V(-90, 0, 0) + V(18 * snip, 26 + 30 * snip, 0), V(-90, 0, 0) + V(-18 * snip, -26 - 30 * snip, 0)); Legs(d, 0, 0, 10 + 14 * Mathf.Abs(side)); Body(d, V(.32f * side, Hop(b) * .06f, 0), V(9, 0, -12 * side)); Head(d, 10 * snip, 22 * side, 0); Turn(d, 24 * side); } },
            new Emote { name = "Wool Wobble", song = 2, snap = .8f, pose = (d, t) => { // all jelly, no bones
                float b = t * 1.7f; Arms(d, V(0, 0, -128 - 34 * S(b * 2)), V(0, 0, 128 + 34 * S(b * 2 + .5f))); Legs(d, 0, 0, 12); Body(d, V(.15f * C(b), 0, .13f * S(b)), V(13 * S(b), 0, -17 * C(b))); Squash(d, 1 + .15f * S(b * 2)); Head(d, 12 * S(b + .4f), 0, 20 * C(b + .4f)); } },
            new Emote { name = "Barn Stomp", song = 3, snap = .25f, pose = (d, t) => { // high knees, quarter turn every four beats
                float b = t * 2.3f, a = S(b), q = Mathf.Floor(b / 4), f = Mathf.Repeat(b, 4); Arms(d, V(-72, 42, 0), V(-60, -42, 0)); Legs(d, -86 * Mathf.Max(0, a), -86 * Mathf.Max(0, -a)); Body(d, V(0, Hop(b) * .15f, 0), V(-6, 0, -7 * a)); Head(d, 8 * C(b * 2), 0, 10 * a); Turn(d, (q + Ease(3.4f, 4, f)) * 90); } },
            new Emote { name = "Disco Mutton", song = 4, snap = .2f, pose = (d, t) => {
                float b = t * 2, a = S(b / 2 + .5f); a = Mathf.Clamp(a * 3, -1, 1); float up = Mathf.Max(0, a), dn = Mathf.Max(0, -a); Arms(d, V(0, 0, -30 - 112 * dn), V(0, 0, 30 + 112 * up)); Legs(d, 0, 0, 14); Body(d, V(-.14f * a, Hop(b) * .05f, 0), V(0, 0, 13 * a)); Head(d, -14, 32 * a, 0); Turn(d, -14 * a); } },
            new Emote { name = "Robo-Ram", song = 5, snap = 1.6f, pose = (d, t) => { // everything snaps to the beat
                float b = t * 2; int i = Mathf.FloorToInt(b); float k = Mathf.Clamp01((b - i) * 5); float Jig(int s) { float P(int n) => new[] { -90f, 0, -150, -90, -45, -180, 0, -90 }[((n * 5 + s) % 8 + 8) % 8]; return Mathf.Lerp(P(i - 1), P(i), k) + (k >= 1 ? Mathf.Sin(t * 60) * 1.5f : 0); }
                Arms(d, V(Jig(0), 0, -8), V(Jig(3), 0, 8)); Legs(d, 0, 0, 4); Body(d, V(0, k < 1 ? -.04f * S(k) : 0, 0), V(0, Jig(6) * .2f + 18, 0)); Head(d, 0, Jig(2) * .5f + 45, 0); } },
        },
        new[] {
            new Emote { name = "Oi Oi", len = 2.6f, sfx = "baa", snap = .5f, pose = (d, t) => { Arms(d, V(0, 0, -18), V(0, 0, 148 + 26 * S(t * 5))); Body(d, V(0, Hop(t * 2.5f) * .05f, 0), V(0, 0, 6)); Head(d, -8, 0, -12 + 5 * S(t * 5)); Legs(d, 0, 0, 5); } },
            new Emote { name = "Gun Show", len = 3.2f, snap = .3f, pose = (d, t) => { float p = Mathf.Abs(S(t * 1.6f)); bool other = Mathf.Repeat(t * 1.6f, 2) > 1; Arms(d, V(0, 0, -95 - 60 * (other ? p : .2f)), V(0, 0, 95 + 60 * (other ? .2f : p))); Legs(d, 0, 0, 16); Body(d, Vector3.zero, V(-9, 0, (other ? 8 : -8) * p)); Squash(d, 1 - .07f * p); Head(d, 4, (other ? -42 : 42) * p, 0); } },
            new Emote { name = "Backflip", len = 1.35f, sfx = "jump", snap = .52f, pose = (d, t) => { float crouch = t < .25f ? S(t / .25f) : t > 1.05f ? S(Mathf.Clamp01((t - 1.05f) / .3f)) : 0, f = Mathf.InverseLerp(.22f, 1.05f, t); Arms(d, V(-170 * S(f), 0, -20), V(-170 * S(f), 0, 20)); Legs(d, -62 * S(f), -62 * S(f), 6); Body(d, V(0, -.12f * crouch, 0), V(16 * crouch, 0, 0)); Flip(d, -360 * Mathf.SmoothStep(0, 1, f), 1.55f * S(f)); } },
            new Emote { name = "Slow Clap", len = 4.2f, snap = .55f, pose = (d, t) => { float sp = t < 2.4f ? 1.25f : 5, c = Mathf.Abs(S(t * sp)); Arms(d, V(-78, -4 + 46 * (1 - c) - 24, 0), V(-78, 4 - 46 * (1 - c) + 24, 0)); Legs(d, 0, 0, 5); Body(d, Vector3.zero, V(5 * c, 0, 0)); Head(d, 14 * c, 0, 7); } },
            new Emote { name = "Baa-ha-ha", len = 3.2f, sfx = "laugh", snap = .4f, pose = (d, t) => { float h = Mathf.Abs(S(t * 5.5f)), lean = S(t * .62f); Arms(d, V(-58, 44, 0), V(-58, -44, 0)); Legs(d, -30 * Mathf.Max(0, S(t * 5)), 0, 6); Body(d, V(0, h * .06f, 0), V(-20 * lean + 6 * h, 0, 5 * S(t * 3))); Head(d, -28 * lean - 10 * h, 0, 12 * S(t * 2.5f)); } },
            new Emote { name = "Ugly Cry", len = 4.2f, sfx = "cry", prop = "tears", snap = .6f, pose = (d, t) => { float h = Mathf.Abs(S(t * 3)); Arms(d, V(-136, 24, 0) + V(8 * h, 0, 0), V(-136, -24, 0) + V(8 * h, 0, 0)); Legs(d, 0, 0, -4); Body(d, V(0, -.05f * h, 0), V(17 + 6 * h, 0, 0)); Head(d, 20 + 10 * h, 14 * S(t * 1.4f), 0); } },
        },
        new[] {
            new Emote { name = "Yeehaw", song = 6, prop = "lasso", snap = .3f, pose = (d, t) => { float b = t * 2.3f; Arms(d, V(-62, 28, 0), V(-168 + 16 * S(b * 2), 0, 14 + 16 * C(b * 2))); Legs(d, 26 * S(b), 26 * S(b + .35f), 17); Body(d, V(0, Hop(b) * .19f, 0), V(9 + 9 * S(b), 0, 0)); Head(d, -8, 0, 8 * S(b)); Turn(d, S(t * .5f) * 28); } },
            new Emote { name = "Baacopter", song = 7, sfx = "jump", snap = .5f, pose = (d, t) => { float up = Ease(.2f, 1.2f, t), y = t * 380 + up * t * 420; Arms(d, V(0, 0, -92), V(0, 0, 92)); Legs(d, 22 * S(t * 3) * up, -22 * S(t * 3) * up, 12 * up); Turn(d, y, up * (.75f + .18f * S(t * .9f))); Head(d, -14, 0, 0); } },
            new Emote { name = "Headspin", song = 5, snap = 1f, pose = (d, t) => { float k = Ease(0, .5f, t); d.vis.localRotation = Quaternion.Euler(0, t * 540 * k, 0) * Quaternion.Euler(180 * k, 0, 0); d.vis.localPosition = V(0, 1.8f * k, 0); Arms(d, V(0, 0, -96 * k), V(0, 0, 96 * k)); Legs(d, 42 * S(t * 2), -42 * S(t * 2), 26 * k); } },
            new Emote { name = "Nap Time", sfx = "snore", prop = "zzz", snap = 1.6f, pose = (d, t) => { float k = Ease(0, .7f, t); d.vis.localRotation = Quaternion.Euler(-86 * k, 0, 0); d.vis.localPosition = V(0, .36f * k, -.75f * k); Arms(d, V(-34, 36, 0) * k, V(-150 * k, 0, 24)); Legs(d, 0, -34 * k, 5); Squash(d, 1 - .05f * (1 + S(t * .8f)) * k); Head(d, 6 * S(t * .8f), 20 * k, 0); } },
            new Emote { name = "Free Range", song = 3, sfx = "baa", snap = .3f, pose = (d, t) => { // thinks it is a chicken
                float b = t * 2.6f, peck = Mathf.Pow(Mathf.Max(0, S(b / 2)), 4), flap = Mathf.Abs(S(b * 2)); Arms(d, V(28, 0, -38 - 58 * flap), V(28, 0, 38 + 58 * flap)); Legs(d, -52 * Mathf.Max(0, S(b)), -52 * Mathf.Max(0, -S(b))); Body(d, V(0, 0, .12f * S(b * 2)), V(20 + 22 * peck, 0, 0)); Head(d, -10 + 46 * peck, 26 * S(b / 4), 0); Turn(d, S(t * .7f) * 50); } },
            new Emote { name = "Timber!", len = 3.6f, sfx = "timber", snap = .62f, pose = (d, t) => { float k = t < .9f ? Mathf.Pow(Mathf.Clamp01((t - .25f) / .65f), 2.4f) : t < 2.5f ? 1 - .06f * Mathf.Abs(S((t - .9f) * 4)) * Mathf.Exp(-(t - .9f) * 4) : 1 - Ease(2.5f, 3.4f, t); d.vis.localRotation = Quaternion.Euler(88 * k, 0, 0); d.vis.localPosition = V(0, .34f * k, 0); Arms(d, V(0, 0, -6 - 50 * k), V(0, 0, 6 + 50 * k)); Legs(d, 0, 0, 8 * k); Head(d, 0, 0, t < .5f ? 8 * S(t * 6) : 0); } },
        },
    };
    public static readonly int Count = Wheels.Sum(w => w.Length); public static Emote Get(int id) => id >= 0 && id < Count ? Wheels[id / 6][id % 6] : null;

    // ---------- the local player's emote ----------
    static bool Can(PlayerInfo me) => me != null && (G.phase == Phase.Lobby || UI.Party || (G.phase == Phase.Playing && me.alive));
    public static void Play(int id) { var me = G.Me; if (!Can(me) || Get(id) == null) return; me.emote = id; me.emoteAt = Time.time; Net.ToServer(Msg.Emote, id); }
    public static void Stop() { var me = G.Me; if (me == null || me.emote < 0) return; me.emote = -1; Net.ToServer(Msg.Emote, -1); }
    public static void Tick() { var me = G.Me; if (me == null || me.emote < 0) return; var e = Get(me.emote); if (!Can(me) || e == null || (e.len > 0 && Time.time > me.emoteAt + e.len)) Stop(); }
}

/// Runs emotes on one sheep: pose, music and props.
public class Emoter {
    readonly Doll d; int cur = -1; float at; AudioSource music; Transform prop; readonly List<Transform> bits = new List<Transform>();
    public Emoter(Doll doll) { d = doll; }
    /// Call after the normal animation. Returns true while an emote is in charge of the pose.
    public bool Tick(int id, float since, bool sound = true) {
        var e = Emotes.Get(id); if (e != null && e.len > 0 && Time.time - since > e.len) e = null; if (e == null) { End(); return false; }
        if (id != cur || since != at) { End(); cur = id; at = since; if (sound && e.sfx != null) Sfx.Play(e.sfx, d.vis.position + Vector3.up, .8f); if (sound && e.song >= 0) Music(e.song); Props(e.prop); }
        d.Rest(); e.pose(d, Time.time - since); Animate(e.prop, Time.time - since); return true;
    }
    public void End() { if (cur < 0) return; cur = -1; d.Rest(); if (music) music.Stop(); if (prop) UnityEngine.Object.Destroy(prop.gameObject); prop = null; bits.Clear(); }
    void Music(int song) {
        if (!music) { music = d.vis.gameObject.AddComponent<AudioSource>(); music.loop = true; music.spatialBlend = 1; music.rolloffMode = AudioRolloffMode.Linear; music.minDistance = 4; music.maxDistance = 32; music.dopplerLevel = 0; music.volume = .45f; }
        music.clip = Sfx.Clip("song" + song); if (music.clip) music.Play();
    }
    void Props(string kind) {
        if (kind == null) return; prop = Models.Root("Prop", d.vis.parent ? d.vis.parent : d.vis).transform; prop.localPosition = d.vis.localPosition; int layer = d.vis.gameObject.layer;
        GameObject Bit(PrimitiveType t, float s, Color c, float emit = 0) { var o = G.Prim(t, prop, Vector3.zero, Vector3.one * s, c, false, default, emit); bits.Add(o.transform); return o; }
        if (kind == "lasso") for (int i = 0; i < 26; i++) Bit(PrimitiveType.Cube, .055f, new Color(.8f, .62f, .35f));
        if (kind == "tears") for (int i = 0; i < 10; i++) Bit(PrimitiveType.Sphere, .09f, new Color(.4f, .75f, 1f), .4f);
        if (kind == "zzz") for (int i = 0; i < 3; i++) { var z = Models.Root("Z", prop).transform; for (int k = -1; k <= 1; k++) G.Prim(PrimitiveType.Cube, z, new Vector3(0, k * .5f, 0), new Vector3(k == 0 ? 1.2f : 1, .2f, .2f), Color.white, false, new Vector3(0, 0, k == 0 ? 48 : 0), .6f); bits.Add(z); }
        foreach (var x in prop.GetComponentsInChildren<Transform>()) x.gameObject.layer = layer;
    }
    void Animate(string kind, float t) {
        if (!prop) return;
        if (kind == "lasso") { // a loop twirling overhead and a rope down to the hand
            var hand = prop.InverseTransformPoint(d.armR.TransformPoint(0, -.55f, 0)); float a = t * 9; var c = hand + new Vector3(Mathf.Cos(a) * .22f, .75f, Mathf.Sin(a) * .22f);
            for (int i = 0; i < bits.Count; i++) { Vector3 p; if (i < 19) { float q = i / 19f * Mathf.PI * 2; p = c + new Vector3(Mathf.Cos(q) * .72f, Mathf.Sin(q + a) * .13f, Mathf.Sin(q) * .72f); } else p = Vector3.Lerp(hand, c + new Vector3(Mathf.Cos(a) * .72f, 0, Mathf.Sin(a) * .72f), (i - 19) / 7f); bits[i].localPosition = p; if (i < 19) { float q = i / 19f * Mathf.PI * 2; bits[i].localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(q), 0, Mathf.Cos(q))); bits[i].localScale = new Vector3(.05f, .05f, .26f); } else { bits[i].localRotation = Quaternion.identity; bits[i].localScale = new Vector3(.045f, .17f, .045f); } }
        } else if (kind == "tears") for (int i = 0; i < bits.Count; i++) { float k = Mathf.Repeat(t * 1.5f + i / (float)bits.Count, 1), side = i % 2 == 0 ? -1 : 1; bits[i].localPosition = new Vector3(side * (.2f + k * .75f), 1.5f + k * .9f - k * k * 2.3f, .5f + k * .3f); bits[i].localScale = Vector3.one * .1f * (1 - k * .5f); }
        else if (kind == "zzz") { var cam = Camera.main; for (int i = 0; i < bits.Count; i++) { float k = Mathf.Repeat(t * .4f + i / 3f, 1); bits[i].localPosition = new Vector3(.2f + Mathf.Sin(k * 6) * .16f, .8f + k * 1.4f, -1.9f); bits[i].localScale = Vector3.one * (t < .8f ? 0 : .12f + .2f * k) * Mathf.Min(1, (1 - k) * 5); if (cam) bits[i].rotation = cam.transform.rotation; } }
    }
}
