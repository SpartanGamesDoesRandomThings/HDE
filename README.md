# HFE Arsenal

## Original HellForge Expansion import

[HFE 0.9.5 source](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/tree/c0ed025d383f56f4518892edf7f2853ce868895c/native) is pinned under `upstream/Hellforge-Expansion`. This is the original editor, including its native SDK headers, F7 renderer, tuners, presets, ammo wheel and tests. No upstream files are modified.

To stage the authentic player package in a working checkout, run

```sh
git submodule update --init --depth 1 upstream/Hellforge-Expansion
python import_hfe.py
```

An optional first argument accepts the original local player ZIP. The importer checks the pinned release hash, source revision, DLL identity and exports, runs upstream asset reconstruction and compares all 66 source-backed files. Output goes to `dist/HellForge-Expansion-0.9.5`. It refuses to overwrite a previous import.

**Runtime status** — This imports the native mod for development. The staged package still requires HellForge. There is no working Arsenal-only build of the native editor.

| Original component | Required host functionality |
| --- | --- |
| [Startup and F7 screens](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/blob/c0ed025d383f56f4518892edf7f2853ce868895c/native/src/console.cpp#L2287) | HfApi version 17 or later, build 25480438, stats_source, add_screen and game-thread callbacks |
| [Apply and readback](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/blob/c0ed025d383f56f4518892edf7f2853ce868895c/native/src/apply.inc) | Session state, native live records and stat setters, ownership and refresh support |
| [Lua bridge](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/blob/c0ed025d383f56f4518892edf7f2853ce868895c/native/sdk/hellforge_lua.h) | A running HellForge host and LuaJIT FFI. The included data patch only forwards a key binding. |

The [Arsenal deployer](https://docs.rsnl.gg/mod-management/deployment) installs patches. [Boot Mod Loader](https://github.com/pat-pat-patrick/boot-mod-loader) runs Lua 5.1 addons. Neither supplies the required native SDK. The existing Lua package below is a separate project and cannot run the original editor.

---

## Legacy Lua package 0.3.0

[Download HFE-Arsenal-0.3.0.zip](https://github.com/SpartanGamesDoesRandomThings/HFE-Arsenal/raw/main/HFE-Arsenal-0.3.0.zip)

F7 opens editable settings. This experimental single-package build includes an extended Boot Mod Loader 0.14.1. No HellForge or external settings app is required.

## Install and check

1. Close Helldivers 2. Disable earlier HFE Arsenal packages, separate Boot Mod Loader copies and competing boot replacements in your Arsenal profile. If other mods need a different loader, use a separate profile.
2. In Arsenal choose **Add Mod → Files**, import the combined ZIP, enable **HFE Arsenal + Boot Mod Loader**, deploy and launch. The bundled loader also starts other enabled Lua addons.
3. On the ship, press **F7**, then **F9**, type **opacity** and press Enter. Press **Insert**, type **80**, press Enter, then **F10**. The panel background should become more transparent. Use **Home** then **F10** to restore the default.
4. Press **F12** to see settings that differ from their defaults. Select Mod options again to return to the full list.

## What the editor changes

- **Mod options** shows HFE settings and compatible installed Lua mods. It supports toggles, sliders, choices and extended keyboard bindings registered with the bundled loader. The receiving mod controls when a change takes effect. Apply stops at a conflict or failed callback. Earlier accepted changes remain in effect. The loader saves settings on its own update cycle.
- **HFE / Interface** controls scale, panel opacity, accent colour, navigation memory, HUD position, independent clock, local countdown, reticle cycling and right-mouse hiding. The manual countdown cannot change the mission deadline.
- **HFE / Camera** appears only when the camera functions are available at startup. This experimental vertical FOV adjustment defaults off. Set a nonzero shift, enable adjustment and apply. It requests an angle during render and restores the original afterwards. It pauses for narrow scopes, multiple cameras or missing camera data. Readback indicates an engine value only. Visible changes still need in-game verification. If another camera mod controls the same view leave this off.
- **Reticles** stores manual overlay styles for 253 catalog entries. Select an item, edit fields and apply to activate. F8 stages enable or disable. F10 commits. The overlay stays visible in menus. A chosen cycle shortcut switches saved styles while F7 is closed. No automatic equipped-weapon detection.
- **Loadout plans** stores three lists. Enter picks or clears one item per category. F2 changes plan, F3 pins the HUD and F6 resets the local clock in this workspace. Plans do not equip gear.

The native HellForge gameplay editor is separate. This package has no direct controls for stock damage, ammo switching, recoil, health, armor effects, enemy spawns, stratagem rules, first-person head tracking or mission time. Native HFE and SHODAN presets are incompatible with these Lua settings.

## Controls

| Input | Action |
| --- | --- |
| F7 / Tab | Open or close / switch workspace |
| Arrows, Page Up/Down | Browse categories and items or scroll fields |
| Enter | Enter or leave field editing |
| Left / Right | Adjust selected field |
| Insert or click value | Type a number, capture a binding or advance a choice |
| Home / right click label | Stage default for one field |
| F6 in editor | Stage section defaults |
| End / F12 | Jump to next changed field / show changed settings |
| F9 | Search the workspace. Down finds next. Enter ends search |
| F10 / Delete | Apply / discard |
| F1 / F2 / F3 in editor | Select one of six slots / stage saved section / save current section including pending values |
| F4 / F5 | Compact scale / start or pause local clock |
| F11 | Export a local diagnostic summary |

Keyboard capture supports letters, digits and function keys except F7. Delete clears the binding. Escape cancels entry. Game input remains active, so edit in a quiet location. Use mouse controls when a cursor is available.

## Storage and verification

Files live under `%APPDATA%\Arrowhead\Helldivers2`. Share or back up `hfe_arsenal_preset_1.txt` through `hfe_arsenal_preset_6.txt`. Saving replaces the chosen slot. Loading matches field IDs in the current section and validates values before staging. Plans and reticles retain their separate v1 files. F11 writes `hfe_arsenal_diagnostics.txt` with camera status, pending count, mod names and field counts. Check `boot_mod_loader.log` for startup errors.

To roll back, disable this package, enable only [0.2.0](https://github.com/SpartanGamesDoesRandomThings/HFE-Arsenal/raw/main/HFE-Arsenal-0.2.0.zip) and redeploy. Other addons may need a separate loader if HFE Arsenal is removed entirely.

Run `python build.py` then `python bundle.py` with Python 3.10+. Each accepts its pinned upstream ZIP as an optional argument. The first combines arsenal.lua, tools.lua and HFE display metadata. The second inserts options.lua into the MIT-licensed loader and packages both patches. After extracting the combined ZIP, run the following from this repository with Lua 5.1.

```sh
lua5.1 test_bundle.lua "HFE Arsenal"
lua5.1 test.lua "HFE Arsenal/9ba626afa44a3aa3.patch_1"
```

The tests use the packaged Lua with simulated engine, input and storage. The startup test replaces the original game boot with a stub in memory. Windows rendering, physical inputs, persistence and actual gameplay still require in-game checks.

[Original HFE](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion) · [Boot Mod Loader](https://github.com/pat-pat-patrick/boot-mod-loader/releases/tag/v0.14.1) · [MIT notice](BOOT-LOADER-LICENSE.txt) · [UI reference](https://github.com/pat-pat-patrick/mod-lag-watchdog)
