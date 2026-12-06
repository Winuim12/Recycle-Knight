# Code and project guide

Current production structure, 2026-11-02. Unity **6000.4.7f1**, C#, URP 2D, Input System. Gameplay and UI are local single-player systems; no external gameplay backend is required.

## Open and run

1. Install the matching Editor with Unity Hub; include Windows build support when exporting for Windows.
2. Add/open the repository root containing `Assets`, `Packages` and `ProjectSettings`. Let Unity restore the committed package dependencies/import assets.
3. Open `Assets/Game/Scenes/TitleMenu.unity` and press Play for the normal campaign.
4. Use New Game and select a student, or Continue an existing local campaign. Direct scene Play is useful for focused testing, but does not replace normal quest progression testing.

No Library folder is required in source control; Unity rebuilds it. Commit `Packages/manifest.json`, `Packages/packages-lock.json`, project settings and every retained asset's `.meta` file. Do not rename classes, save IDs or Resources keys simply to remove the historical `Prototype` naming.

## Folder layout

| Path | Purpose |
| --- | --- |
| `Assets/Game/Code/Runtime` | Gameplay code grouped by feature |
| `Assets/Game/Code/Editor/Importers` | Required authoring/import processing, including female sprite-alpha handling |
| `Assets/Game/Code/Editor/Diagnostics` | Maintained Editor debugging tools |
| `Assets/Game/Code/Editor/Verification` | Automated verification drivers, excluded from player builds |
| `Assets/Game/Content` | Art, prefabs, materials, shaders and Resources catalogs |
| `Assets/Game/Scenes` | Five production scenes |
| `Assets/Game/Settings` | Render/input configuration |
| `Tools/Validation` | External CLI entry files for maintained checks/builds |
| `Tools/Build/build.bat` | Windows release launcher for `WindowsReleaseBuilder` |
| `docs` | Current guides plus historical plans/reviews/reports awaiting archive review |
| `ReviewForDeletion` (historical local archive) | Described in refactor reports but absent from this workspace; if restored, keep outside Assets and review before deletion |
| `Backups`, `Builds`, `tmp` | Local recovery/export/temporary output; excluded from Git |

Runtime folders: **Core, Combat, Inventory, Persistence, Player, Presentation, Quests, Stations, World**. Most current gameplay classes remain in `RecycleKnight.Prototype` to preserve scene and serialized identities.

## Production scenes

| Scene | Purpose |
| --- | --- |
| `TitleMenu` | Title, settings, character selection, opening comic |
| `HCMUTHome` | Authored campus, stations, guides and quest hub |
| `PrototypeMap` | Procedural Map 1 and first-visit teaching |
| `PrototypeMap2` | Procedural Map 2 with acid/ranged enemies |
| `FinalBoss` | Boss arena and ending entry |

Keep these names and their build order/identities. Production home placement is authoritative. Historical preview scenes/builders are not safe replacements for the finished campus.

## Main systems

Paths below are relative to `Assets/Game/Code/Runtime`.

