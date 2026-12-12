<div align="center">

<img src="assets/banner.jpg" alt="Smosh Food Battle Offline for Android" width="100%">

# Smosh Food Battle Offline

**Smosh: Food Battle The Game (2014), playable again on modern Android. No servers needed.**

[![Release](https://img.shields.io/badge/release-2.2.0-blueviolet)](CHANGELOG.md)
[![Platform](https://img.shields.io/badge/Android-6.0_to_16-3DDC84?logo=android&logoColor=white)](docs/COMPATIBILITY.md)
[![Engine](https://img.shields.io/badge/engine-Unity_6-222222?logo=unity&logoColor=white)](docs/TECHNICAL.md#the-unity-6-port-20)
[![Checks](https://github.com/erenjeager-5/Smosh-food-battle-offline/actions/workflows/checks.yml/badge.svg)](https://github.com/erenjeager-5/Smosh-food-battle-offline/actions/workflows/checks.yml)
[![License](https://img.shields.io/badge/license-MIT_(tools_and_docs)-blue)](LICENSE)
[![Discord](https://img.shields.io/badge/Discord-join-5865F2?logo=discord&logoColor=white)](https://discord.gg/BmYZ72aUM3)
[![Stars](https://img.shields.io/github/stars/erenjeager-5/Smosh-food-battle-offline?style=flat&color=ffd64a)](https://github.com/erenjeager-5/Smosh-food-battle-offline/stargazers)

[Screenshots](#screenshots) ·
[What's new](#whats-new) ·
[Features](#features) ·
[Compatibility](#compatibility) ·
[Install](#installing) ·
[How it works](#how-it-works) ·
[FAQ](docs/FAQ.md)

</div>

> [!IMPORTANT]
> **This repository does not contain the game.** It holds documentation, patch tooling and mod
> source code. _Smosh: Food Battle The Game_ is copyrighted by its owners, and this is an
> unofficial fan project. See the [disclaimer](#disclaimer).

## About

When the servers for _Smosh: Food Battle The Game_ shut down, the Android version stopped
working. It hung on the loading screen, and once that was worked around it lost progress on
every scene change, crashed when leaving buildings and locked Challenge Mode for good.

This project fixes those problems and brings the whole game back **offline**: the full story,
all six acts, crafting, pets, shops and Challenge Mode. It's also rebuilt on **Unity 6** with
64-bit code, and comes with a new 11-level adventure called **Space & Time**.

**Made for a wide range of systems:** Android phones and tablets from Android 6.0 to 16,
Chromebooks, and PC through BlueStacks and other emulators. Older Android 4.x and 5.x devices
can use the 1.x build. [See the device list](#compatibility), including which ones have been tested.

## Screenshots

| Village | Stone Age | Ancient Egypt |
|:---:|:---:|:---:|
| <img src="screenshots/smosh-food-battle-village.jpg" alt="Smosh Food Battle village hub" width="100%"> | <img src="screenshots/smosh-food-battle-stone-age.jpg" alt="Smosh Food Battle Stone Age boss fight" width="100%"> | <img src="screenshots/smosh-food-battle-ancient-egypt.jpg" alt="Smosh Food Battle Ancient Egypt level" width="100%"> |
| **Medieval** | **Wild West** | **Future** |
| <img src="screenshots/smosh-food-battle-medieval.jpg" alt="Smosh Food Battle Medieval dragon fight" width="100%"> | <img src="screenshots/smosh-food-battle-wild-west.jpg" alt="Smosh Food Battle Wild West Cowboy Donut boss" width="100%"> | <img src="screenshots/smosh-food-battle-future.jpg" alt="Smosh Food Battle Future Cyber Donut boss" width="100%"> |
| **Moon** | **Comet** | **Final battle** |
| <img src="screenshots/smosh-food-battle-space-moon.jpg" alt="Smosh Food Battle moon level" width="100%"> | <img src="screenshots/smosh-food-battle-space-comet.jpg" alt="Smosh Food Battle comet level" width="100%"> | <img src="screenshots/smosh-food-battle-final-battle.jpg" alt="Smosh Food Battle final battle with every boss" width="100%"> |

<details>
<summary><b>The original game: map, story, kitchen and shop</b></summary>

| World map | Story level | Story dialogue |
|:---:|:---:|:---:|
| <img src="screenshots/map.png" alt="Smosh Food Battle world map" width="100%"> | <img src="screenshots/gameplay.png" alt="Smosh Food Battle story level gameplay" width="100%"> | <img src="screenshots/dialogue.png" alt="Smosh Food Battle story dialogue" width="100%"> |
| **Village** | **Kitchen (crafting)** | **Shop** |
| <img src="screenshots/hub.png" alt="Smosh Food Battle original village" width="100%"> | <img src="screenshots/kitchen.png" alt="Smosh Food Battle kitchen crafting" width="100%"> | <img src="screenshots/shop.png" alt="Smosh Food Battle shop" width="100%"> |

</details>

## What's new

**2.2.0 (latest)**

- **One APK.** The Space & Time levels are built in, so there's nothing else to install.
- **Donut Time Warp remade**, with a different look for every era.
- **11 new enemies, 10 new enemy moves and 6 era weapons** with special attacks.
- **Traps and three-phase boss fights.**
- **Fixes** for enemies that froze, gates that blocked the way after opening, and colours that
  were too bright.

**2.1.x**

- All 11 Space & Time levels became full quests with objectives, story and boss fights.
- 13 new enemy moves, including meteors, lasers, lassos and teleports.
- A much harder final level.
- [Save transfer](docs/SAVE-TRANSFER.md), including from the old 1.x version.

Full history: [CHANGELOG.md](CHANGELOG.md)

## Features

| | |
|---|---|
| **Full story** | All 30 levels across 6 acts, with the story dialogue in English |
| **Space & Time** | 11 extra levels in space and through time, opened from the **Portal** button in the village |
| **Saving** | Progress, coins, crystals, items, pets and story unlocks, with export and import |
| **Crafting and gear** | Kitchen recipes, equipment and clothing, with the starting kit restored |
| **Shops** | Charlie's chests, the raccoon's shop, and crystals for coins |
| **Pets** | Buy, equip, feed and level them up. They fight alongside you |
| **Challenge Mode** | Works offline with full energy |
| **No ads** | And no freezes waiting for an ad server |
| **Languages** | Pet names, levels and abilities show correctly on French, German, Italian and Spanish devices |
| **Mod support** | Load extra level packs. See [docs/MODS.md](docs/MODS.md) |

### What doesn't work

These needed the original servers or Google Play billing. They show the game's own "Offline"
message instead of breaking:

- Buying coins or crystals with real money
- Friends, accounts and Facebook login
- Promo codes
- Restoring purchases

## Compatibility

**2.x (Unity 6)** — recommended. Needs **Android 6.0+** and **OpenGL ES 3.0 or Vulkan**:

| Device | Status |
|---|---|
| Android Studio emulator, Android 15, 64-bit-only (x86_64) | Tested — first story levels, shops, crafting, saving and the Space & Time mod |
| **Samsung Galaxy Tab A9+** (Android 16) | Tested — 2.1.1 with the Space & Time mod |
| **Pixel 7 / 8 / 9 / 10**, **Galaxy S24 / S25**, Snapdragon 8 Gen 3+ / Dimensity 9300+ phones (64-bit-only) | Should work — **2.x only** |
| Pixel 1 – 6, Galaxy S7 – S23 / A / M / Tab series, OnePlus, Xiaomi, Motorola, Nothing, OPPO, realme, vivo… (Android 6 – 16) | Should work |
| Amazon Fire tablets on Fire OS 6+ | Should work |
| Chromebooks, BlueStacks 5, LDPlayer 9, MEmu 9, Nox | Should work (native x86_64 code included) |
| Android 4.x – 5.x, Fire OS 5, GPUs with only OpenGL ES 2.0 | Not supported by Unity 6 — use **1.x** |
| HarmonyOS NEXT, Android TV, iPhone / iPad | Can't run Android touch APKs — see [why](docs/FAQ.md#can-it-run-on-iphone-or-ipad) |

Tried it on a device that isn't marked tested? Tell us on the Discord so it can be added.

**1.x (Unity 4.6)** — for older devices:

| Device | Status |
|---|---|
| Android phones & tablets (~2015–2022) | Tested — works |
| Android 5 – 15 | Should work (newer Android shows an "older app" warning — install anyway) |
| **BlueStacks 5** (PC) | Tested — works |
| 64-bit-only phones, Android Studio emulator | Cannot run 32-bit apps — use **2.x** |

**Easy test:** try installing it. If your device can't run it, Android says
**"App not installed"** and nothing is harmed.

Full device list and requirements: **[docs/COMPATIBILITY.md](docs/COMPATIBILITY.md)**

## Installing

> The patched APK is **not** distributed through this repository. To build it from your own
> copy of the game, see **[docs/BUILDING.md](docs/BUILDING.md)**.

1. Get the patched APK onto your device.
2. Tap it. If Android asks, allow **Install unknown apps**, then tap **Install**.
3. Open **Food Battle**. The first launch can take a while. Tap to skip the intro video.
4. Tap **Fat Guy** in the village for the story map, or **Portal** for Space & Time.

| Where | Guide |
|---|---|
| Android phone or tablet | [INSTALL-ANDROID.md](docs/INSTALL-ANDROID.md) |
| PC (BlueStacks, LDPlayer, MEmu, Nox) | [INSTALL-EMULATORS.md](docs/INSTALL-EMULATORS.md) |
| Moving your save to a new device | [SAVE-TRANSFER.md](docs/SAVE-TRANSFER.md) |
| Something went wrong | [TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) |

> [!WARNING]
> **Upgrading from 1.x to 2.x:** 2.x is signed with a new key, so Android won't install it over
> 1.x. [Copy your save out first](docs/SAVE-TRANSFER.md), then uninstall 1.x. Updates from one
> 2.x version to another install over the top and keep your save.

## How it works

Version 1.x patches the original game. Version 2.x rebuilds it on Unity 6. The full write-up of
every bug and fix is in **[docs/TECHNICAL.md](docs/TECHNICAL.md)**.

<details>
<summary><b>Short technical summary</b></summary>

The game is a Unity 4.6 / Mono build. Its main code (`Assembly-CSharp.dll`) is
shipped encrypted and decrypted at launch by a small native library. For 1.x,
this project:

1. Ships the game code **already decrypted**, so the decryptor is no longer needed.
2. Writes **36 targeted patches** directly into the game's .NET IL code
   (see [`patches/fixes.js`](patches/fixes.js)).
3. Adds a small companion library, [`FoodBattleOffline.dll`](mod/helper/FoodBattleOffline.cs),
   for the features that need new code (the crystal exchange and the English text
   fallback), wired into the game with [Mono.Cecil](https://github.com/jbevain/cecil)
   (see [`mod/injector`](mod/injector/Program.cs)).
4. Merges the 58 MB expansion file into the APK and turns Unity's OBB mode off.
5. Raises `targetSdkVersion` to 23 so Android 14+ will install it, and removes
   the x86 engine libraries so PC emulators use their ARM translator.

**Version 2.0** keeps all of those fixes but replaces the 2014 engine. The
fixed v1.1 game data is exported to a Unity project with
[AssetRipper](https://github.com/AssetRipper/AssetRipper), then scripted steps
port it to Unity 6: every shader rewritten from the original GLSL, scripts
moved to Unity 6 APIs, dead third-party SDKs turned into no-ops, cutscenes moved
to an in-engine video player, the original navigation meshes and character
animators recovered from the game data and rebuilt, and legacy particle
effects rebuilt. Unity 6 then builds it with IL2CPP for 32-bit ARM, 64-bit ARM
and x86_64. Details: [TECHNICAL.md](docs/TECHNICAL.md#the-unity-6-port-20).

The interesting part is **finding** the bugs — the full write-up of every
problem and fix is in **[docs/TECHNICAL.md](docs/TECHNICAL.md)**.

</details>

### Repository layout

| Path | What's inside |
|---|---|
| [`docs/`](docs) | Install guides, compatibility, FAQ and the technical write-up |
| [`modding/`](modding) | Mod loader, level generator, quests, enemy moves and the Space & Time source |
| [`patches/`](patches) | The 1.x code patches |
| [`mod/`](mod) | The 1.x companion library and injector |
| [`tools/`](tools) | Build and analysis scripts |

## Documentation

| Document | Contents |
|---|---|
| [COMPATIBILITY.md](docs/COMPATIBILITY.md) | Which devices work and why |
| [FAQ.md](docs/FAQ.md) | iOS, saves, updates, consoles and more |
| [MODS.md](docs/MODS.md) | The Space & Time levels, add-on mods and making your own |
| [TECHNICAL.md](docs/TECHNICAL.md) | Every bug found and how each fix works |
| [BUILDING.md](docs/BUILDING.md) | Building the patched APK from your own copy |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Reporting bugs, testing devices and sending changes |

## Support the project

- **Star this repository** and share it, so more people can find it.
- **Report problems** in [Issues](https://github.com/erenjeager-5/Smosh-food-battle-offline/issues) or on [Discord](https://discord.gg/BmYZ72aUM3).
- **Tell us which device you play on**, so the compatibility list can grow.

## Credits

- **Smosh** (Ian Hecox & Anthony Padilla), **Defy Media** and **Roadhouse
  Interactive** — for making the game in the first place.
- Built with [Frida](https://frida.re), [apktool](https://apktool.org),
  [ILSpy](https://github.com/icsharpcode/ILSpy),
  [dnfile](https://github.com/malwarefrank/dnfile),
  [Mono.Cecil](https://github.com/jbevain/cecil),
  [AssetRipper](https://github.com/AssetRipper/AssetRipper) and
  [Unity 6](https://unity.com).

## Disclaimer

This is an **unofficial fan preservation project**. It is **not affiliated
with, endorsed by, or sponsored by** Smosh, Defy Media, Roadhouse Interactive or
any rights holder.

_Smosh: Food Battle The Game_ and all of its content (code, art, audio, video
and text) belong to their respective owners. **This repository does not
distribute the game.** Apart from screenshots, it holds only original
documentation and tooling, released under the [MIT license](LICENSE). See [NOTICE.md](NOTICE.md). If you
are a rights holder and have concerns, please open an issue.
