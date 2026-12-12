# Changelog

## 2.2.0 — Donut Time Warp remade

Installs over any 2.x and keeps your save. The Space & Time levels are now **built in**:
one APK, nothing else to install.

### Added
- **Every Donut Time Warp era has its own look**: floors, scenery, landmarks and
  backdrops for the Stone Age, Egypt, the Middle Ages, the Wild West, the Future and
  the Time Rift. Most donuts and every era boss wear costumes.
- **11 new enemies**: Sabertooth Cruller, Volcano Donut, Cobra Cruller, Sandstorm Genie,
  Dragon Donut, Catapult Crumpet, Dynamite Dan, Rattlesnake Roll, Drone Donut,
  Hologram Donut and the Time Reaper.
- **10 new enemy moves**: rolls, ground cracks, burrowing, tornadoes, dynamite, sweeping
  lasers, fire breath, fake clones, rallying and slowing time.
- **6 era weapons** to find in the levels, each with a special attack button.
- **Traps**: rolling boulders, lava vents, spikes, catapult fire, mine carts and laser
  turrets. They hurt enemies too.
- **New places**: the lava path, the Hall of Blades, the siege field, the dragon's nest,
  the church, the mine and the laser hangar.
- **Boss fights in three phases**, with a big health bar.

### Changed
- **Space & Time ships inside the game.** If the separate mod app from 2.1 is still installed, you can
  uninstall it. Levels don't show up twice, and your progress stays.
- Space & Time 2.2 needs game 2.2.0. Older versions say they need an update.
- Enemies in the space levels now show their proper colours.
- Calmer colours in every mod level: no more glaring floors, neon lines or very strong
  contrast.
- Story levels have the original game's softer lighting again.
- The quest text and the boss health bar have their own place at the top, so they no longer
  cover the stars or your health on tablets.

### Fixed
- **Enemies that froze instead of chasing you**, in story levels and mod levels.
- **Gates that still blocked the way after opening.** The same goes for the spot next to a
  puzzle block you just pushed.
- **Enemies that could stay frozen mid-attack.** If an enemy's attack gets cut off, it now
  starts moving again after a few seconds.
- **Missing scenery in mod levels.** The moat, stars and planets around the levels were too
  far away for the camera to draw.
- **Wrong tints in the Donut Time Warp.** Levels took on the coloured light of the story level
  they were built from, such as an all-blue Medieval.
- **Neon colours in story levels.** The lights had been too strong since 2.0.
- **Saves that could stop loading.** Picking up an item you already owned in a mod level
  (2.1.0 to 2.1.3) stored it twice, and the game then hung on the loading screen. Damaged
  saves are repaired when 2.2.0 opens them.
- **Charlie in the village** opened an unused map screen. Tapping him now opens his store.
- **Portal and Save on tablets** could open Anthony's house, which lies behind them.

## 2.1.3 — Mod level loading fix

### Fixed
- **Mod levels that wouldn't open** after you had already played one, until the game was
  restarted. This affected 2.1.2. The mod itself didn't change.

### Known problem
- Saves can still be damaged by picking up an item you already own in a mod level. 2.2.0
  fixes this and repairs damaged saves.

## 2.1.2 — Real quests, new enemy moves, save transfer

Installs over any 2.x and keeps your save. Get the matching
`FoodBattle_Mod_SpaceTime.apk` (mod version 2.1) too.

### Added
- **Every Space & Time level is now a real quest**: on-screen objectives, story scenes,
  waves, survival timers, an arrow to the next goal, and a portal at the end.
- **13 new enemy moves**, such as dashes, meteors, lassos, lasers, teleports, shields and
  time rewinds. Attacks show a red warning first so you can dodge.
- **Move your save.** A **Save** button in the village exports and imports your
  progress, including saves from the old 1.x game. See
  [docs/SAVE-TRANSFER.md](docs/SAVE-TRANSFER.md).

### Changed
- **The finale is much harder**: tougher enemies, three waves on each era island, and
  a five-wave final battle that ends with all seven bosses at once.
- Space & Time 2.1 needs game 2.1.2. Older versions say they need an update.

### Fixed
- **Your progress is now written to the device as you play.** Before, it was only written
  when you left the app, so a crash lost everything since you opened it.
