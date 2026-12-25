// -autohost N -testlook dir: photographs the models and the HUD the way a player sees them. For checking how things look, not how they work.
using System.Collections.Generic; using System.Linq;
using UnityEngine;

public partial class UI {
    public System.Collections.IEnumerator TestLook(string dir) {
        WaitForSecondsRealtime S(float t) => new WaitForSecondsRealtime(t); void Pic(string n) => ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png");
        yield return null; yield return null; Bots.End(); yield return S(1.6f); Pic("a_spawn"); yield return S(.3f); var m = G.map; var me = G.Me; int errs = errors; var pc = PlayerCtl.I;
        var all = G.players.Values.Where(p => p.bot).OrderBy(p => p.id).ToList(); foreach (var p in all) p.invulnUntil = 0;
        me.res = new[] { 38, 12, 5 }; me.items[(int)Item.Frag] = 2; me.items[(int)Item.Pearl] = 1; me.items[(int)Item.Wool] = 28; me.invulnUntil = 0; pc.held = Item.Wool; G.bannerUntil = 0;
        for (int t = 0; t < G.TeamCount; t++) { Net.ToAll(Msg.Drop, t * 2, 0, m.gen[t] + Vector3.right * .7f, 9); Net.ToAll(Msg.Drop, t * 2 + 1, 1, m.gen[t] - Vector3.right * .7f, 9); } for (int i = 0; i < m.diamonds.Count; i++) Net.ToAll(Msg.Drop, 8 + i, 2, m.diamonds[i], 1 + i % 4);
        for (int t = 0; t < G.TeamCount; t++) { var h = G.ToCell(m.bed[t]); for (int x = -4; x <= 4; x++) for (int y = -2; y <= 4; y++) for (int z = -4; z <= 4; z++) { var q = h + new Vector3Int(x, y, z); if (Game.I.IsBlockAt(q)) Net.ToAll(Msg.BlockSet, q, -1); } }
        yield return S(.9f); Pic("b_hud"); yield return S(.3f);
        // a second camera to walk round with
        var cam = new GameObject("T").AddComponent<Camera>(); cam.CopyFrom(pc.cam); cam.depth = 50; cam.fieldOfView = 70; pc.cam.tag = "Untagged"; cam.tag = "MainCamera"; pc.HideHands(true);
        IEnumerator<object> At(string n, Vector3 from, Vector3 to) { cam.transform.position = from; cam.transform.LookAt(to); yield return S(.35f); Pic(n); yield return S(.25f); }
        Vector3 Up(float y) => Vector3.up * y; var b = m.bed[1]; var o = b - m.spawn[1]; o.y = 0; o.Normalize(); var r = new Vector3(o.z, 0, -o.x);
        yield return At("c_bed_enemy", b - o * 7 + r * 1.5f + Up(2.2f), b + Up(.7f)); yield return At("c_bed_close", b - o * 3.4f + r * 1.6f + Up(1.9f), b + Up(.5f)); yield return At("c_bed_side", b + r * 4 + Up(1.8f), b + Up(.5f)); yield return At("c_bed_far", b - o * 28 + Up(5), b + Up(.5f));
        G.teams[1].bedHp = 45; yield return At("c_bed_hurt", b - o * 5 + r * 1.5f + Up(1.9f), b + Up(.8f)); G.teams[1].bedHp = 100;
        yield return At("d_gen_close", m.gen[1] - o * 3 + Up(1.7f), m.gen[1] + Up(.4f)); yield return At("d_gen_mid", m.gen[1] - o * 10 + Up(2.5f), m.gen[1] + Up(.4f)); yield return At("d_gen_far", m.gen[1] - o * 30 + Up(6), m.gen[1]);
        yield return At("e_shop_close", m.shop[1] - (m.shop[1] - m.spawn[1]).normalized * 4 + Up(1.7f), m.shop[1] + Up(1.3f)); yield return At("e_shop_mid", m.spawn[1] - o * 6 + Up(2f), m.shop[1] + Up(1)); yield return At("e_shop_back", m.shop[1] + (m.shop[1] - m.spawn[1]).normalized * 4 + Up(1.7f), m.shop[1] + Up(1.3f));
        int di = m.diamonds.Count - 1; var d = m.diamonds[di]; var dd = new Vector3(d.x, 0, d.z).normalized; yield return At("f_dia_close", d + dd * 2.6f + Up(1.6f), d + Up(.4f)); yield return At("f_dia_mid", d + dd * 9 + Up(3), d + Up(.4f)); yield return At("f_dia_far", m.spawn[0] - m.spawn[0].normalized * 7 + Up(1.7f), m.diamonds.OrderBy(q => (q - m.spawn[0]).sqrMagnitude).First() + Up(1)); yield return At("f_dia_far2", m.spawn[1] + Up(1.7f), m.diamonds.OrderBy(q => (q - m.spawn[1]).sqrMagnitude).Skip(1).First() + Up(1));
        // players in a row, then further off
        var c = m.spawn[0]; var back = c.normalized; var side = new Vector3(back.z, 0, -back.x); string keep = me.skin; var held = new[] { Item.Bat, Item.Pistol, Item.Smg, Item.Shotgun, Item.Rifle, Item.Sniper, Item.Wool, Item.Frag };
        for (int set = 0; set < 2; set++) { for (int i = 0; i < all.Count && i < 8; i++) { var p = all[i]; p.alive = true; p.pos = c + side * ((i - 3.5f) * 1.7f) - back * 3; p.yaw = Quaternion.LookRotation(set == 0 ? -back : back).eulerAngles.y; p.pitch = 0; p.held = held[i % 8]; } yield return S(.8f);
            yield return At("g_players" + set, c - back * 11 + Up(1.9f), c - back * 3 + Up(1.1f)); if (set == 0) { yield return At("g_players_25m", c - back * 28 + Up(3), c - back * 3 + Up(1)); cam.fieldOfView = 24; yield return At("g_players_zoom", c - back * 28 + Up(3), c - back * 3 + Up(1)); cam.fieldOfView = 70; } }
        for (int i = 0; i < all.Count; i++) { var p = all[i]; p.pos = m.nodes[i * 3 % m.nodes.Count]; }
        // a wool bridge from home, in both states
        for (int i = 0; i < 6; i++) { var q = G.ToCell(c - back * (11.5f + i * 1.5f) + Vector3.down * .4f); if (!Game.I.IsBlockAt(q)) Net.ToAll(Msg.BlockSet, q, i < 3 ? 0 : 1); } yield return At("h_bridge", c - back * 6 + side * 3 + Up(2.6f), c - back * 14);
        yield return At("i_over", new Vector3(52, 40, 52), Up(2)); yield return At("i_view", c + back * 3 + Up(1.7f), c - back * 20 + Up(4));
        Destroy(cam.gameObject); pc.cam.tag = "MainCamera"; pc.HideHands(false);
        { pc.Teleport(b - o * 6 + r * 1.5f + Up(.2f)); pc.yaw = Quaternion.LookRotation(o * 6 - r * 1.5f).eulerAngles.y; pc.pitch = 8; pc.held = Item.Bat; G.teams[1].bedHp = 45; G.teams[0].bedHp = 80; yield return S(.6f); Pic("c_bed_bar"); yield return S(.3f); G.teams[1].bedHp = G.teams[0].bedHp = 100; pc.pitch = 0; pc.Teleport(m.spawn[0] + Up(.2f)); pc.yaw = Quaternion.LookRotation(-back).eulerAngles.y; yield return S(.3f); }
        // the HUD in its other moods
        foreach (var it in new[] { Item.Bat, Item.Pistol, Item.Smg, Item.Shotgun, Item.Rifle, Item.Sniper, Item.Wool, Item.Frag, Item.Smoke, Item.Pearl, Item.SheepBomb }) { me.items[(int)it] = Mathf.Max(1, me.items[(int)it]); pc.held = it; me.hp = 100 - (int)it * 9; yield return S(.45f); Pic("j_held_" + (int)it); yield return S(.25f); }
        me.res = new[] { 1234, 240, 88 }; me.hp = 12; G.teams[1].bed = false; G.teams[2].bedHp = 40; G.teams[0].bedHp = 60; for (int i = 0; i < 5; i++) Net.ToAll(Msg.Feed, "<color=#F24038>Fleece Lightning</color> [Sheep Bomb HEAD] <color=#3880FA>Mutton Jeff The 3</color> <b>FINAL KILL</b>"); Net.ToAll(Msg.Banner, "ALL BEDS EXPLODE. NO MORE RESPAWNS.", 5f, 0, "SHEEPOCALYPSE", 100f); yield return S(.6f); Pic("k_busy"); yield return S(.3f);
        lookScores = true; G.bannerUntil = 0; yield return S(.3f); Pic("l_scores"); yield return S(.3f); lookScores = false;
        pc.Teleport(m.shop[0] + (m.spawn[0] - m.shop[0]).normalized * 3 + Up(.1f)); G.shopOpen = false; yield return S(.6f); Pic("m_nearshop"); yield return S(.3f); G.shopOpen = true; yield return S(.6f); Pic("n_shop"); yield return S(.3f); G.shopOpen = false;
        foreach (var p in all) if (p.team == 0) p.alive = false; Game.I.TestKill(me); me.respawnAt = Time.time + 9; yield return S(.6f); Pic("o_dead"); yield return S(1.4f); Pic("o_dead2"); yield return S(.3f); me.eliminated = true; yield return S(.8f); Pic("p_out"); yield return S(.3f);
        Debug.Log($"TEST {(errors == errs ? "pass" : "FAIL")}  no errors"); Debug.Log("TEST look done");
    }
    bool lookScores;
}
