# ✅ Compatibility

There are two builds:

- **2.x** (2.0, 2.1, 2.1.1, **2.1.2** latest) — the game rebuilt on **Unity 6** with 32-bit ARM,
  64-bit ARM and x86_64 code. Runs on 64-bit-only phones and current Android, and
  supports **mods**. **Needs Android 6.0 or newer.**
- **1.x** — the original Unity 4.6 engine with the offline fixes baked in.
  32-bit ARM only. Use it for **Android 4.x – 5.x** devices that 2.x can't run on.

**Easiest test:** try installing it. If your device can't run it, Android says
**"App not installed"** and nothing is harmed.

## Requirements — 2.x

| | Minimum |
|---|---|
| Android | **6.0** (API 23) or newer — up to Android 16 |
| Graphics | **OpenGL ES 3.0** or **Vulkan** (almost every device from 2014 onwards) |
| CPU | 64-bit ARM, 32-bit ARM or x86_64 (all three are in the APK) |
| Storage | ~300 MB free for the game, plus ~60 MB for the Space & Time mod |
| Memory | 2 GB RAM or more recommended |
| Input | A touchscreen (or a mouse on Chromebooks / PC emulators) |

## Device list — 2.x

✅ **Tested** = played on that device or emulator. ✅ **Should work** = meets every
requirement above but hasn't been confirmed yet. If you try one, please report it on
the [Discord](https://discord.gg/BmYZ72aUM3) or in an issue so it can be marked tested.

### Phones and tablets

| Device | 2.x | 1.x | Notes |
|---|---|---|---|
| Android Studio emulator, Android 15, x86_64, 64-bit only | ✅ **Tested** | ❌ | First story levels, shops, crafting, saving, the Portal and the Space & Time mod levels |
| **Google Pixel 7, 7 Pro, 7a, 8, 8 Pro, 8a, 9, 9 Pro, 9a, 10** and Pixel Tablet / Fold | ✅ Should work | ❌ | 64-bit-only: **2.x only** |
| Google Pixel 1 – 6a | ✅ Should work | ✅ | |
| **Samsung Galaxy S24, S25** series, Z Fold6 / Flip6 and newer | ✅ Should work | ❌ | 64-bit-only on many models: **2.x only** |
| Samsung Galaxy S7 – S23, Note 8 – 20, A / M / F series (2016+) | ✅ Should work | ✅ | |
| **Samsung Galaxy Tab A9+** (SM-X210, Android 16) | ✅ **Tested** (2.1.1) | ✅ Should work | Game, village, story levels and the Space & Time mod (Portal finds it) |
| Samsung Galaxy Tab A / S series (2016+) | ✅ Should work | ✅ **Tested** (Tab A SM-T550, Android 7.1) | |
| Phones with **Snapdragon 8 Gen 3 / 8 Elite**, **Dimensity 9300 / 9400** or newer | ✅ Should work | ❌ | These chips can't run 32-bit apps: **2.x only** |
| OnePlus, Xiaomi / Redmi / POCO, Motorola, Nothing, OPPO, realme, vivo, Sony, Nokia, ASUS (Android 6+) | ✅ Should work | ✅ | |
| Huawei / Honor on EMUI or HarmonyOS 2 – 4 | ✅ Should work | ✅ | |
| Huawei on **HarmonyOS NEXT / 5** | ❌ | ❌ | Can't install Android APKs |
| Amazon Fire tablets on **Fire OS 6 or newer** (Fire HD 8 2018+, Fire HD 10 2017+, Fire Max 11) | ✅ Should work | ✅ | Allow "Apps from unknown sources" |
| Amazon Fire tablets on Fire OS 5 (Android 5.1) | ❌ | ✅ | Use **1.x** |
| Android 4.x – 5.x devices | ❌ | ✅ | Unity 6 needs Android 6.0+ — use **1.x** |
| Devices whose GPU only has OpenGL ES 2.0 | ❌ | ✅ | Unity 6 dropped OpenGL ES 2.0 — use **1.x** |

### Computers and other devices

| Device | 2.x | 1.x | Notes |
|---|---|---|---|
| Chromebooks with Google Play / Android apps | ✅ Should work | ✅ | Native x86_64 and ARM code included |
| **BlueStacks 5** | ✅ Should work | ✅ **Tested** (Android 9) | Native x86_64 on 64-bit instances, ARM translation on 32-bit ones |
| **LDPlayer 9**, **MEmu 9**, **Nox** | ✅ Should work | 🟡 Untested | Native x86_64 code included |
| Android Studio emulator (x86_64 images) | ✅ **Tested** | ❌ | See the first table. ARM64 images should also work |
| Windows Subsystem for Android | ❌ | ❌ | Discontinued by Microsoft |
| Android TV / Google TV / Fire TV | ❌ | ❌ | The game needs touch controls |
| iPhone / iPad | ❌ | ❌ | Android only — see the [FAQ](FAQ.md#can-it-run-on-iphone-or-ipad) |

### Mods

| | Needs |
|---|---|
| Mod support (the **Portal** button) | Game **2.1.0** or newer |
| **Space & Time 2.1** (quests, new enemy moves) | Game **2.1.2** or newer. Older versions say they need an update |
| 1.x | ❌ Mods aren't supported |

> [!IMPORTANT]
> 2.x is signed with a **new key**. If 1.x is installed, **uninstall it first**
> — Android won't install 2.x over it. To keep your
> progress, [copy your save out first](SAVE-TRANSFER.md).
> 2.x updates (2.0 → 2.1 → 2.1.2) install over each other and **keep your save**.

## Summary — 1.x (Unity 4.6)

| Platform | Status | Notes |
|---|---|---|
| Android phones & tablets (~2015–2022) | ✅ Tested | Tested on a Samsung Galaxy Tab A (SM-T550, Android 7.1) |
| Android 5 – 13 | ✅ Should work | |
| Android 14 – 15 | ✅ Should work | Shows an "older version of Android" warning — tap **Install anyway** |
| BlueStacks 5 (Android 9) | ✅ Tested | Full play-test: story, Challenge Mode, shops, pets, revive |
| LDPlayer 9 / MEmu / Nox | 🟡 Untested | Same ARM-translation approach as BlueStacks |
| Android Studio emulator | ❌ No | See below — use 2.x |
| 64-bit-only phones | ❌ No | See below — use 2.x |
| iPhone / iPad | ❌ No | Android only |
| Android 4.x | ❓ Unknown | Not tested |

## Why 1.x can't run everywhere

### 64-bit-only phones

The game was built in 2014 with Unity 4.6, which only produced **32-bit ARM
(armeabi-v7a)** code. Some recent phones physically cannot run 32-bit code:

- **Google Pixel 7 and newer**
- Phones with a **Snapdragon 8 Gen 3** or newer, **Dimensity 9300** or newer,
  and similar 2024+ flagship chips (e.g. **Galaxy S24 / S25** series)

On these, Android refuses to install 1.x with **"App not installed"**. This
couldn't be fixed by patching, which is why **2.x rebuilds the whole game on
Unity 6** with native 64-bit code.

**Not sure about your phone?** Just try installing. Nothing is harmed if it fails.

### Android Studio's emulator

Google's emulator translates ARM apps with `libndk_translation`, which cannot run
the 1.x engine's Mono JIT compiler (it crashes with `SEGV_ACCERR`). The original
x86 engine build runs there but only ever renders a black screen. 2.x includes
native x86_64 code, so it runs there directly.

### Why 2.x drops very old devices

Unity 6 requires **Android 6.0 (API 23)** and a GPU with **OpenGL ES 3.0 or
Vulkan**. Older devices should keep using 1.x.

### iPhone / iPad

APKs are Android-only. The original iOS release (v1.0, 2014) is a **32-bit-only**
build, which iOS 11 and later cannot run at all, and the fixes here do not apply
to it. See the [FAQ](FAQ.md#can-it-run-on-iphone-or-ipad).

## Technical details of the APKs

| | 2.1.2 | 1.x |
|---|---|---|
| Package | `com.smosh.foodbattle` | `com.smosh.foodbattle` |
| Game content | v1.31 | v1.31 (version code 20) |
| App version | 2.1.2 (version code 33) | 1.31 (version code 20) |
| Engine | Unity 6 (6000.0.85f2), IL2CPP | Unity 4.6.1p2, Mono scripting backend |
| CPU architecture | armeabi-v7a, arm64-v8a, x86_64 | armeabi-v7a (32-bit ARM) only |
| Graphics | OpenGL ES 3.0 or Vulkan | OpenGL ES 2.0+ |
| minSdkVersion / targetSdkVersion | 23 / 35 | 14 / 23 |
| Size | ~127 MB (expansion data included) | ~68 MB (expansion data included) |
| Signing key | New key (not compatible with 1.x) | 1.x key |
