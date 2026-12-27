// SHARED CONTRACT for Baad Wars. Everything is built in code: no prefabs, no scene content.
using System.Collections.Generic;
using UnityEngine;

public enum Res { Iron, Gold, Diamond }
public enum Item { Bat, Pistol, Smg, Shotgun, Rifle, Sniper, Wool, Frag, Smoke, Pearl, SheepBomb, Grapple,
    Cannon, Ewezi, Ram, Shears, Bandage, Mini, Big, Bucket, Helm } // this row is only found in the battle royale: four guns, things that heal, two hats
public enum Phase { Menu, Lobby, Playing, Over }

// C->S messages are sent with Net.ToServer(msg,args). S->C with Net.ToAll(msg,args) (server only).
public enum Msg : byte {
    // client -> server
    Hello, State, Hit, HitBlock, HitBed, Place, Fire, Throw, Explode, Buy, Collect, Fell, Start, Shear, Teleported, PickMap, PickTeam, Skin, Emote, End, Kick, Ready, SetRules,
    // server -> client
    Welcome, Player, Left, PhaseSet, Team, BlockSet, BedHp, Feed, Knock, Respawn, Drop, DropGone, Hurt, Banner, Countdown, Kicked, Notice, Readies, Link, Rules,
    // battle royale, see Royale.cs. Client -> server first
    Use, Loot, OpenChest, Revive, Landed, LootAdd, LootGone, Chest, Zone, Crate, Bonk
}

public enum Mode { Battle, Campaign, Royale } // Campaign is only a socket so far, see Campaign.cs. Royale is in Royale.cs

public class PlayerInfo {
    public int id; public string name = "?", skin = global::Skin.None; public int team; public bool bot;
    public int hp = 100; public bool alive; public bool eliminated;
    public float invulnUntil;              // compare with Time.time; spawn protection (3s)
    public float respawnAt;                // Time.time when the player comes back
    public int[] res = new int[3];         // indexed by Res
    public int[] items = new int[G.ITEMS]; // indexed by Item: count owned (guns/grapple 0 or 1, consumables a count)
    public int kills, deaths, beds;
    // battle royale only
    public int shield, helmet, hat;        // shield 0-100; helmet: headshots it can still take; hat: which one, 0 none, 1 bucket, 2 knight's helm
    public bool knocked, gliding, usingItem; public float bleedAt, dealt; // knocked: down, a squadmate can help until bleedAt. dealt: damage done
    // movement state, synced ~30Hz
    public Vector3 pos; public float yaw, pitch; public Item held; public bool grappling, scoped, crouch; public int emote = -1; public float emoteAt; public Vector3 hook;
    public Avatar3D avatar;                // body in the world; null for the local player
    public readonly Track net = new Track(); // the way they went lately, as told over the network. Empty for whoever this machine moves itself
    public bool Invuln => Time.time < invulnUntil;
    public Vector3 Chest => pos + Vector3.up * (knocked ? .35f : crouch ? .55f : 1.1f); // where to aim at them
}
public class TeamInfo { public bool playing = true; public bool bed = true; public int bedHp = 100; public int sharp, armor, forge, boots, wool; } // playing: false for a team with nobody in it, when bots are off. Then upgrade levels

public class MapInfo {
    public string name; public Transform root;
    public Vector3[] spawn = new Vector3[4], bed = new Vector3[4], shop = new Vector3[4], gen = new Vector3[4]; // one per team on this map (2 or 4 long); points are ON the ground surface
    public List<Vector3> diamonds = new List<Vector3>();  // diamond generators, on ground surface
    public List<Vector3> nodes = new List<Vector3>();     // safe standing points on islands, for bots
    public float voidY = -25f; public float gravity = -22f;
    public Color sky = Color.cyan;
    // battle royale only
    public float radius;                                  // how far from the middle it's worth playing
    public List<Vector3> chests = new List<Vector3>(); public List<float> chestYaw = new List<float>(); public List<Vector3> loot = new List<Vector3>(); // where things may lie, on the ground
    public List<Area> areas = new List<Area>(); public System.Func<float, float, float> height; // ground height at x, z
}
/// A named place on the battle royale map
public class Area { public string name, tagline; public Vector3 pos; public float radius; }

