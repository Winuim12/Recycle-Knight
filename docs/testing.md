# Testing, debug tools and builds

Current guide: 2026-11-02. This document explains how to verify the game; it does not declare unperformed manual tests passed. The latest evidence and remaining checks are in [final batch verification](art/final-batch-verification-01.md).

## Safe test setup

Use the project in Unity 6000.4.7f1. Start normal player acceptance from `Assets/Game/Scenes/TitleMenu.unity`. For debug checks, prefer an **Isolated Save** preview and finish through its restore/end command. Avoid changing or deleting the real campaign just to reach a quest.

Editor verification uses `GameSave.OverridePath` or the shared isolated debug session. After testing, stop Play and confirm the override is null, original campaign restored, and no test player process remains. Never run two suites/builds concurrently. Test drivers may move actors, grant resources or accelerate combat: read their scope before interpreting a PASS.

## Editor debug menus

Maintained tools live under **Recycle Knight → Debug**. Menu actions enable only in their supported Editor/Play state; isolated quest entry actions generally begin from stopped Play mode. Use the menu's named restore/end action when finished.

| Menu group | Purpose |
| --- | --- |
| Recycling | Add random trash or ten of each category; move to bins; restore original progress |
| Golden Tree | Grant fertilizer, inspect upgrade/apple stages and move to tree |
| Crafting | Grant four materials/recycling points and move to forge |
| Equipment | Grant/equip test equipment, apply test damage and inspect armor/refill behavior |
| Autosorter | Inspect/grant machine state and materials; construction belongs to Châu's Quest 6 |
| Modular Character / Player Character | Inspect selected character, direction, action poses and modular assembly |
| Quest 1–4 | Preview initial/tutorial/recycling/introductions/tree checkpoints |
| Quest 5 / Quest 6 | Preview crafting lesson, material hand-in, construction and Châu's route |
| Quest 7 / Quest 8 | Preview destination gates, victory requirements and boss briefing |
| Opening Comic / Ending Comic | Replay specific presentation pages without using a full campaign run |

Debug menu source: `Assets/Game/Code/Editor/Diagnostics`. These Editor tools are excluded from player builds. Runtime debug overlay switches are Editor-only; default HUD must stay uncluttered. Existing focused guides such as [crafting debug](crafting-debug.md) and [autosorter debug](autosorter-debug.md) provide further controls.

## Maintained automated entry points

The Unity CLI controls the running Editor through the installed Pipeline package. Install/use the Unity plugin's CLI if it is not on PATH. Example from the project root:

```powershell
& "$env:LOCALAPPDATA/Unity/bin/unity.exe" command script eval_file `
  --file Tools/Validation/contracts.cs `
  --project-path (Get-Location).Path --format json --caller plugin --skill unity-cli
```

Replace the file argument with a maintained entry below. For asynchronous suites, a successful CLI response only means **started**: wait for the receipt's final PASS/FAIL and for Play to stop.

| Entry in `Tools/Validation` | Scope / receipt |
| --- | --- |
| `contracts.cs` | Cross-map runtime/economy/generation/cache checks; `docs/reports/project-refactor-2026-11-02/contracts.txt` |
| `animation-check.cs` | Both characters/directions/actions across scenes; `docs/art/task23-scene-fix-01/results.txt` |
| `minimap-check.cs` | Direct Play entry/actual minimap repaint in four production maps; `tmp/minimap-startup/results/checks.txt` |
| `check-retained.cs` | Migration GUIDs and scene references; requires clean Edit mode and retained migration/archive records. Currently cannot run unchanged because `ReviewForDeletion/manifest.json` is absent |
| `campaign-check.cs` | Accelerated quest-to-ending integration; `docs/reports/final-batch-2026-11-02/campaign.txt` |
| `systems-check.cs` | Actual attacks, armor, boss, acid, economy/capacity/tree/save cases; `systems.txt` in that batch folder |
| `presentation-check.cs` | Three resolutions, menus/HUD, comic timing, minimap actor counts; `presentation.txt` and `renders/` in that batch folder |
| `build-windows.cs` | Non-development Windows build; `docs/reports/project-refactor-2026-11-02/build.json` |

See [Tools/Validation/README](../Tools/Validation/README.md). One-off `*-diagnose.cs`/inspection files are diagnostic evidence helpers, not routine commands. Archived builders must not be run against finished scenes. Reference checks relying on local retirement manifests are archival checks, not a clean-clone runtime requirement.

## Last recorded verification

The final batch recorded 11,345 contract assertions, 276 accelerated campaign assertions, 76 systems assertions, 190 presentation assertions/42 captures and 4,048 animation checks/32 camera renders. Direct entries, source references and seed repeatability passed. These are different suites; do not sum them into a claim of that many distinct gameplay scenarios.

The campaign driver grants ingredients, positions the player, accelerates dialogue and resolves combat via handlers; teleported escort following changes test-player collision. It proves integration, not normal combat difficulty or every physical route. Female ran New Game through ending; male Q1–Q3 ran in the preceding attempt and Q4–ending resumed that saved checkpoint. Read the [report](art/final-batch-verification-01.md) before quoting coverage.

## Manual acceptance still required

- Play both students from New Game through Quests 1–8, boss, ending and home in a normal Windows player. Check selected appearance and companion parking.
- Follow An/Châu with ordinary player colliders, wait/catch-up/retry behavior, fountain/bin clearance and construction return routes.
- Test traffic nudges, bus approaches and actual obstacle fade behind buildings/trees/lamps/benches. Check minimap readability/enemy movement during real combat.
- Interrupt/restart at dialogue, material acceptance, construction and return checkpoints; verify no duplicate cost/output or lost trash.
- Test clean install, New Game confirmation, Continue, save/restart, backup recovery and ending access without debug helpers.
- Confirm debug-only overlays/controls remain absent in the release player.
- Investigate the standalone shutdown **ComputeBuffer disposal warning**. No checked managed exception occurred in the last visible smoke, but a fully clean shutdown log has not been established.

Standalone rendering and normal window-close were observed; keyboard automation was unreliable, so that smoke was not accepted as a full input/playthrough pass. User campaign restoration was hash-verified afterward.

## Windows export

Use Unity Build Profiles with the five production scenes in campaign order, or the maintained `build-windows.cs` entry. Keep Development Build off for the release candidate. The latest recorded lossless LZ4HC export is approximately **412 MB** in `Builds/Refactored/Windows-LZ4HC` with zero build errors/warnings.

Distribute the full output directory, including `RecycleKnight.exe`, its data folder and adjacent required DLLs. Do not commit local builds to the source repository. This size is a measured candidate, not a guarantee for later exports. Use a release download separately when publishing a playable build.
