# Mods and the Space & Time levels

**From 2.2.0, Space & Time is built into the game.** Open the game and tap **Portal** in the
village. Levels unlock in order, and there's nothing else to install.

The levels only **add** content. Your save, coins, items and story progress stay as they are.

If you installed the separate mod app for 2.1, you can uninstall it. Your progress is kept, because
it's stored in the game's own save.

## Installing other mods

Food Battle Offline can also load extra level packs that install as a small separate app:

1. Install the mod APK like any other app. It has no icon of its own.
2. Open the game and tap **Portal**.

To remove one, uninstall it like any app (it's listed as *Food Battle mod: …*).

**Alternative:** if your device won't let apps see each other, copy the mod APK into
`Android/data/com.smosh.foodbattle/files/mods/` (create the `mods` folder). The game
loads mods from there too.

## Space & Time

Requested by players: two new worlds with 11 levels in total, all on brand-new maps.
Every level is a proper quest:

- **Objectives** on screen, with progress counts, wave counters and survival timers.
- **An arrow** that leads you to the next objective, around walls and over bridges.
- **Story scenes** with Tickputt and Ultimate Fat Guy as the quest moves along.
- **Tickputt's portal** opens at the end once every objective is done.

### New enemy moves

Attacks show a red warning on the ground first, so you can dodge them.

| Move | What it does |
|---|---|
| Dash | Charges in a straight line |
| Leap | Jumps onto where you're standing |
| Meteors | Calls down several impacts around you |
| Shockwave | Slams the ground all around itself |
| Blink | Teleports behind you |
| Lasso | Ropes you in and holds you |
| Beam | Fires a long laser |
| Summon | Calls in minions |
| Split | Breaks into smaller copies when beaten |
| Explode | Blows up when beaten |
| Shield | Blocks most damage for a few seconds |
| Slime | Leaves sticky puddles |
| Rewind | Turns back time once to heal |

The Donut Time Warp adds ten more:

| Move | What it does |
|---|---|
| Roll | Curls up and rolls at you, sometimes several times in a row |
| Fissure | Cracks the ground in a line towards you |
| Burrow | Digs under, follows you, then bursts up |
| Tornado | Sends a whirlwind that chases you |
| Bombs | Throws dynamite with a short fuse |
| Sweep | Swings a laser round in a wide arc |
| Breath | Breathes fire in a cone |
| Clones | Hides among fake copies that fall over in one hit |
| Rally | Heals nearby donuts and speeds them up |
| Time Slow | Halves your speed if you're caught in the bubble |

### Era weapons

Each era has a weapon to find. It replaces your sword until the level ends and hits harder.
Your sword's level still counts. Tap its button on the right for the special attack.

| Weapon | Special |
|---|---|
| Boulder Drumstick | **Quake**: hurts and stuns everything around you |
| Golden Baguette | **Sunbeam**: a beam through every enemy in a line |
| Candy Cane Lance | **Charge**: dash straight through enemies |
| Dynamite Churros | **Kaboom**: throws three bombs |
| Plasma Whisk | **Orbital**: strikes up to six enemies from above |
| Time Rolling Pin | **Freeze**: stops every donut nearby for a few seconds |

### Galactic Grub (space)

| Level | The quest |
|---|---|
| Moon Cheese Crater | Beam in a moon bridge, clear the Alien Jelly, collect moon rocks, survive an ambush and rescue Ian's Mom |
| Meatball Mars | Race through an airlock, hold the Dust Bowl, smash the meteor rocks and beat the Comet Donuts |
| Comet Freeze | Find heat crystals in an ice maze, survive the frozen lagoon for 40 seconds, then thaw the comet |
| Nebula Noodles | Smash the power crystals, hold the reactor core and grab the Nebula Core |
| The Big Cheese | Realign three satellite dishes, then fight the **Jelly Queen** and **The Big Cheese** |

Space levels have a starfield, planets and **low gravity**.

### Donut Time Warp (time travel)

| Level | The quest | Boss |
|---|---|---|
| Stone Age | Hunt Sabertooth Crullers, dodge boulders in the maze, find the fire stones and light signal fires on the lava path | **Rock Donut** |
| Ancient Egypt | Clear the temple, light a brazier in all four tombs and cross the Hall of Blades | **Pharaoh** |
| Medieval | Cross the siege field, storm the courtyard, raise your banners and slay the **Dragon Donut** | **Sir Sprinkles** |
| Wild West | Win a street brawl, recover the stolen gold, ring the town bells and dodge the mine carts | **Cowboy Donut** |
| Future | Shut down the droids, wreck and hack the servers, survive the meltdown and cross the laser hangar | **Cyber Donut 3000** |
| **Finale: Donuts of All Time** | Smash the time anchor in all five eras, then enter the rift | **All seven, at once** |

**The finale is meant to be brutal.** Enemies have +160% health and +110% damage,
and use their moves far more often than anywhere else. Every era island locks you in
for three waves, with that era's traps. The rift has **five waves**, and the last one is all seven bosses
together. Each boss can rewind time once to heal.

Era bosses get angrier at two thirds and one third health: they attack faster, and most switch on
a trap in their arena.

Every level also has two hidden stars on optional islands.

## How it works

- **A mod is a code-free Android app.** Its manifest carries
  `<meta-data android:name="foodbattle.mod" android:value="1"/>`, and its `assets/`
  hold `mod.json` and Unity AssetBundles (one per level, plus `shared.bundle`).
  Everything is stored uncompressed, so the game reads the bundles straight out of
  the installed APK with `AssetBundle.LoadFromFile(apk, 0, offset)`.
- **Built-in mods.** The game also reads `assets/mods/<id>/` in its own APK, laid out the same way. Space & Time
  ships like this. If a mod is both built in and installed, the newer version is used.
- **Discovery.** The game lists installed apps with that meta-data. This needs
  `QUERY_ALL_PACKAGES` on Android 11+. It also checks `files/mods/*.apk`.
- **Progress.** Mod levels are saved in the normal save file under their own quest
  IDs (`mod:<modId>:<levelId>`). Coins and items go to your normal wallet. Mod stars
  don't count towards unlocking the base game's acts.
- **Levels** are scenes built with the same Unity project as the game, so they reuse
  the game's player, combat, enemies and HUD. Each level can set a gravity scale.
- **Quests and enemy moves** come from scripts inside the game (`FBQuest`, `FBArena`,
  `FBAbility`, `FBHazard`, `FBWeapon`, `FBBoss` and friends). A mod only holds data that uses
  them, which is why this mod needs 2.2.0.
- `mod.json` lists the worlds and levels (name, scene, bundle, which level unlocks it,
  gravity) plus text strings for enemy names and dialogue.

## Making a mod

The Space & Time tooling lives in [`modding/`](../modding). Its README has the build
steps.

| File | What it does |
|---|---|
| `tools/content.py` | Worlds, levels, enemy names and looks, dialogue |
| `tools/themes.py` | Colour themes (moon, mars, ice, egypt, west, future…) |
| `tools/make_levels.py` | Copies base levels into new scenes (as a parts kit), recolours scenery and enemies, swaps names and dialogue, writes `mod.json` |
| `tools/layouts.py` | **The level designs**: islands, bridges, walls, enemies, waves, puzzles and boss move sets for all 11 levels |
| `editor/FBLevelGen*.cs` | Unity editor scripts that build each level from its layout: island meshes, bridges, puzzle wiring, waves, arena locks, navmesh. `FBLevelGen.Snapshot` renders a top-down map of every level for checking |
| `tools/space_art.py` | Generates the starfield and planet textures |
| `editor/FBModBuilder.cs` | Unity editor script: runs the level generator, adds the space / time-rift backdrop and builds the AssetBundles |
| `tools/pack_mod.py` | Packs `mod.json` and the bundles into a signed add-on APK |
| `loader/` | The loader, Portal menu, quest system and enemy moves included in the game |

A mod must be built with the **same Unity version (6000.0.85f2)** as the game.
To update an installed mod, it must also be signed with the **same key**.
