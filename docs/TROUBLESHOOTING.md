# Troubleshooting

## Installing

| Problem | Cause | Fix |
|---|---|---|
| **"App not installed"** (2.0) | Android older than 6.0, or a 1.x build is still installed | Uninstall the 1.x build first. On Android 4.x–5.x use the 1.x build |
| **"App not installed"** (1.x) | Device can't run 32-bit apps, or an emulator instance without ARM translation | Use 2.0 instead. See [COMPATIBILITY.md](COMPATIBILITY.md) |
| **"App not installed" over an existing install** | An install of the original game (different signature) is already there | Uninstall the original first (this deletes its save) |
| **"Blocked by Play Protect"** | The APK isn't from the Play Store | Tap **More details → Install anyway** |
| **"Built for an older version of Android"** | Android 14+ warning for older apps | Tap **Install anyway** |
| **"There was a problem parsing the package"** | The download is incomplete or corrupted | Download the APK again |

## Launching

| Problem | Fix |
|---|---|
| **Black screen on the very first launch** | Normal — wait up to a minute. It only happens once |
| **Black screen every launch (emulator)** | Change the emulator's graphics mode — see [INSTALL-EMULATORS.md](INSTALL-EMULATORS.md#emulator-troubleshooting) |
| **A mod level won't open** (2.1.2) | Update the game to 2.1.3 or newer. Until then, close the game fully and open that level first |
| **Stuck on the loading screen after playing mod levels** (2.1.0 to 2.1.3) | Install 2.2.0 over the top. It repairs the save. Don't uninstall first |
| **Enemies don't move, or an open gate still blocks you** (before 2.2.0) | Update the game to 2.2.0 |
| **"Food Battle has stopped"** | Restart the device and try again. If it keeps happening, open an issue with your device model and Android version |

## Playing

| Problem | Fix |
|---|---|
| **Can't find the level map** | Tap the **raccoon by the pond**, or the **Fat Guy** button (bottom right) once it appears |
| **A house won't open** | Houses unlock as the story progresses — keep playing levels |
| **Coins tab says "Offline"** | Expected — real-money purchases need the original servers. Crystals can be bought with coins in the Crystals tab |
| **"You aren't connected to the server"** | Expected for accounts, friends and promo codes |

## Saves

| Problem | Fix |
|---|---|
| **Progress lost after uninstalling** | Uninstalling deletes the save. Always install updates **over** the old version |
| **Lost the last level's progress** | The game saves when you leave the app. A crash mid-level loses only that level |

## Reporting a bug

Please open an issue with:

1. Your **device model** and **Android version** (or emulator name and version)
2. **What you did** and **what happened**
3. A screenshot if possible
4. If you can, an error log: with the device connected to a PC,
   ```bash
   adb logcat -d -s Unity:* > foodbattle-log.txt
   ```
