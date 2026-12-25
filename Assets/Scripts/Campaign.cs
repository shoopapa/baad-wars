// The second game mode. NOT BUILT YET: this is the socket it plugs into. The menu, hosting and leaving all work already.
// Levels are for one player so far: people can only join from the lobby, and Play below skips it. For friends, stop in the lobby first.
// To build it: write a class per level, add it to Levels, and the campaign page fills itself in. Until then the menu says "coming soon".
using System.Collections.Generic;
using UnityEngine;

public abstract class CampaignLevel {
    public string name = "?", blurb = ""; public int map; // map = index in G.MapNames; new maps go in Maps.cs
    /// Host only, once, when the level starts. Everyone has just spawned.
    public abstract void Begin();
    /// Host only, every frame. Call Campaign.Win() when it's beaten.
    public abstract void Tick();
}

public static class Campaign {
    public static readonly List<CampaignLevel> Levels = new List<CampaignLevel>(); // <- add levels here, in order
    public static bool Ready => Levels.Count > 0; public static CampaignLevel Now { get; private set; }
    /// How many levels can be picked. Beating the last one you have opens the next.
    public static int Unlocked { get => Mathf.Clamp(PlayerPrefs.GetInt("campaign", 1), 1, Mathf.Max(1, Levels.Count)); private set { PlayerPrefs.SetInt("campaign", value); PlayerPrefs.Save(); } }

    /// Called from the menu.
    public static void Play(int i, string playerName) {
        if (i < 0 || i >= Levels.Count || i >= Unlocked) return; Net.Host(playerName); if (!Net.isHost) return;
        G.mode = Mode.Campaign; Now = Levels[i]; Net.ToServer(Msg.PickMap, Now.map); Net.ToServer(Msg.Start, true);
    }
    // ---------- called by Game, host only, and only in this mode. No bots fill the teams, and beds and last-team-standing don't end it ----------
    public static void Begin() => Now?.Begin();
    public static void Tick() => Now?.Tick();
    public static void Win() { int i = Levels.IndexOf(Now); if (i >= 0 && i + 2 > PlayerPrefs.GetInt("campaign", 1)) Unlocked = i + 2; Now = null; Net.Leave(); }
}
