# ✅ Compatibility

There are two builds:

- **2.0** — the game rebuilt on **Unity 6** with 32-bit ARM, 64-bit ARM and
  x86_64 code. Runs on 64-bit-only phones and current Android. **Needs Android
  6.0 or newer.**
- **1.x** — the original Unity 4.6 engine with the offline fixes baked in.
  32-bit ARM only. Use it for **Android 4.x – 5.x** devices that 2.0 can't run on.

## Summary — 2.0 (Unity 6)

| Platform | Status | Notes |
|---|---|---|
| 64-bit-only devices | ✅ Tested | Android 15, 64-bit-only x86_64 emulator — full play-through of the first level, shops, crafting and saving |
| Android Studio emulator (x86_64 images) | ✅ Tested | Runs natively, no ARM translation needed |
| 64-bit-only phones (**Pixel 7 and newer**, Snapdragon 8 Gen 3+ / Dimensity 9300+, **Galaxy S24 / S25**) | ✅ Should work | Ships native 64-bit ARM code |
| Android 6 – 16 phones & tablets | ✅ Should work | 32-bit and 64-bit ARM code both included |
| Chromebooks with Android apps | ✅ Should work | x86_64 and ARM code both included |
| BlueStacks 5 / LDPlayer 9 / MEmu / Nox | ✅ Should work | x86_64 code included, so no ARM translation needed |
| Android 4.x – 5.x | ❌ No | Unity 6 needs Android 6.0+ — use **1.x** |
| Devices without OpenGL ES 3.0 or Vulkan | ❌ No | Unity 6 dropped OpenGL ES 2.0 — use **1.x** |
| iPhone / iPad | ❌ No | Android only |

> [!IMPORTANT]
> 2.0 is signed with a **new key**. If 1.x is installed, **uninstall it first**
> — Android won't install 2.0 over it. **Saves from 1.x don't carry over.**

## Summary — 1.x (Unity 4.6)

| Platform | Status | Notes |
|---|---|---|
| Android phones & tablets (~2015–2022) | ✅ Tested | Tested on a Samsung Galaxy Tab A (SM-T550, Android 7.1) |
| Android 5 – 13 | ✅ Should work | |
| Android 14 – 15 | ✅ Should work | Shows an "older version of Android" warning — tap **Install anyway** |
| BlueStacks 5 (Android 9) | ✅ Tested | Full play-test: story, Challenge Mode, shops, pets, revive |
| LDPlayer 9 / MEmu / Nox | 🟡 Untested | Same ARM-translation approach as BlueStacks |
| Android Studio emulator | ❌ No | See below — use 2.0 |
| 64-bit-only phones | ❌ No | See below — use 2.0 |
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
couldn't be fixed by patching, which is why **2.0 rebuilds the whole game on
Unity 6** with native 64-bit code.

**Not sure about your phone?** Just try installing. Nothing is harmed if it fails.

### Android Studio's emulator

Google's emulator translates ARM apps with `libndk_translation`, which cannot run
the 1.x engine's Mono JIT compiler (it crashes with `SEGV_ACCERR`). The original
x86 engine build runs there but only ever renders a black screen. 2.0 includes
native x86_64 code, so it runs there directly.

### Why 2.0 drops very old devices

Unity 6 requires **Android 6.0 (API 23)** and a GPU with **OpenGL ES 3.0 or
Vulkan**. Older devices should keep using 1.x.

### iPhone / iPad

APKs are Android-only. The original iOS release (v1.0, 2014) is a **32-bit-only**
build, which iOS 11 and later cannot run at all, and the fixes here do not apply
to it. See the [FAQ](FAQ.md#can-it-run-on-iphone-or-ipad).

## Technical details of the APKs

| | 2.0 | 1.x |
|---|---|---|
| Package | `com.smosh.foodbattle` | `com.smosh.foodbattle` |
| Game content | v1.31 | v1.31 (version code 20) |
| App version | 2.0.0 (version code 30) | 1.31 (version code 20) |
| Engine | Unity 6 (6000.0.85f2), IL2CPP | Unity 4.6.1p2, Mono scripting backend |
| CPU architecture | armeabi-v7a, arm64-v8a, x86_64 | armeabi-v7a (32-bit ARM) only |
| Graphics | OpenGL ES 3.0 or Vulkan | OpenGL ES 2.0+ |
| minSdkVersion / targetSdkVersion | 23 / 35 | 14 / 23 |
| Size | ~127 MB (expansion data included) | ~68 MB (expansion data included) |
| Signing key | New key (not compatible with 1.x) | 1.x key |
