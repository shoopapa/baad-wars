// Your own sheep in the battle royale: gliding in, two gun slots, healing, the one-yank grapple, falling too far, and the key that opens, swaps and helps.
using System.Collections.Generic;
using UnityEngine;

public partial class PlayerCtl {
    public bool gliding; GameObject glider; readonly Item[] slots = { Item.Bat, Item.Bat }; Item lastThrow = Item.Frag; // Bat in a slot: it's empty
    public float useAt = -1, helpAt = -1; int helpId = -1; float hookAt, landedHard = -9;
    /// What the use key would do right now: at most one of these
    public PlayerInfo canHelp; public Royale.Box canOpen; public Royale.Thing canSwap; float nextLook;
    public Item Slot(int i) => slots[i]; public Item Throwable => lastThrow;
    public float HookLeft => Mathf.Max(0, nextGrapple - Time.time); public float UseFrac => useAt < 0 ? 0 : Mathf.Clamp01((Time.time - useAt) / Royale.UseTime(held)); public float HelpFrac => helpAt < 0 ? 0 : Mathf.Clamp01((Time.time - helpAt) / Royale.HELP_TIME); public float LandedHard => landedHard;
    static bool Down => G.Royale && G.Me != null && G.Me.knocked; bool Busy => gliding || Down;

    /// Called when a match starts, however it was before
    void FreshRoyale() { gliding = G.Royale; if (glider) Destroy(glider); if (gliding && G.Me != null) { glider = RoyaleModels.Glider(transform, G.TeamColors[Mathf.Clamp(G.Me.team, 0, G.MAX_TEAMS - 1)]); foreach (var c in glider.GetComponentsInChildren<Collider>()) Destroy(c); } slots[0] = slots[1] = Item.Bat; useAt = helpAt = -1; helpId = -1; nextGrapple = 0; canHelp = null; canOpen = null; canSwap = null; prevVy = 0; }
    public void GotUp() { equipAt = Time.time; }
    void Glide(Vector3 wish, float dt) {
        var v = rb.linearVelocity; var flat = Vector3.MoveTowards(new Vector3(v.x, 0, v.z), wish * Royale.GLIDE_SPEED, 26 * dt); v = new Vector3(flat.x, Mathf.MoveTowards(v.y, crouchHeld ? -Royale.GLIDE_DIVE : -Royale.GLIDE_FALL, 45 * dt), flat.z); rb.useGravity = false; prevVy = v.y; rb.linearVelocity = v;
    }
    /// Feet on something. speed: how fast downwards
    void TouchDown(float speed) {
        if (gliding) { gliding = false; if (glider) Destroy(glider); Sfx.Play2D("glide"); equipAt = Time.time; Net.ToServer(Msg.Landed, 0f); }
        else if (speed > Royale.FALL_SAFE) { landedHard = Time.time; Sfx.Play2D("hardland"); Net.ToServer(Msg.Landed, speed); }
    }