- Mod levels that couldn't be finished, or could trap you on a side island.
- Mod levels with ground so bright or dark that it was hard to see.

### Docs
- Saves from 1.x **do** work in 2.x. The docs used to say they didn't.

## 2.1.1 — Space & Time 2.0

Installs over 2.0 / 2.1.0 and keeps your save. Get the matching
`FoodBattle_Mod_SpaceTime.apk` (mod version 2.0) too.

### Changed
- **Every Space & Time level is brand new.** The first version re-themed existing
  maps. Now all 11 levels are new floating-island layouts, each built around its own
  puzzle: beamed-in moon bridges, timed airlock races, lure plates only an enemy can
  press, crystal strikes, a satellite gauntlet, a boulder maze, four tomb seals, a
  castle siege, a Wild West showdown and a laser grid. See [docs/MODS.md](docs/MODS.md).
- **Bosses fight differently.** The Rock Donut is slow and armoured with a jump smash.
  The Pharaoh summons minions. Sir Sprinkles charges and blocks half your damage. The
  Cowboy shoots from range. Cyber Donut 3000 does all of the above.
- **New finale: Donuts of All Time.** The hardest level in the game: five era
  islands, each with its own puzzle and two elite waves, then a locked rift arena
  with seven bosses across three waves, at max enemy level with +80% health and
  +50% damage.
- Difficulty now climbs steadily through both worlds.
- Every enemy in the mod now has its own name (a few still showed base-game names).

### Fixed
- Enemies that appear later in a level (waves, ambushes) can now be auto-targeted
  and hit normally.

### Docs
- Updated compatible-devices list: [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md).

## 2.1.0 — Mods

Installs over 2.0 and keeps your save.

### Added
- **Mod support.** Add-on level packs install as separate, code-free APKs.
  The game finds them automatically, or in `files/mods/`. A new **Portal** button
  in the village lists each mod's worlds and levels. Mod progress is saved with
  your normal save, and coins and items earned in mods go to your wallet. Mod
  stars don't count towards unlocking the base game's acts. See
  [docs/MODS.md](docs/MODS.md).
- **Space & Time mod** (separate download, `FoodBattle_Mod_SpaceTime.apk`):
  - **Galactic Grub**: 5 space levels (Moon Cheese Crater, Meatball Mars, Comet
    Freeze, Nebula Noodles, The Big Cheese), with starfields, planets, low gravity,
    Alien Jelly, Asteroid Meatballs and Moon Cheese Donuts.
  - **Donut Time Warp**: Stone Age (Rock Donut), Ancient Egypt (Pharaoh Donut),
    Medieval (Sir Sprinkles, Knight Donut), Wild West (Cowboy Donut), Future
    (Cyber Donut 3000), and a finale where the era bosses team up.
  - Re-themed scenery, re-coloured and renamed enemies, and new dialogue in every level.
- Modding toolkit in [`modding/`](modding).

### Fixed
- A level could stay on the loading screen if its transition animation didn't
  finish. A safety net now completes the load.

### Changed
- Needs the `QUERY_ALL_PACKAGES` permission so it can find installed mods.

## 2.0.0 — Unity 6 port

The whole game rebuilt on **Unity 6** so it runs on 64-bit-only phones and
current Android. All 1.1.0 offline fixes are carried over.

### Added
- Native **64-bit ARM (arm64-v8a)** and **x86_64** code alongside 32-bit ARM:
  runs on 64-bit-only phones (Pixel 7 and newer, Galaxy S24/S25 and other
  recent flagships), Chromebooks and the Android Studio emulator.

