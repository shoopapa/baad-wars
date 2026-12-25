// PERMANENT part of the app. It can't be updated over Wi-Fi, so keep it small and its public API and wire format stable.
// Picks the newest correctly signed game package (bundled, or downloaded from a host) and runs it from memory.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Net; using System.Net.Sockets; using System.Reflection; using System.Security.Cryptography; using System.Text; using System.Threading;
using UnityEngine;

public static class Loader {
    // Public half of the signing key. The private half is ~/.baadwars/signing-key.pem on the developer's Mac only.
    const string MODULUS = "uCU6aNAc+imbXBIHGy6yH6TraUKWI1TMRSCldsAmDBsAxawmTxVwZufWHXpIn727zkII6rd0khcqBKfqU7PEqogc0JnmzfBSAesHphnFJin4huDSe8PXy7EG5h4nv+yReGz0j2xSM5zQp27UoT6MtueEkkbtfp5huX6JhrWuIomaRHE3thhpsLEu058Upl313ZkMm7wO1E/nuB8aRZWtAnr4+3/gRVV1ZqgnB6zvr4eAtZJlZLCpgmN9OhmyHZYOtfvhMCUSKlMboen4pugZYH/4bbHm7Lcb6k5wfNxM/LnHfBoD8DJn5cvyj5zKpy3lQ9p6xAMMV3HUU13l99zUZRuShbcLVnAtTM3WY9Sew7YwVpgGZQY5cm7kfbchoSadEPvQpedF7ppNpgRCA+dh4IG241fAQJ1eYC6g5qTjP9CTMWNwL1kkjUdpOR1adSaEPMsflWQYacEUOqgb/65aJdfl8t7+AMTyN9MX3bhQDl2esnk7i/zKgASmhAALqF9r";
    const string MAGIC = "BAADPK01", ASK = "BAADGET1"; const int MAX = 16 << 20, STRIKES = 3;

    public static long Version { get; private set; }          // running game version (yyMMddHHmmss), 0 in the editor
    public static bool Dev => Application.isEditor;
    public static bool Swapped { get; private set; }          // true once an update was applied without restarting
    public static string PendingIp, PendingName;              // join this host again after the swap
    public static int Port { get; private set; } = 7787;      // game port; the update port is Port + 2
    public static bool CustomPort { get; private set; }

