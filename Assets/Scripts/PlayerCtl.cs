using System.Collections.Generic;
using UnityEngine;

public partial class PlayerCtl : MonoBehaviour {
    public static PlayerCtl I;
    public static float sens = 2f;
    public Rigidbody rb; public Camera cam;
    public float yaw, pitch; public Item held = Item.Pistol;
    public bool grappling; public Vector3 hook;
    public int ammo; public bool reloading; public float reloadFrac; public bool scoped; public float spreadNow;
    public bool nearShop; public float hitmarkerUntil; public bool hitmarkerHead;

    const int MASK = ~(1 << 2);
    const float RUN = 7.5f, JUMP = 8.6f; public const float EYE = 1.6f, LOW_EYE = 1f, LOW_HEAD = .86f, TALL = 1.8f, SMALL = 1.2f; public static float FOV = 85f; // sens and FOV are set in the settings menu
    static readonly Item[] Best = { Item.Ram, Item.Rifle, Item.Smg, Item.Ewezi, Item.Cannon, Item.Shears, Item.Shotgun, Item.Sniper, Item.Pistol };
    static readonly Vector3Int[] Sides = { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };

    readonly int[] mags = new int[G.ITEMS]; readonly float[] nextFire = new float[G.ITEMS];
    bool alive = true, fell, released, active, swallow, charging, grounded, jumpHeld, walkHeld, crouchHeld;
    Vector2 move; Vector3 groundN = Vector3.up;
    const float JUMP_MEMORY = .1f; float jumpUntil = -9; // a wheel notch lasts one frame, so the next physics steps get to see it too
    float lastGround = -9, lastJump = -9, slideUntil, prevVy, ropeLen, nextGrapple, dip;
    float sprayIdx, lastShot = -9, reloadStart, chargeStart, swingAt = -9, vmKick, bobT, equipAt;
    Vector2 punch, punchTarget, sway; // x = pitch, y = yaw
    Transform vmRoot; GameObject vm; GunRig rig; Item vmItem, lastGun = Item.Pistol; int vmTier, gunTier; LineRenderer rope;

    public static void Create() {
        if (I) return;
        foreach (var c in Camera.allCameras) { var l = c.GetComponent<AudioListener>(); if (l) l.enabled = false; c.enabled = false; }
        new GameObject("LocalPlayer").AddComponent<PlayerCtl>();
    }

    void Awake() {
        I = this; gameObject.layer = 2;
        var col = body = gameObject.AddComponent<CapsuleCollider>(); col.radius = .4f; col.height = TALL; col.center = Vector3.up * TALL / 2;
        col.sharedMaterial = new PhysicsMaterial("Slippy") { dynamicFriction = 0, staticFriction = 0, bounciness = 0, frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum };
        rb = gameObject.AddComponent<Rigidbody>(); rb.mass = 70; rb.linearDamping = 0; rb.freezeRotation = true; rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var co = new GameObject("PlayerCam"); co.transform.SetParent(transform, false); co.transform.localPosition = Vector3.up * EYE; co.tag = "MainCamera";
        cam = co.AddComponent<Camera>(); cam.nearClipPlane = .03f; cam.farClipPlane = 600; cam.fieldOfView = FOV; co.AddComponent<AudioListener>();
        vmRoot = new GameObject("Viewmodel").transform; vmRoot.SetParent(co.transform, false);
        rope = new GameObject("Rope").AddComponent<LineRenderer>(); rope.sharedMaterial = G.Mat(new Color(.55f, .38f, .2f));
        rope.useWorldSpace = true; rope.positionCount = 2; rope.startWidth = .03f; rope.endWidth = .06f; rope.enabled = false;
        ResetAmmo();
    }
    void OnDestroy() { if (self) Destroy(self.gameObject); if (rope) Destroy(rope.gameObject); if (I == this) I = null; Keys.Grab(false); }

    // ---------- public API ----------
    public bool HandsShown => vmRoot.gameObject.activeSelf; public void HideHands(bool h) => vmRoot.localScale = h ? Vector3.zero : Vector3.one; // for photos
    public void Teleport(Vector3 p) {
        Drop(); p = Fit(p); transform.position = p; rb.position = p;
        if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        prevVy = 0; if (G.map != null && p.y > G.map.voidY) fell = false;
    }
    public void Knock(Vector3 v) {
        if (!alive || rb.isKinematic || gliding) return;
        rb.linearVelocity += v; slideUntil = Time.time + .3f; lastGround = -9;
    }
    public void SetAlive(bool a) {
        if (a || alive) { Watch(null); diedAt = Time.time; } alive = a; Drop(); charging = false; reloading = false; scoped = false; punch = punchTarget = Vector2.zero; sprayIdx = 0;
        if (!a && !rb.isKinematic) rb.linearVelocity = Vector3.zero;
        rb.isKinematic = !a; vmRoot.gameObject.SetActive(a); SetCrouch(false); low = 0; useAt = helpAt = -1; if (!a) { gliding = false; if (glider) Destroy(glider); }
        if (a) { fell = false; cam.transform.localPosition = Vector3.up * EYE; }
    }
    public void ResetAmmo() {
        for (int i = 0; i < mags.Length; i++) { var g = G.Gun((Item)i); mags[i] = g != null ? g.mag : 0; }
        reloading = false; reloadFrac = 0; ammo = mags[(int)held]; FreshRoyale(); // everyone starts in the air there
    }

