// Makes the interface cheap. The screens just draw as always; the helpers (Fill, Txt, Round, Pic) write down what they were asked for instead.
// At the end of the frame, whatever has looked the same for a moment goes into a kept picture, and only the rest is drawn again.
// So: draw through the helpers and it's fast by itself. Text fields can't be kept, a page with one is drawn the plain way.
using System.Collections.Generic; using System.Text.RegularExpressions;
using UnityEngine;

public partial class UI {
    static float KEEP = .25f; // seconds something has to stay the same before it goes in the picture
    enum Draw : byte { Fill, Text, Flat, Round, Pic }
    struct Cmd { public Draw k; public bool on, rich, turned, plainM; public Rect r, box; public Color c; public string s; public int size; public TextAnchor a; public Texture t; public ScaleMode m; public Matrix4x4 x; public long key; }
    Cmd[] cmds = new Cmd[256]; int cmdN; bool rec; int plainUntil = -1; long lastKey; bool settled;
    Dictionary<long, (float since, bool up)> seen = new Dictionary<long, (float, bool)>(), seenNow = new Dictionary<long, (float, bool)>(); const int TX = 32, TY = 20;

    static long Mix(long h, int v) => (h ^ v) * 1099511628211L; static long Mix(long h, float v) => (h ^ System.BitConverter.SingleToInt32Bits(v)) * 1099511628211L;
    /// True: written down for later. False: draw it yourself, now.
    bool Note(Draw k, Rect r, Color c, string s = null, int size = 0, TextAnchor a = 0, bool rich = false, Texture t = null, ScaleMode m = 0) {
        if (!rec) return false; if (cmdN == cmds.Length) System.Array.Resize(ref cmds, cmdN * 2);
        ref var q = ref cmds[cmdN++]; q.k = k; q.r = r; q.c = c; q.s = s; q.size = size; q.a = a; q.rich = rich; q.t = t; q.m = m; q.on = GUI.enabled; q.x = GUI.matrix; q.plainM = q.x == baseM; q.turned = !q.plainM && (q.x.m01 != 0 || q.x.m10 != 0);
        long h = Mix(1469598103934665603L + (int)k * 7 + (q.on ? 1 : 0) + (rich ? 2 : 0), r.x); h = Mix(h, r.y); h = Mix(h, r.width); h = Mix(h, r.height); h = Mix(h, c.r); h = Mix(h, c.g); h = Mix(h, c.b); h = Mix(h, c.a);
        if (s != null) h = Mix(Mix(h, s.GetHashCode()), size * 32 + (int)a * 2 + (int)m); if (t != null) h = Mix(Mix(h, t.GetHashCode()), (int)m); else if (k == Draw.Round) h = Mix(h, size); if (!q.plainM) { h = Mix(h, q.x.m00); h = Mix(h, q.x.m01); h = Mix(h, q.x.m03); h = Mix(h, q.x.m10); h = Mix(h, q.x.m13); } q.key = h; return true;
    }
    /// Text fields draw themselves on the spot, so catch up with what should be under them.
    void NotKept() { plainUntil = Time.frameCount + 2; if (!rec) return; rec = false; layers[0].Clear(); for (int i = 0; i < cmdN; i++) layers[0].Add(i); Play(layers[0]); cmdN = 0; settled = false; }

