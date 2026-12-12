# Contributing

Thanks for helping. You don't need to write code to be useful.

## Report a bug

Open a [bug report](https://github.com/erenjeager-5/Smosh-food-battle-offline/issues/new/choose)
and include:

- your device and Android version
- the game version (for example 2.2.0)
- the level or screen, and what you did just before
- a screenshot or recording, if you can

## Report a device

Played on something that isn't marked **Tested** in
[docs/COMPATIBILITY.md](docs/COMPATIBILITY.md)? Open a device report, even if everything works.

## Send a change

1. Fork the repository and make a branch.
2. Keep each pull request to one topic.
3. Run `python tools/check_repo.py` before you push.
4. Describe what you changed and how you tested it.

The mod source and its build steps are in [modding/README.md](modding/README.md).

## Never commit game files

No APK, OBB, DLL or anything else extracted from the game. Pull requests that contain game files
can't be accepted. Don't post links to them in issues either.
