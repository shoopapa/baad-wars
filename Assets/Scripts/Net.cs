// Tiny LAN netcode: TCP (no-delay) for the game, UDP broadcast for finding hosts. The host is server + player.
using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.IO; using System.Net; using System.Net.Sockets; using System.Text; using System.Threading;
using UnityEngine;

public class Pk {
    readonly BinaryReader r; public readonly byte[] raw;
    public Pk(byte[] b) { raw = b; r = new BinaryReader(new MemoryStream(b)); }
    public int I() => r.ReadInt32(); public float F() => r.ReadSingle(); public bool B() => r.ReadBoolean(); public string S() => r.ReadString();
    public Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); public Vector3Int C() => new Vector3Int(r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
    public static byte[] Enc(object[] a) {
        var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        foreach (var o in a) switch (o) {
            case int i: w.Write(i); break; case float f: w.Write(f); break; case bool b: w.Write(b); break; case string s: w.Write(s); break;
            case Vector3 v: w.Write(v.x); w.Write(v.y); w.Write(v.z); break; case Vector3Int c: w.Write(c.x); w.Write(c.y); w.Write(c.z); break;
            case Enum e: w.Write(Convert.ToInt32(e)); break; default: throw new Exception("Net: can't send " + o);
        }
        return ms.ToArray();
    }
}

public static class Net {
    const int MAXLEN = 65536; static int PORT => Loader.Port; static int DISC => Loader.Port + 1; // Loader shares updates on Port + 2
    public static bool isHost; public static string status = ""; public static string myName = "Sheep";
    public static readonly ConcurrentDictionary<string, string> foundRaw = new ConcurrentDictionary<string, string>();
    public static readonly Dictionary<string, string> found = new Dictionary<string, string>();

    class Conn {
        public int id = -1; public float killAt; public TcpClient c; public readonly BlockingCollection<byte[]> outq = new BlockingCollection<byte[]>(); public volatile bool dead;
        public Conn(TcpClient t) {
            c = t; c.NoDelay = true; var s = c.GetStream();
            new Thread(() => { try { foreach (var b in outq.GetConsumingEnumerable()) s.Write(b, 0, b.Length); } catch { } Kill(); }) { IsBackground = true }.Start();
            new Thread(() => {
                try {
                    var h = new byte[5];
                    while (true) { Full(s, h, 5); int n = BitConverter.ToInt32(h, 0); if (n < 0 || n > MAXLEN) break; var b = new byte[n]; Full(s, b, n); inq.Enqueue((this, (Msg)h[4], b)); }
                } catch { } Kill();
            }) { IsBackground = true }.Start();
        }
        static void Full(NetworkStream s, byte[] b, int n) { int o = 0; while (o < n) { int k = s.Read(b, o, n - o); if (k <= 0) throw new IOException(); o += k; } }
        public void Send(byte[] b) { if (!dead) try { outq.Add(b); } catch { } }
        public void Kill() { if (dead) return; dead = true; try { outq.CompleteAdding(); c.Close(); } catch { } gone.Enqueue(this); }
    }
    static readonly ConcurrentQueue<(Conn, Msg, byte[])> inq = new ConcurrentQueue<(Conn, Msg, byte[])>();
    static readonly ConcurrentQueue<Conn> gone = new ConcurrentQueue<Conn>();
    static readonly Queue<(int, Msg, byte[])> local = new Queue<(int, Msg, byte[])>();
    static readonly List<Conn> conns = new List<Conn>(); static Conn server; static TcpListener listener; static UdpClient beacon, ear; static float nextBeacon; static int nextId;
    static volatile TcpClient pending; static volatile string pendingErr, pendingUpdate; static volatile int joinSeq;

    static byte[] Frame(Msg m, byte[] p) { var b = new byte[p.Length + 5]; BitConverter.GetBytes(p.Length).CopyTo(b, 0); b[4] = (byte)m; p.CopyTo(b, 5); return b; }
    public static void ToServer(Msg m, params object[] a) { if (isHost) local.Enqueue((G.myId, m, Pk.Enc(a))); else server?.Send(Frame(m, Pk.Enc(a))); }
    public static void ServerFrom(int id, Msg m, params object[] a) { if (isHost) local.Enqueue((id, m, Pk.Enc(a))); }
    public static void ToAll(Msg m, params object[] a) { if (!isHost) return; var p = Pk.Enc(a); var f = Frame(m, p); foreach (var c in conns) if (c.id >= 0) c.Send(f); Game.I.Client(m, new Pk(p)); }
    public static void ToOne(int id, Msg m, params object[] a) { if (id == G.myId) { Game.I.Client(m, new Pk(Pk.Enc(a))); return; } foreach (var c in conns) if (c.id == id) c.Send(Frame(m, Pk.Enc(a))); }

