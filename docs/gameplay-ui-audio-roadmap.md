# Recycle Knight gameplay, UI and audio implementation roadmap

**Date** 2026-12-04  
**Status** Initial source audit complete. Awaiting approval to begin Task 2.1.  
**Spec** Recycle Knight – Gameplay, UI/UX and Audio Update, attached to the request.  
**Tracking** [TASK_TRACKER.md](../TASK_TRACKER.md)

## Scope and baseline

Unity 6000.4.7f1, URP 2D, C# and IMGUI. The build list contains `TitleMenu`, `HCMUTHome`, `PrototypeMap`, `PrototypeMap2` and `FinalBoss`. Home stations are authored in `HCMUTHome`. Cleanup populations and their AI are instantiated by `ProceduralCleanupMap2D`. `FinalBoss` uses the `ScrapOverlord` prefab and creates reinforcements at runtime. Several HUDs and player visuals are also installed at runtime. All paths below are under `Assets/Game/Code/Runtime/` unless otherwise specified.

This phase inspected production source, scene/prefab bindings, sprite and audio references, package configuration and verification entry points. Findings are from source inspection. Live reproductions and baseline captures belong to each approved task. Existing workspace edits are carried forward as the starting baseline. No gameplay code, assets, scenes, package settings, commits or releases are part of this phase.

## Diagnoses

| Reported issue | Evidence and scope |
| --- | --- |
| Boss health on the left | `Presentation/GameStatusHUD.cs` draws boss HP below player stats using the same left anchor. The laser at 50% is evaluated in `BossEnemy2D`, while the 75% melee and 25% ranged summons are evaluated in `BossReinforcements2D`. At 200 max HP those correspond to 150, 100 and 50 HP. There is no shared threshold readout for the HUD. |
| Floating acid text | `World/AcidPool2D.OnGUI` projects the pool into screen space and draws an independent text box when the player is nearby. VFX, collider, contact and damage run through other methods. The minimap has its own water tooltip. |
| Wrong trash sprites in the recycling tray | `HomeStation2D.SynchronizeItems` displays the next five banked items in storage order and replenishes the tray after sorting, as intended. `ProceduralCleanupMap2D.CreateWaste` chooses one of two sprites per category and records the same category name for both variants. `RecyclingStationArt.TrashUV` infers the sprite row from that name, which can show a different sprite from the pickup. |
| Bus map revision | The first Task 2.4 pass replaced the illustrated map with a list of routes and status labels. The revised brief uses the existing illustrated map as the primary interactive surface. `HomeBusStop2D` owns the existing travel and progression rules. |
| Opening comic plays on first launch | `Presentation/GameFlowUI.SceneLoaded` calls `OpeningComicUI.TryFirstLaunch` when loading the title. The comic uses `RecycleKnight.OpeningComic.v1.Seen` to suppress later launches. `StartCampaign` already has separate new-campaign and saved-campaign paths. |
| Ranged enemy stalls nearby | `Combat/RangedEnemy2D` zeroes velocity before returning inside `minimumFiringRange = 1.3`. The cutoff protects an elevated muzzle from visually firing backwards through the drum. `EnemyProjectile2D` already skips owner colliders and checks the feet-to-muzzle segment for acid shots. That segment can consume a shot before it spawns if a player or wall intersects it. Both the cutoff and the launch geometry need verification. |
| Boss stomp is slow and static | `Combat/BossEnemy2D` stops movement during warnings, triggers slam within 2.5 units, locks the impact center, warns for 1.1 seconds and recovers for 1.4 seconds. The impact tests the player footprint against the original center within radius 3. Current fan fires one locked volley of 3 or 5 projectiles. |
| Boss summons remain idle | `BossReinforcements2D` injects the player and Map 2 health/damage, but spawned actors still use the ordinary detection checks in `MeleeEnemy2D` (6 units) and `RangedEnemy2D` (9 units). Spawn candidates span the arena. Player injection alone does not bypass detection. |
| Telegraphs dominate the view | `RangedAimIndicator2D` uses 0.065-unit bright dashes and a white endpoint with up to 64 dash renderers per ranged actor. `BossAttackWarning2D` uses strongly colored filled geometry, bright edges and arrowheads. Existing warning materials and mesh code can express subtler warnings. |

