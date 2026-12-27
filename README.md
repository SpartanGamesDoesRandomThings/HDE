# HDE

**Windows x64 · 0.2.0 · Experimental Stalwart controls**

[Download HDE.exe](desktop/HDE.exe?raw=true) · [Source and update channel](desktop/) · [Previous Arsenal project](LEGACY.md)

HDE is a portable companion for the regular Steam version of Helldivers 2. It runs without Arsenal, HellForge or an in-game loader. HDE can request a stock fire mode through a keyboard shortcut while HD2 is running. It cannot change or verify the game's internal weapon stats. This is an unsigned test build for Windows with .NET Framework 4.8. Run as a normal user.

## Live rate selection

1. In HD2, equip the M-105. Bind the quick weapon function for the RPM side of the weapon wheel to **F6** as a press. Keep F9 free. Test F6 manually and check the order and current RPM in the wheel. If F6 does not cycle RPM, stop here.
2. On **Stalwart control**, select the observed current rate and target. Reverse the order if necessary. Choose **Arm F9**, return to HD2 with the Stalwart equipped and menus closed, then press **F9 once** within 30 seconds.
3. HDE requests one or two F6 taps and checks foreground process and modifier keys before each. Switching tabs cancels the plan. HD2 may ignore simulated input. Never use this with a different binding or weapon. Check the wheel after each request and click the observed Current rate in HDE to record the outcome, even if unchanged.
4. **Export to Desktop** includes the requested transition, keys sent or cancellation, and your manual observations. If the command fails, compare a single-step request with a physical F6 press. HDE has no access to the equipped weapon or actual rate. The input path is unverified in game.

## Research findings

[Weapon functions](https://allpatchnotes.com/g/helldivers-2/into-the-unjust-5-0-0) expose mode switching. The [Stalwart](https://helldivers.wiki.gg/wiki/M-105_Stalwart) has three stock rates. [HFE Apply](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/blob/c0ed025d383f56f4518892edf7f2853ce868895c/native/src/apply.inc) relies on the HellForge host for live values. [HD2 Mod Setting GUI](https://github.com/pat-pat-patrick/hd2-mod-setting-gui) requires a cooperating mod to consume settings. [BYOG](https://github.com/KEGstudios/Byog) documents a separate loader and a different supported build. None provides a verified standalone setter for Steam build 27243501. Custom RPM, damage, recoil and magazine edits remain unavailable.

## Stalwart burst test

1. Save HDE.exe in a writable folder and open it. Click **Launch HD2**. HDE starts the report before dispatching the Steam request. An already running game is detected while HDE is open, but earlier launch events cannot be recovered.
2. Equip the M-105 Stalwart in game. Set the desired fire rate using the game's own weapon controls. Match the reference on the Burst test tab. Reference buttons label trials only.
3. Choose **Arm F8**. Return to the game, press F8 just before firing, and fire continuously for four to five seconds. The meter samples six seconds from active HD2 audio sessions across Windows playback devices. If another app already uses F8, use **Capture after 5 s** and switch back to HD2. Release F8 in HDE after testing.
4. In a quiet area repeat two or more times at 700, 850 and 1150 RPM. Avoid other gunfire. The meter sees all game sounds and cannot identify a particular weapon. Each estimate comes from playback timing. Inconclusive results and missing audio sessions stay in the report.
5. Click **Export to Desktop** once after the tests, before closing HDE. Share that single HDE-Stalwart JSON file for analysis. No automatic upload occurs.

## Report and privacy

The report includes UTC launch and detection events, Steam build when available, file version, OS version, core count, process working set, CPU time, thread count, test labels, estimated cadence, confidence metrics and onset timings. Each trial includes output and session counts, sampling gaps and peak spacing agreement. The comparison section groups results by selected reference and separates matching estimates from unresolved tests. Median RPM includes all usable estimates for that reference. Samples are collected about every five seconds while HDE observes HD2. The report retains the latest 7,200 samples and 1,500 events. Game exit leaves the session available until HDE closes. No process memory reads, microphone, audio recording, chat, screenshots, player identifiers or raw logs. The optional F8 hotkey is registered only while armed.

## Updates and removal

Use **Updates & removal → Check for updates**. The app resolves the project's numeric GitHub ID, checks the owner and reads desktop/channel.json on main. Installation is manual within the app. HDE verifies the downloaded EXE against the channel SHA-256 and version, keeps a versioned .previous backup and asks you to restart HDE. Both the binary and digest are served by the same repository. This relies on its security and is not independent code signing. No HD2 restart is requested.

**Remove HDE** closes the app and asks Windows to confirm deletion of the running copy. Check the filename in the console before confirming. Unsaved diagnostics are discarded. Exported reports, earlier downloads, update backups, Windows and Steam records remain. The app installs no service or startup task.

## Development

The app lives in desktop/. Update version constants in App.cs and Updates.cs together. Run desktop/build.ps1 on Windows, then commit the sources, HDE.exe and channel.json together. Only a newer version is offered. Validation to date covers all stock transitions in both directions, focus and expiry guards, synthetic cadence, noise rejection, Steam manifest parsing, JSON round trips and Windows executable metadata. Windows runtime and in-game tests are outstanding. The existing Arsenal sources are retained for history and do not run inside HDE.