    // ---------- per frame ----------
    void Update() {
        if (G.map == null || G.phase == Phase.Menu) { active = false; released = false; move = Vector2.zero; crouchHeld = false; Keys.Grab(false); Drop(); ThirdPerson(null); vmRoot.gameObject.SetActive(false); return; }
        if (!G.Royale || G.phase != Phase.Playing || Royale.stage < 0) cam.backgroundColor = G.map.sky; // the fog has its own
        bool can = G.phase == Phase.Playing && !G.shopOpen;
        bool was = !released; released = UI.Paused;
        bool locked = can && !released; Keys.Grab(locked);
        bool hands = G.phase == Phase.Playing && (alive ? !BodyShown && !Busy : watching != null && !watching.knocked && !watching.gliding); if (vmRoot.gameObject.activeSelf != hands) vmRoot.gameObject.SetActive(hands); // no giant bat in the lobby
        var me = G.Me;
        active = locked && alive && me != null;
        if (!active || UI.WheelOpen) swallow = true; else if (!Keys.Held(Act.Fire)) swallow = false;
        if (!active) jumpUntil = -9; else if (Keys.Rolled(Act.Jump)) jumpUntil = Time.time + JUMP_MEMORY;

        if (!alive) {
            ThirdPerson(null); nearShop = false; bool click = locked && was && Time.time > diedAt + DEATH_LOOK; // was: the click that grabs the cursor back doesn't count
            if (click && Keys.Tap(KeyCode.Mouse0)) Cycle(1); else if (click && Keys.Tap(KeyCode.Mouse1)) Cycle(-1); return;
        }
        nearShop = false;
        foreach (var s in G.map.shop) if ((s - transform.position).sqrMagnitude < 25) nearShop = true;
        if (!fell && G.phase == Phase.Playing && transform.position.y < G.map.voidY) { fell = true; Net.ToServer(Msg.Fell); }

        move = Vector2.zero; jumpHeld = walkHeld = crouchHeld = false; Vector2 look = Vector2.zero;
        if (active) {
            move = new Vector2((Keys.Held(Act.Right) ? 1 : 0) - (Keys.Held(Act.Left) ? 1 : 0), (Keys.Held(Act.Forward) ? 1 : 0) - (Keys.Held(Act.Back) ? 1 : 0));
            jumpHeld = Keys.Held(Act.Jump); walkHeld = Keys.Held(Act.Walk); crouchHeld = Keys.Held(Act.Crouch) || Down;
            if (Hands != null) (move, crouchHeld, jumpHeld) = Hands.Value;
            look = Keys.Look * sens * (cam.fieldOfView / FOV); if (UI.WheelOpen) look = Vector2.zero;
            yaw = Mathf.Repeat(yaw + look.x, 360); pitch = Mathf.Clamp(pitch - look.y, -89, 89);
        }
        UpdateRecoil();
        cam.transform.rotation = Quaternion.Euler(Mathf.Clamp(pitch + punch.x, -89.5f, 89.5f), yaw + punch.y, 0);
        dip = Mathf.Lerp(dip, 0, Time.deltaTime * 9); low = Mathf.MoveTowards(low, crouched ? 1 : 0, Time.deltaTime / .15f); cam.transform.localPosition = Vector3.up * (Mathf.Lerp(EYE, LOW_EYE, Mathf.SmoothStep(0, 1, low)) - dip * (1 - low * .6f));

        if (me != null) {
            if (G.Royale) { Slots(me); UseKey(me); } else if (held != Item.Bat && me.items[(int)held] <= 0) Select(me.items[(int)lastGun] > 0 ? lastGun : BestGun(me));
            if (me.emote >= 0 && (me.hp < emoteHp || grappling || Down || (active && !UI.WheelOpen && (move != Vector2.zero || jumpHeld || Time.time < jumpUntil || Keys.Down(Act.Crouch) || Keys.Down(Act.Fire) || Keys.Down(Act.Grapple) || Keys.Down(Act.Scope) || Keys.Down(Act.Reload) || Keys.Down(Act.Bat) || Keys.Down(Act.Gun))))) Emotes.Stop();
            emoteHp = me.hp; if (active && UI.WheelOpen) { charging = false; scoped = false; StopUse(); } else if (active && !Busy && helpAt < 0) { if (G.Royale) SelectRoyale(me); else SelectInput(me); GrappleInput(me); WeaponInput(); }
            else { charging = false; scoped = false; StopUse(); Drop(); }
        }
        UpdateReload();
        var gun = G.Gun(held); spreadNow = gun != null ? Spread(gun) : 0; ammo = mags[(int)held];

        float zoom = scoped && gun != null ? gun.zoom : 1;
        float baseFov = FOV + Mathf.Clamp((HSpeed() - RUN) * .9f, 0, 14);
        float want = zoom > 1 ? 2 * Mathf.Atan(Mathf.Tan(FOV * .5f * Mathf.Deg2Rad) / zoom) * Mathf.Rad2Deg : baseFov;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, want, 1 - Mathf.Exp(-Time.deltaTime * (zoom > 1 ? 25 : 10)));
        if (me != null && G.phase == Phase.Playing) Body(me); ThirdPerson(me);
        UpdateViewmodel(look, G.Me, held, grounded ? Mathf.Clamp01(HSpeed() / RUN) : 0);
    }
    // ---------- emoting: step outside and look at yourself ----------
    Transform self; Doll selfDoll; Emoter selfEmote; string selfSkin; int selfTeam; float bodyYaw; int emoteHp; public bool BodyShown => self && self.gameObject.activeSelf; public float BodyYaw => BodyShown ? bodyYaw : yaw;
    /// Your own sheep, for emotes and for when you die. Made as soon as you're in the match, so it doesn't take time when it's needed.
    void Body(PlayerInfo me) {
        if (self && selfSkin == me.skin && selfTeam == me.team) return; if (self) Destroy(self.gameObject); self = new GameObject("Self").transform; selfDoll = Doll.Make(Models.Root("Vis", self).transform, G.TeamColors[Mathf.Clamp(me.team, 0, G.MAX_TEAMS - 1)], me.id, me.skin, true);
        selfEmote = new Emoter(selfDoll); selfSkin = me.skin; selfTeam = me.team; foreach (var t in self.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2; self.gameObject.SetActive(false);
    }
    /// You died: your body tumbles away in front of you, if there's room.
    public void Fall(PlayerInfo me, Vector3 vel) {
        Body(me); var turn = Quaternion.Euler(0, BodyYaw, 0); var f = turn * Vector3.forward; if (!BodyShown) { selfDoll.Rest(); float room = Physics.SphereCast(transform.position + Vector3.up, .35f, f, out var h, 1.3f, MASK, QueryTriggerInteraction.Ignore) ? h.distance : 1.3f; self.SetPositionAndRotation(transform.position + f * room + (crouched ? Vector3.up * .3f : Vector3.zero), crouched ? turn * Quaternion.Euler(75, 0, 0) : turn); }
        Ragdoll.Drop(selfDoll, vel * .6f + f * 4.5f);
    }
    void ThirdPerson(PlayerInfo me) {
        bool on = alive && G.phase == Phase.Playing && me != null && me.emote >= 0; if (!on) { if (BodyShown) { selfEmote.End(); self.gameObject.SetActive(false); vmRoot.gameObject.SetActive(alive); equipAt = Time.time; } return; }
        Body(me);
        if (!BodyShown) { bodyYaw = yaw; self.gameObject.SetActive(true); vmRoot.gameObject.SetActive(false); }
        self.SetPositionAndRotation(transform.position, Quaternion.Euler(0, bodyYaw, 0)); selfEmote.Tick(me.emote, me.emoteAt);
        var q = Quaternion.Euler(Mathf.Clamp(pitch + 8, -35, 80), yaw, 0); var from = transform.position + Vector3.up * 1.35f; var back = q * Vector3.back; float far = Physics.SphereCast(from, .2f, back, out var h, 4, MASK, QueryTriggerInteraction.Ignore) ? Mathf.Max(h.distance, .6f) : 4; cam.transform.SetPositionAndRotation(from + back * far, q);
    }
    void LateUpdate() {
        if (!alive && G.map != null && G.phase == Phase.Playing) Spectate();
        else if (!alive && watching != null) Watch(null);
        rope.enabled = grappling && alive;
        if (rope.enabled) { rope.SetPosition(0, cam.transform.TransformPoint(-.28f, -.3f, .45f)); rope.SetPosition(1, hook); }
    }
    // ---------- spectating: after a beat on your own death, look out of a teammate's eyes. Left click next, right click previous ----------
    const float DEATH_LOOK = 1; float diedAt = -9; int watchId = -1; public PlayerInfo watching;
    /// Living teammates. Once you're out for good and so is your team, everyone who is left.
    public static List<PlayerInfo> Watchable() {
        var l = new List<PlayerInfo>(); var me = G.Me; if (me == null) return l;
        foreach (var p in G.players.Values) if (p != me && p.alive && p.avatar && p.team == me.team) l.Add(p);
        if (l.Count == 0 && me.eliminated) foreach (var p in G.players.Values) if (p != me && p.alive && p.avatar) l.Add(p);
        l.Sort((a, b) => a.id - b.id); return l;
    }
    public void Cycle(int d) {
        var l = Watchable(); if (l.Count == 0) { Watch(null); return; }
        int at = l.FindIndex(p => p.id == watchId); if (at >= 0) at = (at + d + l.Count) % l.Count; else { at = l.FindIndex(p => p.id > watchId); if (at < 0) at = 0; } // they're gone: whoever comes after them
        if (watching != null && l.Count > 1) Sfx.Play2D("swish"); Watch(l[at]);
    }
    void Watch(PlayerInfo p) {
        if (p == watching) return; if (watching != null && watching.avatar) watching.avatar.Hide(false);
        watching = p; watchId = p?.id ?? -1; scoped = false; vmKick = 0; swingAt = -9; charging = false; sway = Vector2.zero; equipAt = Time.time; vmRoot.gameObject.SetActive(alive || p != null);
    }
    void Spectate() { // LateUpdate, so the player being watched has already moved this frame
        if (Time.time < diedAt + DEATH_LOOK) return;
        if (watching == null || !Watchable().Contains(watching)) { int old = watchId; Cycle(1); if (watching != null && !watching.alive) Watch(null); if (watching == null) { watchId = old; Orbit(); return; } }
        var a = watching.avatar; a.Hide(true); cam.transform.SetPositionAndRotation(a.Eye, a.View);
        var g = G.Gun(watching.held); scoped = watching.scoped && g != null && g.zoom > 1; spreadNow = 1.2f; vmKick = Mathf.Lerp(vmKick, 0, Time.deltaTime * 12); dip = 0;
        float want = scoped ? 2 * Mathf.Atan(Mathf.Tan(FOV * .5f * Mathf.Deg2Rad) / g.zoom) * Mathf.Rad2Deg : FOV; cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, want, 1 - Mathf.Exp(-Time.deltaTime * 25));
        UpdateViewmodel(Vector2.zero, watching, watching.held, Mathf.Clamp01(a.Speed / RUN));
    }
    /// Someone fired, swung or threw. If we're watching them, move their hands too. Returns where the shot should seem to come from.
    public Vector3 WatchedShot(int id, Item i, Vector3 from) {
        if (watching == null || watching.id != id) return from; var g = G.Gun(i); if (g == null) { swingAt = Time.time; return from; }
        vmKick = Mathf.Min(vmKick + .35f + g.kick * .15f, 1.3f); return FromGun(i, scoped ? cam.transform.TransformPoint(0, -.12f, .5f) : vmRoot.TransformPoint(0, .05f, .5f));
    }
    /// Works the gun in your hands. Returns where the shot should seem to come from: its muzzle, if you can see it.
    Vector3 FromGun(Item i, Vector3 other) { if (!rig || rig.item != i) return other; rig.Fire(); return scoped ? other : rig.Muzzle; }
    void Orbit() {
        Vector3 c = Vector3.zero; foreach (var s in G.map.spawn) c += s / G.map.spawn.Length;
        if (G.Royale) { Royale.Fog(out c, out _); c.y = G.map.height(c.x, c.z) + 4; } float r = G.Royale ? 45 : 20; if (!G.Royale) foreach (var s in G.map.spawn) r = Mathf.Max(r, Vector3.Distance(s, c) * .9f);
        float a = Time.time * .12f;
        cam.transform.position = c + new Vector3(Mathf.Cos(a) * r, r * .65f + 6, Mathf.Sin(a) * r);
        cam.transform.LookAt(c); cam.fieldOfView = 65;
    }
    public bool Grounded => grounded;
    float HSpeed() { var v = rb.linearVelocity; v.y = 0; return v.magnitude; }

    // ---------- crouching: a shorter body with the feet where they were, so it never lifts you onto anything ----------
    CapsuleCollider body; bool crouched; float low, landed; static readonly Collider[] inWay = new Collider[4]; // low: how far down the eyes are, 0-1
    public bool Crouched => crouched;
    void SetCrouch(bool c) { if (c == crouched) return; crouched = c; body.height = c ? SMALL : TALL; body.center = Vector3.up * body.height / 2; if (c) Emotes.Stop(); }
    /// Nothing solid from one height above the feet to another. A hair thinner than the body, so a wall you lean on doesn't count.
    static bool Clear(Vector3 feet, float from, float to) { const float R = .385f; return Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (from + R), feet + Vector3.up * (to - R), R, inWay, MASK, QueryTriggerInteraction.Ignore) == 0; }
    public bool RoomToStand => !crouched || Clear(rb.position, SMALL - .8f, TALL);
    void Crouching() { var me = G.Me; bool want = crouchHeld && (me == null || me.emote < 0); if (want) SetCrouch(true); else if (crouched && RoomToStand) SetCrouch(false); }
    /// Someone put a block there. If it's on our head and there's room below it, duck instead of being pushed out.
    public void Duck(Vector3Int cell) {
        var d = G.CellCenter(cell) - transform.position; if (d.sqrMagnitude > 16) return; Physics.SyncTransforms(); if (!alive || crouched || G.phase != Phase.Playing) return;
        const float H = G.CELL * .49f; float under = d.y - H; if (Mathf.Abs(d.x) < H + .36f && Mathf.Abs(d.z) < H + .36f && under < TALL - .02f && under > SMALL) SetCrouch(true);
    }
    /// Arriving somewhere too low to stand (a pearl in a tunnel): crouch there, on the floor if need be.
    Vector3 Fit(Vector3 p) {
        if (!alive || G.phase != Phase.Playing || Clear(p, .1f, TALL)) return p; if (Clear(p, .1f, SMALL)) { SetCrouch(true); return p; }
        if (Physics.Raycast(p + Vector3.up * .05f, Vector3.down, out var h, 1.2f, MASK, QueryTriggerInteraction.Ignore) && Clear(h.point, .1f, SMALL)) { SetCrouch(true); return h.point + Vector3.up * .02f; } return p;
    }

    // ---------- movement ----------
    float Boots() { var me = G.Me; return me != null && me.team >= 0 && me.team < 4 ? 1 + .08f * G.teams[me.team].boots : 1; }

    void FixedUpdate() {
        if (G.map == null || G.phase == Phase.Menu) { rb.useGravity = false; if (!rb.isKinematic) rb.linearVelocity = Vector3.zero; return; }
        if (!alive || rb.isKinematic) return;
        rb.useGravity = true; Crouching();
        float dt = Time.fixedDeltaTime, now = Time.time; Vector3 v = rb.linearVelocity;
        bool was = grounded; grounded = false; groundN = Vector3.up;
        if (now > lastJump + .12f && Physics.SphereCast(rb.position + Vector3.up * .6f, .36f, Vector3.down, out var gh, .32f, MASK, QueryTriggerInteraction.Ignore) && gh.normal.y > .65f && v.y < 4) {
            grounded = true; groundN = gh.normal; lastGround = now;
            if (!was && G.Royale) TouchDown(-prevVy); if (!was) landed = now; if (!was && prevVy < -4) dip = Mathf.Min(-prevVy * .016f, .28f);
        }
        float boots = Boots(), max = RUN * boots * (Down ? .22f : walkHeld || crouched || useAt >= 0 || helpAt >= 0 ? .5f : 1) * (scoped ? .55f : 1);
        Vector3 wish = Quaternion.Euler(0, yaw, 0) * new Vector3(move.x, 0, move.y); if (wish.sqrMagnitude > 1) wish.Normalize(); if (gliding) { Glide(wish, dt); return; }

        if ((jumpHeld || now < jumpUntil) && now - lastGround < .1f && now > lastJump + .2f && !Down && (!crouched || now > landed + .25f && RoomToStand)) { // crouched: no hopping on straight after landing, or it would be a way to run while small
            v.y = Mathf.Max(v.y, 0) + JUMP * Mathf.Sqrt(boots); // no friction on this tick, so bhop keeps speed
            v.y = Mathf.Min(v.y, JUMP * 1.4f); lastJump = now; lastGround = jumpUntil = -9; grounded = false; Sfx.Play2D("jump");
        }
        if (grounded && !grappling && now > slideUntil) {
            var flat = Vector3.ProjectOnPlane(v, groundN); float sp = flat.magnitude;
            float drop = Mathf.Max(sp, 2.5f) * 6.5f * dt;
            v -= flat; flat *= sp > .001f ? Mathf.Max(sp - drop, 0) / sp : 0; v += flat;
            var w = Vector3.ProjectOnPlane(wish, groundN).normalized * wish.magnitude;
            v = Accel(v, w, max, max, 11, dt);
            v -= Vector3.ProjectOnPlane(Physics.gravity, groundN) * dt; // do not slide down slopes
        } else v = Accel(v, wish, 1f, max, 14, dt);

        if (grappling) {
            Vector3 to = hook - (rb.position + Vector3.up * 1.2f); float d = to.magnitude; Vector3 n = d > .01f ? to / d : Vector3.up;
            if (G.Royale && (d < 2.5f || now > hookAt + Royale.HOOK_TIME)) Drop(); if (d > 1.8f) v += n * (G.Royale ? Royale.HOOK_PULL : 38) * dt; else v *= 1 - 3 * dt;
            ropeLen = Mathf.Min(ropeLen, d + .5f);
            float along = Vector3.Dot(v, n); if (d >= ropeLen && along < 0) v -= n * along;
            v = Vector3.ClampMagnitude(v, G.Royale ? Royale.HOOK_MAX : 34);
        }
        if (unhooked) { unhooked = false; if (G.Royale) v.y = Mathf.Min(v.y, Royale.HOOK_UP); } // or a yank up a tower throws you over it and to your death
        prevVy = v.y; rb.linearVelocity = v;
    }
    // Arena-style acceleration: cap limits only speed along the wish direction, which makes air strafing work
    static Vector3 Accel(Vector3 v, Vector3 wish, float cap, float speed, float accel, float dt) {
        float m = wish.magnitude; if (m < .01f) return v; Vector3 dir = wish / m;
        float add = cap * m - Vector3.Dot(v, dir); if (add <= 0) return v;
        return v + dir * Mathf.Min(accel * speed * dt, add);
    }

    void GrappleInput(PlayerInfo me) {
        bool sniper = G.Gun(held) is GunStats hg && hg.zoom > 1; // then a key that does both only scopes
        bool down = sniper ? Keys.Down(Act.Grapple, Act.Scope) : Keys.Down(Act.Grapple), hold = sniper ? Keys.Held(Act.Grapple, Act.Scope) : Keys.Held(Act.Grapple);
        if (grappling && !hold) Drop();
        if (down && !grappling && me.items[(int)Item.Grapple] > 0 && Time.time > nextGrapple) {
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var h, 45, MASK, QueryTriggerInteraction.Ignore)) {
                StopUse(); hook = h.point; grappling = true; ropeLen = h.distance + .5f; Sfx.Play2D("grapple"); hookAt = Time.time; if (G.Royale) { rb.linearVelocity += (hook - cam.transform.position).normalized * Royale.HOOK_KICK + Vector3.up * 3; lastGround = -9; slideUntil = Time.time + .2f; }
            } else { nextGrapple = Time.time + .25f; Sfx.Play2D("nope"); }
        }
    }
    bool unhooked; void Drop() { unhooked |= grappling; if (grappling) nextGrapple = G.Royale ? hookAt + Royale.HOOK_WAIT : Time.time + .3f; grappling = false; }

    // ---------- weapons ----------
    public Item GunSlot => lastGun;
    static Item BestGun(PlayerInfo me) { foreach (var i in Best) if (me.items[(int)i] > 0) return i; return Item.Bat; }
    void Select(Item i) {
        if (i == held) return; StopUse();
        held = i; if (G.Gun(i) != null) lastGun = i; reloading = false; reloadFrac = 0; scoped = false; charging = false; sprayIdx = 0; equipAt = Time.time;
        nextFire[(int)i] = Mathf.Max(nextFire[(int)i], Time.time + .3f); Sfx.Play2D("equip");
    }
    void SelectInput(PlayerInfo me) {
        // Fixed slots: melee, gun (again to cycle the ones you own), five utility
        int tier = G.RangedLevel(me); if (tier > gunTier) { lastGun = G.Ranged[tier - 1]; if (gunTier > 0 && G.Gun(held) != null) Select(lastGun); } gunTier = tier;
        if (me.items[(int)lastGun] <= 0) lastGun = G.Ranged[tier - 1];
        if (Keys.Down(Act.Bat)) Select(Item.Bat);
        if (Keys.Down(Act.Gun)) {
            if (me.items[(int)lastGun] <= 0) { } else if (G.Gun(held) == null) Select(lastGun);
            else { int at = System.Array.IndexOf(G.Ranged, held); for (int n = 1; n < G.Ranged.Length; n++) { var g = G.Ranged[(at - n + G.Ranged.Length) % G.Ranged.Length]; if (me.items[(int)g] > 0) { Select(g); break; } } }
        }
        for (int k = 0; k < 5; k++) if (Keys.Down(Act.Wool + k) && me.items[(int)Item.Wool + k] > 0) Select(Item.Wool + k);
        int step = (Keys.Down(Act.NextItem) ? 1 : 0) - (Keys.Down(Act.PrevItem) ? 1 : 0); if (step == 0) return;
        var own = new List<Item> { Item.Bat }; if (me.items[(int)lastGun] > 0) own.Add(lastGun); for (var i = Item.Wool; i < Item.Grapple; i++) if (me.items[(int)i] > 0) own.Add(i);
        int now = Mathf.Max(0, own.IndexOf(held)); Select(own[(now + step + own.Count) % own.Count]);
    }
    void WeaponInput() {
        bool hold = Keys.Held(Act.Fire) && !swallow || testUse, down = Keys.Down(Act.Fire) && !swallow; int hi = (int)held; float now = Time.time;
        var g = G.Gun(held);
        scoped = g != null && g.zoom > 1 && Keys.Held(Act.Scope) && !reloading;
        if (g != null) {
            if (Keys.Down(Act.Reload)) StartReload(g);
            if (reloading || now < nextFire[hi]) return;
            if (mags[hi] <= 0) { if (down) Sfx.Play2D("dry"); if (hold || now > lastShot + .4f) StartReload(g); return; }
            if (g.auto ? hold : down) FireGun(g);
        } else if (Royale.Heals(held)) HealInput(hold); else if (held == Item.Bat) { if (hold && now >= nextFire[hi]) { nextFire[hi] = now + G.MeleeOf(G.Me).rate; Swing(); } }
        else if (held == Item.Wool) { if (hold && now >= nextFire[hi]) { nextFire[hi] = now + .15f; PlaceWool(); } }
        else {
            if (down && now >= nextFire[hi]) { charging = true; chargeStart = now; Sfx.Play2D("charge"); }
            if (charging && !Keys.Held(Act.Fire)) {
                charging = false; nextFire[hi] = now + .6f; swingAt = now; Sfx.Play2D("throw");
                float power = Mathf.Lerp(.6f, 1.05f, (now - chargeStart) / .5f);
                Net.ToServer(Msg.Throw, hi, cam.transform.position + cam.transform.forward * .4f, cam.transform.forward * 22 * power + Vector3.up * 1.5f + rb.linearVelocity * .5f);
            }
        }
    }
    void StartReload(GunStats g) {
        if (reloading || mags[(int)held] >= g.mag) return;
        reloading = true; reloadStart = Time.time; scoped = false; Sfx.Play2D("reload");
    }
    void UpdateReload() {
        var g = G.Gun(held); if (!reloading || g == null) { reloadFrac = 0; return; }
        reloadFrac = Mathf.Clamp01((Time.time - reloadStart) / g.reload);
        if (reloadFrac >= 1) { mags[(int)held] = g.mag; reloading = false; reloadFrac = 0; sprayIdx = 0; }
    }
    float Spread(GunStats g) {
        float f = HSpeed() / RUN; f = f < .55f || crouched && f < .7f ? f * .25f : Mathf.Min(f, 1.5f); // walking is nearly as good as standing
        float s = g.spread + g.moveSpread * f + Mathf.Min(sprayIdx, 12) * .05f * g.kick;
        if (Time.time - lastGround > .1f) s += 3 + g.moveSpread;
        if (g.zoom > 1 && !scoped) s += 4;
        return s;
    }
    void UpdateRecoil() {
        var g = G.Gun(held); float gap = g != null ? 60 / g.rpm : .1f;
        if (Time.time > lastShot + Mathf.Min(gap * 1.25f, .3f) + .02f) {
            punchTarget = Vector2.Lerp(punchTarget, Vector2.zero, 1 - Mathf.Exp(-Time.deltaTime * 9)); sprayIdx = Mathf.MoveTowards(sprayIdx, 0, Time.deltaTime * 28);
        }
        punch = Vector2.Lerp(punch, punchTarget, 1 - Mathf.Exp(-Time.deltaTime * 35)); vmKick = Mathf.Lerp(vmKick, 0, Time.deltaTime * 12);
    }
    void FireGun(GunStats g) {
        int hi = (int)held; mags[hi]--; nextFire[hi] = Time.time + 60 / g.rpm;
        Vector3 from = cam.transform.position, first = Vector3.zero; float spread = Spread(g);
        var hits = new Dictionary<int, (float dmg, bool head, Vector3 dir)>(); Dictionary<int, float> heads = null; var beds = new Dictionary<int, float>();
        for (int p = 0; p < g.pellets; p++) {
            Vector2 r = Random.insideUnitCircle * spread; Vector3 dir = cam.transform.rotation * Quaternion.Euler(r.y, r.x, 0) * Vector3.forward, end = from + dir * g.range;
            if (Physics.Raycast(from, dir, out var h, g.range, MASK, QueryTriggerInteraction.Ignore)) {
                end = h.point; float low = g.pellets > 1 ? .25f : g.zoom > 1 ? 1 : .65f;
                float dmg = g.dmg * Mathf.Lerp(1, low, h.distance / Mathf.Min(g.range, 100));
                var av = h.collider.GetComponentInParent<Avatar3D>(); BedTag bed; SheepMob sheep;
                if (av) {
                    bool head = h.collider.name == "Head"; if (head) dmg *= g.head; if (head && G.Royale && g.pellets > 1) { heads ??= new Dictionary<int, float>(); heads.TryGetValue(av.id, out float hd); heads[av.id] = hd + dmg; }
                    hits.TryGetValue(av.id, out var old); hits[av.id] = (old.dmg + dmg, old.head || head, dir);
                } else if (bed = h.collider.GetComponentInParent<BedTag>()) { beds.TryGetValue(bed.team, out var o); beds[bed.team] = o + dmg * .35f; }
                else if (sheep = h.collider.GetComponentInParent<SheepMob>()) sheep.Whack(dir * 5 + Vector3.up * 2);
                else if (h.rigidbody && !h.rigidbody.isKinematic) h.rigidbody.AddForceAtPosition(dir * dmg * .3f, h.point, ForceMode.Impulse);
            }
            if (p == 0) first = end;
        }
        foreach (var k in hits) { float hd = 0; heads?.TryGetValue(k.Key, out hd); if (hd > 0 && k.Value.dmg - hd > .5f) { Net.ToServer(Msg.Hit, k.Key, k.Value.dmg - hd, false, (int)held, k.Value.dir); HitPlayer(k.Key, hd, true, Vector3.zero); } else HitPlayer(k.Key, k.Value.dmg, k.Value.head, k.Value.dir); } // some of a shotgun's pellets in the head: a helmet only stops those
        foreach (var k in beds) HitBed(k.Key, k.Value);
        Vector3 muzzle = scoped ? cam.transform.TransformPoint(0, -.12f, .5f) : vmRoot.TransformPoint(0, .05f, .5f);
        Fx.Shot(held, FromGun(held, muzzle), first); Net.ToServer(Msg.Fire, hi, muzzle, first);
        // learnable recoil: climbs for 8 shots, then sways left and right
        int n = Mathf.FloorToInt(sprayIdx);
        punchTarget.x -= g.kick * (n < 8 ? .9f : .12f); punchTarget.y += g.kick * (n < 3 ? .08f : Mathf.Sin((n - 3) * .42f) * .75f);
        sprayIdx += 1; lastShot = Time.time; vmKick = Mathf.Min(vmKick + .35f + g.kick * .15f, 1.3f);
    }
    void HitPlayer(int id, float dmg, bool head, Vector3 dir) {
        Net.ToServer(Msg.Hit, id, dmg, head, (int)held, dir);
        var me = G.Me; if (me != null && G.players.TryGetValue(id, out var t) && t.team == me.team) return;
        hitmarkerUntil = Time.time + .2f; hitmarkerHead = head; Sfx.Play2D(head ? "headshot" : "hit");
    }
    void HitBed(int team, float dmg) {
        var me = G.Me; if (me == null || me.team == team) return;
        Net.ToServer(Msg.HitBed, team, dmg); hitmarkerUntil = Time.time + .2f; hitmarkerHead = false; Sfx.Play2D("hitbed");
    }
    void Swing() {
        swingAt = Time.time; var mt = G.MeleeOf(G.Me); Vector3 f = cam.transform.forward; Sfx.Play2D("bat"); Net.ToServer(Msg.Fire, (int)Item.Bat, cam.transform.position, cam.transform.position + f * 2);
        if (!Physics.SphereCast(cam.transform.position - f * .3f, .3f, f, out var h, 3, MASK, QueryTriggerInteraction.Ignore)) return;
        punchTarget.x += 1.2f; lastShot = Time.time;
        var av = h.collider.GetComponentInParent<Avatar3D>(); if (av) { HitPlayer(av.id, mt.dmg, false, f); return; }
        var bt = h.collider.GetComponentInParent<BlockTag>(); if (bt) { Net.ToServer(Msg.HitBlock, bt.cell, 1f); Fx.Puff(h.point, Color.white, 5); Sfx.Play2D("hitwool"); return; }
        var bed = h.collider.GetComponentInParent<BedTag>(); if (bed) { HitBed(bed.team, mt.bed); return; }
        var sheep = h.collider.GetComponentInParent<SheepMob>(); if (sheep) { sheep.Whack(f * 16 + Vector3.up * 8); Net.ToServer(Msg.Shear); return; }
        if (h.rigidbody && !h.rigidbody.isKinematic) h.rigidbody.AddForceAtPosition(f * 12, h.point, ForceMode.Impulse);
    }

    // ---------- building ----------
    static bool Solid(Vector3Int c) => Physics.CheckBox(G.CellCenter(c), Vector3.one * G.CELL * .42f, Quaternion.identity, MASK, QueryTriggerInteraction.Ignore);
    static bool HasBlock(Vector3Int c) {
        foreach (var o in Physics.OverlapBox(G.CellCenter(c), Vector3.one * G.CELL * .3f, Quaternion.identity, MASK, QueryTriggerInteraction.Ignore)) if (o.GetComponentInParent<BlockTag>()) return true;
        return false;
    }
    public static bool InBody(Vector3Int c, Vector3 feet, bool low) => new Bounds(G.CellCenter(c), Vector3.one * G.CELL).Intersects(low ? new Bounds(feet + Vector3.up * .6f, new Vector3(.7f, 1f, .7f)) : new Bounds(feet + Vector3.up * .95f, new Vector3(.7f, 1.7f, .7f)));
    void PlaceWool() {
        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var h, 6, MASK, QueryTriggerInteraction.Ignore)) { TryPlace(G.ToCell(h.point + h.normal * .2f)); return; }
        Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        var step = Mathf.Abs(f.x) > Mathf.Abs(f.z) ? new Vector3Int(f.x > 0 ? 1 : -1, 0, 0) : new Vector3Int(0, 0, f.z > 0 ? 1 : -1);
        var c = G.ToCell(transform.position + Vector3.down * .3f);
        for (int i = 0; i < 4; i++, c += step) {
            if (Solid(c)) continue;
            foreach (var s in Sides) if (Solid(c + s)) { TryPlace(c); return; }
        }
    }
    void TryPlace(Vector3Int c) {
        if (HasBlock(c) || InBody(c, transform.position, crouched)) return;
        Net.ToServer(Msg.Place, c); swingAt = Time.time; Sfx.Play2D("place");
    }

    // ---------- viewmodel ----------
    void UpdateViewmodel(Vector2 look, PlayerInfo who, Item item, float sp) {
        int vt = G.LookTier(who, item);
        if (!vm || vmItem != item || vmTier != vt) {
            if (vm) Destroy(vm);
            vm = Models.Weapon(item, vmRoot, vt); vmItem = item; vmTier = vt; rig = vm ? vm.GetComponent<GunRig>() : null;
            if (vm) foreach (var c in vm.GetComponentsInChildren<Collider>()) { c.enabled = false; Destroy(c); }
            if (vm && item == Item.Wool) vm.transform.localScale = Vector3.one * .62f; else if (vm && item == Item.SheepBomb) { vm.transform.localScale = Vector3.one * .42f; vm.transform.localEulerAngles = new Vector3(0, -115, 0); } else if (vm && item == Item.Pearl) vm.transform.localScale = Vector3.one * .75f; // so they don't hide the view
        }
        if (vm && vm.activeSelf == scoped) vm.SetActive(!scoped);
        float dt = Time.deltaTime; bobT += dt * 11 * sp;
        sway = Vector2.Lerp(sway, Vector2.ClampMagnitude(look, 6), 1 - Mathf.Exp(-dt * 10));
        float dipR = 0; if (reloading && G.Gun(item) is GunStats gs) { float s = reloadFrac * gs.reload; dipR = Mathf.SmoothStep(0, 1, s / .22f) * Mathf.SmoothStep(0, 1, (gs.reload - s) / .2f + .15f); } // held up so you can see the magazine go in and out
        float eq = 1 - Mathf.Clamp01((Time.time - equipAt) / .25f);
        float st = (Time.time - swingAt) / .28f, sw = st < 1 ? Mathf.Sin(st * Mathf.PI) : 0, ch = charging ? Mathf.Clamp01((Time.time - chargeStart) / .5f) : 0;
        var pos = new Vector3(.26f, -.26f, .48f);
        pos += new Vector3(Mathf.Sin(bobT) * .014f * sp - sway.x * .006f, -Mathf.Abs(Mathf.Cos(bobT)) * .016f * sp - sway.y * .006f, 0);
        pos += new Vector3(-sw * .12f - dipR * .05f, -dipR * .015f - eq * .3f + ch * .08f - dip * .15f, -vmKick * .07f + sw * .2f - ch * .12f);
        float us = who == G.Me && useAt >= 0 ? Time.time - useAt : who != G.Me && who != null && who.usingItem ? .5f : -1, ub = us < 0 ? 0 : Mathf.SmoothStep(0, 1, us / .3f); bool wrap = item == Item.Bandage; // potions tip up to your mouth in gulps, bandages go round and round
        if (ub > 0) pos = Vector3.Lerp(pos, wrap ? new Vector3(.1f + Mathf.Cos(Time.time * 9) * .05f, -.2f + Mathf.Sin(Time.time * 9) * .05f, .44f) : new Vector3(.06f, -.15f + Mathf.Sin(Time.time * 11) * .012f, .36f), ub);
        vmRoot.localPosition = pos;
        vmRoot.localRotation = Quaternion.Euler(-vmKick * 7 - dipR * 22 + eq * 40 + sw * 65 - ch * 25 + sway.y, sway.x - sw * 25 - dipR * 24, -dipR * 26 - sway.x * 1.5f);
        if (ub > 0) vmRoot.localRotation *= Quaternion.Euler(wrap ? 0 : -58 * ub, 0, wrap ? Time.time * 200 * ub % 360 : 12 * ub);
        if (rig) { bool mine = who == G.Me; rig.Tick(mine && reloading ? reloadFrac : -1, mine && mags[(int)item] <= 0, mine ? rb.linearVelocity : Vector3.zero, !scoped); }
    }
}
