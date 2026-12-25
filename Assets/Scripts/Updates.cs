// Looks on GitHub for a newer game when it opens, and when you come back to the main menu (at most every 10 minutes).
// Only fetches the small signed package, the same one a host hands out. No internet, or anything odd: nothing happens, the game just runs.
// release.sh puts two files on every release: version.txt (line 1: game version, line 2: oldest app download that can run it) and game.baad.
using System; using System.IO; using System.Net.Http; using System.Threading;
using UnityEngine;

public class Updates : MonoBehaviour {
    const string LIVE = "https://github.com/shoopapa/baad-wars/releases/latest/download/", PAGE = "https://github.com/shoopapa/baad-wars/releases/latest";
    const float AGAIN = 600; const int BIGGEST = 16 << 20;
    static volatile string line = ""; static volatile bool busy, needsDownload; static volatile Loader.Package ready; // written by the background thread
    string dir, from; float next;

    public static string Line => line;
    public static bool NeedsDownload => needsDownload;
    public static void OpenPage() => Application.OpenURL(PAGE);

    void Start() {
        dir = Path.Combine(Application.persistentDataPath, "updates"); from = Loader.Dev || Loader.CustomPort ? null : LIVE; // tests stay off GitHub
        var a = Environment.GetCommandLineArgs(); for (int i = 0; i + 1 < a.Length; i++) { if (a[i] == "-updates") dir = a[i + 1]; if (a[i] == "-updateurl" && !Loader.Dev) from = a[i + 1]; }
        if (Loader.Swapped) next = Time.unscaledTime + AGAIN; // just got one, from here or from a host
    }
    void Update() {
        if (from == null || G.phase != Phase.Menu || busy) return;
        if (ready != null) { if (UI.CanSwap && !Net.Joining) Apply(); return; }
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + AGAIN; busy = true; line = "Checking for updates..."; string url = from, folder = dir, app = Path.Combine(Application.streamingAssetsPath, "game.baad");
        new Thread(() => { string say = ""; try { say = Check(url, folder, app); } catch (Exception e) { Debug.Log("Updates: skipped, " + (e.InnerException ?? e).GetType().Name + ": " + (e.InnerException ?? e).Message); } line = say; busy = false; }) { IsBackground = true }.Start();
    }

    /// Background thread. Returns what the menu should say.
    static string Check(string url, string folder, string app) {
        var text = System.Text.Encoding.ASCII.GetString(Get(url + "version.txt", 8, 1024)).Split('\n'); if (!long.TryParse(text[0].Trim(), out var v)) throw new Exception("no version number");
        if (v <= Loader.Version) return "";
        if (text.Length > 1 && long.TryParse(text[1].Trim(), out var oldest) && AppVersion(app) < oldest) { needsDownload = true; return ""; }
        try { if (Loader.Parse(File.ReadAllBytes(Path.Combine(folder, v + ".baad"))).version == v) return ""; } catch { } // have it already: Loader runs it, or gave up on it because it kept crashing
        line = "Updating..."; var p = Loader.Parse(Get(url + "game.baad", 60, BIGGEST)); // throws unless it's signed with our key
        if (p.version != v) throw new Exception("package is " + p.version + ", expected " + v); ready = p; return "Updating...";
    }
    static byte[] Get(string url, int seconds, int max) {
        using (var h = new HttpClient { Timeout = TimeSpan.FromSeconds(seconds), MaxResponseContentBufferSize = max }) { h.DefaultRequestHeaders.UserAgent.ParseAdd("BaadWars"); return h.GetByteArrayAsync(url).GetAwaiter().GetResult(); }
    }
    /// The version that came inside the download, as opposed to the one running now.
    static long AppVersion(string app) { using (var f = File.OpenRead(app)) { f.Position = 8; return new BinaryReader(f).ReadInt64(); } }

    /// Save it and swap in the same frame, so nothing can start in between.
    void Apply() {
        var p = ready; ready = null; if (p.version <= Loader.Version) { line = ""; return; } // a host was quicker
        try {
            Directory.CreateDirectory(dir); var path = Path.Combine(dir, p.version + ".baad"); var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllBytes(tmp, p.raw); if (File.Exists(path)) File.Delete(path); File.Move(tmp, path);
        } catch (Exception e) { Debug.Log("Updates: couldn't save, " + e.Message); line = ""; return; }
        Debug.Log("Updates: got " + p.version + " from the web"); UI.I.KeepName(); Net.Shutdown(); Net.status = "Updating..."; Loader.Swap();
    }
}

public partial class UI {
    /// Not while you're dressing up or in the settings.
    public static bool CanSwap => I && !I.dressing && !Paused;
    public void KeepName() { if (menu == "battle") SaveName(); }
    /// Bottom right of every menu page, above the version number.
    void UpdateLine() {
        if (Updates.NeedsDownload) { if (Btn(new Rect(W - 372, 636, 360, 46), "NEW VERSION TO DOWNLOAD", Pink, 19)) Updates.OpenPage(); }
        else if (Updates.Line != "") Txt(new Rect(W - 412, 670, 400, 22), Updates.Line, 15, Color.yellow, TextAnchor.MiddleRight);
    }
}
