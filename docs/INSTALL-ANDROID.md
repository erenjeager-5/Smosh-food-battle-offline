# Installing on Android (phones & tablets)

## Before you start

- **2.0:** any Android phone or tablet on **Android 6.0 or newer**, 32-bit or
  64-bit (including Pixel 7 and newer).
- **1.x:** a device that can run **32-bit apps**, for Android 4.x–5.x devices.
  See [COMPATIBILITY.md](COMPATIBILITY.md).
- If a **1.x** build is already installed, **uninstall it first**: 2.0 is signed
  with a different key, so Android will refuse to install over it.
- About **400 MB** of free space for 2.x (150 MB for 1.x).
- The patched `FoodBattle_Offline.apk` (build it from your own copy of the game
  with [BUILDING.md](BUILDING.md)).

## Steps

1. **Copy the APK to your device** — over USB, Google Drive, email to yourself,
   Bluetooth, etc.
2. **Open it** from the **Files** app or your **Downloads**.
3. If Android says _"For your security, your phone is not allowed to install
   unknown apps from this source"_:
   tap **Settings** → turn on **Allow from this source** → go back.
4. Tap **Install**.
   - If **Play Protect** warns about an unknown app, tap **More details → Install anyway**.
   - On Android 14+ you may see _"This app was built for an older version of
     Android"_ — tap **Install anyway**.
5. Open **Food Battle** from your app drawer.
   - **The very first launch can sit on a black screen for up to a minute**
     while Android prepares the app. This only happens once.

## Playing

- Tap the **raccoon by the pond** — or the **Fat Guy button** (bottom right,
  once unlocked) — to open the **level map**.
- **Tap the ground** to walk, **tap enemies** to attack, **tap characters** to talk.
- Visit the houses in the village to craft, change equipment, buy items and more
  as the story unlocks them.

## Saving

- The game **saves automatically whenever you leave it** (Home button, switching
  apps, or closing it). If it ever crashes mid-level, you only lose that level.
- **Uninstalling the app or using "Clear storage" deletes your save.**

### Backing up or moving your save

Tap **Save → Export** in the village (2.1.2+). See [SAVE-TRANSFER.md](SAVE-TRANSFER.md),
which also covers saves from 1.x.

## Updating to a newer patched build

Install the new APK **over** the old one — it uses the same package name and
signature, so your save is kept. Do **not** uninstall first.

Having problems? → [TROUBLESHOOTING.md](TROUBLESHOOTING.md)
