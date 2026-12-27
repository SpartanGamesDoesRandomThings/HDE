# HDE 0.3.0

[Windows x64 executable](desktop/HDE.exe?raw=true) · [Source](desktop/) · [Previous Arsenal work](LEGACY.md)

HDE edits numeric presets and reviews HFE diagnostics. Run the unsigned portable build with .NET Framework 4.8. The editor, search, preset files and archive reader run independently of Arsenal and HellForge. The old hotkeys, simulated input and audio meter are gone.

**HDE cannot apply a draft directly to the running Steam game.** SHODAN Offline installs data with the game closed. Live HFE observations require an existing HFE session with diagnostics enabled. A recorded value alone does not establish a change in gameplay.

## Editing

1. Start with the Stalwart filter or clear it for all categories. Search terms match the item, field, internal ID and mapped SHODAN key. Select a row to see type, limits, units, shared status where known and the exact identity. A blank bound means the catalog did not specify it.
2. Enter a number with a decimal point if needed and press Enter or **Stage value**. Blank cells mean unavailable. Zero is a real value. **Undo field** removes the draft override. Timing is the source catalog's expectation. Shared values may affect multiple items.
3. **Save preset** writes a new HFE JSON or SHODAN TXT. Save both formats for a mixed draft. Existing files are protected. **Send to SHODAN** places a new numeric preset in `%LOCALAPPDATA%\SHODAN\StatEditor\import`. Reopen SHODAN Offline with a free preset slot, review and load the preset there. A full preset can replace existing overrides. Back up your settings first. Use SHODAN's own installation workflow with HD2 closed.
4. **Import preset** merges supported numeric entries into the draft. **Open SSEO config** reads the local config. Review the skipped count. Unmatched numeric SHODAN triples remain editable under SHODAN only and can be saved as TXT. Their stat IDs, ranges and applicability are unverified. Non-numeric directives, strings, share codes, composite fields and settings are not round-tripped. Keep original files.
5. HFE output uses version 1 hd2r-editor-preset with numeric hellforgeExpansion entries. Use the original editor's preset workflow. An HFE catalog can reject entries based on its build, context or dependencies.

## Automated reader

**Open HFE ZIP** reads session-events.json, research-values.jsonl and category files in an HFE research export without unpacking them to disk. Archive-only tuner definitions stay available for this editor session. Restart HDE before comparing different builds. **Watch HFE file** selects a session-events.json in the active hfe-capture session folder. Every two seconds HDE checks for a new snapshot and reads up to 20 complete pages from the neighboring research-values.jsonl. Select the new file when HFE creates another session. Backlogs take time to drain. HDE cannot generate these files for stock HD2.

| Column | Source |
|---|---|
| Draft | Local edits |
| Before | HFE first pre-edit effective value, possibly with earlier overrides |
| Requested | Most recent relevant HFE event for the ID |
| Observed | SDK observation from that event |
| Audit | Last separate audit sample in file order. It may predate the event. |
| HFE result | HFE event status, or audit status if no event exists |

**Readbacks** filters to fields with edit events. **Mismatches** shows latest event mismatches and latest failed audit comparisons. **Export to Desktop** writes one HDE-Research JSON with launch and process samples, drafts, retained edit events, audit requests and latest audit evidence for drafted IDs. The selected capture can belong to a separate game installation. The Steam build belongs to the locally detected game. No automatic upload.

## Mapping research and validation

The generator reads [HFE catalogs](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/tree/0fc3dc907796babde71353bfa165cccbb163ae81/native), [transfer rules](https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/blob/0fc3dc907796babde71353bfa165cccbb163ae81/native/src/shodan_transfer.h) and [SHODAN Offline 4.6.0](https://github.com/SHODAN-HORAI/SHODAN-Stat-Editor/blob/1072b9b8e8263508f700349fd1e209f51bc4275a/src/stat_editor_offline.lua). It joins object aliases to source weapon IDs and matches field keys, component and field position. It normalizes primary projectile and damage keys, excludes duplicate SHODAN destinations and keeps mounted variants distinct. It packages names and preset identities without process addresses. Credits to HFE maintainers and SHODAN-HORAI. See upstream source notices and licenses.

- Catalog build 25480438 has 86,813 static IDs across 25 categories plus 121 conditional one-handed candidates. 207 unsigned 64-bit references stay read-only to avoid precision loss.
- 3,652 cross-editor candidates include 31 for the carried Stalwart. Source matches do not validate the current Steam build. Effects, units and availability can vary.
- Bulk serializer tests round-tripped 86,727 HFE numeric fields and 3,652 mapped TXT entries. A separate research archive exercised both matched and failed readbacks. No user archives are distributed. Windows UI, external editor acceptance and in-game effects remain unverified.
- This is partial parity. Structured reference pickers, transmog workflows, complete enemy preset semantics, native editor behavior and direct game interaction remain outside this build.

## Build, updates and removal

Run desktop/build.ps1 on Windows. To regenerate fields.gz from the pinned sources, run `python catalog.py <HFE checkout> <SHODAN checkout>` inside desktop. Tests run without a game. The optional archive regression uses a specific private fixture and is skipped in normal builds.

**Updates** checks the repository by numeric ID. Install, close and reopen HDE. Version and SHA-256 checks use the same repository as the executable. A previous executable is retained for rollback. **Remove HDE** asks Windows to delete the current copy after exit. Exports, presets, backups and system records remain.
