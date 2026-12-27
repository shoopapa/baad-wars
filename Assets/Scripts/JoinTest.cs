// People only get in from the lobby, and wait in line for it. Start one copy with -autolobby -testjoin dir, and a second with -testjoiner dir. See README.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public partial class UI {
    /// The host: lobby, match, end screen, lobby again, then the friend knocking right as the match starts, many times.
    public System.Collections.IEnumerator TestJoin(string dir) {
        WaitForSecondsRealtime S(float t) => new WaitForSecondsRealtime(t); void Say(string n, bool ok) => Debug.Log($"TEST {(ok ? "pass" : "FAIL")}  {n}");
        int errs = errors; string Ids() => string.Join(",", G.players.Keys.OrderBy(i => i)); string Old() => Net.Beacon.Split(new[] { '|' }, 3)[2]; void Kick() { foreach (var p in G.players.Values.Where(p => !p.bot && p.id != 0).ToList()) Net.ToServer(Msg.Kick, p.id); }
        System.Collections.IEnumerator Friend(string n) { float w = 0; while (Friends < 1 && w < 40) { w += Time.unscaledDeltaTime; yield return null; } yield return S(1); Say(n, Friends == 1 && G.phase == Phase.Lobby); }
        System.Collections.IEnumerator Nobody(string n, float secs) { string was = Ids(); bool same = true; for (float t = 0; t < secs; t += Time.unscaledDeltaTime) { same &= Ids() == was && Friends == 0; yield return null; } Say($"{n}: still {was}", same); }
        yield return Friend("a friend joins in the lobby"); string name = Old(); Say("older games read: " + name, name.EndsWith("'s barn"));
        Net.ToServer(Msg.Start, true); yield return S(3); var f = G.players.Values.FirstOrDefault(p => !p.bot && p.id != 0); Say("the friend is in the match", f != null && f.alive && G.phase == Phase.Playing); Say("older games read: " + Old(), Old() == name + " (busy)"); yield return S(2);
        Kick(); yield return S(1.5f); yield return Nobody("nobody gets in during the match", 8);
        for (int t = 1; t < G.TeamCount; t++) { Game.I.TestBed(t); foreach (var p in G.players.Values.Where(p => p.team == t).ToList()) if (G.phase == Phase.Playing && !p.eliminated) Game.I.TestKill(p); }
        yield return S(.5f); Say("match over", G.phase == Phase.Over && Old() == name + " (busy)"); yield return Nobody("nor on the end screen", 6);
        Net.ToServer(Msg.Ready); yield return S(.2f); Say("lobby again, and it says so", G.phase == Phase.Lobby && Old() == name); yield return Friend("the friend is let in from the line");
        Net.ToServer(Msg.Start, true); yield return S(2); Kick(); yield return S(3); Net.ToServer(Msg.End, false); Net.ToServer(Msg.Start, true); yield return S(.2f); yield return Nobody("the next match starts too soon to get in", 3); Net.ToServer(Msg.End, false); yield return Friend("but still in line for the one after");
        int ins = 0, outs = 0; for (int i = 0; i < 16; i++) { // a kicked friend knocks again at once, so the match starts a little before, during or after that
            Kick(); yield return S(i * .015f); Net.ToServer(Msg.Start, true); yield return S(1.6f); f = G.players.Values.FirstOrDefault(p => !p.bot && p.id != 0); int sheep = G.players.Count; bool full = Enumerable.Range(0, G.TeamCount).All(t => G.players.Values.Count(p => p.team == t) == sheep / G.TeamCount);
            if (f != null) ins++; else outs++; Say($"start {i}: {(f != null ? "in, playing on team " + f.team : "left out")}, {sheep} sheep", G.phase == Phase.Playing && full && sheep == G.TeamCount * 2 && (f == null || f.alive && !f.eliminated)); yield return S(.6f);
            Net.ToServer(Msg.End, false); float w = 0; while (Friends < 1 && w < 10) { w += Time.unscaledDeltaTime; yield return null; } if (Friends != 1) Say("back in for the next go", false); yield return S(.5f);
        }
        Say($"both happened: {ins} in, {outs} left out", ins > 0 && outs > 0); string me = "BAAD2|" + Loader.Version + "|", newer = "BAAD2|" + (Loader.Version + 1) + "|";
        Net.Leave(); yield return S(.5f); menu = "battle"; Net.Heard("10.0.0.5", me + "Dolly's barn"); Net.Heard("10.0.0.6", me + "Baabara's barn (busy)"); Net.Heard("10.0.0.7", newer + "Ram|bo's barn (busy)"); Net.Heard("10.0.0.8", "rubbish");
        Say("the list: " + string.Join(", ", Net.found.Select(x => x.Value + (Net.busy.Contains(x.Key) ? " BUSY" : ""))), Net.found.Count == 3 && Net.found["10.0.0.6"] == "Baabara's barn" && Net.busy.SetEquals(new[] { "10.0.0.6", "10.0.0.7" })); yield return S(.5f); ScreenCapture.CaptureScreenshot(dir + "/list.png"); yield return S(.4f);
        Net.Heard("10.0.0.6", me + "Baabara's barn"); Say("free again when they're back in the lobby", !Net.busy.Contains("10.0.0.6")); yield return S(.5f); ScreenCapture.CaptureScreenshot(dir + "/list_free.png"); yield return S(.4f); Net.found.Clear(); Net.busy.Clear();
        Say($"no errors ({errors - errs})", errors == errs); Debug.Log("TEST join done");
    }
    /// The friend: knocks whenever they're outside, waits when told to (the first time they give up once), and says what they see.
    public System.Collections.IEnumerator TestJoiner(string dir) {
        string was = ""; var pics = new HashSet<string>(); float outside = 0, inside = 0; string[] fine = { "", Net.WAITING, "The host kicked you out", "Connected", "Updating..." };
        while (true) {
            string s = $"{G.phase} on {(G.phase == Phase.Menu ? menu : "map " + G.mapIndex)}, status [{Net.status}]"; bool waiting = Net.Waiting;
            if (Net.status == "Host went home" && !was.StartsWith("Menu")) { Debug.Log("TEST joiner done, the host left"); yield break; } // only fine from the inside
            if (s != was) { Debug.Log("TEST sees " + s); if (G.phase == Phase.Menu && !fine.Contains(Net.status) && !Net.status.StartsWith("Connecting to")) Debug.Log("TEST FAIL  wrong words: " + Net.status); } was = s;
            if (waiting && pics.Add("waiting_" + menu)) { yield return new WaitForSecondsRealtime(1.4f); ScreenCapture.CaptureScreenshot(dir + "/waiting_" + menu + ".png"); yield return new WaitForSecondsRealtime(.4f); if (menu == "main") { menu = "battle"; StopWaiting(); Debug.Log($"TEST {(!Net.Joining && !Net.Waiting && Net.status == "" ? "pass" : "FAIL")}  stopped waiting"); yield return new WaitForSecondsRealtime(.5f); } }
            inside = G.phase == Phase.Playing ? inside + Time.unscaledDeltaTime : 0; if (inside > 1 && (G.Me == null || !G.players.ContainsKey(0))) { Debug.Log("TEST FAIL  half in"); inside = 0; }
            if (inside > 1.5f && pics.Add("leave")) { AskLeave(); yield return new WaitForSecondsRealtime(.4f); ScreenCapture.CaptureScreenshot(dir + "/leave.png"); yield return new WaitForSecondsRealtime(.3f); ClosePause(); }
            outside = G.phase == Phase.Menu && !Net.Joining ? outside + Time.unscaledDeltaTime : 0; if (outside > .02f) { outside = 0; Net.Join("127.0.0.1", "Joiner"); }
            yield return null;
        }
    }
}