public class GunStats { public float dmg, rpm, reload, spread, moveSpread, kick, head = 2.5f, range = 200, zoom = 1; public int mag, pellets = 1; public bool auto; }

public enum Cat { Melee, Ranged, Utility, Team }
public enum BuyState { Ok, Poor, Locked, Owned, Full } // Locked: buy the tier before it first
public class MeleeTier { public string name; public float dmg, bed, rate, knock; public int woolHits; }

/// One thing in the shop. Melee and Ranged are ladders: tier N needs tier N-1. Tier 1 is what you spawn with.
public class ShopEntry {
    public Cat cat; public int tier; public string label, blurb; public Res cost; public int price; public Item item; public int count = 1;
    public string upgrade; // "heal", or a team upgrade: "sharp","armor","forge","boots","wool" (price is per level: 1x, 2x, 3x)
}

public static class G {
    public const float CELL = 1.5f;                       // wool block size in metres
    public const int ITEMS = 21, MAX_TEAMS = 24;         // teams past the fourth only exist in the battle royale
    public static readonly string[] TeamNames = { "RED", "BLUE", "GREEN", "YELLOW", "PURPLE", "ORANGE", "PINK", "TEAL", "LIME", "BROWN", "SKY", "PLUM", "PEACH", "MINT", "NAVY", "RUST", "LEMON", "ROSE", "MOSS", "LILAC", "SAND", "BERRY", "SMOKE", "SNOW" };
    public static readonly Color[] TeamColors = { new Color(.95f,.25f,.22f), new Color(.22f,.5f,.98f), new Color(.3f,.85f,.3f), new Color(1f,.85f,.15f),
        new Color(.62f,.3f,.9f), new Color(1f,.55f,.12f), new Color(1f,.5f,.75f), new Color(.1f,.7f,.68f), new Color(.68f,.95f,.2f), new Color(.55f,.35f,.2f), new Color(.5f,.82f,1f), new Color(.5f,.15f,.42f), new Color(1f,.73f,.56f), new Color(.6f,1f,.8f),
        new Color(.14f,.2f,.55f), new Color(.7f,.28f,.1f), new Color(1f,.97f,.5f), new Color(.92f,.2f,.5f), new Color(.38f,.5f,.2f), new Color(.78f,.7f,1f), new Color(.85f,.75f,.5f), new Color(.75f,.1f,.3f), new Color(.42f,.45f,.5f), new Color(.95f,.95f,1f) };
    public static readonly Color[] ResColors = { new Color(.8f,.8f,.85f), new Color(1f,.75f,.1f), new Color(.3f,.95f,1f) };
    public static readonly string[] MapNames = { "Drowning In Sheep", "Dodgy Docks", "Breakfast In Space", "Ewe Vs Ewe", "Once Upon A Baa" };
    public const int BATTLE_MAPS = 4, ROYALE_MAP = 4;    // the first four are for bed battles, the last one only for the battle royale
    public static readonly int[] MapTeams = { 4, 4, 4, 2, 1 }; // teams per map; two-team maps use RED and BLUE
    public static bool Royale => mode == Mode.Royale; public static int royaleTeams = 4; // how many teams the rules make in a battle royale
    public static int TeamCount => Royale ? royaleTeams : MapTeams[Mathf.Clamp(mapIndex, 0, MapTeams.Length - 1)];

    /// Teams in this match. Fewer than TeamCount when bots are off and nobody picked a team.
    public static int TeamsIn { get { int n = 0; for (int t = 0; t < TeamCount; t++) if (teams[t].playing) n++; return n; } }
    /// Nobody to fight: bots are off and everyone is on one team. It never ends by itself and nothing explodes.
    public static bool Practice => mode != Mode.Campaign && phase == Phase.Playing && TeamsIn < 2;
    public static Phase phase = Phase.Menu; public static Mode mode;
    public static int mapIndex; public static MapInfo map;
    public static int myId = -1;
    public static Dictionary<int, PlayerInfo> players = new Dictionary<int, PlayerInfo>();
    public static TeamInfo[] teams = MakeTeams(); static TeamInfo[] MakeTeams() { var a = new TeamInfo[MAX_TEAMS]; for (int i = 0; i < a.Length; i++) a[i] = new TeamInfo(); return a; }
    public static PlayerInfo Me => players.TryGetValue(myId, out var p) ? p : null;
    public static float matchStart;                       // Time.time at match start
    public static float startAt; // lobby countdown ends then; 0 = not running
    public static int winner = -1;                        // winning team when phase==Over
    public static float overAt, overEnds; public static int ready, readyOf; public static int[] places = new int[MAX_TEAMS]; // the end: when it began, when the lobby comes, who wants to go now, where each team came (0 = still in when it stopped)
    public static bool shopOpen;                          // UI sets; player input is ignored while true
    public static List<string> feed = new List<string>(); // kill feed, newest last (rich text)
    public static string banner = ""; public static float bannerUntil;
    public static string nextEvent = ""; public static float nextEventAt; // Time.time of next timed match event