## Execution order and approval

**2.1 → 2.2 → 2.3 → 2.4 → 3.1 → 3.2 → 4.1 → 4.2 → 2.5 → 5.1 → 5.2 → 5.3 → 6.5 → 6.1 → 6.2 → 6.3 → 6.4 → 4.3 → integration testing.**

Task 2.1 starts with a low-risk HUD change and establishes the shared boss threshold readout. Task 6.5 follows the ranged warning work so both use a consistent visual treatment, then the new boss attacks can feed it their actual geometry. Task 6.3 audits phase and laser behavior after both boss attacks land. Task 6.4 follows the completed ranged burst so boss spawns can reuse it.

Task 3.2 follows localization so the comic can use the shared EN/VI string keys and language preference. It stays in its own review cycle and does not change the scope or approval status of the active task.

Each task starts after approval of the prior task and has its own baseline, implementation, verification and review. A task with new assets first gets task-specific specifications, a manifest, usable preview files and a separate asset approval before import or implementation. Reuse approved resources and preserve GUIDs. Recommend one commit per approved task, with explicit permission before committing or pushing. Update the maintained gameplay, game data, story/dialogue, code and test guides only where production behavior changes.

## UI tasks

### 2.1 Boss health bar

- **Files** `Presentation/GameStatusHUD.cs`, `Combat/BossEnemy2D.cs`, `Combat/BossReinforcements2D.cs`. Prefer a read-only threshold API over the canonical values used by gameplay. If serialized thresholds are introduced, add defaults to `Assets/Game/Content/Enemies/Boss/Prefabs/ScrapOverlord.prefab` and check the `FinalBoss` prefab instance for overrides.
- **Design** Draw a horizontal top-center bar for Scrap Overlord using `PixelUITheme`. Give it a responsive width in the space between the left HUD and right minimap. Show current/max HP and distinct marker lines for melee summons, laser phase and ranged summons. Markers should stay readable over both depleted and filled regions. Keep the boss name ready for a localization key. Render during a living boss encounter with existing blocking rules.
- **Assets** Existing theme and HUD drawing are sufficient.
- **Verify** Capture 1920×1080, 1280×720 and 4:3. Drive HP above, at and below each threshold including a hit crossing multiple thresholds. Check marker placement, one-time summons, unchanged laser activation and bar visibility on defeat, menus and other scenes.

### 2.2 Acid pool overlay

- **Files** `World/AcidPool2D.cs`. Inspect `Assets/Game/Content/Environments/Cleanup/Prefabs/AcidPool-{0,1,2}.prefab` and runtime Map 2 instances. No prefab edit is expected.
- **Design and assets** Remove the pool's world label hook. Reuse all existing pool sprites, bubbles and materials. Keep the polygon trigger, shared exposure cooldown and restoration behavior.
- **Verify** Walk on each pool at restoration below 50%, at 50% and at 80%. Verify damage 2/1/0, visuals, absence of floating text and continued drawing of unrelated labels.

### 2.3 Recycling inventory

- **Files** `Stations/HomeStation2D.cs`, `Stations/RecyclingStationArt.cs`, `World/ProceduralCleanupMap2D.cs`, `World/WasteItem2D.cs`, `World/CleanupProgress2D.cs`, `Persistence/PrototypeRunState.cs` and `Persistence/GameSave.cs` where stable variant data must pass through a save. Check shared sprite callers and Quest 2 for regressions.
- **Design** Keep the existing five loose items, replenishment order, drag/drop and Auto Sort behavior. Carry the actual pickup sprite variant through collection, banking and save/load, then draw the matching sprite for each physical record in the tray. For old records with no recoverable variant, use the existing name/category fallback and preserve the record.
- **Assets** Existing 4×2 trash art and bag/bin assets. Audit runtime variants against the atlas before considering new art.
- **Verify** Pick up both variants of the same category, sort or Auto Sort the first five of a larger batch, and check that each newly revealed item matches its pickup sprite. Repeat after close/reopen and save reload. Check separate records with the same item name, incorrect drops, Quest 2 and legacy records with no variant.

