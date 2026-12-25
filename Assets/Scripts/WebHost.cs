// Lets friends join from a browser, nothing to install. While you host, your game is also a tiny website on Port + 3:
// it hands out the browser version of this very build, and that connects straight back here (a WebSocket on the same address).
// The page has to come from the host: browsers don't let a page from the internet (https) talk to a computer on your network.
// The browser version is about 9 MB. It is fetched once per game version from our GitHub page, where release.sh puts it (web.sh makes it).
#if !UNITY_WEBGL
using System; using System.Collections.Generic; using System.IO; using System.Net; using System.Net.Http; using System.Net.Sockets; using System.Security.Cryptography; using System.Text; using System.Threading;
using UnityEngine;

public class WebHost {
    const string SITE = "https://shoopapa.github.io/baad-wars/v/"; const int BIGGEST = 32 << 20, HEAD = 8192, GUESTS = 32;
    static readonly string[] Files = { "page.html", "data.gz", "framework.js.gz", "loader.js.gz", "wasm.gz" };
    static WebHost now; static volatile string say = "";
    /// For the lobby: the address friends open, or why there isn't one. Link: Line is an address.
    public static bool Link => now != null && now.ready; public static string Line => now == null ? "" : now.ready ? Address : say;
    public static string Address => "http://" + Net.LocalIP + ":" + (Loader.Port + 3);

    TcpListener listener; volatile bool stop, ready; int busy; string dir, site, version;

    /// Main thread. Does nothing in the editor and in tests, unless they say where to get the files: -weburl http://.../ or -weburl none (only what's in -webdir).
    public static void Start() {
        Stop(); if (Loader.Dev) return; var a = Environment.GetCommandLineArgs(); string site = Loader.CustomPort ? null : SITE, root = Path.Combine(Application.persistentDataPath, "web");
        for (int i = 0; i + 1 < a.Length; i++) { if (a[i] == "-weburl") site = a[i + 1]; if (a[i] == "-webdir") root = a[i + 1]; } if (site == null) return;
        var h = now = new WebHost { site = site, version = Loader.Version.ToString(), dir = Path.Combine(root, Loader.Version.ToString()) }; say = "Getting the browser version...";
        new Thread(() => h.Run(root)) { IsBackground = true }.Start();
    }
    public static void Stop() { var h = now; now = null; if (h == null) return; h.stop = true; try { h.listener?.Stop(); } catch { } }

    void Run(string root) {
        try { Fetch(root); } catch (Exception e) { e = e.InnerException ?? e; Debug.Log("Web: no browser version, " + e.Message); if (now == this) say = "Browsers can't join this version"; return; }
        try { listener = new TcpListener(IPAddress.Any, Loader.Port + 3); listener.Start(); } catch (Exception e) { Debug.LogWarning("Web: can't open the door: " + e.Message); if (now == this) say = "Browsers can't join: port in use"; return; }
        if (stop) { try { listener.Stop(); } catch { } return; }
        ready = true; Debug.Log("Web: browsers can join on port " + (Loader.Port + 3));
        while (!stop) {
            TcpClient c; try { c = listener.AcceptTcpClient(); } catch { return; }
            if (Interlocked.Increment(ref busy) > GUESTS) { Interlocked.Decrement(ref busy); c.Close(); continue; }
            new Thread(() => { bool kept = false; try { kept = Answer(c); } catch { } finally { Interlocked.Decrement(ref busy); if (!kept) c.Close(); } }) { IsBackground = true }.Start();
        }
    }
    void Fetch(string root) {
        Directory.CreateDirectory(dir);
        foreach (var f in Files) {
            var path = Path.Combine(dir, f); if (File.Exists(path)) continue; if (site == "none") throw new Exception("not here: " + f); if (stop) return; byte[] b;
            using (var h = new HttpClient { Timeout = TimeSpan.FromSeconds(120), MaxResponseContentBufferSize = BIGGEST }) { h.DefaultRequestHeaders.UserAgent.ParseAdd("BaadWars"); b = h.GetByteArrayAsync(site + version + "/" + f).GetAwaiter().GetResult(); }
            var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp"; File.WriteAllBytes(tmp, b); if (File.Exists(path)) File.Delete(path); File.Move(tmp, path);
        }
        foreach (var d in Directory.GetDirectories(root)) if (long.TryParse(Path.GetFileName(d), out var v) && v < Loader.Version) try { Directory.Delete(d, true); } catch { } // older ones are never needed again
    }