    /// Layers: 0 kept, 1 moving, 2 kept (things that sit on top of something moving), 3 moving. Mostly it's just 0 and 1.
    void Present() {
        rec = false; long all = cmdN; float now = Time.unscaledTime; for (int i = 0; i < cmdN; i++) all = (all ^ cmds[i].key) * 1099511628211L;
        if (!(settled && all == lastKey && keep[0].Fine && keep[1].Fine)) { // something changed: sort out what is still and what isn't
            foreach (var l in layers) l.Clear(); seenNow.Clear(); long k0 = 17, k1 = 17; settled = true; System.Array.Clear(top, 0, top.Length);
            for (int i = 0; i < cmdN; i++) {
                ref var q = ref cmds[i]; if (!seen.TryGetValue(q.key, out var was)) was = (now, false); float since = was.since; bool moving = q.turned || q.t != null && q.t == live, young = now - since < KEEP; if (young && !moving) settled = false;
                float grow = q.k == Draw.Text || q.k == Draw.Flat ? q.size * .25f : 1; q.box = new Rect(q.r.x - grow, q.r.y - grow, q.r.width + 2 * grow, q.r.height + 2 * grow); if (!q.plainM) q.box = Around(q.x, q.box);
                int x0 = Mathf.Clamp((int)(q.box.xMin / W * TX), 0, TX - 1), x1 = Mathf.Clamp((int)(q.box.xMax / W * TX), 0, TX - 1), y0 = Mathf.Clamp((int)(q.box.yMin / H * TY), 0, TY - 1), y1 = Mathf.Clamp((int)(q.box.yMax / H * TY), 0, TY - 1);
                int at = was.up ? 2 : 0; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (top[y * TX + x] > at) at = top[y * TX + x]; // never under something that was drawn before it, and once on top it stays there
                bool loose = moving || young; if ((at & 1) != (loose ? 1 : 0)) at++; if (at < 3) foreach (int j in layers[3]) if (cmds[j].box.Overlaps(q.box)) { at = 3; break; } if (at > 3) at = 3; seenNow[q.key] = (since, at == 2); if (at < 3) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) top[y * TX + x] = (byte)at;
                layers[at].Add(i); if (at == 0) k0 = Mix(Mix(k0, (int)q.key), (int)(q.key >> 32)); else if (at == 2) k1 = Mix(Mix(k1, (int)q.key), (int)(q.key >> 32));
            }
            (seen, seenNow) = (seenNow, seen); lastKey = all; keep[0].Fill(this, layers[0], k0); keep[1].Fill(this, layers[2], k1);
        }
        keep[0].Show(this, layers[0]); Play(layers[1]); keep[1].Show(this, layers[2]); Play(layers[3]);
    }
    readonly List<int>[] layers = { new List<int>(), new List<int>(), new List<int>(), new List<int>() }; readonly Keep[] keep = { new Keep(), new Keep() }; readonly byte[] top = new byte[TX * TY];

    /// A finished picture of the things in one layer.
    class Keep {
        RenderTexture rt; long key; bool few = true; readonly bool[] tiles = new bool[TX * TY]; float idle;
        public bool Fine => few || Ok(rt) && rt.width == Screen.width && rt.height == Screen.height;
        public void Fill(UI u, List<int> l, long k) {
            few = l.Count < 9; if (few) foreach (int i in l) if (u.cmds[i].k != Draw.Fill) few = false; if (few) { key = 0; if (rt && Time.unscaledTime > idle + 2) Free(); return; } // a couple of boxes don't need one
            idle = Time.unscaledTime; if (k == key && Fine) return; key = k; if (!Fine) { Free(); rt = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point }; rt.Create(); }
            var was = RenderTexture.active; RenderTexture.active = rt; GL.Clear(false, true, Color.clear); u.Play(l); RenderTexture.active = was;
            System.Array.Clear(tiles, 0, tiles.Length); foreach (int i in l) { var b = u.cmds[i].box; int x1 = Mathf.Clamp((int)(b.xMax / u.W * TX), 0, TX - 1), y1 = Mathf.Clamp((int)(b.yMax / H * TY), 0, TY - 1); for (int y = Mathf.Clamp((int)(b.yMin / H * TY), 0, TY - 1); y <= y1; y++) for (int x = Mathf.Clamp((int)(b.xMin / u.W * TX), 0, TX - 1); x <= x1; x++) tiles[y * TX + x] = true; }
        }
        void Free() { if (rt) { rt.Release(); Destroy(rt); } rt = null; }
        public void Show(UI u, List<int> l) { // only the parts that have something on them
            if (few) { u.Play(l); return; } float w = Screen.width, h = Screen.height; Quads(rt); GL.Color(Color.white);
            for (int y = 0; y < TY; y++) for (int x = 0; x < TX; x++) if (tiles[y * TX + x]) { int x0 = x; while (x < TX && tiles[y * TX + x]) x++; float a = Mathf.Round(w * x0 / TX), b = Mathf.Round(w * x / TX), c = Mathf.Round(h * y / TY), d = Mathf.Round(h * (y + 1) / TY); Corner(a, c, a / w, 1 - c / h); Corner(b, c, b / w, 1 - c / h); Corner(b, d, b / w, 1 - d / h); Corner(a, d, a / w, 1 - d / h); }
            GL.End(); GL.PopMatrix();
        }
    }
    static void Corner(float x, float y, float u, float v) { GL.TexCoord2(u, v); GL.Vertex3(x, y, 0); }
    static void Quads(Texture t) { var m = G.Layer; m.mainTexture = t; GL.PushMatrix(); GL.LoadPixelMatrix(0, Screen.width, Screen.height, 0); m.SetPass(0); GL.Begin(GL.QUADS); }
    Rect Around(Matrix4x4 x, Rect r) { // where a tilted rect ends up, in the usual 720-high units
        float k = H / Screen.height; Vector3 a = x.MultiplyPoint3x4(new Vector3(r.xMin, r.yMin)) * k, b = x.MultiplyPoint3x4(new Vector3(r.xMax, r.yMin)) * k, c = x.MultiplyPoint3x4(new Vector3(r.xMax, r.yMax)) * k, d = x.MultiplyPoint3x4(new Vector3(r.xMin, r.yMax)) * k;
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x, Mathf.Min(c.x, d.x)), Mathf.Min(a.y, b.y, Mathf.Min(c.y, d.y)), Mathf.Max(a.x, b.x, Mathf.Max(c.x, d.x)), Mathf.Max(a.y, b.y, Mathf.Max(c.y, d.y)));
    }
    /// Really draw. Boxes in a row go together.
    void Play(List<int> l) {
        if (l.Count == 0) return; bool on = GUI.enabled; var mat = GUI.matrix; var col = GUI.color;
        for (int n = 0; n < l.Count; n++) {
            ref var q = ref cmds[l[n]];
            if (q.k == Draw.Fill) {
                Quads(Texture2D.whiteTexture);
                for (; n < l.Count; n++) { ref var f = ref cmds[l[n]]; if (f.k != Draw.Fill) break; var r = f.r; GL.Color(new Color(f.c.r * f.c.a, f.c.g * f.c.a, f.c.b * f.c.a, f.c.a)); At(f.x, r.xMin, r.yMin); At(f.x, r.xMax, r.yMin); At(f.x, r.xMax, r.yMax); At(f.x, r.xMin, r.yMax); }
                GL.End(); GL.PopMatrix(); n--; continue;
            }
            GUI.enabled = q.on; GUI.matrix = q.x;
            switch (q.k) {
                case Draw.Text: DrawTxt(q.r, q.s, q.size, q.c, q.a, q.rich); break;
                case Draw.Flat: DrawFlat(q.r, q.s, q.size, q.c, q.a, q.rich, q.m != 0); break;
                case Draw.Round: GUI.DrawTexture(q.r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, q.c, 0, q.size * .25f); break;
                case Draw.Pic: if (q.t) { GUI.color = q.c; GUI.DrawTexture(q.r, q.t, q.m); GUI.color = col; } break;
            }
        }
        GUI.enabled = on; GUI.matrix = mat;
    }
    static void At(in Matrix4x4 m, float x, float y) => GL.Vertex3(m.m00 * x + m.m01 * y + m.m03, m.m10 * x + m.m11 * y + m.m13, 0);
}