### 2.4 Interactive minimalist bus map

- **Files** `Presentation/BusDestinationMenu.cs` and `HomeBusStop2D.cs` for selection and confirmation. Check the existing `HomeBusJourney2D.cs` and `TravelTransitionUI.cs` paths, the authored stop in `HCMUTHome.unity` and the destination map configurations.
- **Map and layout** Use the existing `BusRouteMap-v1` pixel-art background as the main surface. Fit it without distortion, anchor each marker to a normalized position on the fitted image and keep markers clear of important art. Use the annotated reference to place the markers and define the map and panel proportions. The area below the map contains only compact destination details and the Travel action.
- **Marker states** Use small square buttons for the three field destinations. Available markers use a normal bevel. Completed markers remain selectable under existing rules and show a small upper-right check. Locked markers are muted with an upper-right padlock and are ineligible for both selection and travel, including through any retained shortcut. Draw HCMUT with an inverted teardrop pin over the campus. It is selectable for information, with travel eligibility still governed by the existing route rules. Show exactly one darker inset selection at a time and keep the completion check visible on a selected completed marker. Give each marker a comfortable click area.
- **Destination details and controls** Show the selected name and a one- or two-line primary objective. Source mission counts from existing map configuration where available. Use icon states in place of repeated status text. Keep one **Travel** button below the map and **Close** at the top right. Marker clicks only select. Travel starts only when the enabled Travel button is explicitly activated. Route selection and button activation must respect the original unlock gates, boarding sequence, transitions and progression.
- **Asset and layout review** Audit the existing map, square controls, checkmark, padlock and HCMUT pin. Reuse suitable assets. If icons are missing, prepare only the necessary pixel-art assets and present them with a proposed layout preview for approval before implementation. Replacing the map background would require separate approval.
- **Localization** Keep destination names, mission descriptions and button labels as live text ready for the Task 3.1 EN/VI catalog. Keep the illustration and icons free of embedded UI text.
- **Verify** In isolated fresh and progressed campaigns, click markers at multiple aspect ratios and compare their positions to the map. Verify the home pin, locked clicks and shortcuts, completed marker under selection, single selection, changing objective text, disabled Travel and explicit confirmation. Check Close and repeated input, and run each unlocked route through boarding and scene arrival.

### 2.5 Last remaining trash directional indicator

- **Design** Reuse the HCMUT cyan arrow renderer on Map 1 and Map 2. Show one arrow next to the player when one or two spawned, active, uncollected items remain. Select the nearest item at activation and keep it until deposit or invalidation. Draw toward off-screen targets using the same texture and opacity.
- **Implementation** Refresh the candidate list when the existing objective or waste registry changes. Keep the arrow centered on the moving player with continuous rotation. Inspector defaults are a threshold of 2, a 56-pixel distance at 720p and a scale of 1. The campus quest arrow keeps its existing eight directions and bob.
- **Verify** Check both cleanup maps for threshold, target lock, completed deposit, off-screen tracking, invalidation and reload. Check campus navigation and absence of the trash locator in the boss arena.

## Localization and player feedback

### 3.1 English and Vietnamese

- **Files** Proposed `Presentation/GameLocalization.cs` and `Assets/Game/Content/Resources/Localization/` table data. Migrate `GameFlowUI`, HUD/minimap/travel/comic UI, station/inventory/crafting/tree menus, failure/victory and notification text, quest objectives, `MapOneTutorial2D` and dialogue in `QuestOneHome2D` through `QuestEightHome2D`. Touch `PixelUITheme` only where language layout/font handling requires it.
- **Design** Unity Localization is absent from the manifest and lockfile. Recommend a lightweight keyed catalog for the existing IMGUI system, with English fallback, named semantic identifiers, format validation and language persisted in `PlayerPrefs` separately from campaign data. Resolve strings when drawing, including current dialogue, to switch from Title or Pause without losing gameplay/quest state. Migrate preformatted notifications to a key plus arguments where they can outlive a language switch. Keep item IDs and script branching stable. Inventory baked-in text in production images, especially ending/credits/title controls, and use localized UI text when those images can be used without their embedded words.
- **Assets** Test the existing font first using the full Vietnamese alphabet, including composed accents and Đ/đ. A licensed, Vietnamese-capable font is conditional and must be reviewed if needed. A baked image that cannot be separated from required text may need a text-free derivative, also subject to asset review.
- **Verify** Check key parity, placeholders, supported glyphs, accents, overflow and line wrapping in both languages, active dialogue and all menus, relapse to English on unknown keys, saved preference after restart, and an unchanged campaign save. Cover longer Vietnamese strings at all supported aspects.

