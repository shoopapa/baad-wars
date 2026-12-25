// When a sheep dies its own body falls over: same outfit, same wool, same scarf. The parts are drawn with the meshes it was already wearing, so nothing is built when it happens.
using System.Collections.Generic;
using UnityEngine;

public class Ragdoll : MonoBehaviour {
    const int MAX = 8; const float LIFE = 6, SHRINK = .35f; static readonly List<Ragdoll> all = new List<Ragdoll>();
    readonly List<Transform> looks = new List<Transform>(); readonly List<Vector3> sizes = new List<Vector3>(); MeshBin bin; float end;

    public static void Clear() { for (int i = all.Count - 1; i >= 0; i--) if (all[i]) Destroy(all[i].gameObject); all.Clear(); }
    /// Takes the pose the doll is in right now.
    public static void Drop(Doll d, Vector3 vel) {
        if (d == null || !d.vis) return; while (all.Count >= MAX) { if (all[0]) Destroy(all[0].gameObject); all.RemoveAt(0); }
        var r = new GameObject("Ragdoll").AddComponent<Ragdoll>(); all.Add(r); r.end = Time.time + LIFE; if (d.vis.TryGetComponent(out r.bin)) r.bin.Hold();
        float tall = d.headY / 1.46f; var body = r.Part(d.wob, 2.4f, vel, 5); var sz = d.wob.lossyScale; Capsule(body, new Vector3(0, .8f * tall * sz.y, 0), .33f * sz.x, 1.05f * tall * sz.y);
        var head = r.Part(d.head, .7f, vel, 0); head.gameObject.AddComponent<SphereCollider>().radius = .33f * d.head.lossyScale.x; Join(head, body, new Vector3(0, -.28f * d.head.lossyScale.y, 0), 30);
        for (int i = 0; i < 4; i++) { var t = i == 0 ? d.armL : i == 1 ? d.armR : i == 2 ? d.legL : d.legR; var s = t.lossyScale; bool arm = i < 2; var p = r.Part(t, arm ? .3f : .4f, vel, 0); Capsule(p, new Vector3(0, (arm ? -.3f : -.17f) * s.y, 0), (arm ? .09f : .11f) * s.x, (arm ? .62f : .36f) * s.y); Join(p, body, Vector3.zero, arm ? 75 : 55); }
        Fx.Puff(d.wob.position + Vector3.up, Color.white, 10); // stuffing
    }
    static void Capsule(Rigidbody b, Vector3 mid, float r, float h) { var c = b.gameObject.AddComponent<CapsuleCollider>(); c.center = mid; c.radius = r; c.height = h; }
    static void Join(Rigidbody a, Rigidbody to, Vector3 at, float bend) { var j = a.gameObject.AddComponent<CharacterJoint>(); j.anchor = at; j.connectedBody = to; j.enableProjection = true; var l = new SoftJointLimit { limit = bend }; j.swing1Limit = j.swing2Limit = l; l.limit = 25; j.highTwistLimit = l; l.limit = -25; j.lowTwistLimit = l; }
    Rigidbody Part(Transform from, float mass, Vector3 vel, float tumble) {
        var o = Models.Root(from.name, transform).transform; o.SetPositionAndRotation(from.position, from.rotation); o.gameObject.layer = 2; // layer 2: never blocks shots
        var look = Models.Root("Look", o).transform; look.localScale = from.lossyScale; look.gameObject.layer = 2; looks.Add(look); sizes.Add(look.localScale);
        for (int i = 0; i < from.childCount; i++) { var c = from.GetChild(i); if (!c.TryGetComponent<MeshRenderer>(out var r) || !c.TryGetComponent<MeshFilter>(out var f)) continue; var q = Models.Root("Piece", look).transform; q.gameObject.layer = 2; q.SetLocalPositionAndRotation(c.localPosition, c.localRotation); q.localScale = c.localScale; q.gameObject.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; r.GetSharedMaterials(mats); q.gameObject.AddComponent<MeshRenderer>().SetSharedMaterials(mats); }
        var b = o.gameObject.AddComponent<Rigidbody>(); b.mass = mass; b.interpolation = RigidbodyInterpolation.Interpolate; b.angularDamping = .6f; b.linearVelocity = vel + Random.insideUnitSphere; b.angularVelocity = Random.insideUnitSphere * tumble; return b;
    }
    static readonly List<Material> mats = new List<Material>();
    void Update() {
        float left = end - Time.time; if (left <= 0) { Destroy(gameObject); return; }
        if (left < SHRINK) for (int i = 0; i < looks.Count; i++) looks[i].localScale = sizes[i] * (left / SHRINK);
    }
    void OnDestroy() { all.Remove(this); if (!ReferenceEquals(bin, null)) bin.LetGo(); }
}
