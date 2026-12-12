# Moving your save

Your progress moves between devices, **including from the old 1.x game to 2.x**. Both
versions use the same save file, `PlayerData.dat`.

> [!WARNING]
> Get the file out **before** you uninstall the old game. Uninstalling deletes the save.

## From 1.x (old game, usually on an emulator)

1. Play until the village shows up, then press Home so the game saves.
2. Open the emulator's file manager and go to
   `Android/data/com.smosh.foodbattle/files/`.
3. Copy **`PlayerData.dat`** to a shared folder or send it to yourself (Discord,
   email, Google Drive).
4. On the new device, install **2.1.2** or newer and open it.
5. On the village screen tap **Save → Import**, pick `PlayerData.dat`, then tap **Use it**.
   The game restarts with your old progress.

If that folder is empty, the old game kept its save in private storage. You can only
reach that on an emulator with root turned on, in `/data/data/com.smosh.foodbattle/files/`.

## From 2.1.2 to another device

1. Tap **Save → Export** on the village screen and save the file.
2. Send it to the other device.
3. There, tap **Save → Import**, pick the file, then tap **Use it**.

## Good to know

- Importing **replaces** the progress on that device. The old save is kept next to it as
  `PlayerData.backup`.
- Saves made by the original Play Store game while it was logged in to its servers are
  locked to that account and can't be moved.
