# Current verification entry points

Use the running Unity Editor for this project. Tests use isolated campaign state. Refactor receipts are under docs/reports/project-refactor-2026-11-02; final campaign/systems/presentation receipts are under docs/reports/final-batch-2026-11-02. Read docs/art/final-batch-verification-01.md for substitutions and remaining manual acceptance checks.

```powershell
& "$env:LOCALAPPDATA/Unity/bin/unity.exe" command script eval_file --file Tools/Validation/contracts.cs --project-path C:/Users/ADMIN/RecycleKnight --format json --caller plugin --skill unity-cli
```

- contracts.cs starts asynchronous cross-map runtime/economy/cache/generation contracts. Wait for contracts.txt to finish and Play to stop.
- animation-check.cs starts asynchronous male/female directional action checks. Wait for docs/art/task23-scene-fix-01/results.txt and Play to stop.
- minimap-check.cs starts asynchronous direct-Play checks of the four maintained production scenes. Historical preview scenes were archived.
- boss-camera-check.cs is a reversible Edit-mode check of the compiled boss camera logic: full-window viewport, preserved zoom and arena clamping at five positions in three aspect ratios. It creates temporary objects and restores the original camera without changing campaign state.
- boss-phase-check.cs runs in a fresh, isolated FinalBoss Play Mode session. It verifies HP thresholds, one-time waves, blocked-spawn retry, attack commitment, laser timing/geometry, and defeat cleanup. It uses prefab fixtures and can write to the isolated save. Stop Play Mode after the check.
- check-retained.cs checks the original GUID migration/archive and all production scene references. Requires clean Edit mode.
- build-windows.cs creates a non-development Windows build using lossless LZ4HC compression; the build receipt is build.json.
- campaign-check.cs starts the accelerated male/female quest-to-ending integration suite. It positions the player, injects ingredients and substitutes combat/follower collision; it is not a full standalone playthrough. Wait for campaign.txt to end and Play to stop.
- systems-check.cs starts live attacks, armor, boss, hazards, reward/capacity and migration checks. Wait for systems.txt to end and Play to stop.
- presentation-check.cs captures menus/HUD at three resolutions and verifies comic timing/minimap counts. Wait for presentation.txt to end and Play to stop. Captures are evidence outside Assets.

Do not run multiple Unity tests/builds concurrently. One-off relocation/retirement/diagnostic scripts are archived in ReviewForDeletion/TestsAndVerification/RefactorMigrationTools; they are historical receipts, not routine commands to rerun.

Station atlas regression: evaluate `StationAtlasVerification.Run()` in clean Edit mode. Its temporary Editor window draws all four entries with empty/truncated caches; read `docs/reports/station-regression-2026-11-02/atlas-test.txt`, then close the window. It does not change inventory or campaign state.
