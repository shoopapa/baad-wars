// Tiny LAN netcode. The host is server + player. TCP (no-delay) for everything that must arrive, gathered and sent once a frame.
// UDP on the same port number for where everybody is (see Sync.cs), and UDP broadcast for finding hosts. If UDP doesn't get through, positions go over TCP too.
// Friends in a browser come in through WebHost.cs: a WebSocket carrying the same messages, positions included.
using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.IO; using System.Net; using System.Net.Sockets; using System.Text; using System.Threading;
using UnityEngine;

public class Pk {
    readonly byte[] b; int o;
    public Pk(byte[] raw) { b = raw; }
    public int I() { uint v = 0; int sh = 0; byte x; do { x = b[o++]; v |= (uint)(x & 127) << sh; sh += 7; } while (x > 127); return (int)(v >> 1) ^ -(int)(v & 1); }
    public float F() { float f = BitConverter.ToSingle(b, o); o += 4; return f; } public bool B() => b[o++] != 0; public string S() { int n = I(); var s = Encoding.UTF8.GetString(b, o, n); o += n; return s; }
    public Vector3 V() => new Vector3(F(), F(), F()); public Vector3Int C() => new Vector3Int(I(), I(), I());

    static byte[] w = new byte[1024]; static int n; // whole numbers take only as many bytes as they need, and most need one
    static void Room(int k) { if (n + k > w.Length) Array.Resize(ref w, Mathf.NextPowerOfTwo(n + k)); }
    static void Put(int i) { Room(5); uint v = (uint)(i << 1) ^ (uint)(i >> 31); while (v > 127) { w[n++] = (byte)(v | 128); v >>= 7; } w[n++] = (byte)v; }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)] struct Bits { [System.Runtime.InteropServices.FieldOffset(0)] public float f; [System.Runtime.InteropServices.FieldOffset(0)] public int i; }
    static void Put(float f) { Room(4); int i = new Bits { f = f }.i; w[n++] = (byte)i; w[n++] = (byte)(i >> 8); w[n++] = (byte)(i >> 16); w[n++] = (byte)(i >> 24); }
    public static byte[] Enc(object[] a) {
        n = 0;
        foreach (var o in a) switch (o) {
            case int i: Put(i); break; case float f: Put(f); break; case bool b: Room(1); w[n++] = (byte)(b ? 1 : 0); break; case string s: { var t = Encoding.UTF8.GetBytes(s); Put(t.Length); Room(t.Length); t.CopyTo(w, n); n += t.Length; break; }
            case Vector3 v: Put(v.x); Put(v.y); Put(v.z); break; case Vector3Int c: Put(c.x); Put(c.y); Put(c.z); break;
            case Enum e: Put(Convert.ToInt32(e)); break; default: throw new Exception("Net: can't send " + o);
        }
        var r = new byte[n]; Array.Copy(w, r, n); return r;
    }
}

public static class Net {
    const int MAXLEN = 65536; static int PORT => Loader.Port; static int DISC => Loader.Port + 1; // Loader shares updates on Port + 2
    public static bool isHost; public static string status = ""; public static string myName = "Sheep";
    public static readonly ConcurrentDictionary<string, string> foundRaw = new ConcurrentDictionary<string, string>();
    public static readonly Dictionary<string, string> found = new Dictionary<string, string>(); public static readonly HashSet<string> busy = new HashSet<string>(); // busy: the found ones that are in a match