    public static void Host(string n) {
        Leave(); myName = n;
        try { listener = new TcpListener(IPAddress.Any, PORT); listener.Start(); } catch (Exception e) { listener = null; status = "Can't host: " + e.Message; return; }
        try { beacon = Loader.CustomPort ? null : new UdpClient { EnableBroadcast = true }; } catch { beacon = null; }
        isHost = true; nextId = 1; status = ""; G.myId = 0; Loader.Serve(true); Game.I.ServerBegin(n);
    }
    public static void Join(string ip, string n) {
        Leave(); myName = n; status = "Connecting to " + ip + "..."; int seq = joinSeq; ip = ip.Trim();
        new Thread(() => { // first match the host's version (downloads and verifies its signed update if newer), then connect
            try {
                var r = Loader.Sync(ip, out var why); if (seq != joinSeq) return;
                if (r == Loader.Result.Failed) { pendingErr = why; return; }
                if (r == Loader.Result.Updated) { pendingUpdate = ip; return; }
                var t = new TcpClient(); if (!t.ConnectAsync(ip, PORT).Wait(4000)) throw new Exception("no answer"); if (seq == joinSeq) pending = t; else t.Close();
            } catch (Exception e) { if (seq == joinSeq) pendingErr = e.InnerException?.Message ?? e.Message; }
        }) { IsBackground = true }.Start();
    }
    /// Leave and release every socket, ready for the Loader to swap in a new version.
    public static void Shutdown() { Leave(); try { ear?.Close(); } catch { } ear = null; }
    public static void Leave() {
        joinSeq++; Loader.Serve(false);
        foreach (var c in conns) c.Kill(); conns.Clear(); server?.Kill(); server = null; try { listener?.Stop(); beacon?.Close(); } catch { } listener = null; beacon = null;
        while (inq.TryDequeue(out _)) { } while (gone.TryDequeue(out _)) { } local.Clear(); pending = null; pendingErr = null; pendingUpdate = null; isHost = false; if (Game.I) Game.I.ToMenu();
    }
    /// Tells them first, so they see why, then hangs up a second later in case they didn't go by themselves.
    public static void Kick(int id) { foreach (var c in conns) if (c.id == id) { c.Send(Frame(Msg.Kicked, new byte[0])); c.killAt = Time.unscaledTime + 1; } }
    public static string LocalIP { get {
        if (ipCache != null) return ipCache;
        try { using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0); s.Connect("192.168.255.254", 9); ipCache = ((IPEndPoint)s.LocalEndPoint).Address.ToString(); } catch { ipCache = "127.0.0.1"; }
        return ipCache; } }
    static string ipCache;
    public static bool Joining => server != null || status.StartsWith("Connecting to");

    public static void Poll() {
        if (pendingUpdate != null) { Loader.PendingIp = pendingUpdate; Loader.PendingName = myName; Shutdown(); status = "Updating..."; Loader.Swap(); return; }
        if (pendingErr != null) { status = "Couldn't join: " + pendingErr; Debug.Log("Net: " + status); pendingErr = null; }
        if (pending != null) { server = new Conn(pending); pending = null; status = "Connected"; ToServer(Msg.Hello, myName, Loader.Version.ToString()); }
        if (isHost) {
            while (listener != null && listener.Pending()) conns.Add(new Conn(listener.AcceptTcpClient()));
            if (Time.unscaledTime > nextBeacon && beacon != null) { nextBeacon = Time.unscaledTime + 1; var b = Encoding.UTF8.GetBytes("BAAD2|" + Loader.Version + "|" + myName + "'s barn"); foreach (var t in new[] { IPAddress.Broadcast, IPAddress.Loopback }) try { beacon.Send(b, b.Length, new IPEndPoint(t, DISC)); } catch { } }
        } else if (server == null) Listen();
        foreach (var c in conns) if (c.killAt > 0 && Time.unscaledTime > c.killAt) c.Kill();
        while (gone.TryDequeue(out var g)) { if (g == server) { Leave(); status = "Host went home"; return; } if (conns.Remove(g) && g.id >= 0) Game.I.ServerLeft(g.id); }
        int n = 0;
        while (n++ < 2000 && inq.TryDequeue(out var q)) try {
            if (!isHost) { if (q.Item1 == server) Game.I.Client(q.Item2, new Pk(q.Item3)); }
            else if (q.Item1.id < 0) { if (q.Item2 == Msg.Hello) {
                var pk = new Pk(q.Item3); string nm = null, ver = null; try { nm = pk.S(); ver = pk.S(); } catch { }
                if (ver != Loader.Version.ToString()) q.Item1.Kill(); // different build: they need to update first
                else { q.Item1.id = nextId++; Game.I.ServerJoin(q.Item1.id, nm); }
            } }
            else Game.I.Server(q.Item1.id, q.Item2, new Pk(q.Item3));
        } catch (Exception e) { Debug.LogException(e); }
        for (int k = local.Count; k > 0 && local.Count > 0; k--) { var l = local.Dequeue(); try { Game.I.Server(l.Item1, l.Item2, new Pk(l.Item3)); } catch (Exception e) { Debug.LogException(e); } }
    }
    static void Listen() {
        if (Loader.CustomPort) return; if (ear == null) try { ear = new UdpClient(); ear.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); ear.Client.Bind(new IPEndPoint(IPAddress.Any, DISC)); } catch { ear = null; return; }
        try { while (ear.Available > 0) { IPEndPoint ep = null; var s = Encoding.UTF8.GetString(ear.Receive(ref ep)); var f = s.Split(new[] { '|' }, 3); if (f.Length == 3 && f[0] == "BAAD2" && long.TryParse(f[1], out var v)) found[ep.Address.ToString()] = f[2] + (v > Loader.Version ? "  (new version!)" : v < Loader.Version ? "  (old version)" : ""); } } catch { }
    }
}
