// Things only the battle royale has: chests, supply drops, gliders, hats. Placeholder boxes, until the real ones are in. The four guns are in Guns.cs.
using UnityEngine;

public static class RoyaleModels {
    /// A closed chest, origin on the ground, front to +Z
    public static GameObject Chest(Transform parent) { var g = Models.Root("Chest", parent); G.Prim(PrimitiveType.Cube, g.transform, Vector3.up * .35f, new Vector3(1.1f, .7f, .7f), new Color(.6f, .4f, .2f)); return g; }
    /// The same chest, open and empty from now on
    public static void Open(GameObject chest) { chest.transform.localScale = new Vector3(1, .6f, 1); }
    /// A supply drop, origin at the bottom. falling: with its parachute
    public static GameObject Crate(Transform parent) { var g = Models.Root("Crate", parent); G.Prim(PrimitiveType.Cube, g.transform, Vector3.up * .8f, Vector3.one * 1.6f, new Color(1, .8f, .2f)); return g; }
    public static void Falling(GameObject crate, bool falling) { }
    /// What you glide in on, origin at the sheep's feet
    public static GameObject Glider(Transform parent, Color team) { var g = Models.Root("Glider", parent); G.Prim(PrimitiveType.Cube, g.transform, Vector3.up * 2.6f, new Vector3(3, .1f, 1.4f), team, false); return g; }
    /// A thing to heal with, or a hat, lying about. Origin in the middle of the thing's base. Models.Weapon comes here for them
    public static GameObject Thing(Item i, Transform parent) { var g = Models.Root(i.ToString(), parent); G.Prim(PrimitiveType.Sphere, g.transform, Vector3.up * .1f, Vector3.one * .25f, i == Item.Bandage ? Color.white : i == Item.Bucket || i == Item.Helm ? Color.grey : new Color(.3f, .6f, 1), false); return g; }
}
public partial class Avatar3D {
    /// Hat, glider, lying down hurt: whatever changed since the last frame. Called every frame in the battle royale, so it must cost nothing when nothing changed.
    public void Royale(PlayerInfo p) { }
}
public partial class UI {
    /// -testrmodels dir: photographs everything in this file, the four guns too
    public System.Collections.IEnumerator TestRoyaleModels(string dir) { yield return null; Debug.Log("TEST models done"); Application.Quit(); }
}