### 3.2 Opening comic in the New Game flow

- **Files** `Presentation/GameFlowUI.cs`, `OpeningComicUI.cs`, the Task 3.1 localization catalog and `Assets/Game/Code/Editor/Diagnostics/OpeningComicDebugTools.cs`. Check existing comic and presentation verification callers. Inspect `Persistence/GameSave.cs`, `PrototypeRunState.NewCampaign` and `TravelTransitionUI.cs` to preserve the existing save and travel contract. No save-schema, scene or prefab changes are expected.
- **Flow** Launch or return to title → main menu. New Game → confirm replacement if required → existing character selection → opening comic → existing new campaign initialization and transition to campus. Cancel during confirmation or back out of character selection → main menu with the existing save intact. Continue → existing save load and campus transition. The automatic comic runs on every confirmed and started New Game, independent of past viewing history.
- **Lifecycle and saves** Move the automatic trigger out of title scene load and into the confirmed Start Game path. Hold the selected character and the intent to start until the last panel finishes or the player skips. Both actions consume the same one-shot completion and then use the existing campaign initialization and loading path. Repeated input must neither open a second comic nor launch another campaign. Scene unload, component disable or forced test cleanup restore input and cursor state without consuming a pending start. If the required art is unavailable, keep the title usable and use a recoverable path instead of leaving a blocked start. Retain the separately invoked title comic preview as a replay-only action with no callback to create a campaign.
- **Legacy flags** Audit and retire the use of `RecycleKnight.OpeningComic.v1.Seen`, the first-launch check and the reset-only debug command. If removing the obsolete stored value, delete that exact key only. Keep unrelated preferences, the existing campaign and its backup intact until the normal new-game initialization runs.
- **Localization and assets** Localize Next, Finish and any existing user-facing skip instructions through the Task 3.1 catalog in English and Vietnamese. Reuse the existing text-free illustrations, panel timing, appearance and transitions, music and skip input. No new asset is expected. Any genuinely necessary new asset follows the established review and approval workflow.
- **Verify** Check fresh and returning users with and without the legacy Seen flag. Launch displays only the menu. Continue and cancel leave the existing slot unchanged. Test finish and skip for a fresh game and a confirmed overwrite with both character choices. Start multiple campaigns in one process, verify one comic and one transition per start, and test rapid confirm/skip input and interrupted presentation. Check that EN and VI fit the comic controls and that the saved language, audio settings and unrelated preferences survive the flow.

### 4.1 Screen feedback on damage

- **Files** `Player/PlayerHealth2D.cs`, proposed `Presentation/PlayerHurtFeedback2D.cs`, and the camera integration points in `World/CameraFollow2D.cs` and `World/BossArena2D.cs`. Check the active cameras in `PrototypeMap`, `PrototypeMap2` and `FinalBoss`.
- **Design** When a hit reduces HP, briefly shake the gameplay view and flash a translucent red border around the edges of the screen. Keep the center clear and HUD fixed. Apply the damped camera offset after the follow position is calculated, respecting map bounds and restoring the base view after the pulse. Keep character position, colliders, attacks and aim behavior intact. Restart from a bounded peak on another damaging hit. Armor blocks and hits rejected by invulnerability retain their existing feedback. Clear the effect on pause, scene changes and when the defeat overlay takes over.
- **Inspector proposal** Shake amplitude **0.06 world units**, shake duration **0.16 s**, initial border opacity **25%**, border fade **0.25 s**, and edge width **2% of the shorter screen dimension**. Draw the border with the existing UI system. No new assets are required.
- **Verify** Test both heroes in all three combat maps, including a hit near the camera boundary. Check real HP loss, full armor block, invulnerability, rapid hits, pause, scene transition and a fatal hit. Confirm the border fades, the camera returns to its base view, the HUD stays still, and movement and aiming remain accurate.

