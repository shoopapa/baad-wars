// Sound, the game's side of it. Sfx.Play("name", place) or Sfx.Play2D("name") from anywhere on the main thread.
// The names and their levels are in AudioMix.cs (Mixer.Table), the recipes in AudioSynth.cs. A name nobody knows is just silent.
// Browsers have no threads to mix on, so there it's silent for now.
// One AudioSource plays our own mix, so the Volume slider (AudioListener.volume) works as ever.
using System; using System.Collections.Generic; using System.Threading;
using UnityEngine;

public static class Sfx {
    public static float Effects = 1, Music = 1; static SfxHost host; static readonly HashSet<string> unknown = new HashSet<string>();
    public static void Play(string name, Vector3 pos, float vol = 1, float pitch = 1) => Go(name, pos, vol, pitch, false);
    public static void Play2D(string name, float vol = 1, float pitch = 1) => Go(name, Vector3.zero, vol, pitch, true);
    static void Go(string name, Vector3 pos, float vol, float pitch, bool flat) {
        if (name == null || Web.On) return; Begin(); var s = host.mix.Get(name); if (s == null) { if (unknown.Add(name)) Debug.LogWarning("Sfx: no sound called " + name); return; }
        host.mix.Play(s, Time.realtimeSinceStartupAsDouble, vol, pitch, flat, pos.x, pos.y, pos.z);
    }
    /// Someone is dancing. Call every frame; the nearest dancer's song plays, the others stay quiet.
    public static void Song(object who, int song, Vector3 pos, float since) { if (Web.On) return; Begin(); host.Dancer(who, song, pos, since); }
    /// Called once at the start, so the sounds are being made while the menu comes up
    public static void Begin() {
        if (host || Web.On) return; Effects = PlayerPrefs.GetFloat("effects", 1); Music = PlayerPrefs.GetFloat("music", 1);
        var o = new GameObject("Sound"); UnityEngine.Object.DontDestroyOnLoad(o); host = o.AddComponent<SfxHost>();
    }
    public static void Save() { PlayerPrefs.SetFloat("effects", Effects); PlayerPrefs.SetFloat("music", Music); }
}

public class SfxHost : MonoBehaviour {
    public Mixer mix; AudioSource src; volatile bool stop, broken; readonly AutoResetEvent wake = new AutoResetEvent(false);

    void Awake() {
        src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0; src.priority = 0; src.dopplerLevel = 0; src.bypassReverbZones = true;
        Tune(); AudioSettings.OnAudioConfigurationChanged += Changed; new Thread(Work) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Sounds" }.Start();
    }
    void Changed(bool device) => Tune(); // headphones in or out: new sample rate, and Unity has stopped our source
    void Tune() { mix = new Mixer(AudioSettings.outputSampleRate) { effects = Sfx.Effects, music = Sfx.Music }; src.Play(); }
    void OnDestroy() { stop = true; wake.Set(); AudioSettings.OnAudioConfigurationChanged -= Changed; }
    void OnAudioFilterRead(float[] data, int channels) { if (broken || mix == null) return; try { mix.Render(data, channels); } catch (Exception e) { broken = true; Array.Clear(data, 0, data.Length); Debug.LogException(e); } }

    // ---------- background: make the effects once, then songs when somebody dances (the last few are kept) ----------
    readonly Dictionary<int, short[]> songs = new Dictionary<int, short[]>(); readonly List<int> used = new List<int>(); volatile int wanted = -1;
    void Work() {
        try {
            Mixer.MakeAll(() => stop);
            while (!stop) { int k = wanted; bool have; lock (songs) have = k < 0 || songs.ContainsKey(k); if (have) { wake.WaitOne(); continue; } var p = Mixer.MakeSong(k); lock (songs) { songs[k] = p; used.Remove(k); used.Add(k); if (used.Count > 3) { songs.Remove(used[0]); used.RemoveAt(0); } } }
        } catch (Exception e) { Debug.LogException(e); }
    }
    short[] SongPcm(int k) { lock (songs) if (songs.TryGetValue(k, out var p)) { if (used[used.Count - 1] != k) { used.Remove(k); used.Add(k); } return p; } if (wanted != k) { wanted = k; wake.Set(); } return null; }

