# HFE Arsenal 0.1.1

[Download HFE-Arsenal-0.1.1.zip](https://github.com/SpartanGamesDoesRandomThings/HFE-Arsenal/raw/main/HFE-Arsenal-0.1.1.zip)

Experimental F7 loadout planner with [Boot Mod Loader 0.14.1](https://github.com/pat-pat-patrick/boot-mod-loader/releases/tag/v0.14.1) included. One Arsenal import. No HellForge installation or HD2 Mod Setting GUI required for HFE. Other addons may still use that GUI for their settings.

## Install or update

1. Close the game. In the target Arsenal profile, disable HFE Arsenal 0.1.0, the old bindings bridge, separate Boot Mod Loader copies and any other boot replacements. Only one boot can run. Use a separate profile if other mods need a different loader.
2. Choose **Add Mod → Files** and import **HFE-Arsenal-0.1.1.zip**. Enable **HFE Arsenal + Boot Mod Loader**, deploy and launch.
3. On the ship, press F7. Try F9, type liberator, press Enter to finish searching and Enter again to save. Close with F7. Restart to check persistence.

The bundle contains the unmodified upstream loader patch, including its build-specific game startup code. It discovers other enabled Lua addons too. Check loader compatibility after game updates. If you already maintain a compatible shared loader, the [addon-only ZIP](https://github.com/SpartanGamesDoesRandomThings/HFE-Arsenal/raw/main/HFE-Arsenal-0.1.0.zip) is still available. Use only one HFE package per profile.

This is a Lua port of a subset of HFE. The original native editor remains separate. The catalog contains 253 entries across ten categories from HFE 0.9.5 Experimental, build 25480438. Names and reference sections may differ from current equipment. Plans store one choice per category. They do not equip items or change game stats. Live tuners, ammunition switching, enemy spawns, camera overrides and the original preset format depend on native functionality absent here.

## Controls

Game input remains active while the panel is visible. Use the menu away from combat.

| Key | Action |
| --- | --- |
| F7 | Show or hide panel |
| Left / Right | Switch category |
| Up / Down, Page Up / Page Down | Browse, jump seven items |
| F9 | Start or cancel global search. Type letters, numbers or spaces. Backspace edits, Down finds the next match and Enter exits search. |
| Enter | Save or clear the highlighted item in the current plan |
| F2 | Cycle three local plans |
| F3 | Keep the plan and stopwatch on screen when closing |
| F4 | Toggle compact mode |
| F5 / F6 | Start or pause the manual stopwatch / reset it |

## Diagnostics and removal

Check `%APPDATA%\Arrowhead\Helldivers2\boot_mod_loader.log` for `mods/hfe/arsenal`. If absent, confirm both patch files deployed, check for another boot replacement and verify loader support for your game build. If present but invisible, check for F7 conflicts and try again on the ship. The overlay waits for a non-main UI world.

Plans use `%APPDATA%\Arrowhead\Helldivers2\hfe_arsenal_v1.txt`. A failed save keeps edits in memory for the session. To uninstall, disable the bundle and redeploy. Re-enable a separate compatible loader if other addons depend on it. Keep the plan file for later or delete it to reset plans.

## Build and checks

Run `python build.py` with Python 3.10+ or pass the original [HFE player ZIP](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/releases/tag/v0.9.5-experimental) as an argument. The builder verifies its SHA-256, extracts display metadata and reuses the single-resource archive layout with a distinct Lua resource ID. This produces the addon-only ZIP. Run `python bundle.py` next to download the pinned loader or supply its ZIP as the argument. The builder checks SHA-256, preserves both patches and their sidecars, and puts them in one manifest option. See BOOT-LOADER-LICENSE.txt for patpatpatrick’s MIT notice.

Extract the combined ZIP and run `lua5.1 test_bundle.lua "HFE Arsenal"` and `lua5.1 test.lua "HFE Arsenal/9ba626afa44a3aa3.patch_1"`. The loader test replaces only the game startup code in memory with a stub and simulates a Windows data folder. The simulation covers controls, scene changes, persistence and write failure. The archive was also checked with the [Boot Mod Loader reader](https://github.com/pat-pat-patrick/boot-mod-loader/tree/a6e935999f0cbe4a591041dbccdcc874f032fc53). Arsenal import, real keyboard input, rendering and gameplay still need testing on Windows.

[HFE source and credits](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/tree/c0ed025d383f56f4518892edf7f2853ce868895c/native) · [Stingray UI reference](https://github.com/pat-pat-patrick/mod-lag-watchdog) · [Arsenal import guide](https://docs.rsnl.gg/mod-management/adding-mods)
