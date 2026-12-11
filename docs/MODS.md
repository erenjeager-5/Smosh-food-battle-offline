# Mods (add-on levels)

From **2.1.0**, Food Battle Offline can load **mods**: extra worlds and levels that
install as a separate small app next to the game. A mod only **adds** content.
Your save, coins, items and story progress stay as they are, whether you install
the mod at the start or after finishing all six acts.

## Installing a mod

1. Install (or update to) **Food Battle Offline 2.1.0 or newer**. 2.1 installs over
   2.0 and keeps your save.
2. Install the mod APK, for example `FoodBattle_Mod_SpaceTime_v1.0.apk`, the same way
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

Requested by players: two new worlds with 11 levels in total.

### Galactic Grub (space)

| Level | What's new |
|---|---|
| Moon Cheese Crater | Ian's Mom is beamed up to the Moon. Moon Cheese Donuts, Alien Jelly and Asteroid Meatballs. |
| Meatball Mars | The red planet, with Asteroid Meatballs raining down. |
| Comet Freeze | An icy comet full of Comet Donuts. |
| Nebula Noodles | A glowing nebula with Nebula Jelly and Black Hole Cream. |
| The Big Cheese | Boss: the Alien Jelly Queen and The Big Cheese. |

Every space level has a starfield, planets (including a frosted donut planet) and
**low gravity**: you float slightly above the ground, and hit sparks and debris
drift down slowly.

### Donut Time Warp (time travel)

A time portal links the eras. Each era has its own donut boss:

| Level | Boss |
|---|---|
| Stone Age | **Rock Donut**: slow, but very tough |
| Ancient Egypt | **Pharaoh Pyramid Donut**, with Mummy Donuts and Scarab Holes |
| Medieval | **Sir Sprinkles, Knight Donut**, with his sprinkle shield |
| Wild West | **Cowboy Donut**, who flings Lasso Holes |
| Future | **Cyber Donut 3000**, with laser glaze |
| Finale: Donuts of All Time | The Rock Donut, the Pharaoh, Sir Sprinkles and the Cowboy team up |

Every level has its own colour theme, recoloured enemies and new dialogue.

> Mods can't add new code, so mod enemies keep the moves of the enemies they are
> based on (for example, the Rock Donut fights like the original White JuggerNut).
> The new names, looks, levels and story are all new.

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
- `mod.json` lists the worlds and levels (name, scene, bundle, which level unlocks it,
  gravity) plus text strings for enemy names and dialogue.

## Making a mod

The Space & Time tooling lives in [`modding/`](../modding). Its README has the build
steps.

| File | What it does |
|---|---|
| `tools/content.py` | Worlds, levels, enemy names and looks, dialogue |
| `tools/themes.py` | Colour themes (moon, mars, ice, egypt, west, future…) |
| `tools/make_levels.py` | Copies base levels into new scenes, recolours scenery and enemies, swaps names and dialogue, writes `mod.json` |
| `tools/space_art.py` | Generates the starfield and planet textures |
| `editor/FBModBuilder.cs` | Unity editor script: adds the space backdrop and builds the AssetBundles |
| `tools/pack_mod.py` | Packs `mod.json` and the bundles into a signed add-on APK |
| `loader/` | The loader and Portal menu included in the game from 2.1 |

A mod must be built with the **same Unity version (6000.0.85f2)** as the game.
To update an installed mod, it must also be signed with the **same key**.
