# HFE Arsenal

Experimental split install for **local HellForge sessions** with HellForge Expansion 0.9.5. Arsenal manages the optional Mod Bindings Menu integration. HellForge loads the native F7 editor and gameplay features. The patch alone cannot open the editor on stock Helldivers 2.

[Download the Arsenal bindings ZIP](https://github.com/SpartanGamesDoesRandomThings/HFE-Arsenal/raw/main/HFE-Bindings-Arsenal-0.9.5.zip) · [Original HFE release](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/releases/tag/v0.9.5-experimental)

## Install and test

1. Back up your presets. Close the game. Use Windows x64, HellForge SDK 17 and local game build 25480438. The optional bridge needs a compatible HD2-Addon loader with LuaJIT FFI and CowboyBingus Mod Bindings Menu with the extended API.
2. Use the paired core ZIP or run `python build.py` with Python 3.10+ to create both ZIPs under `dist`. To work offline, pass the original player ZIP as the first argument.
3. In HellForge, choose **Mods → Add mods** and select **HFE-Core-HellForge-0.9.5.zip**. Replace the existing HFE installation and enable it. The full upstream ZIP already includes the patch, so avoid combining it with the Arsenal ZIP.
4. In Arsenal, confirm **Settings → Directories** points to the separate local HellForge game copy containing bin and data. If Arsenal cannot target that copy, stop and use the original HFE package alone. Keep the Steam installation separate.
5. In an isolated profile choose **Add Mod → Files**, select **HFE-Bindings-Arsenal-0.9.5.zip**, enable it and deploy. Check for conflicts with 9ba626afa44a3aa3 and confirm the patch remains staged after HellForge starts. Launch the local session through HellForge.
6. Check **Open Expansion editor** under **HellForge Expansion** in Mod Bindings Menu. Rebind to an unused key, press once to open and again to close, then restore F7. F7 alone can work through native fallback even if Arsenal deployment failed.

To roll back, close the game, remove the bindings mod from the isolated Arsenal profile, confirm its files are gone and replace the core in HellForge with the original player ZIP.

## Verification and credits

The builder pins the original release by SHA-256 and compares every output member against the input. Only the three data patch files move to Arsenal. Both empty sidecars match upstream. The unchanged DLL, manifest, Lua source, licenses and credits stay with the core.

To repeat the simulated input test, extract the bindings ZIP and run `lua test_binding.lua 9ba626afa44a3aa3.patch_0` with Lua 5.3+. The test mocks the menu and native binding channel. Arsenal import, local staging and in-game behavior still need Windows testing.

[Original Lua source](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/blob/c0ed025d383f56f4518892edf7f2853ce868895c/native/bridge/open_editor.lua) · [HFE credits](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/blob/main/native/CREDITS.txt) · [Arsenal import](https://docs.rsnl.gg/mod-management/adding-mods) · [Deployment](https://docs.rsnl.gg/mod-management/deployment)
