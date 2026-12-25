// Where everybody is, 30 times a second. One small packet with all the sheep in it, sent over UDP: a lost or late one is skipped, because the next is already on its way.
// The other side plays the positions back a moment late (just enough to cover the hiccups it has been seeing), so sheep glide even when the Wi-Fi stutters.
using System; using UnityEngine;

/// The other machine's clock, guessed from the stamps on its packets.
public class PeerClock {
    ushort last; bool any; double t, heard, off, best, prev, turn, slewed;
    /// False for a packet that is older than one we already had. at: its time on their clock, in seconds.
    public bool Take(ushort ms, out double at) {
        double now = Time.timeAsDouble; at = t; bool fresh = !any || now - heard > 5; if (!fresh) { int d = (short)(ms - last); if (d <= 0) return false; t += d * .001; } else t = ms * .001;
        last = ms; heard = now; any = true; at = t; double o = t - now; if (fresh) { off = best = prev = o; turn = now + 4; slewed = now; } if (now > turn) { prev = best; best = o; turn = now + 4; } if (o > best) best = o; return true;
    }
    /// Their clock right now, going by the quickest packets of the last few seconds.
    public double Now { get { double now = Time.timeAsDouble, want = Math.Max(best, prev), step = (now - slewed) * .1; slewed = now; off = Math.Abs(want - off) > .25 ? want : want > off ? Math.Min(want, off + step) : Math.Max(want, off - step); return now + off; } }
}

/// The last second or so of one sheep's way.
public class Track {
    struct P { public double t; public Vector3 pos; public float yaw, pitch; public bool low; }
    readonly P[] q = new P[32]; int n; PeerClock clock; double delay = .08, late1, late2, was2, turn, asked;
    public ulong sentA, sentB; public int same; public float age; // used by the host: what was last sent, and by both: how old it was already
    public bool Any => n > 0; public double Delay => delay; public double Age => clock.Now - At(0).t;
    P At(int back) => q[(n - 1 - back) % q.Length];
    public void Clear() => n = 0;
    public void Push(PeerClock c, double t, Vector3 pos, float yaw, float pitch, bool low) {
        clock = c; if (n > 0) {
            double gap = t - At(0).t; if (gap < -1 || gap > 2) n = 0;
            else if (gap < .002) return;
            else { double need = c.Now - At(0).t, now = Time.timeAsDouble; if (now > turn) { was2 = late2; late1 = late2 = 0; turn = now + 3; } if (need > late1) { late2 = late1; late1 = need; } else if (need > late2) late2 = need; } // how long the one before had to last; a single hiccup doesn't count
        }
        q[n++ % q.Length] = new P { t = t, pos = pos, yaw = yaw, pitch = pitch, low = low }; if (n > 1 << 20) n -= 1 << 19;
    }
    public void Again(PeerClock c, double t) { if (n > 0) { var a = At(0); Push(c, t, a.pos, a.yaw, a.pitch, a.low); } }
    public void Get(out Vector3 pos, out float yaw, out float pitch, out bool low) {
        double now = Time.timeAsDouble, dt = Math.Min(.1, now - asked), want = Math.Min(.25, Math.Max(.05, Math.Max(late2, was2) + .005)); asked = now; delay = want > delay ? Math.Min(want, delay + dt * .4) : Math.Max(want, delay - dt * .03);
        double r = clock.Now - delay; var a = At(0); int k = Math.Min(n, q.Length);
        if (r >= a.t) { // nothing newer yet: carry on the same way for a blink, then wait
            pos = a.pos; yaw = a.yaw; pitch = a.pitch; low = a.low; if (k > 1) { var b = At(1); var step = a.pos - b.pos; double gap = a.t - b.t; if (gap < .2 && step.sqrMagnitude < 64) pos += step * (float)(Math.Min(.06, r - a.t) / gap); } return;
        }
        for (int i = 1; i < k; i++) { var b = At(i); if (b.t <= r) { float f = (float)((r - b.t) / (a.t - b.t)); if ((a.pos - b.pos).sqrMagnitude > 64) f = 0; pos = Vector3.Lerp(b.pos, a.pos, f); yaw = Mathf.LerpAngle(b.yaw, a.yaw, f); pitch = Mathf.Lerp(b.pitch, a.pitch, f); low = f > .5f ? a.low : b.low; return; } a = b; } // that far apart is a teleport
        pos = a.pos; yaw = a.yaw; pitch = a.pitch; low = a.low;
    }
}

public static class Sync {
    const int GRAPPLE = 16, SCOPE = 32, AGED = 64, CROUCH = 128; static readonly byte[] buf = new byte[8192]; static int tick; static PeerClock host = new PeerClock();
    /// Somebody new is listening: tell them where everyone is, also those who stand still.
    public static int Everyone;
    public static void Reset() { host = new PeerClock(); Everyone = 5; }

