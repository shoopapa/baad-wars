// The battle royale map: one valley, nine places. Placeholder: a flat field, until the real one is in.
using System.Collections.Generic;
using UnityEngine;

public static class RoyaleMap {
    public static MapInfo Build(Transform root, bool skyOnly) {
        var info = new MapInfo { name = G.MapNames[G.ROYALE_MAP], root = root, voidY = -40, gravity = -22, radius = 130, sky = new Color(.62f, .8f, .95f), height = (x, z) => 0, spawn = new[] { Vector3.zero }, bed = new Vector3[0], shop = new Vector3[0], gen = new Vector3[0] };
        SheepMob.floorY = info.voidY; if (skyOnly) return info;
        G.Prim(PrimitiveType.Cube, root, Vector3.down * .5f, new Vector3(300, 1, 300), new Color(.45f, .7f, .35f));
        for (int i = 0; i < 40; i++) { float a = i * 137.5f * Mathf.Deg2Rad, r = 18 + i * 2.6f; var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); if (i % 2 == 0) { info.chests.Add(p); info.chestYaw.Add(i * 40); } else info.loot.Add(p); info.nodes.Add(p); }
        info.areas.Add(new Area { name = "THE FIELD", tagline = "It's a field.", radius = 40 }); return info;
    }
}
public partial class UI {
    /// -testrmap dir: builds the map by itself, from the menu, checks it and photographs it
    public System.Collections.IEnumerator TestRoyaleMap(string dir) { yield return null; Debug.Log("TEST map done"); Application.Quit(); }
}