### Changed
- Ported from Unity 4.6.1 to **Unity 6 (6000.0.85f2, IL2CPP)**, starting from
  an [AssetRipper](https://github.com/AssetRipper/AssetRipper) export of the
  fixed 1.1 game data.
- All **68 shaders** rewritten for Unity 6 from the original GLSL recovered from
  the game, keeping their names and properties so every material still works.
- Game scripts migrated to Unity 6 APIs (component shortcuts, `PhysicMaterial`,
  `UnityEngine.AI` navigation, scene-loaded callbacks, removed platforms, and
  similar changes).
- Dead third-party SDK bridges made no-ops: Facebook, Chartboost, MAT,
  Localytics, Tapstream, prime31 Etcetera and GoogleIAB, and the Google Play
  OBB downloader.
- Cutscenes now play through an in-engine `VideoPlayer`; the old full-screen
  movie API froze the game on Unity 6.
- `minSdkVersion` 14 → **23** (Android 6.0), `targetSdkVersion` 23 → **35**.
- Signed with a **new key**: uninstall 1.x before installing 2.0. Saves from
  1.x don't carry over.

### Fixed
- Case-insensitive `Resources` loading restored (Unity 4 behaviour the game's
  code relies on; Unity 6 is case-sensitive).
- **Navigation recovered from the original game**: Unity 6 can't read Unity
  4.6 navmeshes, and a fresh bake found no walkable ground (the shipped scenes
  have no static flags). The original navmesh tiles of all 33 levels were
  decoded and rebuilt as Unity 6 navmeshes with the same walkable areas and
  connections, so the player and enemies move exactly where they did before.
- **Character animation recovered**: the export left all 41 animator
  controllers empty, so nothing animated and attacks never landed. They were
  rebuilt from the compiled controllers in the original game (states,
  transitions, blend trees, parameters and layers).
- Player character no longer renders black (the clothing texture atlas is now
  kept after its render camera is destroyed).
- Sword-trail effect no longer produces invalid geometry, and pooled sounds no
  longer spam warnings.
- Act V glow effects (Unity 4 legacy particles, removed from Unity) rebuilt as
  `ParticleSystem`s from their original settings.
- Duplicate object IDs left by the export repaired in **37 prefabs**, including
  the village, map, inventory and shop screens.

### Known limitations
- Needs Android 6.0+ and a GPU with OpenGL ES 3.0 or Vulkan. Older devices
  should keep using 1.x.
- Real-money purchases, friends, accounts, promo codes and restore purchases
  still require the original servers.

## 1.1.0

### Added
- **Crystals for coins.** With Google Play billing gone, the Crystals tab in
  Stevie's store showed "Offline". It now sells the game's own crystal packs for
  coins, priced like the coin pack of the same tier in the original store
  (5 crystals = 100 coins, 25 = 500, 60 = 1,500, 150 = 5,000, 400 = 10,000,
  1,000 = 30,000). Tap a pack once to arm it and again to buy. The crystal packs
  on the in-level revive screen work the same way.

### Fixed
- Pet card, pet level-up and pet evolution screens showed raw placeholders
  (`[PetName] - Lv[Level]`, `[petType]`, `[food]`, `[level]`, `[xp]`,
  `[ability]`) on devices set to French, German, Italian or Spanish.

### Changed
- New companion library `FoodBattleOffline.dll`, injected with Mono.Cecil, for
  the features above. Building now also needs the .NET 8 SDK.

## 1.0.0 — Offline Edition

First complete offline release of _Smosh: Food Battle The Game_ v1.31 (Android).

### Fixed
- Startup hang on the server health check, login and player fetch
- Player profile wiped on every scene change (missing `DontDestroyOnLoad`) —
  restored the starter Celery Sword (and with it tap-to-move), clothing, coins
  and crystals
- Saving and loading never worked (`forceOnlineConnection`)
- Story dialogue stuck on screen (analytics exception in `DialogueScreen.Start`)
- Black screen after leaving any building or shop (`CanMakePurchases`)
- Challenge Mode unplayable (server-side energy)
- Possible freezes at level start/end waiting for the ad server
- Local reminder notifications never initialised
- Errors at every level start from the missing analytics record
- Every remaining online request hanging forever (`ServiceRequest.Execute`)

### Changed
- Expansion (OBB) data merged into the APK — one file to install
- Game code ships pre-decrypted with all fixes built in; no runtime injection
- `targetSdkVersion` raised to 23 so Android 14+ can install it
- x86 libraries removed so PC emulators use ARM translation
- Ads removed

### Known limitations
- Real-money purchases, friends, accounts, promo codes and restore purchases
  require the original servers and show "Offline" / "not connected"
- 32-bit ARM only: does not run on 64-bit-only phones or Android Studio's emulator
