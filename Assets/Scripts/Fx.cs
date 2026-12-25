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
        if (!repeat) Sfx.Play(i.ToString().ToLowerInvariant(), from);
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
        bool sheep = i == Item.SheepBomb; float s = sheep ? 1.4f : 1; Sfx.Play(sheep ? "boombaa" : "boom", pos);
        for (int k = 0; k < 7; k++) {
            var off = Random.insideUnitSphere * 1.5f * s;
            Blob(pos + off, .3f, Random.Range(1.8f, 3.6f) * s, .18f, Random.Range(.25f, .5f), .2f, Color.Lerp(Fire, Flash, Random.value), off);
        }
        for (int k = 0; k < 6; k++) Blob(pos + Random.insideUnitSphere * s, .2f, Random.Range(1f, 2f) * s, .6f, Random.Range(.9f, 1.6f), .7f, new Color(.3f, .29f, .32f, .7f), Random.insideUnitSphere + Vector3.up * 1.8f);
        for (int k = 0; k < 14; k++) Chunk(G.Prim(PrimitiveType.Cube, null, pos, Vector3.one * Random.Range(.1f, .28f), k % 2 == 0 ? Fire : new Color(.25f, .24f, .27f), false), (Random.onUnitSphere + Vector3.up * .6f) * Random.Range(5f, 12f), Random.Range(.6f, 1.3f));
        var lo = new GameObject("BoomLight"); lo.transform.position = pos + Vector3.up; var l = lo.AddComponent<Light>(); l.type = LightType.Point; l.color = Fire; l.range = 16 * s; l.intensity = 5; Object.Destroy(lo, .13f);
        if (!sheep) return;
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

    public static void Ragdoll(Vector3 pos, float yaw, int team, Vector3 vel, bool low = false) { // low: they were crouching, maybe under a roof
        var c = G.TeamColors[Mathf.Clamp(team, 0, 3)]; var d = Color.Lerp(c, Color.black, .35f); var rot = Quaternion.Euler(0, yaw, 0);
        GameObject Part(PrimitiveType t, Vector3 off, Vector3 size, Color col, float mass) {
            if (low) off.y *= .55f; var o = G.Prim(t, null, pos + rot * off, size, col); o.name = "Ragdoll"; o.layer = 2; o.transform.rotation = low ? rot * Quaternion.Euler(80, 0, 0) : rot; // layer 2: never blocks shots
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