    public static GunStats Gun(Item i) => guns.TryGetValue(i, out var g) ? g : null; // null if not a gun
    static readonly Dictionary<Item, GunStats> guns = new Dictionary<Item, GunStats> {
        { Item.Pistol,  new GunStats{dmg=24,rpm=380,reload=1.3f,spread=.4f,moveSpread=2f,kick=1.0f,mag=12} },
        { Item.Smg,     new GunStats{dmg=17,rpm=850,reload=1.8f,spread=.9f,moveSpread=1.4f,kick=.55f,mag=30,auto=true,head=2f} },
        { Item.Shotgun, new GunStats{dmg=12,rpm=75,reload=2.2f,spread=4.5f,moveSpread=1f,kick=4f,mag=6,pellets=9,head=1.5f,range=45} },
        { Item.Rifle,   new GunStats{dmg=33,rpm=600,reload=2.3f,spread=.25f,moveSpread=5f,kick=.95f,mag=30,auto=true,head=4f} },
        { Item.Sniper,  new GunStats{dmg=110,rpm=42,reload=3f,spread=.02f,moveSpread=9f,kick=5f,mag=5,zoom=4f} },
        { Item.Cannon,  new GunStats{dmg=50,rpm=140,reload=2f,spread=.3f,moveSpread=2.5f,kick=3.2f,mag=7,head=2f} },
        { Item.Ewezi,   new GunStats{dmg=13,rpm=1150,reload=1.6f,spread=1.5f,moveSpread=.9f,kick=.45f,mag=32,auto=true,head=1.8f,range=120} },
        { Item.Ram,     new GunStats{dmg=46,rpm=450,reload=2.5f,spread=.25f,moveSpread=4f,kick=1.35f,mag=25,auto=true,head=2.5f} },
        { Item.Shears,  new GunStats{dmg=60,rpm=130,reload=2.6f,spread=.05f,moveSpread=6f,kick=2.4f,mag=10,zoom=3f,head=2.2f} },
    };
    public static readonly MeleeTier[] Melee = { // index = tier - 1; the player's tier is items[Item.Bat]
        new MeleeTier { name = "Wooden Bat", dmg = 30, bed = 20, rate = .45f, knock = 9, woolHits = 3 },
        new MeleeTier { name = "Nail Bat", dmg = 40, bed = 25, rate = .45f, knock = 10, woolHits = 3 },
        new MeleeTier { name = "Metal Bat", dmg = 50, bed = 34, rate = .42f, knock = 13, woolHits = 2 },
        new MeleeTier { name = "Golden Baat", dmg = 70, bed = 34, rate = .38f, knock = 17, woolHits = 1 },
    };
    public static readonly Item[] Ranged = { Item.Pistol, Item.Smg, Item.Shotgun, Item.Rifle, Item.Sniper }; // index = tier - 1
    public static readonly ShopEntry[] Shop = {
        new ShopEntry { cat = Cat.Melee, tier = 2, cost = Res.Iron, price = 15, item = Item.Bat, label = "Nail Bat" },
        new ShopEntry { cat = Cat.Melee, tier = 3, cost = Res.Gold, price = 6, item = Item.Bat, label = "Metal Bat" },
        new ShopEntry { cat = Cat.Melee, tier = 4, cost = Res.Diamond, price = 3, item = Item.Bat, label = "Golden Baat" },
        new ShopEntry { cat = Cat.Ranged, tier = 2, cost = Res.Iron, price = 20, item = Item.Smg, label = "SMG" },
        new ShopEntry { cat = Cat.Ranged, tier = 3, cost = Res.Gold, price = 4, item = Item.Shotgun, label = "Shotgun" },
        new ShopEntry { cat = Cat.Ranged, tier = 4, cost = Res.Gold, price = 10, item = Item.Rifle, label = "Rifle" },
        new ShopEntry { cat = Cat.Ranged, tier = 5, cost = Res.Diamond, price = 3, item = Item.Sniper, label = "Sniper" },
        new ShopEntry { cat = Cat.Utility, cost = Res.Iron, price = 4, item = Item.Wool, count = 8, label = "Wool x8", blurb = "Build bridges, hide your bed" },
        new ShopEntry { cat = Cat.Utility, cost = Res.Iron, price = 12, item = Item.Frag, label = "Frag", blurb = "Blows up people and wool" },
        new ShopEntry { cat = Cat.Utility, cost = Res.Iron, price = 8, item = Item.Smoke, label = "Smoke", blurb = "Blocks sight for 14 seconds" },
        new ShopEntry { cat = Cat.Utility, cost = Res.Gold, price = 4, item = Item.Pearl, label = "Pearl", blurb = "Teleports you where it lands" },
        new ShopEntry { cat = Cat.Utility, cost = Res.Gold, price = 5, item = Item.SheepBomb, label = "Sheep Bomb", blurb = "Hops at enemies, then boom" },
        new ShopEntry { cat = Cat.Utility, cost = Res.Iron, price = 10, upgrade = "heal", label = "Milk", blurb = "Back to full health" },
        new ShopEntry { cat = Cat.Team, cost = Res.Diamond, price = 2, upgrade = "sharp", label = "Damage", blurb = "+15% damage" },
        new ShopEntry { cat = Cat.Team, cost = Res.Diamond, price = 2, upgrade = "armor", label = "Armor", blurb = "-12% damage taken" },
        new ShopEntry { cat = Cat.Team, cost = Res.Diamond, price = 2, upgrade = "forge", label = "Forge", blurb = "+50% iron and gold" },
        new ShopEntry { cat = Cat.Team, cost = Res.Diamond, price = 2, upgrade = "boots", label = "Speed", blurb = "+8% speed and jump" },
        new ShopEntry { cat = Cat.Team, cost = Res.Diamond, price = 2, upgrade = "wool", label = "Tough Wool", blurb = "+1 hit to break wool" },
    };
    public static int MeleeLevel(PlayerInfo p) => Mathf.Clamp(p.items[(int)Item.Bat], 1, Melee.Length);
    /// Bat hits needed to break a team's wool. Read at hit time, so an upgrade covers wool already placed and wool still in inventories.
    public static int WoolHits(PlayerInfo by, int ownerTeam) => MeleeOf(by).woolHits + TeamLevel(ownerTeam, "wool");
    /// Which look an item has for this player (bat tier, wool frame).
    public static int LookTier(PlayerInfo p, Item i) => p == null ? 1 : i == Item.Bat ? MeleeLevel(p) : i == Item.Wool ? 1 + TeamLevel(p.team, "wool") : 1;
    public static MeleeTier MeleeOf(PlayerInfo p) => Melee[MeleeLevel(p) - 1];
    public static int RangedLevel(PlayerInfo p) { for (int i = Ranged.Length - 1; i > 0; i--) if (p.items[(int)Ranged[i]] > 0) return i + 1; return 1; }
    public static int TeamLevel(int team, string up) { var t = teams[Mathf.Clamp(team, 0, MAX_TEAMS - 1)]; switch (up) { case "sharp": return t.sharp; case "armor": return t.armor; case "forge": return t.forge; case "boots": return t.boots; case "wool": return t.wool; default: return 0; } }
    public static int Price(PlayerInfo p, ShopEntry e) => e.cat == Cat.Team ? e.price * Mathf.Min(3, TeamLevel(p.team, e.upgrade) + 1) : e.price;
    /// The one set of shop rules, used by the host, the shop screen and the bots.
    public static BuyState CanBuy(PlayerInfo p, ShopEntry e) {
        if (e.cat == Cat.Ranged && !BattleRules.Now.Guns) return BuyState.Locked;
        if (e.cat == Cat.Melee || e.cat == Cat.Ranged) { int lv = e.cat == Cat.Melee ? MeleeLevel(p) : RangedLevel(p); if (e.tier <= lv) return BuyState.Owned; if (e.tier > lv + 1) return BuyState.Locked; }
        if (e.cat == Cat.Team && TeamLevel(p.team, e.upgrade) >= 3) return BuyState.Owned;
        if (e.upgrade == "heal" && p.hp >= 100) return BuyState.Full;
        return p.res[(int)e.cost] >= Price(p, e) ? BuyState.Ok : BuyState.Poor;
    }