    // ---------- one visitor ----------
    /// True when it became a player, who keeps the connection.
    bool Answer(TcpClient c) {
        c.ReceiveTimeout = c.SendTimeout = 10000; c.NoDelay = true; var s = c.GetStream(); var r = new BufferedStream(s, 8192); var until = DateTime.UtcNow.AddSeconds(10);
        var text = new StringBuilder(); while (true) { int x = r.ReadByte(); if (x < 0 || text.Length > HEAD || DateTime.UtcNow > until) return false; text.Append((char)x); if (x == '\n' && text.Length > 3 && text[text.Length - 3] == '\n') break; }
        var lines = text.ToString().Split(new[] { "\r\n" }, StringSplitOptions.None); var ask = lines[0].Split(' '); if (ask.Length != 3) return false;
        var head = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); for (int i = 1; i < lines.Length; i++) { int k = lines[i].IndexOf(':'); if (k > 0) head[lines[i].Substring(0, k).Trim()] = lines[i].Substring(k + 1).Trim(); }
        string H(string n) => head.TryGetValue(n, out var v) ? v : ""; string host = H("Host"), path = ask[1].Split('?')[0];
        // Only by plain address. A website somewhere else could point its own name at this computer, and would then count as this page.
        string bare = host.Split(':')[0]; if (bare != "localhost" && !IPAddress.TryParse(bare, out _)) { Reply(s, "403 Forbidden", "text/plain", Encoding.ASCII.GetBytes("Use the host's IP address")); return false; }
        if (ask[0] != "GET") { Reply(s, "405 Method Not Allowed", "text/plain", new byte[0]); return false; }
        if (path == "/ws") {
            string key = H("Sec-WebSocket-Key"); if (key == "" || H("Upgrade").ToLowerInvariant() != "websocket" || H("Origin") != "http://" + host) { Reply(s, "403 Forbidden", "text/plain", new byte[0]); return false; } // Origin: other websites stay out
            string yes; using (var sha = SHA1.Create()) yes = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
            var b = Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + yes + "\r\n\r\n"); s.Write(b, 0, b.Length);
            c.ReceiveTimeout = c.SendTimeout = 0; if (stop) return false; Net.Knock(c, new WebStream(s, r)); return true;
        }
        if (path == "/") { Reply(s, "200 OK", "text/html; charset=utf-8", Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(dir, "page.html")).Replace("hosted: false", "hosted: true"))); return false; }
        string pre = "/v/" + version + "/", f = path.StartsWith(pre) ? path.Substring(pre.Length) : ""; if (Array.IndexOf(Files, f) < 1) { Reply(s, "404 Not Found", "text/plain", Encoding.ASCII.GetBytes("Nothing here but sheep")); return false; }
        c.SendTimeout = 60000; Reply(s, "200 OK", "application/octet-stream", File.ReadAllBytes(Path.Combine(dir, f)), true); return false;
    }
    static void Reply(Stream s, string code, string type, byte[] body, bool keep = false) {
        var h = Encoding.ASCII.GetBytes($"HTTP/1.1 {code}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\nCache-Control: {(keep ? "max-age=31536000, immutable" : "no-store")}\r\nX-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY\r\nConnection: close\r\n\r\n"); s.Write(h, 0, h.Length); s.Write(body, 0, body.Length); s.Flush();
    }
}

/// A WebSocket that reads and writes like an ordinary connection, so the rest of Net.cs doesn't know the difference. Every Write is one message.
public class WebStream : Stream {
    readonly Stream to, from; readonly object door = new object(); readonly byte[] mask = new byte[4]; long left; int at;
    public WebStream(Stream to, Stream from) { this.to = to; this.from = from; }
    void Put(int op, byte[] b, int o, int n) {
        int h = n < 126 ? 2 : n < 65536 ? 4 : 10; var f = new byte[h + n]; f[0] = (byte)(128 | op); f[1] = (byte)(h == 2 ? n : h == 4 ? 126 : 127); for (int i = h - 1, v = n; i > 1; i--, v >>= 8) f[i] = (byte)v;
        Buffer.BlockCopy(b, o, f, h, n); lock (door) to.Write(f, 0, f.Length);
    }
    public override void Write(byte[] b, int o, int n) => Put(2, b, o, n);
    int One() { int x = from.ReadByte(); if (x < 0) throw new EndOfStreamException(); return x; }
    public override int Read(byte[] b, int o, int n) {
        while (left == 0) {
            int a = One(), l = One(), op = a & 15; if ((a & 112) != 0 || (l & 128) == 0) throw new IOException("not a WebSocket"); left = l & 127;
            if (left > 125) { int more = left == 126 ? 2 : 8; left = 0; while (more-- > 0) left = left << 8 | (uint)One(); if (left < 0 || left > 1 << 20) throw new IOException("too much"); }
            for (int i = 0; i < 4; i++) mask[i] = (byte)One(); at = 0; if (op == 0 || op == 2) continue;
            if (op < 9 || left > 125) return 0; var p = new byte[left]; for (int i = 0; i < p.Length; i++) p[i] = (byte)(One() ^ mask[i & 3]); left = 0; if (op == 9) Put(10, p, 0, p.Length); // goodbye or text: that's the end. Ping: pong
        }
        int k = from.Read(b, o, (int)Math.Min(n, left)); for (int i = 0; i < k; i++) b[o + i] ^= mask[at++ & 3]; left -= k; return k;
    }
    public override void Flush() { } public override bool CanRead => true; public override bool CanWrite => true; public override bool CanSeek => false;
    public override long Length => throw new NotSupportedException(); public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override long Seek(long o, SeekOrigin w) => throw new NotSupportedException(); public override void SetLength(long v) => throw new NotSupportedException();
}
#endif
