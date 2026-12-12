<div align="center">

# Food Battle Offline
https://discord.gg/BmYZ72aUM3

**A fan preservation project that makes _Smosh: Food Battle The Game_ (2014) fully playable again — no servers required.**

![Platform](https://img.shields.io/badge/platform-Android-3DDC84?logo=android&logoColor=white)
![Game version](https://img.shields.io/badge/game-v1.31-orange)
![Release](https://img.shields.io/badge/release-2.1.3-blueviolet)
![Engine](https://img.shields.io/badge/engine-Unity_6-222222)
![64-bit](https://img.shields.io/badge/64--bit-supported-brightgreen)
![Status](https://img.shields.io/badge/status-playable-brightgreen)
![License](https://img.shields.io/badge/license-MIT%20(tools%20%26%20docs)-blue)

[Features](#features) •
[Compatibility](#compatibility) •
[Install](#installing) •
[What doesn't work](#what-doesnt-work) •
[How it works](#how-it-works) •
[FAQ](docs/FAQ.md) •
[Discord](https://discord.gg/BmYZ72aUM3)

</div>

> [!IMPORTANT]
> **This repository does not contain the game.** It contains documentation and the
> patch tooling only. _Smosh: Food Battle The Game_ is copyrighted by its owners;
> see the [disclaimer](#disclaimer).

---

## About

When the official servers for _Smosh: Food Battle The Game_ were shut down, the
Android version stopped working entirely: it hung on the loading screen, then —
once that was worked around — wiped the player's progress on every scene change,
never saved, crashed when leaving buildings, and locked Challenge Mode forever.

This project documents every one of those problems and fixes them by patching
the game's own code so that it runs **completely offline**, exactly as it did
when it was released: the full story, all six acts, crafting, pets, shops and
Challenge Mode.

The fixes are written directly into the game's code (no runtime injection, no
root, no PC needed to play), and every fix uses the game's **own** built-in
offline behaviour wherever one exists. Join the discord for updates: https://discord.gg/BmYZ72aUM3

**Version 2.0** goes further: the whole game is rebuilt on **Unity 6** with
native **64-bit** code, so it also runs on phones that can't run 32-bit apps
(Pixel 7 and newer, Galaxy S24/S25 and other recent flagships), on current
Android versions and on the Android Studio emulator. The 1.x build stays
available for older Android 4.x–5.x devices.

**Version 2.1** adds **mods**: add-on level packs that install next to the game
and keep your progress. The first one is the player-requested **Space & Time**
mod: 11 brand-new levels across a space world and a donut time-travel arc, each
with its own puzzles and boss fights, ending in the hardest level in the game.
**2.1.2** turns every mod level into a real quest with new enemy moves, and
lets you **[move your save](docs/SAVE-TRANSFER.md)**, even from 1.x. See
**[docs/MODS.md](docs/MODS.md)**.

**Coming next: 2.2.0** remakes the Donut Time Warp with new enemies, weapons, traps and
boss fights. Fixes for enemies that stand still and gates that block the way after
opening are being worked on. It is not released yet. See the [changelog](CHANGELOG.md).

## Screenshots

| Village hub | World map | Gameplay |
|:---:|:---:|:---:|
| ![Hub](screenshots/hub.png) | ![Map](screenshots/map.png) | ![Gameplay](screenshots/gameplay.png) |
| **Story dialogue** | **Kitchen (crafting)** | **Shop** |
| ![Dialogue](screenshots/dialogue.png) | ![Kitchen](screenshots/kitchen.png) | ![Shop](screenshots/shop.png) |

## Features

- **Boots straight to the game** — no server login, health check or hang
- **Full story** — all 30 levels across 6 acts, with all story dialogue in English
- **Saving works** — progress, coins, crystals, items, pets and story unlocks
- **Starting kit restored** — Celery Sword, clothing, 250 coins, 5 crystals
- **Crafting** in the kitchen, **equipment & clothing** in Ian's room
- **Shops** — Charlie's chests and the raccoon's shop (in-game currency)
- **Crystals for coins** — Stevie's Crystals tab and the revive screen sell crystal packs for coins
- **Pets** — buy, equip, feed and level up; pets fight alongside you
- **Challenge Mode** — energy works offline (always full)
- **No ads**, and no freezes waiting for the ad server
- **Local reminder notifications** work again
- **Works in every game language** — pet names, levels and abilities show correctly on French, German, Italian and Spanish devices
- **Self-contained APK** — the expansion (OBB) data is merged in; nothing else to copy
- **Mods (2.1)** — install add-on level packs such as **Space & Time** (11 levels: moon, Mars, comets, and a donut time-travel arc); open them from the **Portal** button in the village. [How it works](docs/MODS.md)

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

| Where | Guide |
|---|---|
| Android phone or tablet | **[docs/INSTALL-ANDROID.md](docs/INSTALL-ANDROID.md)** |
| PC (BlueStacks, LDPlayer, MEmu, Nox) | **[docs/INSTALL-EMULATORS.md](docs/INSTALL-EMULATORS.md)** |
| Something went wrong | **[docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md)** |
| Add-on mods (Space & Time) | **[docs/MODS.md](docs/MODS.md)** |
| Move your save to a new device | **[docs/SAVE-TRANSFER.md](docs/SAVE-TRANSFER.md)** |

> [!WARNING]
> **Upgrading from 1.x to 2.x:** 2.x is signed with a **new key**, so Android
> won't install it over 1.x. To keep your progress, **[copy your save
> out first](docs/SAVE-TRANSFER.md)**, then uninstall 1.x. Any 2.x update installs
> over the top and keeps your save.

**Quick version (Android):**
1. Get the patched APK onto your device.
2. Tap it → allow **Install unknown apps** if asked → **Install** (tap **Install anyway** on any warning).
3. Open **Food Battle**. The very first launch can take a while (1.x can sit on a black screen for up to a minute) — wait. Tap to skip the intro video.
4. Tap the **raccoon by the pond** (or the **Fat Guy** button) to open the level map.

> The patched APK is **not** distributed through this repository. To build it
> from your own copy of the game, see **[docs/BUILDING.md](docs/BUILDING.md)**.

## What doesn't work

These features depended on the original servers or Google Play billing and
cannot be restored. They now show the game's own **"Offline"** / **"not
connected"** messages instead of breaking:

- Buying coins or crystals with real money (crystals can be bought with coins instead)
- Friends, accounts, and Facebook login
- Promo / redeem codes
- Restore purchases

Everything else works offline.

## How it works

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

## Documentation

| Document | Contents |
|---|---|
| [INSTALL-ANDROID.md](docs/INSTALL-ANDROID.md) | Installing on phones and tablets |
| [INSTALL-EMULATORS.md](docs/INSTALL-EMULATORS.md) | BlueStacks, LDPlayer, MEmu, Nox — requirements and setup |
| [COMPATIBILITY.md](docs/COMPATIBILITY.md) | Which devices work and why |
| [TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) | Black screens, install errors, saves |
| [FAQ.md](docs/FAQ.md) | iOS, saves, updates, consoles and more |
| [TECHNICAL.md](docs/TECHNICAL.md) | Every bug found and how each fix works |
| [BUILDING.md](docs/BUILDING.md) | Building the patched APK from your own copy |
| [MODS.md](docs/MODS.md) | Installing add-on mods, the Space & Time mod, and making mods |
| [CHANGELOG.md](CHANGELOG.md) | Version history |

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
contain or distribute the game or any part of it** — only original
documentation and tooling, released under the [MIT license](LICENSE). If you
are a rights holder and have concerns, please open an issue.