    static Shader opaque, fade; static readonly Dictionary<(Color, float), Material> mats = new Dictionary<(Color, float), Material>();
    /// Cached shared toon material. emit>0 glows.
    public static Material Mat(Color c, float emit = 0) {
        if (mats.TryGetValue((c, emit), out var m) && m) return m;
        if (!opaque) opaque = Resources.Load<Shader>("Goofy");
        m = new Material(opaque) { color = c, enableInstancing = true }; m.SetFloat("_Emit", emit); mats[(c, emit)] = m; tints[m] = (c, emit); return m;
    }
    static readonly Dictionary<Material, (Color c, float emit)> tints = new Dictionary<Material, (Color, float)>(); static bool packed; static Material paint, layer, snow;
    /// The colour behind a material from Mat, to paint on a mesh instead.
    public static bool Tint(Material m, out Color c, out float emit) { bool ok = tints.TryGetValue(m, out var t); c = t.c; emit = t.emit; return ok; }
    /// One material for all painted meshes, one that shows a finished picture of the interface, one for snow. Null where this app can't have them (a browser, a very old graphics chip): do it the old way then.
    public static Material Paint { get { Unpack(); return paint; } } public static Material Layer { get { Unpack(); return layer; } } public static Material Snow { get { Unpack(); return snow; } }
    static void Unpack() {
        if (packed) return; packed = true; if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-plain") >= 0) return;
        try {
            paint = Resources.Load<Material>("GoofyPaint"); layer = Resources.Load<Material>("UILayer"); snow = Resources.Load<Material>("SnowFade"); if (paint && layer) return; var chip = SystemInfo.graphicsDeviceType; bool mac = chip == UnityEngine.Rendering.GraphicsDeviceType.Metal; if (!mac && chip != UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 && chip != UnityEngine.Rendering.GraphicsDeviceType.Direct3D12) return;
            FromPack(mac ? ShaderPack.Mac : ShaderPack.Windows); if (!mac) snow = null; // one snowy map, not worth the gamble
            if (paint && !paint.shader.isSupported) paint = null; if (layer && !layer.shader.isSupported) layer = null; if (snow && !snow.shader.isSupported) snow = null;
            if (paint && !PaintWorks()) { Debug.LogWarning("The paint shader draws the wrong thing here"); paint = null; } if (layer && !LayerWorks()) { Debug.LogWarning("The interface shader draws the wrong thing here"); layer = null; }
        } catch (System.Exception e) { Debug.LogWarning("No shader pack: " + e.Message); paint = layer = snow = null; }
    }
    // Every graphics chip gets to prove it: draw something tiny, look at what came out. A wrong picture means the old way, not an invisible game.
    static Color[] Try(System.Action draw) {
        var rt = RenderTexture.GetTemporary(8, 8, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); var was = RenderTexture.active; RenderTexture.active = rt; GL.Clear(true, true, Color.black); GL.PushMatrix(); GL.LoadPixelMatrix(0, 8, 8, 0); draw(); GL.PopMatrix();
        var t = new Texture2D(8, 8, TextureFormat.RGBA32, false, true); t.ReadPixels(new Rect(0, 0, 8, 8), 0, 0); t.Apply(); var px = t.GetPixels(); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); return new[] { px[2 * 8 + 4], px[6 * 8 + 4] }; // low, high
    }
    static bool PaintWorks() { // a glowing green square
        var m = new Mesh { vertices = new[] { new Vector3(0, 0, -1), new Vector3(8, 0, -1), new Vector3(8, 8, -1), new Vector3(0, 8, -1) }, normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 } }; var g = new Color(.05f, .8f, .05f, 1); m.colors = new[] { g, g, g, g };
        var px = Try(() => { if (paint.SetPass(0)) Graphics.DrawMeshNow(m, Matrix4x4.identity); }); Object.DestroyImmediate(m); foreach (var c in px) if (c.g < .5f || c.r > c.g * .7f || c.b > c.g * .7f) return false; return true;
    }
    static bool LayerWorks() { // red over the top half, and the right way up
        var px = Try(() => { layer.mainTexture = Texture2D.whiteTexture; layer.SetPass(0); GL.Begin(GL.QUADS); GL.Color(Color.red); foreach (var (x, y) in new[] { (0, 0), (8, 0), (8, 4), (0, 4) }) { GL.TexCoord2(0, 0); GL.Vertex3(x, y, 0); } GL.End(); }); return px[1].r > .8f && px[1].g < .2f && px[0].r < .2f;
    }
    /// For the log: how this computer draws.
    public static string Drawing => $"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {(Paint ? "fast" : "slow")} models, {(Layer ? "fast" : "slow")} interface";
    static void FromPack(string pack) { // looked up by name: every app has this part of Unity, but asking for it in the project settings would make everyone download the game again
        var t = System.Type.GetType("UnityEngine.AssetBundle, UnityEngine.AssetBundleModule"); if (t == null) return; var b = t.GetMethod("LoadFromMemory", new[] { typeof(byte[]) }).Invoke(null, new object[] { System.Convert.FromBase64String(pack) }); if (b == null) return;
        Material Get(string n) => t.GetMethod("LoadAsset", new[] { typeof(string), typeof(System.Type) }).Invoke(b, new object[] { n, typeof(Material) }) as Material; paint = Get("GoofyPaint"); layer = Get("UILayer"); snow = Get("SnowFade"); t.GetMethod("Unload", new[] { typeof(bool) }).Invoke(b, new object[] { false });
    }
    /// New (uncached) transparent material; set .color alpha to fade.
    public static Material FadeMat(Color c) { if (!fade) fade = Resources.Load<Shader>("GoofyFade"); return new Material(fade) { color = c }; }
    /// Primitive helper. collider=false strips the collider. local position/scale/euler relative to parent.
    public static GameObject Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, bool collider = true, Vector3 euler = default, float emit = 0) {
        GameObject o; if (collider) o = GameObject.CreatePrimitive(t); else { o = new GameObject(primNames[(int)t]); o.AddComponent<MeshFilter>().sharedMesh = PrimMesh(t); o.AddComponent<MeshRenderer>(); }
        o.transform.SetParent(parent, false); o.transform.localPosition = pos; o.transform.localScale = scale; o.transform.localEulerAngles = euler;
        o.GetComponent<MeshRenderer>().sharedMaterial = Mat(c, emit); return o;
    }
    static readonly Mesh[] prims = new Mesh[6]; static readonly string[] primNames = { "Sphere", "Capsule", "Cylinder", "Cube", "Plane", "Quad" };
    public static Mesh PrimMesh(PrimitiveType t) { ref var m = ref prims[(int)t]; if (!m) { var tmp = GameObject.CreatePrimitive(t); m = tmp.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(tmp); } return m; }
    public static bool IsPrimMesh(Mesh m) => System.Array.IndexOf(prims, m) >= 0;
    public static Vector3Int ToCell(Vector3 w) => new Vector3Int(Mathf.FloorToInt(w.x / CELL), Mathf.FloorToInt(w.y / CELL), Mathf.FloorToInt(w.z / CELL));
    public static Vector3 CellCenter(Vector3Int c) => ((Vector3)c + Vector3.one * .5f) * CELL;
}