    // ---------- dancing: one song at a time ----------
    object star; int starSong; Vector3 starPos; float starSince, starDist, starFrom; object nextStar; int nextSong; Vector3 nextPos; float nextSince, nextDist = 1e9f; bool starHere;
    public void Dancer(object who, int song, Vector3 pos, float since) {
        float d = (pos - ear).sqrMagnitude; if (who == star) { starHere = true; starSong = song; starPos = pos; starSince = since; starDist = d; }
        if (d < nextDist) { nextStar = who; nextSong = song; nextPos = pos; nextSince = since; nextDist = d; }
    }
    Vector3 ear;
    void LateUpdate() {
        mix.effects = Sfx.Effects; mix.music = Sfx.Music; if (!src.isPlaying) src.Play();
        var c = PlayerCtl.I ? PlayerCtl.I.cam.transform : null; if (c) { ear = c.position; var r = c.right; var f = c.forward; mix.Listen(ear.x, ear.y, ear.z, r.x, r.y, r.z, f.x, f.y, f.z); }
        if (!starHere || (nextStar != star && nextDist < starDist * .35f && Time.unscaledTime > starFrom + 3)) { if (nextStar != star) starFrom = Time.unscaledTime; star = nextStar; starSong = nextSong; starPos = nextPos; starSince = nextSince; starHere = star != null && nextDist < 40 * 40; } // someone else has to be much closer to take over, and not all the time
        var song = starHere ? SongPcm(starSong) : null; mix.Song(song, Math.Max(0, starSince), false, starPos.x, starPos.y, starPos.z); if (!starHere) star = null;
        starHere = false; nextStar = null; nextDist = 1e9f; Notice();
    }

    // ---------- small things nobody else has to remember to play ----------
    bool shop, alive, shield, reloading, air; int count; Phase phase; float fall, stride; Vector3 lastPos;
    void Notice() {
        var me = G.Me; var c = PlayerCtl.I; bool playing = G.phase == Phase.Playing && me != null && c;
        int left = G.startAt > 0 ? Mathf.CeilToInt(G.startAt - Time.time) : 0; if (left != count) { if (left > 0 && count > 0) Sfx.Play2D("tick"); count = left; } // 3, 2, 1
        if (G.phase != phase) { if (G.phase == Phase.Playing) Sfx.Play2D("go"); alive = me != null && me.alive; phase = G.phase; }
        if (G.shopOpen != shop) { shop = G.shopOpen; if (shop) Sfx.Play2D("shop"); }
        if (!playing) { reloading = shield = air = false; alive = me != null && me.alive; return; }
        if (me.alive != alive) { alive = me.alive; if (alive) Sfx.Play2D("respawn"); }
        bool inv = me.alive && me.Invuln; if (inv != shield) { shield = inv; if (!inv && me.alive) Sfx.Play2D("shieldend"); }
        if (c.reloading != reloading) { reloading = c.reloading; if (!reloading && me.alive && G.Gun(c.held) is GunStats g && c.ammo >= g.mag) Sfx.Play2D("reloaded"); }
        var p = c.transform.position; var move = p - lastPos; lastPos = p; move.y = 0; float went = move.magnitude; if (!me.alive || went > 5) { air = false; stride = 0; return; }
        if (!c.Grounded) { air = true; fall = Mathf.Min(fall, c.rb.linearVelocity.y); return; }
        if (air) { air = false; float v = -fall; fall = 0; stride = 0; if (v > 5) Sfx.Play2D("land", Mathf.Clamp((v - 3) / 14, .25f, 1.4f), Mathf.Lerp(1.12f, .9f, v / 25)); return; }
        stride += went; if (stride > 2.3f) { stride = 0; Sfx.Play2D("step", went / Mathf.Max(Time.deltaTime, .001f) < 4.5f ? .45f : 1); } // your own hooves only, and barely
    }
}