    // position to the centimetre (6 bytes), where they look (3), what they hold and do (1), the grapple's hook if it's out (6)
    static ushort Stamp => (ushort)(long)(Time.timeAsDouble * 1000);
    static void Put16(byte[] b, ref int o, int v) { b[o++] = (byte)v; b[o++] = (byte)(v >> 8); }
    static int Get16(byte[] b, ref int o) { int v = b[o] | b[o + 1] << 8; o += 2; return v; }
    static void PutV(byte[] b, ref int o, Vector3 v) { for (int i = 0; i < 3; i++) Put16(b, ref o, (int)Mathf.Clamp(Mathf.Round(v[i] * 100), -32767, 32767)); }
    static Vector3 GetV(byte[] b, ref int o) { Vector3 v; v.x = (short)Get16(b, ref o) * .01f; v.y = (short)Get16(b, ref o) * .01f; v.z = (short)Get16(b, ref o) * .01f; return v; }
    static void Put(byte[] b, ref int o, PlayerInfo p, int more) {
        b[o++] = (byte)((int)p.held & 15 | (p.grappling ? GRAPPLE : 0) | (p.scoped ? SCOPE : 0) | (p.crouch ? CROUCH : 0) | more); PutV(b, ref o, p.pos);
        int y = Mathf.RoundToInt(Mathf.Repeat(p.yaw, 360) * (4096 / 360f)) & 4095, q = Mathf.RoundToInt((Mathf.Clamp(p.pitch, -90, 90) + 90) * (4095 / 180f)); b[o++] = (byte)y; b[o++] = (byte)(y >> 8 | (q & 15) << 4); b[o++] = (byte)(q >> 4); if (p.grappling) PutV(b, ref o, p.hook);
    }
    struct Seen { public int f; public Vector3 pos, hook; public float yaw, pitch; }
    static Seen Get(byte[] b, ref int o) { var s = new Seen { f = b[o++], pos = GetV(b, ref o) }; int y = b[o] | (b[o + 1] & 15) << 8, q = b[o + 1] >> 4 | b[o + 2] << 4; o += 3; s.yaw = y * (360f / 4096); s.pitch = q * (180f / 4095) - 90; if ((s.f & GRAPPLE) != 0) s.hook = GetV(b, ref o); return s; }
    static void Apply(PlayerInfo p, Seen s) { p.pos = s.pos; p.yaw = s.yaw; p.pitch = s.pitch; p.held = (Item)(s.f & 15); p.grappling = (s.f & GRAPPLE) != 0; p.scoped = (s.f & SCOPE) != 0; p.crouch = (s.f & CROUCH) != 0; if (p.grappling) p.hook = s.hook; }

    /// A friend tells the host where they are.
    public static void SendMine(PlayerInfo me) { int o = 0; Put16(buf, ref o, Stamp); Put(buf, ref o, me, 0); Net.Fast(buf, o); }
    /// The host tells everyone where everyone is. Whoever stands still is left out, apart from a reminder now and then.
    public static void SendAll() {
        tick++; int o = 0; Put16(buf, ref o, Stamp); int k = 0; bool all = Everyone > 0; if (all) Everyone--; double now = Time.timeAsDouble;
        foreach (var p in G.players.Values) {
            k++; if (!p.alive || o > 7900) continue; int start = o; uint id = (uint)p.id; while (id > 127) { buf[o++] = (byte)(id | 128); id >>= 7; } buf[o++] = (byte)id; int from = o; Put(buf, ref o, p, p.net.Any ? AGED : 0);
            ulong a = 0, b = 0; for (int i = from; i < o; i++) if (i - from < 8) a = a << 8 | buf[i]; else b = b << 8 | buf[i]; if (a == p.net.sentA && b == p.net.sentB) p.net.same++; else { p.net.sentA = a; p.net.sentB = b; p.net.same = 0; }
            if (p.net.same > 3 && !all && (tick + k) % 10 != 0) { o = start; continue; }
            if (p.net.Any) buf[o++] = (byte)Mathf.Clamp((float)(p.net.Age * 1000), 0, 255);
        }
        Net.Fast(buf, o);
    }
    public static void FromFriend(int id, PeerClock clock, byte[] b, int o, int end) {
        if (G.phase != Phase.Playing || !G.players.TryGetValue(id, out var p) || !p.alive || !clock.Take((ushort)Get16(b, ref o), out double t)) return;
        var s = Get(b, ref o); if (o > end) return; Apply(p, s); p.net.Push(clock, t, p.pos, p.yaw, p.pitch, p.crouch);
    }
    public static void FromHost(byte[] b, int o, int end) {
        if (!host.Take((ushort)Get16(b, ref o), out double t)) return; tick++;
        while (o < end) {
            int id = 0, sh = 0; while (b[o] > 127) { id |= (b[o++] & 127) << sh; sh += 7; } id |= b[o++] << sh; var s = Get(b, ref o); float age = (s.f & AGED) != 0 ? b[o++] * .001f : 0; if (o > end) return;
            if (id == G.myId || !G.players.TryGetValue(id, out var p) || !p.alive) continue; Apply(p, s); p.net.age = age; p.net.same = tick; p.net.Push(host, t - age, p.pos, p.yaw, p.pitch, p.crouch);
        }
        foreach (var p in G.players.Values) if (p.net.same != tick && p.alive && p.id != G.myId) p.net.Again(host, t - p.net.age); // not in it: hasn't moved
    }
}