// Markers found with hit.collider.GetComponentInParent<T>()
public class BlockTag : MonoBehaviour { public Vector3Int cell; }  // placed wool block
public class BedTag : MonoBehaviour { public int team; }
public class ShopTag : MonoBehaviour { public int team; }

/* ===== OWNERSHIP (class -> file -> public API others rely on) =====
Net.cs / Game.cs (LEAD):
  Net.ToServer(Msg m, params object[] args)   args: int,float,bool,string,Vector3,Vector3Int,(enums cast to int)
  Net.isHost ; Net.Host(string playerName) ; Net.Join(string ip,string playerName) ; Net.Leave() ; Net.status (string) ; Net.LocalIP (string)
  Net.found : Dictionary<string,string> ip -> server name (LAN discovery, auto-filled on the menu) ; Net.busy : the ips that are in a match ; Net.Waiting : too late, in line for their lobby
  Payloads C->S (exact order):
   State(pos Vector3, yaw float, pitch float, held int, grappling bool, hook Vector3)   -- sent by Game itself from PlayerCtl
   Hit(targetId int, dmg float, head bool, weapon int, dir Vector3)   server applies upgrades, invuln, team check
   HitBlock(cell Vector3Int, dmg float)   HitBed(team int, dmg float)   Place(cell Vector3Int)  (server takes 1 wool)
   Fire(item int, from Vector3, to Vector3)   relayed to other clients -> Fx.Shot
   Throw(item int, pos Vector3, vel Vector3)  relayed to everyone INCLUDING thrower -> Projectile.Spawn(item,pos,vel,ownerId). Server removes 1 from items
   Explode(item int, pos Vector3, ownerId int) only sent by the owner's machine (host for bots); server deals damage+knockback, and everyone gets Fx.Explosion/Fx.SmokeCloud
   Teleported(pos Vector3)   Buy(shopIndex int)   Shear()  (+2 wool)   Fell()   Start()   PickMap(int)  PickTeam(int)
  Game.I (MonoBehaviour singleton).  Game.IsBlockAt(Vector3Int) bool.  Bots on the host act via Net.ServerFrom(botId, Msg, args) (same payloads as ToServer but as that bot)
PlayerCtl.cs (class PlayerCtl : MonoBehaviour)  static PlayerCtl I; Rigidbody rb; Camera cam; float yaw,pitch; Item held; bool grappling; Vector3 hook; int ammo; bool reloading; float reloadFrac; bool scoped; float spreadNow (degrees);
   static void Create();  void Teleport(Vector3 p);  void Knock(Vector3 impulseVelocity);  void SetAlive(bool);  void ResetAmmo();
   bool nearShop ; float hitmarkerUntil ; bool hitmarkerHead ; int grenade-type items are selected like weapons
Models.cs  class Avatar3D : MonoBehaviour { int id; static Avatar3D Create(PlayerInfo p); void SetTarget(Vector3 pos,float yaw,float pitch); void SetHeld(Item i); void Refresh(PlayerInfo p) }  head collider GameObject is named "Head"; colliders on body; kinematic rigidbody
   static class Models { GameObject Weapon(Item i, Transform parent, int tier = 1); GameObject Sheep(Transform parent); GameObject Bed(int team, Transform parent); GameObject Shopkeeper(int team, Transform parent); GameObject ResPickup(Res r, Transform parent); GameObject Block(int team, Transform parent) } all origins at ground/base centre; Weapon origin at grip, barrel along +Z
Fx.cs      static class Fx { void Shot(Item i,Vector3 from,Vector3 to); void Explosion(Item i,Vector3 pos); void SmokeCloud(Vector3 pos); void Puff(Vector3 pos,Color c,int n); }
Ragdoll.cs static void Ragdoll.Drop(Doll d,Vector3 vel): a sheep's own body, falling over
           static class Sfx { void Play(string name, Vector3 pos, float vol=1, float pitch=1); void Play2D(string name,float vol=1,float pitch=1) } names: pistol smg shotgun rifle sniper bat boom smoke pearl baa pickup buy hurt hit headshot bedbreak place jump reload click grapple win lose
Projectile.cs class Projectile : MonoBehaviour { static void Spawn(Item i, Vector3 pos, Vector3 vel, int ownerId) }
Bots.cs    class Bots : MonoBehaviour (host only) { static void Begin(); static void End(); }  bots are PlayerInfo with bot=true already in G.players; writes p.pos/yaw/pitch/held directly
Maps.cs    static class Maps { MapInfo Build(int index) }   and class SheepMob : MonoBehaviour (local physics sheep) { static SheepMob Spawn(Vector3 pos, Transform parent); void Whack(Vector3 vel) }
UI.cs      class UI : MonoBehaviour (IMGUI, everything 2D)
Layers: only default layer (0) and 2 (Ignore Raycast, used by the local player's body). Legacy Input class. Unity 6000.6 built-in render pipeline; use rb.linearVelocity / linearDamping; use Object.FindObjectsByType not FindObjectOfType.
*/
