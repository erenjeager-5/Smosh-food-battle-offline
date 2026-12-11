# Mods (add-on levels)

From **2.1.0**, Food Battle Offline can load **mods**: extra worlds and levels that
install as a separate small app next to the game. A mod only **adds** content.
Your save, coins, items and story progress stay as they are, whether you install
the mod at the start or after finishing all six acts.

## Installing a mod

1. Install (or update to) **Food Battle Offline 2.1.1 or newer** (Space & Time 2.0 needs it). 2.1.1 installs over
   2.0 and keeps your save.
2. Install the mod APK, for example `FoodBattle_Mod_SpaceTime.apk`, the same way
   you installed the game. It has no icon of its own, because it is only a data pack.
3. Open the game. A **Portal** button appears on the village screen, under the
   settings button.
4. Tap **Portal** to see each mod's worlds and levels. Levels unlock in order. Finished
   levels show **Completed**.

To remove a mod, uninstall it like any app (it's listed as *Food Battle mod: …*).
Your save isn't affected.

**Alternative:** if your device won't let apps see each other, copy the mod APK into
`Android/data/com.smosh.foodbattle/files/mods/` (create the `mods` folder). The game
loads mods from there too.

## Space & Time (official example mod)

Requested by players: two new worlds with 11 levels in total. **Version 2.0 of the mod**
(needs game **2.1.1**) rebuilds every level from scratch. None of them reuse a base-game
map. Each one is a new set of floating islands joined by bridges, and each has its own
puzzle idea built from the game's switches, gates and triggers:

| Puzzle piece | How it works |
|---|---|
| Pressure plate | Stand on it to open a gate or beam in a missing bridge |
| Timed plate | The gate only stays open for a few seconds, so run |
| Hidden switch | Buried under moss, ferns or hedges: cut the plants to find it |
| **Lure plate** (red) | Only an **enemy** can press it. Lead one onto it |
| Crystal / target strike | Hit every target within a few seconds of each other |
| Arena lock | The gates slam shut until every enemy, and every wave, is beaten |
| Multi-lock | Several of the above at once (for example, a lured enemy **and** you on the other plate) |

### Galactic Grub (space)

| Level | The idea |
|---|---|
| Moon Cheese Crater | **Moon bridges.** The craters aren't connected until you find the switches that beam the bridges in. One is hidden under moon moss, and one needs two switches. |
| Meatball Mars | **Airlock races.** Timed gates that slam shut again, each faster than the last, then a dust-bowl ambush that locks you in for two waves. |
| Comet Freeze | **Lure the comets.** An ice maze, then switches only an enemy can press. The last gate needs a lured donut *and* you on the other plate. |
| Nebula Noodles | **Crystal strike.** Hit every glowing pylon within seconds, clear both side nebulas, then survive the core's two waves. |
| The Big Cheese | **Satellite gauntlet.** Three satellites, each opened a different way, must all be cleared before the bridge to the crater appears. Then the **Alien Jelly Queen** (summons, shockwave) and **The Big Cheese** (jump smash, charge). |

Every space level has a starfield, planets (including a frosted donut planet) and
**low gravity**: you float slightly above the ground, and hit sparks and debris
drift down slowly.

### Donut Time Warp (time travel)

| Level | The idea | Boss |
|---|---|---|
| Stone Age | **Boulder maze.** Three switches hidden under giant ferns in the maze's dead ends open the pit. | **Rock Donut**: slow, armoured, very tough, with jump smash and shockwave |
| Ancient Egypt | **Four seals.** Each corner tomb locks you in with mummies, and a seal plate waits inside each one. Press all four to raise the bridge. | **Pharaoh Pyramid Donut**: summons minions, shockwave |
| Medieval | **Castle siege.** Strike the winch to drop the drawbridge, storm the courtyard, take both towers, then sprint through the portcullis before it drops. | **Sir Sprinkles, Knight Donut**: charges, sprinkle shield (takes half damage) |
| Wild West | **Showdown town.** Ring the saloon bell, lasso a bandit onto the bank's plate, then outrun the canyon gate. | **Cowboy Donut**: shoots from range, charges |
| Future | **Laser grid.** Laser-fence halls, server rooms opened by a timed switch and a lured droid, a three-pylon strike and a three-wave reactor. | **Cyber Donut 3000**: lasers, shockwave, summons droids |
| **Finale: Donuts of All Time** | **The hardest level in the game.** Five era islands around a rift hub, each sealed by a different puzzle and guarded by two waves of that era's elite donuts. Beat all five, then a 5-second dash opens the Time Rift: **seven bosses from both worlds** across three waves, with the arena locked. | All of them, at once |

Difficulty climbs through the arc: enemies get stronger level by level, and the
finale runs at the game's maximum enemy level plus **+80% health and +50% damage**.
Every level has two hidden stars on optional islands, and every level has its own
colour theme, recoloured enemies and new dialogue.

## How it works

- **A mod is a code-free Android app.** Its manifest carries
  `<meta-data android:name="foodbattle.mod" android:value="1"/>`, and its `assets/`
  hold `mod.json` and Unity AssetBundles (one per level, plus `shared.bundle`).
  Everything is stored uncompressed, so the game reads the bundles straight out of
  the installed APK with `AssetBundle.LoadFromFile(apk, 0, offset)`.
- **Discovery.** The game lists installed apps with that meta-data. This needs
  `QUERY_ALL_PACKAGES` on Android 11+. It also checks `files/mods/*.apk`.
- **Progress.** Mod levels are saved in the normal save file under their own quest
  IDs (`mod:<modId>:<levelId>`). Coins and items go to your normal wallet. Mod stars
  don't count towards unlocking the base game's acts.
- **Levels** are scenes built with the same Unity project as the game, so they reuse
  the game's player, combat, enemies and HUD. Each level can set a gravity scale.
- **Puzzles need no new code.** Plates, gates, waves and arena locks are wired from
  the game's own level scripts (`SwitchNode`, `ConditionNode`, `ActionNode`,
  `BranchNode`). Bosses get new move sets by turning on attacks the game's boss AI
  already has (charge, ranged, jump smash, shockwave, summon), with new health,
  damage, speed and armour values.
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
| `loader/` | The loader and Portal menu included in the game from 2.1 |

A mod must be built with the **same Unity version (6000.0.85f2)** as the game.
To update an installed mod, it must also be signed with the **same key**.
