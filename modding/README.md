# Modding toolkit

Source for the mod system in Food Battle Offline 2.1+ and for the **Space & Time** mod.
See [docs/MODS.md](../docs/MODS.md) for what mods are and how players install them.

This folder holds no game files. Building a mod needs your own Unity 6 project of the
game, made as described in [docs/BUILDING.md](../docs/BUILDING.md).

## Layout

| Path | What |
|---|---|
| `loader/FBModLoader.cs`, `loader/FBModMenu.cs` | In-game loader and Portal menu. They go in `Assets/Scripts/Assembly-CSharp/FBMod/`. |
| `loader/FBQuest.cs`, `FBArena.cs`, `FBAbility.cs` and the other `FB*.cs` | Quest objectives, waves, gates, pickups and the 13 basic enemy moves. Same folder as the loader. |
| `loader/FBAbilityEras.cs`, `FBHazard.cs`, `FBWeapon.cs`, `FBBoss.cs` | The 10 era moves, traps, era weapons and boss phases. Same folder. |
| `loader/FBSaveTransfer.cs`, `loader/FBSaveActivity.java` | Save export and import. The Java file goes in `Assets/Plugins/Android/`. |
| `loader/FBModQuery.androidlib/` | Adds `QUERY_ALL_PACKAGES` so the game can find installed mods. It goes in `Assets/Plugins/Android/`. |
| `editor/FBModBuilder.cs` | Editor script that runs the level generator, adds the space / time-rift backdrop and builds the bundles. It goes in `Assets/Editor/`. |
| `editor/FBLevelGen*.cs` | The level generator: builds each level from `layouts.json` (islands, bridges, walls, puzzles, waves, arena locks, boss move sets, navmesh). `FBLevelGen.Snapshot` writes a top-down map of every level to `tools/snaps/`. They go in `Assets/Editor/`. |
| `editor/FBEraArt.cs`, `FBEraMesh.cs`, `EraToon.shader` | Scenery, costumes, traps and weapons, all built from code. The shader goes in `Assets/Mods/SpaceTime/Era/`. |
| `editor/FBLookShots.cs` | `FBLevelGen.LookShots` takes pictures of every level and its enemies (`tools/looks/`). Needs graphics, so don't pass `-nographics`. |
| `tools/content.py` | **Edit this to make your own mod:** worlds, levels, base scene (used as a parts kit), theme, gravity, difficulty, enemy names and looks, dialogue. |
| `tools/layouts.py` | **The level designs.** Islands, bridges, walls, enemies and waves, puzzles and boss tuning for each level. Writes `layouts.json`. |
| `tools/themes.py` | Colour themes for scenery, as hue-band remaps. |
| `tools/make_levels.py` | Generates the mod scenes, materials and textures plus `mod.json`. |
| `tools/space_art.py` | Generates starfield and planet textures. |
| `tools/era_art.py` | Generates the ground textures and backdrops for each era. |
| `tools/pack_mod.py` | Packs a signed add-on APK. |

## Changes to the game's own code

The loader needs these small hooks (already in 2.1):

- `LevelManager`: a `SceneOverride` string. `StartCurrentSelectedLevel` loads it
  instead of the base level when it's set.
- `LocManager.AddModStrings(Dictionary<string,string>)`: adds the mod's text to
  every language.
- `PlayerData.GetTotalQuestStarsCollected`: skips quests named `mod:*`.
- `IntermissionScreen.TransitionScene`: starts
  `FBModLoader.EnsureSceneLoads(...)`, a safety net that finishes a scene load
  if the loading-screen transition stalls.
- `PersistenceManager.SaveCacheRequest.Process`: calls `SaveCacheInternal()`. It used to
  call a coroutine that never ran, so nothing was written until the app was paused.
  `PlayerData.SavePersistentData` queues `SaveCacheAsync` after each save.
- `GameplayHUD`: shows `FBQuest.Current.HudText` during mod quests.
- `AIMovementController.MoveToVector` and the NodeCanvas move actions: call `FBNav.Resume(agent)` after setting a
  destination, because Unity 5 and newer keep a stopped agent stopped.
- `ActionNode.DoMove` and `MovableBlock.Update`: call `FBNav.RecarveClosely(target)` after moving it. `LevelCleanup` raises the
  carving threshold to half a unit, which left the last bit of a gate's or block's move out of the navmesh.
- `MeshPrelighter`: writes `colors32`, because Unity 4 capped vertex light at 1, and reads light strength through
  `FBNav.OldIntensity`, as `ShaderManager` does, because converted scenes store it doubled.
- `AIProfile.AttackGotLost`: called by the three AI profiles. Frees an enemy whose attack animation was interrupted
  before its end event.
- `VisibilityManager`: `FBModMenu` raises the camera's far plane in mod levels so the backdrop is drawn; enemies still
  wake up at the old distance.
- `UICamera.Raycast`: returns false where `FBModMenu.Covers(pos)` does, so a tap on Portal or Save doesn't reach the village.
- `GameplayInputHandler.IsTouchPositionOverHUD`: returns true when `FBModMenu.OverHud(pos)` does, so tapping
  the weapon button doesn't also move the player.
- `VillageBaseScreen`: the Portal button is added at runtime by `FBModMenu`, with
  no scene edits.

## Building a mod

Set `FB_PORT` to the folder that holds `ripped/ExportedProject` (your Unity project)
and `tools/Unity6000.0.85f2`. Then:

```bash
pip install pillow numpy
python tools/space_art.py "$FB_PORT/ripped/ExportedProject/Assets/Mods/SpaceTime/Shared"
python tools/era_art.py "$FB_PORT/ripped/ExportedProject/Assets/Mods/SpaceTime/Era"
python tools/make_levels.py          # scenes, materials, textures, mod.json, levels.txt
python tools/layouts.py              # level designs -> layouts.json
Unity -batchmode -quit -nographics -projectPath "$FB_PORT/ripped/ExportedProject" \
      -buildTarget Android -executeMethod FBModBuilder.Build
export FB_KS_PASS=...                 # your keystore password (FB_KEYSTORE / FB_KS_ALIAS optional)
python tools/pack_mod.py "$FB_PORT/mod_src/build/spacetime" FoodBattle_Mod_SpaceTime.apk
```

To build the mod **into** the game instead, as 2.2.0 does, copy `mod.json` and the `*.bundle` files to
`Assets/StreamingAssets/mods/spacetime/` before building the game, and skip `pack_mod.py`.

`make_levels.py` caches recoloured textures and materials. Delete
`Assets/Mods/SpaceTime/Textures/<theme>` or `Materials/<theme>` after you change a theme.

### Limits

- Mods are data only. Enemies are re-skinned and renamed copies of existing ones.
  Bosses can switch on any attack the game's boss AI already has (melee, ranged,
  charge, jump smash, shockwave, summon) and get new health, damage, speed and armour,
  but new attack types would need new code.
- Puzzles use the game's own level scripts (pressure plates, timed plates,
  enemy-only plates, damage targets, "all enemies dead" checks, AND-gates, move /
  show / hide actions). Enemies that appear later (waves) need the 2.1.1 loader.
- Bundles must be built with the same Unity version as the game (6000.0.85f2).
- Sign every version of your mod with the same key so it can update in place.
