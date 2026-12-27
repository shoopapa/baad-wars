**[▶ Play in your browser](https://shoopapa.github.io/baad-wars/)** (nothing to install)

# BAAD WARS

A goofy low-poly bed-defence game for you and your friends on the same network. Guard your bed, break theirs, and mind the sheep. There are guns, bats, grappling hooks, exploding sheep and far too many hats. Bots fill the empty spots, so you can also play alone.

![A match: a sheep with its tongue out stands between two team flags](docs/match.png)

## Download

**[Windows](https://github.com/shoopapa/baad-wars/releases/latest/download/BaadWars-Windows.zip)** (64-bit Windows 10 or 11)  
**[Mac](https://github.com/shoopapa/baad-wars/releases/latest/download/BaadWars-Mac.zip)** (macOS 12 or newer, works on both Intel and Apple chips)

This is a beta. The app isn't signed by a developer registered with Apple or Microsoft, so your computer will warn you the first time. Only continue if you got it from this page.

### Install on Windows

1. Right-click `BaadWars-Windows.zip`, choose **Extract All**, and open the new folder.
2. Double-click `BaadWars.exe`. Keep it in its folder, it needs the other files.
3. If you see "Windows protected your PC", click **More info**, then **Run anyway**.
4. If Windows asks about the network, tick **Private networks** and allow it.

If the message comes from **Smart App Control** instead, there is no Run anyway button and that PC won't run the game. We don't suggest turning that protection off just for this.

### Install on a Mac

1. Double-click `BaadWars-Mac.zip`, then drag **BaadWars** into Applications.
2. Open it. macOS says it can't check the app. Click **Done**, not Move to Trash.
3. Open **System Settings > Privacy & Security**, scroll down to Security, and click **Open Anyway** next to BaadWars. The button stays for about an hour after step 2.
4. Enter your Mac password and confirm. You only do this once.
5. If it asks to find devices on your local network, click **Allow**. You can change that later in Privacy & Security > Local Network.

### Updates

The game looks here for a newer version when it opens, fetches it (about 1 MB) and swaps to it at the main menu. It never does that in the middle of a match, and without internet it just starts as usual. It only accepts updates signed by us, and it sends nothing about you. Now and then an update needs a whole new download: then the menu shows a button for it.

## Play together

Everyone needs to be on the same Wi-Fi or home network. Guest, school and office Wi-Fi often stop computers from seeing each other.

1. One person picks **PLAY > BAAD WARS > HOST A GAME**.
2. Everyone else goes to the same page. The game shows up under **GAMES ON YOUR LAN**: press **JOIN**.
3. Not in the list? Type the host's IP (the host sees it in the lobby) and press **JOIN**.
4. The host presses **START THE VIOLENCE**.

Too late? You get in from the lobby, not in the middle of a match. The list then says **IN A MATCH**: press **WAIT**, and you're let in automatically when the host is back in the lobby. That also goes for anyone who drops out halfway.

### Join from a browser

Friends don't have to install anything. Somebody still hosts from the desktop game, and everybody needs to be on the same network.

1. The host's lobby shows an address at the top left, like `http://192.168.1.23:7790`. Click it to copy it.
2. Friends open that in Chrome, Edge, Firefox or Safari on a computer, and press **JOIN THE GAME**. If a match is going on, they wait on that page and are let in when it's over.

Or they go to [the browser version](https://shoopapa.github.io/baad-wars/), pick **PLAY > BAAD WARS** and type the host's IP there. That page also plays against bots, without anybody hosting.

In a browser there's no sound yet, you can't host, and crouch is **C**, because Ctrl + W closes the page on Windows. The first time you host a new version, your game fetches the browser version from here (about 9 MB).

### Match settings

In the lobby, the host can press **CHANGE** next to **MATCH SETTINGS** (also in the Esc menu). Everyone sees the choices, only the host can change them. They start with the next match and are kept for next time. **BACK TO NORMAL** undoes everything.

| Setting | Choices |
|---|---|
| Bots | none, or fill every team up to 1, 2 (normal), 3 or 4 sheep |
| Bot skill | Easy, Normal, Hard, Ewe're dead |
| Respawn time | 2, 5 (normal) or 10 seconds |
| Beds | Soft (5 hits with the first bat), Normal (10), Tough (20) |
| Money speed | half, normal, double, five times |
| Starting gear | Normal, Pocket money, Tooled up, Everything |
| Timed events | Normal, Fast (twice as soon), Off |
| Weapons | Everything, or No guns |
| Gravity | Normal, Low |

Shortcuts: **CHILL**, **CHAOS** and **SWEATY** set several at once. With no bots, empty teams sit the match out. If everyone is on one team, it's a practice match that runs until the host ends it.

If the host has a newer version, your game updates itself when you join. If yours is the newer one, you host.
Still stuck? Allow BaadWars in the host's firewall. It uses TCP 7787, 7789 and 7790 (browsers), and UDP 7787 and 7788.

## Controls

| Key | Does |
|---|---|
| W A S D / Space / Shift | run / jump (hold to keep hopping) / walk, for steadier aim |
| Ctrl (hold) | crouch: fits through gaps one block high, also under wool |
| Left click | shoot, swing, place wool, hold and release to throw |
| Right click or Q (hold) | grappling hook (right click is the scope on the Sniper) |
| 1 / 2 / 3-7 / wheel | bat / gun (press again to swap guns) / wool, frag, smoke, pearl, sheep bomb |
| R | reload |
| B or E next to the shop sheep | shop |
| T (hold) | emotes |
| Tab / Esc | scores / menu |

These are the keys you start with. Change any of them under **CONTROLS**, from the main menu or with Esc during a match: click a box, then press a key or a mouse button, or roll the wheel. Every action has room for two keys, and one key can do several things at once: put the wheel on Jump and it still switches items too, until you clear it there with the small ×. Things you hold down, like running or the grappling hook, can't go on the wheel. Esc and F10 (leave) always stay put, and so do the number keys inside the shop.

![The main menu](docs/menu.png)
![The wardrobe: a sheep in a Santa hat, a puffer jacket and a tutu](docs/wardrobe.png)

## How it works

- Stand on your generator for iron and gold. Diamonds are on the middle islands. Whack sheep with the bat for wool.
- While your bed stands you come back after dying, with 3 seconds of protection that ends when you attack. Once it's gone, the next death is your last.
- Beds have 100 health and heal after 3 seconds without a hit. Wool only breaks to bats and explosives.
- Bats and guns are ladders, bought one step at a time. Dying drops you one step in each, but your first upgrade is yours for good.
- 2:00 Diamond Rush, 4:00 Sheepocalypse, 7:00 all beds explode, 9:00 Wolf Hour.
- Out of the match? You watch through a teammate's eyes. Click to switch.
- Three maps for 4 teams, plus Ewe Vs Ewe for Red against Blue.

## Baad Royale

**PLAY > BAAD ROYALE**: no beds, no shop, no building. Everybody glides down into one medieval valley with a bat, and the last flock standing wins. Play it solo, in duos or in squads of four, up to 24 sheep. Bots fill the empty places. Hosting and joining work the same as above.

- **Loot for about three minutes.** Guns lie around, chests have better ones, and supply drops come down with a sniper. The colour says how rare it is: grey, green, blue, purple (rifles, 10 a match) and gold (snipers, 5 a match). You carry two guns. Walk over things to take them, press E (or B) to open a chest or swap a gun.
- **The Wolf Fog closes in.** The first circle is sized for the number of sheep, so small games start small. The fog bites your health straight through your shield, harder every time.
- **Shield** soaks up damage before your health. A Mini Shield gives 25 up to half full, a Big Shield gives 50. **Bandages** heal health. Hold the fire button to use them: you're slow while you do.
- **Helmets** stop headshots: a bucket takes one, a knight's helm three.
- **New guns:** Hand Cannon (pistol), Ewezi (SMG), Battle Ram (rifle) and Shearshot (quick sniper).
- **The grappling hook is loot.** One hard yank that leaves you flying, then 14 seconds of waiting. Falls hurt here, so plan the landing.
- **Knocked down** in duos or squads? Crawl to a friend: they hold E for 4 seconds to get you up. When the whole flock is down, it's out.
- **Tab** shows the big map and the scores.

The host's match settings here are squad size, number of sheep, bot skill, fog speed, grappling hooks, starting gear and gravity.

---

## For the people making it

Unity 6000.6.5f1 with Mac and Windows build support. Everything is built in code, there are no imported assets.

**Publish an update:** `./release.sh "What's new"`. That's all: everyone's game picks it up by itself the next time it's opened, or back at the main menu. It asks before adding any changed files, builds both games, checks them for private details, zips them, writes checksums, and publishes the next beta here. `./release.sh --dry-run` does everything except publish. It needs Unity, the signing key, and `gh` logged in to the account that owns this repo. The download links above always point to the newest release. Publish when nobody is in the middle of a game night: someone who updates can't join a host that is still on the old version until that host is back at the main menu and has updated too.

**Try something with people on your network, without publishing:** change code in `Assets/Scripts`, run `./ship.sh`, go to the menu (your game swaps itself) and host. Friends update when they press JOIN. In Unity: Baad Wars > Ship update.
**After every `./ship.sh`:** run `./push.sh "What changed"`, so GitHub always has the latest code. It checks for private details first, refuses if scripts changed since the last ship (somebody may be halfway), and updates nobody's game.

Changes outside `Assets/Scripts` (shaders, `Assets/Boot`, project settings, Unity version) can't travel in an update. `release.sh` notices, and the game then asks everyone to download again.

**Browser version:** `release.sh` makes it and puts it on the `gh-pages` branch, by game version, because it has to match the host's exactly. Trying something with `./ship.sh`? Run `./web.sh` right after it, and browsers can join your own game too. Without that, your lobby says they can't. `web/Loader.cs` replaces the real Loader there, `web/page.html` is the page. Test copies need `-webdir folder -weburl none`.

**Signing key:** game updates only run if they are signed. The private key lives outside this project and must never be shared or committed: whoever has it can run code on your friends' computers. Back it up. If it's lost, make a new one, put its public half in `Assets/Boot/Loader.cs`, and everyone reinstalls. To build your own copy of the game, do the same with your own key.

**Where things are** (`Assets/Scripts`):

| File | Has |
|---|---|
| `Core.cs` | guns, shop prices, shared types |
| `Game.cs` | rules, events, match flow (`BED_TOUGH`, `OVER_TIME`) |
| `MatchRules.cs`, `MatchRulesUI.cs` | match settings: every option, the shortcuts and what they do; the settings page and its tests. Respawn time lives here |
| `Bots.cs` | bots: each team's first one guards the bed; `Skills` has the numbers for each bot skill |
| `Maps.cs`, `Models.cs`, `Fx.cs` | islands, 3D models, effects |
| `Guns.cs`, `Ragdoll.cs` | what the guns look like and how their parts move (times match the sounds in `AudioSynth.cs`); bodies falling over |
| `Audio.cs`, `AudioMix.cs`, `AudioSynth.cs` | playing sounds (`Sfx.Play("name", place)`), every sound's level and the mixer, the recipes that make the sounds and dance tunes |
| `Skins.cs`, `Bodies.cs`, `WardrobeUI.cs` | clothes and hair, body shapes, the dress-up screen (add new items at the end of a list) |
| `Emotes.cs`, `EmoteUI.cs` | emotes and their wheels |
| `MainMenuUI.cs`, `MenuUI.cs`, `ShopUI.cs`, `EndUI.cs`, `Lobby.cs` | menus, shop, win screen, barnyard lobby and podium |
| `Keys.cs`, `KeysUI.cs` | every key, button and wheel notch, what they do and the hints that name them; the CONTROLS page. Ask `Keys.Down`, `Held` or `Up` for an action, never `Input` |
| `Royale.cs` | Baad Royale: all its balance numbers, loot odds, the fog, knocking down, chests and supply drops. Match settings are in `MatchRules.cs`, gun numbers in `Core.cs` |
| `RoyalePlayer.cs`, `RoyaleBots.cs`, `RoyaleUI.cs` | gliding, falling, two gun slots and healing; the bots' looting, fighting and way finding; its HUD, maps and lobby |
| `RoyaleMap*.cs`, `RoyaleModels.cs` | the valley with its places and their stories; its loot, chests, hats and poses |
| `RoyaleTest.cs`, `RoyaleModelsTest.cs` | its tests, see below |
| `Campaign.cs` | the campaign, not built yet; the file says how to add levels |
| `WebHost.cs`, `Web.cs`, `Web.jslib` | friends in a browser: the little website in the host's game, and the game's side of it in the browser |
| `Net.cs`, `Sync.cs`, `Updates.cs` | playing over the network, where everybody is (30 times a second, smoothed), looking for updates here |
| `CrouchTest.cs` | `-testcrouch dir` and `-testcrouchnet dir`: tunnels, blocks overhead, poses and hits, with real copies of the game |
| `Batch.cs`, `UICache.cs` | the two things that keep it fast, see below |
| `PerfTest.cs` | `-testperf dir` measures every screen and map, `-testpix dir` takes the same pictures every time, `-testnet file seconds` logs how smoothly others move |
| `GunTest.cs` | `-autohost N -testguns dir` photographs every gun, shot and reload, bodies falling over and the numbers at the generators |
| `KeysTest.cs` | `-autohost 0 -testkeys dir` checks the keys and jumping with the wheel, `-keylog` writes down what the real ones do |

**Testing match settings:** add these when starting the game. Tests keep their own saved settings, away from yours.
- `-autolobby -testsettings dir` checks every setting. It waits for a second copy with `-autojoin 127.0.0.1 -testsettingsjoin dir`.
- `-autolobby -testskill 4` lets bots of each skill fight the next one up, 4 matches each, then plays whole matches with odd settings. With `-batchmode -nographics` it runs without a window, much faster than real time.

**Testing joining:** start one copy with `-autolobby -testjoin dir` and a second with `-testjoiner dir`. It checks that people get in from the lobby, never during a match or on the end screen, and that whoever is late waits and is let in after it. Other tests that need a friend in the match: `-autolobby -autostart 1` starts it once one is in.

**Testing Baad Royale:**
- `-autoroyale squad=2,flock=2 -testroyale dir` checks every rule one by one, then that a normal match still works.
- `-autoroyale "" -speed 4 -testroyale full` lets bots play three whole rounds and reports how long they took, who got stuck and how smoothly it ran.
- Over the network: `-royalelobby squad=1,flock=2 -autostart 1 -testroyalenet host` and `-autojoin 127.0.0.1 -testroyalenet friend`. Their lines should agree.
- `-testrmap dir` and `-testrmodels dir` photograph and check the map and the models.

**Keeping it fast:**
- Models are built from many small shapes. `Batch.Weld` turns things that never move into one mesh, `Batch.Kit` does it for a model that exists many times, `Batch.Joint` for a moving limb. Put the `Own` marker on anything that moves or disappears by itself, or it gets welded to the ground.
- Draw menus and HUD only with `Fill`, `Box`, `Txt`, `Lbl`, `Round`, `Img`, `Pic`, `Btn` and `Field`. The game keeps the finished picture of whatever didn't change; anything drawn directly with `GUI.` ends up underneath it.
- New shaders live in `Assets/Shaders` and travel inside the update, once for Mac and once for Windows (Baad Wars > Pack shaders after a change; it needs `com.unity.modules.assetbundle` in the package list for that moment only). Each computer tries them out on a tiny picture first, and draws the older, slower way if it looks wrong. `-plain` shows that way.
- The battle royale map is built once, bit by bit in the lobby, and kept for the next match (`RoyaleMap.Prepare`, `Show`, `Hide`). Nothing in it may break or change during a match; what a match adds to it is thrown away.
- A computer that stays under 48 fps gets plainer pictures by itself (`Game.Ease`).
- Somebody stutters? The host's log has a line every 15 seconds with each friend's ping, fps, slowest frame and whether their models are drawn the fast way.
- `-royalelobby squad=1,flock=4 -autostart 1 -testsoak dir 5 70` and `-autojoin 127.0.0.1 -testsoak dir2 5 70` play five matches in a row and write down memory and smoothness after each.