### 4.2 Character sound effects

- **Files** `Presentation/GameFeedback.cs`, `GameFlowUI.cs`, `PlayerHealth2D.cs`, `PlayerAttack2D.cs`, `PlayerCollect2D.cs` and `PlayerMovement2D.cs` or its step-distance event.
- **Design** The current service synthesizes cached cues and a looping ambient clip with `AudioClip.Create`. Hurt, swing, pickup and defeat have gameplay hooks. There is one global `RecycleKnight.Volume` control through `AudioListener.volume` and two sources with fixed gain. Keep compatibility with the master volume, and add persisted SFX and music gain/mute controls in the shared Title/Pause settings as needed by 4.2/4.3. Trigger footsteps only while grounded and moving a real distance, starting at **0.45 world units per step** with **0.12 s minimum interval**. Gate duplicate short cues and give death/hurt priority over footsteps.
- **Assets** Reuse distinct cues where they meet the brief. If audition shows a missing or insufficient cue, produce only the needed original clips for this task, proposed mono PCM WAV, 44.1 kHz, 16-bit, approximately 80–350 ms, no loop. Store candidates under `reviews/approved-assets/player-sfx/`, and approved clips under a task-specific `Assets/Game/Content/Resources/Audio/Player/` directory. Provide actual files and manifest before import.
- **Verify** Count events per hit, swing, pickup and death, listen at different movement speeds, confirm drops in movement silence footsteps, and check master/SFX/music controls, persistence and worst-case overlap.

## Ranged combat

### 5.1 Close-range firing

- **Files** `Combat/RangedEnemy2D.cs`, `RangedMonsterVisual2D.cs`, `EnemyProjectile2D.cs`, and `EnemyNavigation2D.cs` if its visibility query needs a narrowly scoped adjustment. Check Map 2 runtime creation and boss reinforcements. Existing muzzle, acid projectile and impact art are sufficient.
- **Design** Remove the idle dead zone and resolve a safe, consistent origin and aim when the player is level with or behind the elevated visual muzzle. Preserve normal muzzle appearance at distance. For overlap, use the player footprint and a stable facing fallback; make one collision decision per shot with valid cover priority and owner filtering. Feed the same resolved ray to warnings and projectile spawn. Ordinary range, damage and projectile speed stay unchanged.
- **Verify** Overlap, 0.5, 1.29, 1.3, intermediate and max-range targets across all facings, plus walls at origin and between enemy/player. Record attempts, impacts and hit counts using isolated saves. Verify no self-hit, duplicate damage, wall bypass or zero-velocity shot.

### 5.2 Minimal ranged indicator

- **Files** `Combat/RangedAimIndicator2D.cs` and ranged enemy warning setup. Reuse the current LineRenderer/material or the existing cached warning mesh if profiling warrants consolidation. No generated image.
- **Design** Thin dashed, semi-transparent warning matching actual direction and clipped cover. Remove the strong white endpoint or recast it at the same visual weight. Initial Inspector proposal **0.04 world units** width and **45% opacity**, maintain roughly **0.18 / 0.30** dash/step spacing from the current indicator. Reuse buffers when updating aim continuously. Keep its lifecycle held by the attack state.
- **Verify** Visible across wetland and boss backgrounds at small and large window sizes, aligned with shots, clipped by solid cover and cleaned up on hit/death, interruption, pause and unload.

### 5.3 Charged burst