    class Conn {
        public int id = -1; public float killAt; public TcpClient c; public readonly BlockingCollection<byte[]> outq = new BlockingCollection<byte[]>(); public volatile bool dead; int waiting;
        public uint key; public EndPoint ep; public readonly IPAddress ip; public float heard = -9, fastUntil = -9; public readonly PeerClock clock = new PeerClock(); public string inLine, report = ""; // inLine: the name of someone waiting for the lobby. UDP side: key proves it's them, ep is where they are
        readonly MemoryStream now = new MemoryStream(); public readonly bool web;
#if UNITY_WEBGL // the page's one connection. No threads here: the browser collects what comes in, Pump picks it up
        public bool Backlog => Web.Backlog;
        public void Pump() {
            byte[] b; while (!dead && (b = Web.Next()) != null) for (int o = 0; o < b.Length;) { int n = 0, sh = 0, x; do { x = b[o++]; n |= (x & 127) << sh; sh += 7; } while (x > 127); var m = (Msg)b[o++]; var p = new byte[n]; Array.Copy(b, o, p, 0, n); o += n; inq.Enqueue((this, m, p)); }
            if (!Web.Ready) Kill();
        }
        public void Flush() { if (dead || now.Length == 0) return; Web.Send(now.ToArray()); now.SetLength(0); }
        public void Kill() { if (dead) return; dead = true; Web.Close(); gone.Enqueue(this); }
#else
        public bool Backlog => waiting > 0;
        public Conn(TcpClient t, Stream s = null) {
            c = t; web = s != null; c.NoDelay = true; c.SendBufferSize = 32768; ip = ((IPEndPoint)c.Client.RemoteEndPoint).Address; s = s ?? c.GetStream(); var r = new BufferedStream(s, 8192);
            new Thread(() => { try { foreach (var b in outq.GetConsumingEnumerable()) { s.Write(b, 0, b.Length); Interlocked.Add(ref waiting, -b.Length); } } catch { } Kill(); }) { IsBackground = true }.Start();
            new Thread(() => {
                try {
                    while (true) { int n = 0, sh = 0, x; do { x = r.ReadByte(); if (x < 0) throw new IOException(); n |= (x & 127) << sh; sh += 7; } while (x > 127 && sh < 28); int m = r.ReadByte(); if (n > MAXLEN || m < 0) break; var b = new byte[n]; Full(r, b, n); inq.Enqueue((this, (Msg)m, b)); }
                } catch { } Kill();
            }) { IsBackground = true }.Start();
        }
        static void Full(Stream s, byte[] b, int n) { int o = 0; while (o < n) { int k = s.Read(b, o, n - o); if (k <= 0) throw new IOException(); o += k; } }
        public void Flush() { if (dead || now.Length == 0) return; var b = now.ToArray(); now.SetLength(0); bytes += b.Length; packets++; Interlocked.Add(ref waiting, b.Length); try { outq.Add(b); } catch { } }
        public void Kill() { if (dead) return; dead = true; try { outq.CompleteAdding(); c.Close(); } catch { } gone.Enqueue(this); }
#endif
        public void Send(byte[] b) { if (!dead) now.Write(b, 0, b.Length); }
    }
    static readonly ConcurrentQueue<(Conn, Msg, byte[])> inq = new ConcurrentQueue<(Conn, Msg, byte[])>();
    static readonly ConcurrentQueue<Conn> gone = new ConcurrentQueue<Conn>();
    static readonly Queue<(int, Msg, byte[])> local = new Queue<(int, Msg, byte[])>();
    static readonly List<Conn> conns = new List<Conn>(); static Conn server; static TcpListener listener; static UdpClient beacon, ear; static float nextBeacon; static int nextId;
    static readonly ConcurrentQueue<(TcpClient, Stream)> knocks = new ConcurrentQueue<(TcpClient, Stream)>(); static bool opening;
    /// Someone's browser is at the door. Called from WebHost's threads.
    public static void Knock(TcpClient c, Stream s) => knocks.Enqueue((c, s));
    static volatile TcpClient pending; static volatile string pendingErr, pendingUpdate; static volatile int joinSeq;

    static byte[] Frame(Msg m, byte[] p) => Frame(m, p, p.Length);
    static byte[] Frame(Msg m, byte[] p, int n) { int h = n < 128 ? 1 : n < 16384 ? 2 : 3, o = 0; var b = new byte[n + h + 1]; for (int v = n; o < h; v >>= 7) { b[o] = (byte)(v & 127 | (o + 1 < h ? 128 : 0)); o++; } b[o++] = (byte)m; Array.Copy(p, 0, b, o, n); return b; }
    /// Everything said this frame leaves in one go. Many tiny packets are what Wi-Fi is worst at.
    public static void Flush() { server?.Flush(); foreach (var c in conns) c.Flush(); }
    public static void ToServer(Msg m, params object[] a) { if (isHost) local.Enqueue((G.myId, m, Pk.Enc(a))); else server?.Send(Frame(m, Pk.Enc(a))); }
    public static void ServerFrom(int id, Msg m, params object[] a) { if (isHost) local.Enqueue((id, m, Pk.Enc(a))); }
    public static void ToAll(Msg m, params object[] a) { if (!isHost) return; var p = Pk.Enc(a); var f = Frame(m, p); foreach (var c in conns) if (c.id >= 0) c.Send(f); Game.I.Client(m, new Pk(p)); }
    public static void ToOne(int id, Msg m, params object[] a) { if (id == G.myId) { Game.I.Client(m, new Pk(Pk.Enc(a))); return; } foreach (var c in conns) if (c.id == id) c.Send(Frame(m, Pk.Enc(a))); }

