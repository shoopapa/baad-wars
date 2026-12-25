using UnityEngine;

// Every machine simulates its own copy; only the owner's machine reports what happened.
public class Projectile : MonoBehaviour {
    Item item; int ownerId; Rigidbody rb; Collider col; Collider[] ownerCols; GameObject blink; Material trailMat;
    float born, nextBaa, nextHop; bool done, grounded, ignoring;
    static PhysicsMaterial bouncy, dull;

    public static void Spawn(Item i, Vector3 pos, Vector3 vel, int ownerId) {
        var o = new GameObject("Projectile " + i); o.layer = 2; o.transform.position = pos;
        if (vel.sqrMagnitude > .01f) o.transform.rotation = Quaternion.LookRotation(vel);
        o.AddComponent<Projectile>().Init(i, vel, ownerId);
    }

    void Init(Item i, Vector3 vel, int owner) {
        item = i; ownerId = owner; born = Time.time; nextBaa = born + .3f;
        if (!bouncy) {
            bouncy = new PhysicsMaterial("bouncy") { bounciness = .55f, dynamicFriction = .5f, staticFriction = .5f, bounceCombine = PhysicsMaterialCombine.Maximum };
            dull = new PhysicsMaterial("dull") { bounciness = .15f, dynamicFriction = .3f, staticFriction = .3f };
        }
        var visual = Models.Weapon(i, transform);
        if (visual) foreach (var c in visual.GetComponentsInChildren<Collider>()) DestroyImmediate(c);
        var sc = gameObject.AddComponent<SphereCollider>(); sc.radius = i == Item.SheepBomb ? .28f : .13f; sc.sharedMaterial = i == Item.SheepBomb ? dull : bouncy; col = sc;
        rb = gameObject.AddComponent<Rigidbody>(); rb.mass = .5f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearVelocity = vel;
        if (i == Item.SheepBomb) rb.freezeRotation = true; else rb.angularVelocity = Random.insideUnitSphere * 12f;

        if (G.players.TryGetValue(owner, out var p) && p.avatar) ownerCols = p.avatar.GetComponentsInChildren<Collider>();
        else if (owner == G.myId && PlayerCtl.I) ownerCols = PlayerCtl.I.GetComponentsInChildren<Collider>();
        IgnoreOwner(true);

        if (i == Item.Frag || i == Item.SheepBomb) {
            blink = G.Prim(PrimitiveType.Sphere, transform, new Vector3(0, i == Item.Frag ? .15f : .65f, 0), Vector3.one * .13f, Color.red, false, default, 2f);
            blink.SetActive(false);
        }
        var tr = gameObject.AddComponent<TrailRenderer>(); tr.time = .3f; tr.startWidth = .14f; tr.endWidth = 0; tr.minVertexDistance = .1f;
        tr.sharedMaterial = trailMat = G.FadeMat(i == Item.Pearl ? new Color(.2f, .75f, .8f, .6f) : i == Item.Frag ? new Color(1f, .4f, .2f, .5f) : new Color(1, 1, 1, .45f));
    }

    void IgnoreOwner(bool on) {
        ignoring = on; if (ownerCols == null) return;
        foreach (var c in ownerCols) if (c && col) Physics.IgnoreCollision(col, c, on);
    }
    void OnDestroy() { if (trailMat) Destroy(trailMat); }

    bool IsOwnerMachine => ownerId == G.myId || (Net.isHost && G.players.TryGetValue(ownerId, out var p) && p.bot);

    void Update() {
        if (done) return;
        float age = Time.time - born;
        if (ignoring && age > .3f) IgnoreOwner(false);
        if (age > 8f || G.map == null || transform.position.y < G.map.voidY - 10f) { done = true; Destroy(gameObject); return; }
        float fuse = item == Item.Frag ? 2.2f : item == Item.Smoke ? 1.6f : item == Item.SheepBomb ? 4f : 99f;
        if (blink) blink.SetActive(Mathf.Repeat(age * Mathf.Lerp(2f, 9f, age / fuse), 1f) < .5f);
        if (item == Item.SheepBomb) SheepBrain(age);
        if (!done && age >= fuse) Explode();
    }

    void SheepBrain(float age) {
        if (Time.time >= nextBaa) {
            float k = Mathf.Clamp01(age / 4f);
            Sfx.Play("baa", transform.position, .8f, 1f + k * .8f); nextBaa = Time.time + Mathf.Lerp(.9f, .15f, k);
        }
        PlayerInfo best = null; float bd = 1e9f; int team = G.players.TryGetValue(ownerId, out var own) ? own.team : -1;
        foreach (var p in G.players.Values) {
            if (!p.alive || p.id == ownerId || p.team == team) continue;
            float d = (p.pos + Vector3.up * .5f - transform.position).magnitude; if (d < bd) { bd = d; best = p; }
        }
        if (best != null && bd < 1.5f && age > .25f) { Explode(); return; }
        if (!grounded || Time.time < nextHop) return;
        Vector3 dir = best != null && bd < 40f ? best.pos - transform.position : Random.insideUnitSphere; dir.y = 0;
        dir = Quaternion.Euler(0, Random.Range(-30f, 30f), 0) * dir.normalized;   // an idiot, after all
        if (dir.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(dir);
        rb.linearVelocity = dir * Random.Range(5f, 8f) + Vector3.up * Random.Range(4f, 7f);
        grounded = false; nextHop = Time.time + .25f;
    }

    void Explode() {
        done = true;
        if (IsOwnerMachine) {
            if (ownerId == G.myId) Net.ToServer(Msg.Explode, (int)item, transform.position, ownerId);
            else Net.ServerFrom(ownerId, Msg.Explode, (int)item, transform.position, ownerId);
        }
        Destroy(gameObject);
    }

    void OnCollisionStay(Collision c) { grounded = true; }
    void OnCollisionEnter(Collision c) {
        grounded = true;
        if (done || item != Item.Pearl) return;
        done = true;
        Vector3 pt = transform.position, n = Vector3.up;
        if (c.contactCount > 0) { var ct = c.GetContact(0); pt = ct.point; n = ct.normal; }
        Vector3 dest = pt + n * .6f + Vector3.up * .1f;
        Sfx.Play("pearl", pt); Fx.Puff(pt, new Color(.4f, 1f, .8f), 14);
        if (IsOwnerMachine && G.players.TryGetValue(ownerId, out var p) && p.alive) {
            if (ownerId != G.myId) p.pos = dest;
            else if (PlayerCtl.I) { PlayerCtl.I.Teleport(dest); Net.ToServer(Msg.Teleported, dest); }
        }
        Destroy(gameObject);
    }
}