- **Files** `Combat/RangedEnemy2D.cs`, `RangedMonsterVisual2D.cs`, and the indicator API. Check procedural and reinforcement factories for consistent defaults and per-encounter overrides. Reuse the existing firing row, muzzle, projectile, impact and audio cue pending readability testing.
- **Design** Extend existing attack states to Chase → Charge → Burst → Recover. Remain stationary during charge and burst, track the player, sample aim immediately before each shot and leave spawned directions immutable. Keep existing clear-path eligibility and define how a newly intervening obstacle blocks a committed shot without duplicating it. Inspector defaults proposed **1 s charge**, **3 shots**, **0.22 s between shots**, **1.6 s recovery**, **4.5 units/s speed**, **5.5 attack range** and **9 detection range**. Turn directly to tracked aim initially; expose a turn rate only if smoothing proves necessary.
- **Verify** Exact 3-shot bursts for moving and stationary targets, timestamp spacing, changing subsequent aim, fixed flight paths, cover, pause, owner/player death and scene unload. Ensure visual frame and sound align with each release.

## Boss combat

### 6.5 Boss warning design

- **Files** `Combat/BossAttackWarning2D.cs`, `BossBeam2D.cs` and `BossEnemy2D.cs` for presentation options only. Reuse `Assets/Game/Content/Resources/BossWarningGround.mat` and the existing warning meshes.
- **Design** Use a subtle outlined stomp ring, thin dashed projectile paths and subdued laser edges. For the future 90° fan, show the sector edges and selected trajectory guides rather than ten full bright strips. Preserve accurate limits, current warning durations and actual hitboxes. Expose visual widths and opacity where useful. Start with **0.06 world units** visual stroke, **35–45%** directional opacity and **25%** stomp opacity.
- **Verify** Compare warning coordinates to live damage and projectile directions at arena boundaries, preserve five laser spokes and check for stale markers after every attack exit.

### 6.1 Moving stomp

- **Files** `Combat/BossEnemy2D.cs`, `BossVisual2D.cs`, `BossAttackWarning2D.cs`, boss prefab and any actual scene instance overrides. Use existing boss stomp art, effect and sound cue unless live review reveals missing feedback.
- **Design** While pursuing the player, run one stomp timer independent of movement and target distance. Keep moving throughout the stomp animation and follow the boss's footprint with the warning. At impact, sample the current footprint center once for the effect and the player collider test. Suspend and clear when entering fan, laser, transition or defeat. Resume pursuit and warning on the same physics tick that returns to pursuit. Settings are **0.8 s impact interval**, **0.25 s warning**, **1.0 movement multiplier**, **25% warning opacity**, **configurable radius 2**, **damage 10** and **1.3 units/s** base movement. Use the same radius for the ring, impact art and collision.
- **Verify** While moving, check warning motion and impact overlap, exact cadence under fixed-step scheduling, no duplicate hits, player invulnerability, synchronized pose/effect/cue and fair dodges at base movement speed. Verify stomp suspension and resumption during other patterns.

### 6.2 Sustained fan

- **Files** `Combat/BossEnemy2D.cs`, `BossVisual2D.cs`, `BossAttackWarning2D.cs`, `EnemyProjectile2D.cs` as needed, and boss prefab. Reuse scrap sprites, warning material and current firing audio.
- **Design** Stationary preparation followed by a barrage that updates its aim each volley. The **5 s** barrage fires at **0.75 s** intervals from **0.00 to 4.50 s**, with **7 projectiles** per volley and **49** total. The **90°** spread from −45° to +45° gives **15°** spacing. Projectiles maintain their launch direction, **4.5 units/s** speed and **10 damage**. Preparation lasts **1 s**, recovery lasts **1.6 s**, and stomp and laser remain mutually exclusive with the barrage.
- **Verify** Count and timestamp volleys, check endpoints and spacing, track a moving player, verify immutable shots and recovery, measure frame time/GC/peak objects and verify death or scene unload cleanup.
- **Visual follow-up** Use a cyan sector at 15% opacity with two dashed outer boundaries at 25%. Fan projectiles reuse the scrap sprites and have a #FF3333 outline with an Inspector setting of 1–2 gameplay sprite pixels (default 2) and optional glow (default off). The existing projectile sweep determines hits.

### 6.3 Preserve laser and summons