    public static void Host(string n, Mode mode = Mode.Battle) {
        Leave(); myName = n;
#if UNITY_WEBGL // just you and the bots
        isHost = true; nextId = 1; status = ""; G.myId = 0; Sync.Reset(); Game.I.ServerBegin(n, mode);
#else
        try { listener = new TcpListener(IPAddress.Any, PORT); listener.Start(); } catch (Exception e) { listener = null; status = "Can't host: " + e.Message; return; }
        try { beacon = Loader.CustomPort ? null : new UdpClient { EnableBroadcast = true }; } catch { beacon = null; }
        isHost = true; nextId = 1; status = ""; G.myId = 0; Loader.Serve(true); Sync.Reset(); try { udp = Udp(); udp.Bind(new IPEndPoint(IPAddress.Any, PORT)); } catch (Exception e) { udp = null; Debug.LogWarning("Net: no UDP, " + e.Message); } WebHost.Start(); Game.I.ServerBegin(n, mode);
#endif
    }
    public static void Join(string ip, string n) {
#if UNITY_WEBGL // a page can only call the computer it came from. Anyone else: go to their page, it lets you in from there
        Leave(); myName = n; if (Web.Hosted) { status = "Connecting to the host..."; opening = true; Web.Open(); return; }
        var to = Web.Address(ip); if (to == null) { status = "That's not an IP address. It looks like 192.168.1.23"; return; } status = "Going to " + to + "..."; Web.Go(to, n);
#else
        Leave(); myName = n; status = "Connecting to " + ip + "..."; int seq = joinSeq; ip = ip.Trim();
        new Thread(() => { // first match the host's version (downloads and verifies its signed update if newer), then connect
            try {
                var r = Loader.Sync(ip, out var why); if (seq != joinSeq) return;
                if (r == Loader.Result.Failed) { pendingErr = why; return; }
                if (r == Loader.Result.Updated) { pendingUpdate = ip; return; }
                var t = new TcpClient(); if (!t.ConnectAsync(ip, PORT).Wait(4000)) throw new Exception("no answer"); if (seq == joinSeq) pending = t; else t.Close();
            } catch (Exception e) { if (seq == joinSeq) pendingErr = e.InnerException?.Message ?? e.Message; }
        }) { IsBackground = true }.Start();
#endif
    }
    /// Leave and release every socket, ready for the Loader to swap in a new version.
    public static void Shutdown() { Leave(); try { ear?.Close(); } catch { } ear = null; }
    public static void Leave() {
        joinSeq++; Loader.Serve(false); opening = false;
#if UNITY_WEBGL
        Web.Close();
#else
        WebHost.Stop(); while (knocks.TryDequeue(out var k)) k.Item1.Close();
#endif
        foreach (var c in conns) c.Kill(); conns.Clear(); server?.Kill(); server = null; try { listener?.Stop(); beacon?.Close(); } catch { } listener = null; beacon = null; try { udp?.Close(); } catch { } udp = null; key = 0; heard = -9;
        while (inq.TryDequeue(out _)) { } while (gone.TryDequeue(out _)) { } local.Clear(); pending = null; pendingErr = null; pendingUpdate = null; isHost = false; if (Game.I) Game.I.ToMenu();
    }
    /// Tells them first, so they see why, then hangs up a second later in case they didn't go by themselves.
    public static void Kick(int id) { foreach (var c in conns) if (c.id == id) Dismiss(c, "The host kicked you out"); }
    static void Dismiss(Conn c, string why) { c.Send(Frame(Msg.Kicked, Pk.Enc(new object[] { why }))); c.Flush(); c.killAt = Time.unscaledTime + 1; }
    /// Too late for the lobby: they stay connected, hear nothing of the match, and Poll lets them in when the host is back. Nobody has to try again.
    public const string WAITING = "They're in the middle of a match"; public static bool Waiting => server != null && G.phase == Phase.Menu && status == WAITING;
    static void Admit(Conn c, string name) {
        if (G.Royale && Friends >= G.MAX_TEAMS - 1) { Dismiss(c, "That barn is full"); return; }
        c.id = nextId++; c.key = BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0) | 1; if (udp != null && !c.web) c.Send(Frame(Msg.Link, Pk.Enc(new object[] { (int)c.key }))); if (c.inLine != null) ToOne(c.id, Msg.Notice, "You're in!"); c.inLine = null; Sync.Everyone = 5; Game.I.ServerJoin(c.id, name);
    }
    public static string LocalIP { get {
        if (ipCache != null) return ipCache;
        try { using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0); s.Connect("192.168.255.254", 9); ipCache = ((IPEndPoint)s.LocalEndPoint).Address.ToString(); } catch { ipCache = "127.0.0.1"; }
        return ipCache; } }
    static string ipCache;
    public static bool Joining => server != null || opening || status.StartsWith("Connecting to");

    public static void Poll() {
        if (pendingUpdate != null) { Loader.PendingIp = pendingUpdate; Loader.PendingName = myName; Shutdown(); status = "Updating..."; Loader.Swap(); return; }
        if (pendingErr != null) { status = "Couldn't join: " + pendingErr; Debug.Log("Net: " + status); pendingErr = null; }
#if UNITY_WEBGL
        if (opening && !Web.Opening) { opening = false; if (Web.Ready) { server = new Conn(); Sync.Reset(); status = "Connected"; ToServer(Msg.Hello, myName, Loader.Version.ToString()); } else status = "The host isn't answering. Are they still hosting?"; }
        server?.Pump();
#else
        if (pending != null) { server = new Conn(pending); pending = null; Sync.Reset(); status = "Connected"; ToServer(Msg.Hello, myName, Loader.Version.ToString()); }
        if (isHost) {
            while (listener != null && listener.Pending()) conns.Add(new Conn(listener.AcceptTcpClient())); while (knocks.TryDequeue(out var k)) conns.Add(new Conn(k.Item1, k.Item2));
            if (Time.unscaledTime > nextBeacon && beacon != null) { nextBeacon = Time.unscaledTime + 1; var b = Encoding.UTF8.GetBytes(Beacon); foreach (var t in new[] { IPAddress.Broadcast, IPAddress.Loopback }) try { beacon.Send(b, b.Length, new IPEndPoint(t, DISC)); } catch { } }
        } else if (server == null) Listen();
#endif
        foreach (var c in conns) if (c.killAt > 0 && Time.unscaledTime > c.killAt) c.Kill();
        bool lost = false; while (gone.TryDequeue(out var g)) { if (g == server) { lost = true; continue; } if (conns.Remove(g) && g.id >= 0) Game.I.ServerLeft(g.id); }
        if (isHost && G.phase == Phase.Lobby) foreach (var c in conns) if (c.inLine != null && !c.dead && c.killAt == 0) Admit(c, c.inLine); // first come, first in
        PollFast(); int n = 0;
        while (n++ < 2000 && inq.TryDequeue(out var q)) try {
            if (!isHost) { if (q.Item1 != server) continue; if (q.Item2 == Msg.State) Sync.FromHost(q.Item3, 0, q.Item3.Length); else if (q.Item2 == Msg.Link) Link(new Pk(q.Item3)); else Game.I.Client(q.Item2, new Pk(q.Item3)); }
            else if (q.Item1.id < 0) { if (q.Item2 == Msg.Hello && q.Item1.killAt == 0) {
                var pk = new Pk(q.Item3); string nm = null, ver = null; try { nm = pk.S(); ver = pk.S(); } catch { }
                if (ver != Loader.Version.ToString()) { if (q.Item1.web) Dismiss(q.Item1, "The host has another version. Reload this page"); else q.Item1.Kill(); } // different build: they need to update first
                else if (G.phase != Phase.Lobby) { Debug.Log("Net: someone is waiting for the lobby"); q.Item1.inLine = nm; q.Item1.Send(Frame(Msg.Notice, Pk.Enc(new object[] { WAITING }))); }
                else Admit(q.Item1, nm);
            } }
            else if (q.Item2 == Msg.State) Sync.FromFriend(q.Item1.id, q.Item1.clock, q.Item3, 0, q.Item3.Length);
            else Game.I.Server(q.Item1.id, q.Item2, new Pk(q.Item3));
        } catch (Exception e) { Debug.LogException(e); }
        for (int k = local.Count; k > 0 && local.Count > 0; k--) { var l = local.Dequeue(); try { Game.I.Server(l.Item1, l.Item2, new Pk(l.Item3)); } catch (Exception e) { Debug.LogException(e); } }
        if (lost && server != null) { Leave(); status = "Host went home"; } // last, so if they said why, that's what you see
    }

    // ---------- the quick lane: key(4) kind(1) then the packet. Both sides keep saying hello, and use it only while the other one answers ----------
    const byte HI = 0, YO = 1, STATE = 2; static Socket udp; static uint key; static readonly byte[] rx = new byte[9000], tx = new byte[9000]; static float heard = -9, nextHi, nextReport; static int hiSeq, got, ping, worst, asked, frames, fps, slowest; static float hiAt, fpsAt; static long bytes, packets;
    public static int Friends { get { int n = 0; foreach (var c in conns) if (c.id >= 0) n++; return n; } }
    static Socket Udp() { var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, ReceiveBufferSize = 1 << 18, SendBufferSize = 1 << 17 }; try { s.IOControl(-1744830452, new byte[4], null); } catch { } return s; } // Windows: a friend who vanished must not break the socket
    static void Link(Pk k) { key = (uint)k.I(); try { udp = Udp(); udp.Connect(new IPEndPoint(server.ip, PORT)); } catch (Exception e) { udp = null; Debug.LogWarning("Net: no UDP, " + e.Message); } nextHi = 0; heard = -9; hiSeq = got = ping = worst = asked = 0; }
    static void Raw(uint k, byte kind, int n, EndPoint to) { tx[0] = (byte)k; tx[1] = (byte)(k >> 8); tx[2] = (byte)(k >> 16); tx[3] = (byte)(k >> 24); tx[4] = kind; bytes += n + 5; packets++; try { if (to == null) udp.Send(tx, 0, n + 5, SocketFlags.None); else udp.SendTo(tx, 0, n + 5, SocketFlags.None, to); } catch { } }
    /// Positions: to the host, or to all friends. Skipped for someone who is still busy with older news.
    public static void Fast(byte[] b, int n) {
        float now = Time.unscaledTime;
        if (!isHost) { if (server == null) return; if (udp != null && now - heard < 2) { Array.Copy(b, 0, tx, 5, n); Raw(key, STATE, n, null); } else if (!server.Backlog) server.Send(Frame(Msg.State, b, n)); return; }
        foreach (var c in conns) if (c.id >= 0 && !c.dead) { if (udp != null && c.ep != null && now < c.fastUntil) { Array.Copy(b, 0, tx, 5, n); Raw(c.key, STATE, n, c.ep); } else if (!c.Backlog) c.Send(Frame(Msg.State, b, n)); }
    }
    static void PollFast() {
        if (udp == null) return; float now = Time.unscaledTime; frames++; slowest = Mathf.Max(slowest, (int)(Time.unscaledDeltaTime * 1000)); if (now > fpsAt + 2) { fps = (int)(frames / (now - fpsAt)); frames = 0; fpsAt = now; }
        for (int i = 0; i < 1000; i++) {
            int n; EndPoint from = Any; try { if (udp.Available <= 0) break; n = isHost ? udp.ReceiveFrom(rx, 0, rx.Length, SocketFlags.None, ref from) : udp.Receive(rx, 0, rx.Length, SocketFlags.None); } catch (SocketException) { continue; } catch { break; }
            if (n < 5) continue; uint k = BitConverter.ToUInt32(rx, 0); byte kind = rx[4];
            try {
                if (!isHost) { if (k != key || server == null) continue; heard = now; if (kind == STATE) Sync.FromHost(rx, 5, n); else if (kind == YO && n >= 6 && rx[5] == (byte)hiSeq) { got++; ping = (int)((Time.realtimeSinceStartup - hiAt) * 1000); worst = Mathf.Max(worst, ping); } continue; }
                Conn c = null; foreach (var x in conns) if (x.id >= 0 && x.key == k) c = x; if (c == null || !((IPEndPoint)from).Address.Equals(c.ip)) continue; c.ep = from; c.heard = now;
                if (kind == STATE) Sync.FromFriend(c.id, c.clock, rx, 5, n);
                else if (kind == HI && n >= 11) { c.fastUntil = rx[6] != 0 ? now + 2 : -9; c.report = $"ping {rx[7] | rx[8] << 8} ms, worst {rx[9] | rx[10] << 8}" + (n >= 14 ? $", {rx[11]} fps, slowest frame {rx[12] * 10} ms, {(rx[13] != 0 ? "fast" : "slow")} models" : ""); tx[5] = rx[5]; Raw(k, YO, 1, from); }
            } catch (Exception e) { Debug.LogException(e); }
        }
        if (!isHost && server != null && now > nextHi) { nextHi = now + .5f; hiSeq++; asked++; hiAt = Time.realtimeSinceStartup; tx[5] = (byte)hiSeq; tx[6] = (byte)(now - heard < 2 ? 1 : 0); tx[7] = (byte)ping; tx[8] = (byte)(ping >> 8); tx[9] = (byte)worst; tx[10] = (byte)(worst >> 8); tx[11] = (byte)Mathf.Min(fps, 255); tx[12] = (byte)Mathf.Min(slowest / 10, 255); tx[13] = (byte)(G.Paint ? 1 : 0); Raw(key, HI, 9, null); }
        if (now > nextReport) { // for finding out whose Wi-Fi is the bad one, or whose computer
            if (nextReport > 0 && G.phase == Phase.Playing) { string who = isHost ? string.Join("; ", conns.FindAll(c => c.id >= 0).ConvertAll(c => $"{(G.players.TryGetValue(c.id, out var p) ? p.name : "?")} {(c.web ? "in a browser" : now < c.fastUntil ? c.report : "no UDP")}")) : $"ping {ping} ms, worst {worst}, {asked - got} of {asked} lost"; if (who != "") Debug.Log($"Net: {bytes / 15 / 1000f:0.0} KB/s and {packets / 15} packets/s out. {who}"); }
            nextReport = now + 15; bytes = packets = 0; worst = slowest = 0; got = asked = 0;
        }
    }
    static readonly EndPoint Any = new IPEndPoint(IPAddress.Any, 0);

    /// What the host shouts every second. Older games show everything after the second | as the name, so the note has to read well there, and be short.
    const string BUSY = " (busy)"; public static string Beacon => "BAAD2|" + Loader.Version + "|" + myName + "'s barn" + (G.phase == Phase.Lobby ? "" : BUSY);
    public static void Heard(string ip, string s) {
        var f = s.Split(new[] { '|' }, 3); if (f.Length != 3 || f[0] != "BAAD2" || !long.TryParse(f[1], out var v)) return; string n = f[2];
        if (n.EndsWith(BUSY)) { found[ip] = n.Substring(0, n.Length - BUSY.Length); busy.Add(ip); return; } busy.Remove(ip);
        found[ip] = n + (v > Loader.Version ? "  (new version!)" : v < Loader.Version ? "  (old version)" : "");
    }
    static void Listen() {
        if (Loader.CustomPort) return; if (ear == null) try { ear = new UdpClient(); ear.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); ear.Client.Bind(new IPEndPoint(IPAddress.Any, DISC)); } catch { ear = null; return; }
        try { while (ear.Available > 0) { IPEndPoint ep = null; var s = Encoding.UTF8.GetString(ear.Receive(ref ep)); Heard(ep.Address.ToString(), s); } } catch { }
    }
}