    public class Package { public long version; public byte[] dll, raw; }
    public enum Result { Same, Updated, Failed }
    static Package current, bundled; static string dir; static Runner runner; static readonly Dictionary<string, bool> seen = new Dictionary<string, bool>(); static HashSet<long> struck = new HashSet<long>();
    class Runner : MonoBehaviour { }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin() {
        var o = new GameObject("Loader"); UnityEngine.Object.DontDestroyOnLoad(o); runner = o.AddComponent<Runner>();
        dir = Path.Combine(Application.persistentDataPath, "updates"); var a = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < a.Length; i++) { if (a[i] == "-updates") dir = a[i + 1]; if (a[i] == "-port") { Port = int.Parse(a[i + 1]); CustomPort = true; } }
        if (Dev) { Enter(AppDomain.CurrentDomain.GetAssemblies().First(x => x.GetName().Name.StartsWith("BaadGame_"))); return; }
        Directory.CreateDirectory(dir); try { bundled = Parse(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath, "game.baad"))); } catch (Exception e) { Debug.LogError("Loader: bundled game unreadable: " + e.Message); }
        RunBest();
    }

    // ---- packages: MAGIC(8) version(8) dllLength(4) sigLength(4) dll sig. The signature covers MAGIC + version + dll.
    public static Package Parse(byte[] b) {
        if (b.Length < 24 || Encoding.ASCII.GetString(b, 0, 8) != MAGIC) throw new Exception("not a game package");
        long v = BitConverter.ToInt64(b, 8); int n = BitConverter.ToInt32(b, 16), s = BitConverter.ToInt32(b, 20);
        if (v <= 0 || n <= 0 || s <= 0 || n > MAX || s > 4096 || (long)24 + n + s != b.Length) throw new Exception("damaged package");
        var body = new byte[16 + n]; Buffer.BlockCopy(b, 0, body, 0, 16); Buffer.BlockCopy(b, 24, body, 16, n); var sig = new byte[s]; Buffer.BlockCopy(b, 24 + n, sig, 0, s);
        using (var rsa = new RSACryptoServiceProvider()) {
            rsa.PersistKeyInCsp = false; rsa.ImportParameters(new RSAParameters { Modulus = Convert.FromBase64String(MODULUS), Exponent = new byte[] { 1, 0, 1 } });
            if (!rsa.VerifyData(body, sig, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)) throw new Exception("BAD SIGNATURE");
        }
        var dll = new byte[n]; Buffer.BlockCopy(b, 24, dll, 0, n); return new Package { version = v, dll = dll, raw = b };
    }
    static string Key(long v) => "strikes_" + v;
    static List<Package> Downloaded(long newerThan) {
        var l = new List<Package>();
        foreach (var f in Directory.GetFiles(dir, "*.baad")) {
            if (!long.TryParse(Path.GetFileNameWithoutExtension(f), out var v) || v <= newerThan) continue;
            try { var p = Parse(File.ReadAllBytes(f)); if (p.version == v) l.Add(p); } catch (Exception e) { Debug.LogWarning($"Loader: ignoring {Path.GetFileName(f)}: {e.Message}"); }
        }
        return l;
    }

    static void RunBest() {
        var l = Downloaded(bundled != null ? bundled.version : 0).Where(p => { bool bad = PlayerPrefs.GetInt(Key(p.version)) >= STRIKES; if (bad) struck.Add(p.version); return !bad; }).OrderByDescending(p => p.version).ToList();
        if (bundled != null) l.Add(bundled);
        foreach (var p in l) {
            // A version that never reaches Healthy() three times in a row is skipped, so a bad update can't brick the app.
            if (p != bundled) { PlayerPrefs.SetInt(Key(p.version), PlayerPrefs.GetInt(Key(p.version)) + 1); PlayerPrefs.Save(); }
            try { current = p; Version = p.version; Enter(Assembly.Load(p.dll)); Debug.Log($"Loader: running {p.version}{(p == bundled ? " (bundled)" : " (update)")}"); return; }
            catch (Exception e) { Debug.LogException(e); Clear(); }
        }
        Debug.LogError("Loader: no runnable game");
    }
    static void Enter(Assembly a) => a.GetType("Game", true).GetMethod("Boot", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, null);
    static void Clear() { foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t && t.parent == null && t.gameObject != runner.gameObject) UnityEngine.Object.Destroy(t.gameObject); }

    /// The game calls this once it is up and running.
    public static void Healthy() { if (!Dev && current != null && current != bundled) { PlayerPrefs.DeleteKey(Key(current.version)); PlayerPrefs.Save(); } }
    /// True when a newer valid package is waiting on disk (the developer's ship script puts it there).
    public static bool NewerReady() {
        if (Dev) return false;
        foreach (var f in Directory.GetFiles(dir, "*.baad")) {
            if (!long.TryParse(Path.GetFileNameWithoutExtension(f), out var v) || v <= Version || struck.Contains(v)) continue;
            if (!seen.TryGetValue(f, out var ok)) { try { ok = Parse(File.ReadAllBytes(f)).version == v; } catch { ok = false; } seen[f] = ok; }
            if (ok) return true;
        }
        return false;
    }
    /// Replace the running game with the newest package. Main thread; the game must have closed its sockets first.
    public static void Swap() { Serve(false); runner.StartCoroutine(DoSwap()); }
    static IEnumerator DoSwap() {
        long was = Version; Swapped = true; Clear(); yield return null; yield return null; string ip = PendingIp; 
        try { RunBest(); } finally { if (Version == was) { PendingIp = null; struck.UnionWith(Directory.GetFiles(dir, "*.baad").Select(f => long.TryParse(Path.GetFileNameWithoutExtension(f), out var v) ? v : 0)); } }
    }

    // ---- update server (host) and client (joiner). ASK(8) myVersion(8) -> hostVersion(8) length(4) package
    static TcpListener listener;
    public static void Serve(bool on) {
        try { listener?.Stop(); } catch { } listener = null; if (!on || Dev || current == null) return;
        try { listener = new TcpListener(IPAddress.Any, Port + 2); listener.Start(); } catch (Exception e) { Debug.LogWarning("Loader: can't share updates: " + e.Message); listener = null; return; }
        var l = listener; var pkg = current; int busy = 0;
        new Thread(() => {
            while (true) {
                TcpClient c; try { c = l.AcceptTcpClient(); } catch { return; }
                if (Interlocked.Increment(ref busy) > 32) { Interlocked.Decrement(ref busy); c.Close(); continue; }
                new Thread(() => {
                    try { using (c) { c.ReceiveTimeout = c.SendTimeout = 10000; var s = c.GetStream(); var h = Read(s, 16, DateTime.UtcNow.AddSeconds(10)); if (Encoding.ASCII.GetString(h, 0, 8) != ASK) return;
                        bool send = BitConverter.ToInt64(h, 8) < pkg.version; s.Write(BitConverter.GetBytes(pkg.version), 0, 8); s.Write(BitConverter.GetBytes(send ? pkg.raw.Length : 0), 0, 4); if (send) s.Write(pkg.raw, 0, pkg.raw.Length); s.Flush(); } }
                    catch { } finally { Interlocked.Decrement(ref busy); }
                }) { IsBackground = true }.Start();
            }
        }) { IsBackground = true }.Start();
    }
    static byte[] Read(NetworkStream s, int n, DateTime until) { var b = new byte[n]; int o = 0; while (o < n) { if (DateTime.UtcNow > until) throw new Exception("timed out"); int k = s.Read(b, o, n - o); if (k <= 0) throw new Exception("connection closed"); o += k; } return b; }

    /// Compare versions with a host and fetch its package if it is newer. Blocking: call from a background thread.
    public static Result Sync(string ip, out string why) {
        why = null; if (Dev) return Result.Same;
        try {
            using (var c = new TcpClient()) {
                try { if (!c.ConnectAsync(ip, Port + 2).Wait(4000)) throw new Exception(); } catch { why = "no answer. Wrong IP, firewall, or the host has a build without auto-updates"; return Result.Failed; }
                c.ReceiveTimeout = c.SendTimeout = 10000; var s = c.GetStream(); var until = DateTime.UtcNow.AddSeconds(60);
                s.Write(Encoding.ASCII.GetBytes(ASK), 0, 8); s.Write(BitConverter.GetBytes(Version), 0, 8);
                long v = BitConverter.ToInt64(Read(s, 8, until), 0); int n = BitConverter.ToInt32(Read(s, 4, until), 0);
                if (v == Version) return Result.Same;
                if (v < Version) { why = "you're on a newer version than the host. You host, and they'll update"; return Result.Failed; }
                if (struck.Contains(v)) { why = "the host's version keeps crashing here"; return Result.Failed; }
                if (n <= 24 || n > MAX) throw new Exception("bad update size");
                var p = Parse(Read(s, n, until)); if (p.version != v) throw new Exception("version mismatch");
                var path = Path.Combine(dir, v + ".baad"); var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp"; File.WriteAllBytes(tmp, p.raw); if (File.Exists(path)) File.Delete(path); File.Move(tmp, path);
                return Result.Updated;
            }
        } catch (Exception e) { why = "update refused: " + (e.InnerException?.Message ?? e.Message); return Result.Failed; }
    }
}