- **Files** `Combat/BossEnemy2D.cs`, `BossReinforcements2D.cs`, `BossBeam2D.cs` and tests. No new assets.
- **Design** Preserve melee at **75%**, laser at **50%**, ranged at **25%** and existing phase commitment rules. Preserve the five-spoke wheel, **1.5 s warning**, **6 s channel**, damage geometry, sweep and shared tick cooldown. Keep spawn counts, randomness and Map 2 stats. Check where a committed multi-second barrage should yield so the phase transition remains readable. Initial proposal completes the committed barrage unless actor validity is lost, then runs the existing phase transition.
- **Verify** Single threshold and multi-threshold damage crossing during each state, exactly two of each reinforcement, retry when space is temporarily blocked, no double triggers and complete cleanup on either defeat or scene change.

### 6.4 Boss-only reinforcement tracking

- **Files** `Combat/BossReinforcements2D.cs`, `MeleeEnemy2D.cs`, `RangedEnemy2D.cs` and, if required, `EnemyNavigation2D.cs`. Check procedural ordinary spawns for unchanged defaults. No new art.
- **Design** Configure encounter-only arena-wide awareness on summoned units. Preserve existing navigation/clearance and normal attack distances. Reuse the new ranged burst. No global detection increase. Preserve independent actors, existing spawn exclusion around the player and 20 HP / 5 damage.
- **Verify** Spawn both waves with player far away and near cover, observe chase and suitable attack transitions, check updates when player moves, verify teardown and replay a normal Map 2 to compare default detection.

## Music and integration

### 4.3 Original background music

- **Files** `Presentation/GameFeedback.cs`, proposed `Assets/Game/Content/Resources/Audio/Music/`, and an asset-review manifest. Keep the existing audio service, event API and saved settings established in 4.2.
- **Asset required** A new original instrumental retro-adventure loop. There is no dedicated music generation tool exposed in this session. Use deterministic local synthesis for a composed track and render a real preview file, proposed **60–90 seconds**, **44.1 kHz stereo 16-bit PCM WAV**. Use a moderate tempo, varied phrases, soft upper frequencies and a loop aligned to musical/sample boundaries. Keep editable synthesis source/metadata for reproducibility. Store the candidate outside Assets in `reviews/approved-assets/background-music/`. Provide preview, file locations, intended use, synthesis method and loop points for approval. After approval, check Unity compression/decode settings for loop seams and integrate playback through the existing persistent music source.
- **Verify** Inspect the sample boundary and listen through repeated loops, make sure travel and menus do not create duplicate music sources, and check volume, mute, restart persistence and no SFX disruption.

### Integration and performance review

- Start from disposable campaign state. Capture a compile/console baseline and run `contracts.cs`, `systems-check.cs`, `presentation-check.cs`, `campaign-check.cs`, `animation-check.cs` and `minimap-check.cs` as documented in `Tools/Validation/README.md`. Run sequentially. Update old assertions that encode superseded attack counts or timings only after the corresponding task is approved. Record results in the tracker.
- Compare scene/prefab references and resource imports before and after. Verify EN and VI at narrow, default and wide layouts. Replay both selectable heroes through the opening comic, campus, recycling, Map 2, boss, loss and ending. Check New Game, Continue, cancellation and repeated starts. Validate existing save migration and verify that checking the release build leaves normal saves untouched.
- Run a non-development Windows build after relevant regressions pass. Compare combat frame times, GC allocations, concurrent projectiles and audio overlap on the same machine and resolution. Distinguish Editor automation, manual interaction, playback/listening and standalone checks in the handoff.

## Decisions to confirm during task review

| Item | Proposed starting decision |
| --- | --- |
| Recycling legacy sprites | A legacy record without recoverable variant data uses the existing sprite fallback for its saved name/category. New pickups retain their actual variant. |
| Localization | A lightweight keyed table fits current IMGUI and avoids a new package. Approve Vietnamese wording and any font or text-free asset when the corresponding UI is reviewed. |
| Audio settings | Keep the existing master control and add separate SFX/music controls. Audition current cues before generating replacements. |
| Boss timing | Begin with the specified cadence/defaults and finish a committed barrage before an ordinary phase transition. Adjust any unapproved defaults after the isolated playtest. |
| First implementation | Approve Task 2.1 first. It uses existing artwork and can be checked independently of the later combat changes. |