    /// Which gun is in which slot. Runs before anything else looks at what you hold.
    void Slots(PlayerInfo me) {
        for (int s = 0; s < 2; s++) if (slots[s] != Item.Bat && me.items[(int)slots[s]] <= 0) slots[s] = Item.Bat;
        for (int i = 0; i < G.ITEMS; i++) {
            var g = (Item)i; if (me.items[i] <= 0 || G.Gun(g) == null || slots[0] == g || slots[1] == g) continue; int s = slots[0] == Item.Bat ? 0 : slots[1] == Item.Bat ? 1 : -1; if (s < 0) break; slots[s] = g; mags[i] = G.Gun(g).mag;
            if (G.Gun(held) != null && me.items[(int)held] <= 0 || held == Item.Bat && slots[1 - s] == Item.Bat) Select(g); // swapped, or your first one
        }
        if (me.items[(int)lastThrow] <= 0) for (var i = Item.Frag; i <= Item.SheepBomb; i++) if (me.items[(int)i] > 0) { lastThrow = i; break; }
        if (gliding && !me.gliding) TouchDown(0); // the host says that was long enough
        if (held != Item.Bat && me.items[(int)held] <= 0) { swallow = true; /* that click was for the potion, not for the gun */ Select(slots[0] != Item.Bat ? slots[0] : slots[1]); }
    }
    void SelectRoyale(PlayerInfo me) {
        bool Has(Item i) => i != Item.Bat && me.items[(int)i] > 0; if (useAt >= 0 && !Royale.Heals(held)) StopUse();
        if (Keys.Down(Act.Bat)) Select(Item.Bat); if (Keys.Down(Act.Gun) && Has(slots[0])) Select(slots[0]); if (Keys.Down(Act.Wool) && Has(slots[1])) Select(slots[1]);
        for (int k = 0; k < 3; k++) if (Keys.Down(Act.Frag + k) && Has(Item.Bandage + k)) Select(Item.Bandage + k);
        if (Keys.Down(Act.SheepBomb)) { if (!Royale.Throws(held)) { if (Has(lastThrow)) Select(lastThrow); } else for (int n = 1; n < 4; n++) { var i = Item.Frag + ((int)held - (int)Item.Frag + n) % 4; if (Has(i)) { Select(lastThrow = i); break; } } }
        int step = (Keys.Down(Act.NextItem) ? 1 : 0) - (Keys.Down(Act.PrevItem) ? 1 : 0); if (step == 0) return;
        var own = new List<Item> { Item.Bat }; foreach (var s in slots) if (Has(s)) own.Add(s); for (var i = Item.Bandage; i <= Item.Big; i++) if (Has(i)) own.Add(i); for (var i = Item.Frag; i <= Item.SheepBomb; i++) if (Has(i)) own.Add(i);
        var to = own[(Mathf.Max(0, own.IndexOf(held)) + step + own.Count) % own.Count]; if (Royale.Throws(to)) lastThrow = to; Select(to);
    }
    void StopUse() { if (useAt < 0) return; useAt = -1; Net.ToServer(Msg.Use, -1, false); }
    /// Hold to drink or bandage. Let go and it was for nothing.
    void HealInput(bool hold) {
        var me = G.Me; int i = (int)held; if (!hold || !Royale.CanUse(me, held)) { if (hold && useAt < 0 && Time.time > nextFire[i]) { nextFire[i] = Time.time + .8f; Sfx.Play2D("nope"); } StopUse(); return; }
        if (useAt < 0) { if (Time.time < nextFire[i]) return; useAt = Time.time; Net.ToServer(Msg.Use, i, false); Sfx.Play2D(held == Item.Bandage ? "bandage" : "drink"); return; }
        if (UseFrac >= 1) { useAt = -1; nextFire[i] = Time.time + .5f; Net.ToServer(Msg.Use, i, true); Sfx.Play2D("healed"); }
    }

    /// Finds what the use key is for, and does it.
    void UseKey(PlayerInfo me) {
        var at = transform.position; if (Time.time > nextLook) {
            nextLook = Time.time + .06f; canHelp = null; canOpen = null; canSwap = null; float best = Royale.HELP_DIST;
            if (!Busy) {
                foreach (var p in G.players.Values) if (p != me && p.team == me.team && p.alive && p.knocked) { float d = (p.pos - at).magnitude; if (d < best && Royale.Reach(cam.transform.position, p.pos, null)) { best = d; canHelp = p; } }
                if (canHelp == null) { best = 2.8f; foreach (var b in Royale.boxes.Values) { float d = (b.pos - at).magnitude; if (!b.open && Time.time > b.landAt && d < best && Royale.Reach(cam.transform.position, b.pos, b.go ? b.go.transform : null)) { best = d; canOpen = b; } } }
                if (canHelp == null && canOpen == null) { best = .75f; foreach (var x in Royale.things.Values) { var to = x.pos + Vector3.up * .4f - cam.transform.position; if ((x.pos - at).sqrMagnitude > 9 || !Royale.Swaps(me, x.item)) continue; float dot = Vector3.Dot(to.normalized, cam.transform.forward); if (dot > best && Royale.Reach(cam.transform.position, x.pos, null)) { best = dot; canSwap = x; } } }
            }
        }
        bool held_ = active && !UI.WheelOpen && Keys.Held(Act.Shop), down = active && !UI.WheelOpen && Keys.Down(Act.Shop);
        if (helpAt >= 0 && (!held_ || canHelp == null || canHelp.id != helpId)) { helpAt = -1; helpId = -1; Net.ToServer(Msg.Revive, 0, false); }
        if (held_ && helpAt < 0 && canHelp != null) { helpAt = Time.time; helpId = canHelp.id; Net.ToServer(Msg.Revive, helpId, true); }
        if (!down || canHelp != null) return; if (canOpen != null) Net.ToServer(Msg.OpenChest, canOpen.id); else if (canSwap != null) Net.ToServer(Msg.Loot, canSwap.id, (int)(G.Gun(held) != null ? held : lastGun)); nextLook = 0;
    }
    public void TestUse(bool on) { testUse = on; } bool testUse;
}
