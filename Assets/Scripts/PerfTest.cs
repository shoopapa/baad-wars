// Test hooks for speed and memory. -testperf dir: measures every screen and map. -testpix dir: the same pictures every time, for comparing two versions.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using System.Text;
using Unity.Profiling;
using UnityEngine; using UnityEngine.Scripting;

public partial class UI {
    [DllImport("/usr/lib/libproc.dylib")] static extern int proc_pid_rusage(int pid, int flavor, ulong[] buf); [DllImport("libc")] static extern int getpid();
    public static bool HoldCaps; // a test is choosing the frame rate
    static readonly ulong[] use = new ulong[64]; static readonly float[] ft = new float[60000];
    static void Usage(out double cpu, out double mb, out double instr) { cpu = mb = instr = 0; try { if (proc_pid_rusage(getpid(), 4, use) == 0) { cpu = (use[2] + use[3]) * (125.0 / 3) / 1e9; mb = use[9] / 1048576.0; instr = use[31] / 1e6; } } catch { } } // Mac only
    static string dirP; static void Out(string s) { Debug.Log("TEST perf " + s); System.IO.File.AppendAllText(dirP + "/perf.tsv", s + "\n"); }

    IEnumerator Measure(string scene, System.Action each = null) {
        int v0 = QualitySettings.vSyncCount, t0 = Application.targetFrameRate; string[] names = { "SetPass Calls Count", "Draw Calls Count", "Triangles Count", "Shadow Casters Count" };
        var args = System.Environment.GetCommandLineArgs(); int mi = System.Array.IndexOf(args, "-modes"); string modes = mi >= 0 ? args[mi + 1] : "0123";
        for (int mode = 0; mode < 4; mode++) if (modes.Contains((char)('0' + mode))) { // as shipped, fixed 60, as fast as it goes, garbage
            HoldCaps = mode > 0; if (mode > 0) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = mode == 1 ? 60 : mode == 2 ? -1 : 60; }
            for (float w = 0; w < 1; w += Time.unscaledDeltaTime) { each?.Invoke(); yield return null; }
            var rec = names.Select(n => ProfilerRecorder.StartNew(ProfilerCategory.Render, n)).ToArray(); var sum = new double[rec.Length]; int n0 = 0; float len = mode == 0 ? 8 : mode == 3 ? 3 : 6;
            if (mode == 3) { System.GC.Collect(); yield return null; GarbageCollector.GCMode = GarbageCollector.Mode.Disabled; } int gcs = System.GC.CollectionCount(0); long m0 = System.GC.GetTotalMemory(false); Usage(out var c0, out _, out var i0); float at = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < at + len && n0 < ft.Length) { each?.Invoke(); yield return null; ft[n0++] = Time.unscaledDeltaTime * 1000; for (int i = 0; i < rec.Length; i++) sum[i] += rec[i].LastValue; }
            Usage(out var c1, out var mb, out var i1); float took = Time.realtimeSinceStartup - at; long m1 = System.GC.GetTotalMemory(false); gcs = System.GC.CollectionCount(0) - gcs; if (mode == 3) GarbageCollector.GCMode = GarbageCollector.Mode.Enabled; foreach (var r in rec) r.Dispose();
            System.Array.Sort(ft, 0, n0); int worst = Mathf.Max(1, n0 / 100); float bad = 0; for (int i = n0 - worst; i < n0; i++) bad += ft[i]; float avg = took * 1000 / n0;
            Out($"{scene}\t{new[] { "shipped", "fixed60", "uncapped", "garbage" }[mode]}\tfps {1000 / avg:0.0}\tms {avg:0.000}\tworst1% {bad / worst:0.00}\tcpu% {(c1 - c0) / took * 100:0.0}\tcpums/frame {(c1 - c0) * 1000 / n0:0.000}\tMinstr/frame {(i1 - i0) / n0:0.00}\tMB {mb:0}\tsetpass {sum[0] / n0:0}\tdraws {sum[1] / n0:0}\tktris {sum[2] / n0 / 1000:0}\tcasters {sum[3] / n0:0}\tgarbageKB/frame {(mode == 3 ? (m1 - m0) / 1024.0 / n0 : -1):0.00}\tgcs {gcs}\tcap {Application.targetFrameRate}/{QualitySettings.vSyncCount}\t{Screen.width}x{Screen.height}");
        }
        HoldCaps = false; QualitySettings.vSyncCount = v0; Application.targetFrameRate = t0;
    }
    static void Heap(string n) {
        Usage(out _, out var mb, out _); int C<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length; long rt = Resources.FindObjectsOfTypeAll<RenderTexture>().Sum(r => (long)r.width * r.height * (r.antiAliasing > 1 ? r.antiAliasing * 8 + 4 : 8));
        Out($"heap {n}\tMB {mb:0}\tunity {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576.0:0.0}\treserved {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576.0:0.0}\tgfx {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576.0:0.0}\tmono {System.GC.GetTotalMemory(false) / 1048576.0:0.0}/{UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong() / 1048576.0:0.0}\tmeshes {C<Mesh>()}\tmats {C<Material>()}\ttex {C<Texture>()}\trts {C<RenderTexture>()} (~{rt / 1048576.0:0.0} MB)\tclips {C<AudioClip>()}\tobjects {C<GameObject>()}\trenderers {C<Renderer>()}\tcolliders {C<Collider>()}");
    }
    /// -testperf dir [-perfonly menu,lobby,wardrobe,map0..map3,repeat]: about six minutes. Numbers go to dir/perf.tsv.
    public IEnumerator TestPerf(string dir) {
        dirP = dir; AudioListener.volume = 0; WaitForSecondsRealtime S(float t) => new WaitForSecondsRealtime(t); var args = System.Environment.GetCommandLineArgs(); int oi = System.Array.IndexOf(args, "-perfonly"); var only = oi >= 0 ? args[oi + 1].Split(',') : null; bool Do(string n) => only == null || only.Contains(n);
        Random.InitState(5); yield return S(6); Out($"start v{Loader.Version}\t{SystemInfo.graphicsDeviceType}\tquality {QualitySettings.GetQualityLevel()}\taa {QualitySettings.antiAliasing}\tshadows {QualitySettings.shadows} {QualitySettings.shadowResolution} x{QualitySettings.shadowCascades} {QualitySettings.shadowDistance}\tcap {Application.targetFrameRate}/{QualitySettings.vSyncCount}\tfocus {Application.isFocused}\thz {Screen.currentResolution.refreshRateRatio}"); Heap("menu");
        if (Do("menu")) yield return Measure("menu"); Net.Host("Perf"); yield return S(4); Heap("lobby"); if (Do("lobby")) yield return Measure("lobby");
        if (Do("wardrobe")) { for (int t = 0; t < Skin.SLOTS; t++) { OpenWardrobe(t); yield return S(1.2f); } Heap("wardrobe, all tabs seen"); yield return Measure("wardrobe"); CloseWardrobe(); yield return S(2); Heap("after wardrobe"); }
        for (int m = 0; m < 4; m++) if (Do("map" + m)) {
            Net.ToServer(Msg.PickMap, m); yield return S(1); Random.InitState(100 + m); Net.ToServer(Msg.Start, true); yield return S(4); float a = 0; Heap("map" + m);
            yield return Measure("map" + m, () => { var me = G.Me; if (me == null || G.phase != Phase.Playing) return; me.hp = 100; if (!me.alive) me.respawnAt = 0; a += Time.unscaledDeltaTime * 45; PlayerCtl.I.yaw = Mathf.Repeat(a, 360); PlayerCtl.I.pitch = 4; }); // stands at spawn, looks all the way round every 8 seconds
            Heap("map" + m + " end"); Debug.Log($"TEST perf phase {G.phase} blocks {blocksSeen} players {G.players.Count}"); Net.ToServer(Msg.End, false); yield return S(1.5f);
        }
        if (Do("repeat")) { for (int i = 0; i < 9; i++) { Net.ToServer(Msg.PickMap, i % 4); yield return S(.5f); Random.InitState(200 + i); Net.ToServer(Msg.Start, true); yield return S(9); Net.ToServer(Msg.End, false); yield return S(2.5f); Heap("after match " + (i + 1)); } if (System.Array.IndexOf(args, "-stay") >= 0) { Net.ToServer(Msg.PickMap, 0); yield return S(1); Net.ToServer(Msg.Start, true); yield return S(5); Debug.Log("TEST perf staying in a match"); yield break; } Net.Leave(); yield return S(3); Heap("back on the menu"); }
        Debug.Log("TEST perf done"); yield return S(.5f); if (System.Array.IndexOf(args, "-stay") < 0) Application.Quit();
    }
    /// -testsoak dir matches seconds: battle royales one after the other, on the host (-royalelobby squad=1,flock=4 -autostart 1) and on a friend (-autojoin 127.0.0.1). Memory after each one and how smooth it was, so a leak or a stutter shows.
    public IEnumerator TestSoak(string dir, int matches, float secs) {
        System.IO.Directory.CreateDirectory(dir); dirP = dir; AudioListener.volume = 0; Dictionary<string, int> Names<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().GroupBy(x => x.name).ToDictionary(g => g.Key, g => g.Count()); Dictionary<string, int> mesh0 = null, mat0 = null, obj0 = null;
        string Grew(Dictionary<string, int> was, Dictionary<string, int> now) => string.Join(", ", now.Select(x => (x.Key, n: x.Value - (was.TryGetValue(x.Key, out int w) ? w : 0))).Where(x => x.n > 0).OrderByDescending(x => x.n).Take(7).Select(x => x.Key + " +" + x.n));
        for (int m = 1; m <= matches; m++) {
            while (G.phase != Phase.Playing || G.Me == null || G.map == null) yield return null; float t0 = Time.realtimeSinceStartup, hop = 0; int n = 0, gcs = System.GC.CollectionCount(0), last = gcs, over25 = 0, over50 = 0; float opening = 0; double made = 0; long mem = System.GC.GetTotalMemory(false); string spikes = ""; bool shot = false;
            while (G.phase == Phase.Playing && (!Net.isHost || Time.realtimeSinceStartup - t0 < secs)) {
                if (Net.isHost) foreach (var p in G.players.Values) if (!p.bot) { p.hp = 100; p.invulnUntil = Time.time + 9; if (p.items[(int)Item.Rifle] == 0) p.items[(int)Item.Rifle] = 1; }
                float el = Time.realtimeSinceStartup - t0; if (el > 12 && el > hop && G.Me.alive) { hop = el + 6; PlayerCtl.I.Teleport(G.map.nodes[(int)(el * 7) % G.map.nodes.Count] + Vector3.up * .3f); } PlayerCtl.I.yaw += Time.unscaledDeltaTime * 50; if (!shot && el > secs - 2) { shot = true; ScreenCapture.CaptureScreenshot($"{dir}/match{m}.png"); }
                yield return null; float ms = Time.unscaledDeltaTime * 1000; long now = System.GC.GetTotalMemory(false); if (now > mem) made += now - mem; mem = now; int gc = System.GC.CollectionCount(0); if (el <= 2) opening = Mathf.Max(opening, ms); if (el > 2 && n < ft.Length) { ft[n++] = ms; if (ms > 25) over25++; if (ms > 50) over50++; if (ms > 25 && spikes.Length < 400) spikes += $" {el:0.0}s:{ms:0}{(gc != last ? "gc" : "")}"; } last = gc;
            }
            float took = Time.realtimeSinceStartup - t0; var all = ft.Take(n).OrderBy(x => x).ToArray(); if (n > 100) Out($"soak {(Net.isHost ? "host" : "friend")} match {m}: {took:0} s, {n / (took - 2):0} fps, half {all[n / 2]:0.0} ms, 1 in 100 {all[n * 99 / 100]:0.0}, 1 in 1000 {all[n * 999 / 1000]:0.0}, worst {all[n - 1]:0}, over 25 ms: {over25}, over 50: {over50}, garbage {made / 1048576 / took:0.00} MB/s, collected {System.GC.CollectionCount(0) - gcs} times, longest frame while it started {opening:0} ms. {spikes}");
            if (Net.isHost) Net.ToServer(Msg.End, false); while (G.phase != Phase.Lobby) yield return null; yield return new WaitForSecondsRealtime(2.5f); System.GC.Collect(); yield return null; Heap((Net.isHost ? "host" : "friend") + " after match " + m); var a = Names<Mesh>(); var b = Names<Material>(); var c = Names<GameObject>(); if (mesh0 != null) Out($"grew since match 1: meshes [{Grew(mesh0, a)}] materials [{Grew(mat0, b)}] objects [{Grew(obj0, c)}]"); else { mesh0 = a; mat0 = b; obj0 = c; }
            if (Net.isHost && m < matches) Net.ToServer(Msg.Start, true);
        }
        Debug.Log("TEST soak done"); yield return new WaitForSecondsRealtime(Net.isHost ? 4 : 1); Application.Quit();
    }
    static int blocksSeen => FindObjectsByType<BlockTag>(FindObjectsSortMode.None).Length;

    /// -testpix dir: fixed clock and fixed dice, so two versions give (nearly) the same pictures.
    public IEnumerator TestPix(string dir) {
        AudioListener.volume = 0; Time.captureFramerate = 50; HoldCaps = true; KEEP = 1e-5f; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; IEnumerator F(int n) { while (n-- > 0) yield return null; } void Pic(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); string keep = mine; mine = "502230g0f000004600"; tag = 0; playerName = "Perf"; Time.timeScale = 0; while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null; yield return new WaitForSecondsRealtime(2); Time.timeScale = 1; Random.InitState(9);
        for (int m = 0; m < 4; m++) {
            Net.Host("Perf"); if (m == 0) { yield return F(200); Pic("lobby"); yield return F(3); OpenWardrobe(0); yield return F(60); Pic("wardrobe"); yield return F(3); CloseWardrobe(); yield return F(3); }
            Net.ToServer(Msg.PickMap, m); yield return F(5); Random.InitState(100 + m); Net.ToServer(Msg.Start, true); yield return F(2); Bots.End(); var c = PlayerCtl.I; var me = G.Me; me.invulnUntil = 0; c.Teleport(G.map.spawn[0] + Vector3.up * .1f); int k = 0; foreach (var p in G.players.Values.Where(p => p != me).OrderBy(p => p.team).ThenBy(p => p.name)) { p.invulnUntil = 0; p.skin = Looks[k % Looks.Length]; p.held = (Item)(k % 12); p.pos = G.map.spawn[0] + Quaternion.Euler(0, G.Me.yaw - 28 + 9 * k++, 0) * Vector3.forward * 5.5f; p.yaw = c.yaw + 160; }
            for (int a = -1; a <= 1; a++) for (int b = 0; b < 2; b++) Net.ToServer(Msg.Place, G.ToCell(me.pos + Quaternion.Euler(0, c.yaw, 0) * new Vector3(a * 1.5f + 4, .6f + b * 1.5f, 4)));
            for (int i = 0; i < 9; i++) Net.ToAll(Msg.Drop, 900 + i, i % 3, me.pos + Quaternion.Euler(0, c.yaw + i * 40 - 20, 0) * Vector3.forward * (3 + i % 3 * 1.3f), 1 + i); G.teams[1].bedHp = 45;
            yield return F(60); Time.timeScale = 0; yield return F(2); Pic("m" + m + "_spawn"); yield return F(3); c.yaw += 100; yield return F(3); Pic("m" + m + "_side"); yield return F(3); c.yaw += 80; yield return F(3); Pic("m" + m + "_bed"); yield return F(3);
            var cam = new GameObject("T").AddComponent<Camera>(); cam.depth = 50; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = G.map.sky; cam.farClipPlane = 600; void At(Vector3 p, Vector3 l) { cam.transform.position = p; cam.transform.LookAt(l); }
            At(new Vector3(52, 40, 52), Vector3.up * 2); yield return F(3); Pic("m" + m + "_over"); yield return F(3); At(G.map.spawn[0] + new Vector3(5, 5, 9), G.map.spawn[0] - Vector3.forward * 12); yield return F(3); Pic("m" + m + "_base"); yield return F(3); At(new Vector3(9, 5, 14), Vector3.up * 3); yield return F(3); Pic("m" + m + "_mid"); yield return F(3); At(G.map.shop[0] + (G.map.spawn[0] - G.map.shop[0]).normalized * 4 + Vector3.up * 1.8f, G.map.shop[0] + Vector3.up * 1.3f); yield return F(3); Pic("m" + m + "_shop"); yield return F(3); At(G.map.bed[0] + new Vector3(3, 3, -4), G.map.bed[0]); yield return F(3); Pic("m" + m + "_bedclose"); yield return F(3);
            Destroy(cam.gameObject); Time.timeScale = 1; me.res = new[] { 300, 100, 60 }; if (m == 0) { c.Teleport(G.map.shop[0] + (G.map.spawn[0] - G.map.shop[0]).normalized * 2.5f); yield return F(10); G.shopOpen = true; yield return F(5); Pic("shop"); yield return F(3); G.shopOpen = false; OpenPause("settings"); yield return F(4); Pic("settings"); yield return F(3); ClosePause(); c.Teleport(G.map.spawn[0]); yield return F(5); Fx.Explosion(Item.SheepBomb, me.pos + c.transform.forward * 9); Fx.SmokeCloud(me.pos + Vector3.forward * 12); yield return F(6); Pic("boom"); yield return F(40); Pic("smoke"); yield return F(3); }
            Net.Leave(); yield return F(5);
        }
        yield return F(200); Pic("menu"); yield return F(5); mine = keep; Time.captureFramerate = 0; Debug.Log("TEST look done"); Application.Quit();
    }
    /// -testnet file seconds: every frame, where everybody really is (host) or seems to be (friend). Two copies on one Mac share a clock, so the files can be laid side by side.
    public IEnumerator TestNet(string file, float secs) {
        AudioListener.volume = 0; HoldCaps = true; QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; while (G.phase != Phase.Playing || G.Me == null || !G.Me.alive) yield return null; yield return new WaitForSecondsRealtime(3); var w = new System.IO.StreamWriter(file); float end = Time.realtimeSinceStartup + secs, turn = 0; var c = PlayerCtl.I; var mid = G.map.spawn[G.Me.team] + Vector3.up * .3f;
        while (Time.realtimeSinceStartup < end && G.phase == Phase.Playing) {
            string t = (System.DateTime.UtcNow.Ticks / 10000 % 100000000).ToString(); if (Net.isHost) foreach (var p in G.players.Values) p.invulnUntil = Time.time + 100; else { turn += Time.deltaTime * 2; c.Teleport(mid + new Vector3(Mathf.Cos(turn) * 3, 0, Mathf.Sin(turn) * 3)); }
            foreach (var p in G.players.Values) if (p.alive) { var a = p == G.Me ? c.transform.position : p.avatar ? p.avatar.transform.position : Vector3.zero; w.WriteLine(t + " " + p.id + " " + a.x.ToString("0.000") + " " + a.y.ToString("0.000") + " " + a.z.ToString("0.000") + " " + p.pos.x.ToString("0.000") + " " + p.pos.y.ToString("0.000") + " " + p.pos.z.ToString("0.000") + " " + (p == G.Me ? 1 : 0)); } yield return null;
        }
        w.Close(); Debug.Log("TEST net done"); Application.Quit();
    }
    static readonly string[] Looks = { "502230g0f000004600", "000000000000000000", "123456103010402010", "302010504020103050", "a010203040501060a0", "705030107020304070" };
}
