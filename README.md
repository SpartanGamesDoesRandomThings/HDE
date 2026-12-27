# HFE Arsenal 0.1.0

Experimental F7 loadout planner for Helldivers 2. Install both mods through Arsenal. No HellForge, DLL, external settings app or manual game file edits are required.

[Download HFE-Arsenal-0.1.0.zip](https://github.com/SpartanGamesDoesRandomThings/HFE-Arsenal/raw/main/HFE-Arsenal-0.1.0.zip) · [Boot Mod Loader releases](https://github.com/pat-pat-patrick/boot-mod-loader/releases)

## Install

1. Close the game. Create a clean Arsenal profile. Remove any earlier HFE Bindings test package from this profile.
2. Add a compatible **Boot Mod Loader** release ZIP through **Add Mod → Files**. Only one mod can own boot. HFE does not bundle the game's boot script.
3. Add **HFE-Arsenal-0.1.0.zip** through the same dialog. Select the actual mod ZIP, not the GitHub source archive. Enable both, deploy and launch.
4. On the ship, press F7. Try F9, type liberator, press Enter to finish searching and Enter again to save. Close with F7. Restart to check persistence.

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

Check `%APPDATA%\Arrowhead\Helldivers2\boot_mod_loader.log` for `mods/hfe/arsenal`. If absent, confirm both mods deployed, check for another boot replacement and verify loader support for your game build. If present but invisible, check for F7 conflicts and try again on the ship. The overlay waits for a non-main UI world.

Plans use `%APPDATA%\Arrowhead\Helldivers2\hfe_arsenal_v1.txt`. A failed save keeps edits in memory for the session. To uninstall, disable HFE Arsenal and redeploy. Remove Boot Mod Loader only if no other mods need it. Keep the plan file for later or delete it to reset plans.

## Build and checks

Run `python build.py` with Python 3.10+ or pass the original [HFE player ZIP](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/releases/tag/v0.9.5-experimental) as an argument. The builder verifies its SHA-256, extracts display metadata and reuses the single-resource archive layout with a distinct Lua resource ID. Only the new Lua addon and empty sidecars ship.

Extract the ZIP and run `lua5.1 test.lua 9ba626afa44a3aa3.patch_0`. The simulation covers controls, scene changes, persistence and write failure. The archive was also checked with the [Boot Mod Loader reader](https://github.com/pat-pat-patrick/boot-mod-loader/tree/a6e935999f0cbe4a591041dbccdcc874f032fc53). Arsenal import, real keyboard input, rendering and gameplay still need testing on Windows.

[HFE source and credits](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/tree/c0ed025d383f56f4518892edf7f2853ce868895c/native) · [Stingray UI reference](https://github.com/pat-pat-patrick/mod-lag-watchdog) · [Arsenal import guide](https://docs.rsnl.gg/mod-management/adding-mods)