| System | Main files | Responsibility |
| --- | --- | --- |
| Campaign/save | `Persistence/PrototypeRunState.cs`, `GameSave.cs` | Owned items/resources, completed maps, equipment wear, quest checkpoints, migration and save recovery |
| Scene/resource access | `Core/SceneReferences.cs`, `GameAssets.cs`, `SceneActors.cs` | Scene-local service lookup cache, Resources loading cache and explicit dynamic actor registration |
| Application flow | `Presentation/GameFlowUI.cs`, `TravelTransitionUI.cs` | Title/pause/Continue and travel/loading blocking |
| Movement/actions | `Player/PlayerMovement2D.cs`, `PlayerAttack2D.cs`, `WeaponSlashEffect2D.cs` (weapon swing trails, air-gun burst/impact puff), `PlayerCollect2D.cs`, `PlayerFertilize2D.cs`, `PlayerHealth2D.cs` | Facing, attack resolution, collection/fertilization timing, damage/armor and defeat |
| Modular player art | `Player/ModularStudentRig2D.cs`, `ModularPlayerAction2D.cs` and art catalogs | Assemble interchangeable parts and directional action frames; preserve equipped chest/head replacements |
| Inventory/economy | `Inventory/InventoryStorage.cs`, `InventoryViewData.cs`, `CraftingRecipes.cs`, `EquipmentRules.cs`, `MaterialTransactions.cs` | Storage/999-stack projection, recipes/stats and checked ingredient commits |
| Home menus | `Stations/HomeStation2D.cs`, `CraftingStation2D.cs`, `MagicalTree2D.cs`, `AutosorterStation2D.cs`; `Presentation/PlayerInventoryUI.cs` | Sorting, forging, tree use, machine visual/platform and home-only inventory |
| Travel | `Presentation/HomeBusStop2D.cs`, `BusDestinationMenu.cs`, `HomeBusJourney2D.cs` | Destination access, route menu and forced arrival/boarding/departure |
| Cleanup generation | `World/ProceduralCleanupLayout.cs`, `ProceduralCleanupMap2D.cs` | Seeded pure manifest and runtime objects/objective registration |
| Cleanup success/appearance | `World/CleanupProgress2D.cs`, `CleanupRestoration2D.cs`, `MapReturn2D.cs`, `CleanupLocator2D.cs` | Banking, pending-drop barrier, restoration, home return and remaining-trash pointers |
| Enemies/boss | `Combat/MeleeEnemy2D.cs`, `RangedEnemy2D.cs`, `EnemyNavigation2D.cs`, `EnemyHitFeedback2D.cs`, `EnemyKnockback2D.cs`, `BossEnemy2D.cs`, `BossBeam2D.cs`, `BossReinforcements2D.cs` | Movement, committed warnings, attacks, hit flash/recoil pose and knockback (not on the boss), beams and threshold summons |
| Acid | `World/AcidPool2D.cs`, `Player/PlayerAcidExposure2D.cs`, `Player/PlayerPoisonFeedback2D.cs` | Fixed trigger geometry, progress-based visuals/damage, shared player exposure cooldown and green poison feedback (sprite tint, green health bars, border flash and damage numbers) |
| Quests | `Quests/QuestOneController.cs`, `QuestOneHome2D.cs` through `QuestEightHome2D.cs`, `QuestOneProgress.cs` | Runtime scene installation, independent quest steps and unlock gates |
| NPC dialogue/routes | `Quests/QuestDialogueUI.cs`, `GuideRoute2D.cs`, guide/An/Châu animation components | Expression/mouth presentation, input ownership, collision-aware escort/build routes |
| HUD/comics | `Presentation/MiniMapHUD2D.cs`, `GameStatusHUD.cs`, `HudSkin.cs`, `HudOcclusion.cs`, `OpeningComicUI.cs`, `EndingComicUI.cs`, `PixelUITheme.cs` | Minimap, status panels (faded by `HudOcclusion` while the player is underneath), overhead player health bar on combat maps, timed frame reveals and consistent IMGUI styling |
| Localization | `Presentation/GameLocalization.cs`, `Assets/Game/Content/Resources/Localization/GameText.json` | EN/VI catalog, presentation text lookup, interpolation and language preference |
| Audio | `Presentation/GameFeedback.cs`, `Assets/Game/Content/Resources/Audio/` | Music switching (*Ươm Mầm Xanh* `uom-mam-xanh.mp3` on the title screen, credits and ending comic; *Midnight Blueprint* `midnight-blueprint.mp3` at low gain during play; *Campus Trail* only as a fallback), synthesized world and menu cues, imported player sounds, authored UI/crafting clips in `Audio/Sfx` (correct sort chime, inventory open, forge open/place/three hammer strikes/finish, dialogue voice blip), boss clips in `Audio/Boss` (roar, stomp, three volley variants, laser charge and looping laser via `StartLoop`/`StopLoop`), and independent SFX/music settings |
| Scenery | `World/CampusProp2D.cs`, `ObstacleOcclusion2D.cs`, `OcclusionSceneSystem2D.cs`, `StreetTraffic2D.cs` | Feet/depth conventions, obscuration fade and harmless traffic |

