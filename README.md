# HFE Arsenal 0.2.0

[Download the combined ZIP](https://github.com/SpartanGamesDoesRandomThings/HFE-Arsenal/raw/main/HFE-Arsenal-0.2.0.zip)

F7 now opens an editor with three workspaces. The reticle is a local screen overlay. Mod options affect settings exposed by compatible installed Lua mods. The loadout planner remains separate. **Base game damage, ammunition, recoil, enemy spawns and inventory are outside this editor's capabilities.**

## Install

Close the game. Disable previous HFE Arsenal packages, separate Boot Mod Loader copies and conflicting boot replacements. In Arsenal choose **Add Mod → Files**, select HFE-Arsenal-0.2.0.zip, enable **HFE Arsenal + Boot Mod Loader** and deploy. The single package includes an extended Boot Mod Loader 0.14.1. No HellForge or external settings GUI is needed. The loader also starts other enabled Lua addons. Check compatibility after game updates.

## Make an edit

1. Press **F7**. In Reticles, select a category with Left/Right and an item with Up/Down. F9 searches names. Enter finishes the search.
2. Press **Enter** to focus the fields. Up/Down selects a field. Left/Right changes it. Try changing Style from Cross + dot to Dot. A preview appears below. Yellow marks pending edits.
3. Press **F10** to apply and **F7** to see the overlay. This selects a preset manually. The game does not report weapon swaps to this addon. The overlay stays visible in menus too. To turn it off, open F7 and press F8 then F10.
4. **Tab** switches to Mod options. Pick an installed mod and edit its fields the same way. The list is empty when no compatible mods have registered settings. The bundled loader exposes Mod Options Menu sliders, choices and toggles. Mods using private settings files, key bindings and native HellForge fields are excluded. Applying sends the value to the loader and calls registered change handlers. The receiving mod determines when it takes effect. A conflict stops the batch, leaving earlier accepted edits in place.
5. **Tab** again opens Loadout plans. Enter saves or clears an item, F2 cycles three plans and F3 pins the list. F5 starts or pauses the manual clock and F6 resets it. Plans do not equip gear.

Enter returns from editing to the item list. Home stages the selected field's default. Delete discards pending changes. Page Up/Down scrolls. F4 toggles compact scale in list mode. Click rows, minus, plus, Reset, Discard or Apply when the game cursor is available. Right-click a field label or control to reset it. The game still receives input, so test in a quiet location.

## Storage and rollback

Plans and reticles use separate hfe_arsenal_v1.txt and hfe_arsenal_reticles_v1.txt files under `%APPDATA%\Arrowhead\Helldivers2`. Loader-managed settings use their existing files. To uninstall, disable this package and redeploy. Other Lua mods may need their own compatible loader again. [Previous 0.1.1 package](https://github.com/SpartanGamesDoesRandomThings/HFE-Arsenal/raw/main/HFE-Arsenal-0.1.1.zip)

## Build and test

Run `python build.py` then `python bundle.py` with Python 3.10+. Each script also accepts its pinned upstream ZIP as an argument. The first creates the addon intermediate using 253 display entries from HFE 0.9.5. The second adds options.lua to the MIT-licensed loader, keeps the original game boot payload unchanged and packages both patches. Use the combined ZIP for the mod settings editor.

Extract the bundle. Run `lua5.1 test_bundle.lua "HFE Arsenal"` and `lua5.1 test.lua "HFE Arsenal/9ba626afa44a3aa3.patch_1"`. These simulate the engine, keyboard, mouse, files and registered mod settings. The startup test substitutes a stub for the game boot in memory. Windows rendering, input and third-party gameplay behavior require in-game checks.

[Original HFE](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion) · [Boot Mod Loader](https://github.com/pat-pat-patrick/boot-mod-loader/releases/tag/v0.14.1) · [MIT notice](BOOT-LOADER-LICENSE.txt) · [Stingray UI reference](https://github.com/pat-pat-patrick/mod-lag-watchdog)