Do not use an old plan's pre-refactor path to recreate a second copy of a class.

## Runtime installation and input ownership

Several systems bootstrap through `RuntimeInitializeOnLoadMethod` and scene-loaded callbacks. An empty-looking scene hierarchy in Edit mode does not mean a runtime HUD/rig is missing. Inspect the live instance before adding duplicates. `QuestOneController` waits for loading/comic completion before installing home guidance or Map 1 teaching.

`GameFlowUI` owns New Game confirmation and save initialization. It hands a one-shot continuation to `OpeningComicUI` after character selection. Finish or Skip consumes that continuation. The title replay calls the comic independently and cancellation clears any pending continuation.

Interactions coordinate through gameplay-blocking flags, dialogue/cinematic status and `PlayerInventoryUI.SuppressForFrame()`. Preserve station/conversation priority over inventory and map-return priority over incidental interactions. Home intentionally does not require `PlayerHealth2D`; use optional health references there rather than adding combat dependencies to fix an E interaction.

Scene caches must invalidate at unload; dynamic enemies/trash/NPCs register/unregister with `SceneActors`. Missing Resources must not be cached forever. New scene-specific services should follow existing registration conventions.

## Save model

`GameSave.SavePath` is `Application.persistentDataPath/campaign-v1.json`. On this Windows project the location is normally `%USERPROFILE%/AppData/LocalLow/HCMUT Student Project/Recycle Knight/`. Use the API path rather than hard-coding that Windows location.

Writes validate state, stage a `.tmp` file and replace the primary while retaining `.bak`. Loading tries the backup if the primary is invalid. Optional fields preserve older campaigns. The durable state includes selected student, quest steps/unlocks, returned unsorted trash, resources/materials, recipes, equipment selections/wear, tree state/application count/apples/HP bonuses and completed destinations. Existing legacy bonuses/consumables remain compatible.

`GameSave.OverridePath` is for isolated verification/debugging only. Never leave it active for ordinary play. Scene positions, active attack timers and an entire generated encounter are not a resumable campaign snapshot; Continue returns safely to home/checkpoints.

## Editing rules

- Tune recipes in `CraftingRecipes`, equipment effects in `EquipmentRules`/damage handling, bin rewards in the `RecyclingRewardRules` asset and map population in `ProceduralCleanupConfig.ApplyDistribution`. Update [game data](game-data.md) alongside changes.
- Quest dialogue is currently embedded in the quest components, not loaded from Markdown. After dialogue edits, refresh [story-and-dialogue.md](story-and-dialogue.md). Stage actions and unlock callbacks are code and must be maintained too.
- Add new player-facing copy to the EN/VI catalog. Keep stable catalog IDs, match the displayed English source when using the shared IMGUI resolver and keep the same placeholders in both translations. Lookup happens when text is displayed, so quest state, item IDs, stored names and queued messages stay language-independent. Settings saves the language in `PlayerPrefs` under `RecycleKnight.Language`.
- Keep down/up/right authored views with mirrored-left, uniform artwork scale, consistent feet/attachment pivots and separate collider dimensions. Current weapon action sheets deliberately include calibrated arm-and-weapon poses for depth; do not restore an older rotate-one-icon approach.
- Blocking scenery must register `ObstacleOcclusion2D.Ensure(root)` (or the existing campus/cleanup registration). Use physical footprint colliders, not full transparent sprite bounds.
- Move assets through Unity-aware operations and keep original `.meta` GUIDs. Do not hand-edit scene/prefab YAML to restructure references. Keep Resources keys stable.
- Keep required importers and apparently historical classes that still have dependencies. Retiring files requires a reference audit and restoration record, not a filename guess.

For build/debug commands and current verification limits, see [testing](testing.md). No runtime behavior changed as part of this documentation pass.
