# Recycle Knight update tracker

[Implementation roadmap](docs/gameplay-ui-audio-roadmap.md) · 2026-12-04

[Optional player animation and equipment polish](ANIMATION_TASK_TRACKER.md) is tracked separately as a low-priority backlog.

The user approved the prior implementation updates on 2026-12-05. Task 12 is ready for user review. Task 11, integration and performance verification, remains TODO.

## Status definitions

| Status | Meaning |
| --- | --- |
| TODO | Awaiting task approval or prerequisite completion |
| ANALYZING | Approved task baseline and affected systems under investigation |
| GENERATING_ASSETS | Preparing the assets required by the current approved task |
| WAITING_FOR_ASSET_APPROVAL | Asset files and review manifest are ready for review |
| IMPLEMENTING | Applying changes for the current approved task |
| TESTING | Running task-specific verification and regression checks |
| WAITING_FOR_REVIEW | Deliverable and verification evidence are ready for user review |
| COMPLETED | User approved the results |
| BLOCKED | An identified decision, dependency or technical issue prevents progress |

## Initial task register

The roadmap lists exact paths, dependencies, risks and test scenarios. The per-task review records capture implementation details and verification results.

| ID and task | Status | Required assets and proposed touchpoints | Planned decisions / Inspector parameters | Manual verification and open findings |
| --- | --- | --- | --- | --- |
| 1 Initial planning | COMPLETED | None. Created this tracker and the roadmap. | Source/prefab audit and task ordering. | User authorized starting implementation task by task. |
| 2.1 Boss health bar | COMPLETED | Reused UI theme. Changed `GameStatusHUD`, `BossEnemy2D` and `BossReinforcements2D`. | Top-center with canonical 75/50/25% landmarks. | Play Mode verified, see record below. |
| 2.2 Acid overlay | COMPLETED | Reused pool art/VFX. Changed `AcidPool2D` only. | Remove the floating world label. | All three prefabs passed trigger, visual and damage-value checks in a separate preview scene. |
| 2.3 Recycling tray sprite accuracy | COMPLETED | Reused bag, bin and pickup sprites. Updated pickup, save and station drawing. | Preserve the five-item tray, refill order, drag/drop and Auto Sort. Draw the original variant of each collected item. | All eight atlas crops, banking, save reload, legacy fallback and five-item tray checks passed. |
| 2.4 Interactive minimalist bus map | COMPLETED | [Approved layout and icons](reviews/approved-assets/bus-map-2-4-review/README.md). Integrated in `BusDestinationMenu` and `HomeBusStop2D`. | Use map markers, show completion and locks with icons, and require explicit Travel activation. | Unity checked marker geometry, objectives and selection gates. See the review record. |
| 2.5 Last remaining trash directional indicator | COMPLETED | Reused the cyan arrow in `QuestNavigation`. Replaced the marker logic in `CleanupLocator2D` using existing trash tracking. | Activate for one or two available items. Lock the nearest target until collected or unavailable. Expose arrow distance and scale. | Both cleanup maps passed Play Mode checks. See the review record for coverage and remaining campus visual check. |
| 3.1 EN/VI localization | COMPLETED | Reused Unity's current font. Added `GameLocalization` and `GameText.json`. | Immediate switch from Title or Pause. Preference is separate from campaign saves. UI text resolves at presentation time. | Unity compiler, 402 catalog entries, glyphs, placeholders, preference reload and dialogue/control layout checks passed. |
| 3.2 Opening comic trigger | COMPLETED | Reused existing comic art, timing and skip. Updated `GameFlowUI`, `OpeningComicUI`, the comic debug command, campaign verification and EN/VI catalog. | Title opens directly. After selection, Finish or Skip starts New Game once. Continue and standalone replay preserve prior campaign behavior. | Isolated Play Mode covered a fresh start, confirmed replacement, repeated and interrupted playback, Continue, title replay and the legacy flag. |
| 4.1 Screen feedback on damage | COMPLETED | No new art assets. Added `PlayerHurtFeedback2D`, wired `PlayerHealth2D` and shared the existing boss camera clamp. | Shake on HP loss. Defaults 0.06-unit amplitude, 0.16 s shake, 25% red border opacity, 0.25 s fade and 2% edge width. | Both heroes passed isolated checks in Map 1, Map 2 and FinalBoss. |
| 4.2 Player SFX | COMPLETED | [Six approved WAVs and review reel](reviews/approved-assets/player-sfx/README.md). Imported clips and connected the accepted player events and settings. | Master volume, separate music/SFX volume and mute, distance-based alternating steps, hurt/defeat priority. | Unity verified clip settings, in-game event routing, gain/mute independence and preference reload. |
| 5.1 Close-range shooting | COMPLETED | Reused muzzle, projectile and impact art. Updated ranged AI, warning geometry and acid projectile collision. | Removed the 1.3-unit cutoff, with a feet-level origin for close/overlap cases. Warning and projectile share a locked ray. | 27 Unity cases passed, plus production Map 2 and boss reinforcement checks. |
| 5.2 Ranged warning | COMPLETED | Reused cyan LineRenderers and existing material. | Use 0.04-unit width, 45% opacity and no endpoint symbol. | Map 2 and boss reinforcements passed Play Mode and render checks at 800×450 and 1600×900. |
| 5.3 Ranged burst | COMPLETED | Reused firing row, aim dashes, acid art and existing attack cue. | 1 s charge, 3 shots 0.22 s apart, 1.6 s recovery. | Verified cadence, tracking, cover, interruption and cleanup on Map 2 and in the boss arena. |
| Ranged projectile visibility | COMPLETED | Shared projectile outline renderer, material and four cached acid-frame meshes. | #FF3333, 2 gameplay pixels by default, adjustable from 1 to 2, glow off. | Verified on Map 2 and boss summons, with a test-only ranged enemy on Map 1. |
| 6.5 Boss warnings | COMPLETED | Reused meshes and BossWarningGround material. | 0.06-unit stroke, 40% directional opacity and 25% stomp opacity. | Production boss geometry, live damage alignment, cleanup and arena captures passed. |
| 6.1 Moving stomp | COMPLETED | Continuous moving stomp with the existing animation, ring, impact and sound. | Configurable radius 2, 0.8 s impact interval, 0.25 s warning, 1.0 movement multiplier, 25% opacity and damage 10. | Verified prefab inheritance, matching damage/art, melee reach and prior pursuit cadence. |
| 6.2 Sustained fan | COMPLETED | Updated C# defaults and the ScrapOverlord prefab. FinalBoss inherits its fan settings. | 7 projectiles per volley, 0.75 s interval, 5 s duration, 90° fan, 15° spacing. | Verified 7 volleys and 49 shots in FinalBoss Play Mode. Prior visual settings retained. |
| 6.3 Boss phase preservation | COMPLETED | Audited existing laser and spawn logic and fixed player-defeat cleanup. | Two melee at 75%, laser at 50% and two ranged at 25%. | Passed 156 checks across 10 scenarios plus production scene unload. |
| 6.4 Summon tracking | COMPLETED | Boss reinforcement factory opts both enemy types into arena-wide pursuit. | Existing navigation and attack rules. Map 2 retains 6/9-unit detection. | Verified all four summons, all six Map 2 actors, phase regression and scene unload. |
| 4.3 Original BGM | COMPLETED | Approved [Campus Trail WAV](reviews/approved-assets/background-music/README.md) integrated through the persistent music source. | 76.8-second loop, imported as lossless 44.1 kHz stereo PCM. | Verified loop playback, pause/travel continuity, independent audio settings and preference reload. |
| 11 Integration and performance | TODO | Existing validation tools, production scenes and a Windows build after approved changes. | Run isolated checks sequentially and compare combat performance to the baseline. | Complete manual campaign and standalone verification, and record any untested scenarios. |

| 12 Equipment & Armor Visual and Animation Audit | WAITING_FOR_REVIEW | Existing equipment assets and the two playable student rigs only. | Inspection, extraction and runtime capture. | [Offline comparison report](reviews/equipment_animation_audit/index.html) with 12 equipment combinations per model, 5,024 Unity frames, source sprites, frame sheets, GIFs and visual findings. |

## Per-task review record

### 2.1 Boss health bar

- **Status** COMPLETED
- **Assets and files** Existing UI theme. No generated assets, scene or prefab changes.
- **Implementation** Centered boss name and current/max HP above the bar. Each milestone draws from the same constant as the corresponding existing combat trigger. A narrow window places the bar below the side HUDs. No new Inspector fields or editor configuration.
- **Automated checks** Unity compilation passed. Layout checks passed at 1920×1080, 1280×720, 800×600 and 420×700. Play Mode validated HP immediately above, at and below the three thresholds and confirmed the summon counts did not repeat. The boss health reference cleared on entry to Map 2. The normal campaign save was compared byte-for-byte after the run and was unchanged.
- **Visual review** Captures in `tmp/boss-hud-1920x1080.png`, `tmp/boss-hud-1280x720.png` and `tmp/boss-hud-800x600.png`. To review manually, open FinalBoss in an isolated test campaign and watch the bar across 150, 100 and 50 HP, then pause and defeat the boss.
- **Known issues and scope** The first cleanup call logged invalid Game View size indices. A follow-up removed only the three labeled test sizes and verified the original custom size remains. No game code errors or compilation errors were observed in the task checks. Standalone build and full encounter playthrough were outside this focused check.
- **User review outcome** Approved to proceed to 2.2.

### 2.2 Acid overlay

- **Status** COMPLETED
- **Assets and files** No new assets, Inspector parameters, prefab or scene changes. Removed the floating text hook from `World/AcidPool2D.cs`. The minimap water tooltip is separate.
- **Checks** Unity compilation passed. The compiled component has no `OnGUI` hook. A separate preview scene instantiated all three production acid prefabs. Each passed its polygon trigger check and six restoration samples across 0%, 49%, 50%, 79%, 80% and 100%, including sprite presence, layer and bubble opacity and the 2/1/0 damage values.
- **Manual verification** In Map 2, walk near a pool at different restoration levels and confirm it has no floating label. Walk into the pool to check HP ticks. The active campaign session was left running, so live Map 2 exposure and screenshot checks were outside this isolated pass.
- **User review outcome** Approved to proceed to 2.3.

### 2.3 Recycling tray sprite accuracy

- **Status** COMPLETED
- **Assets and files** Existing pickup and tray use the same atlas. Production changes are in `WasteItem2D`, `ProceduralCleanupMap2D`, `CleanupArt`, `CleanupProgress2D`, `GameSave`, `PrototypeRunState`, `RecyclingStationArt` and `HomeStation2D`. No new art, scene, prefab or Inspector setup.
- **Implementation** Record the atlas row at pickup spawn, carry it through collection, banking and v1 save/load, and draw the exact same pixel crop in the tray. Saves lacking that row use the existing name/category mapping.
- **Checks** Unity compilation passed with no new Console errors. In isolated Play Mode, collected all eight sprite variants from four placed items and four drop-path spawns. Compared each tray crop against the world sprite and verified banking after defeat and completion, disk reload, legacy fallback, five-item cap, refill order, wrong-bin rejection, reopening and Auto Sort. The original save remained byte-for-byte identical.
- **Manual verification** See `tmp/recycling-variant-tray.png`. To review, collect both variants of a category, return to campus, then drag a piece out of the bag and compare the refilled item to the pickup. The automated check called the sorting handler without replaying mouse movement or the full Quest 2 tutorial.
- **User review outcome** Approved to proceed to 2.4.

### 2.4 Bus map first pass

- **Status** First pass superseded by revised task scope. The test results below describe the current list-based baseline.
- **Assets and files** Existing beveled UI style. Updated `Presentation/BusDestinationMenu.cs` and the prompt in `Presentation/HomeBusStop2D.cs`. No new artwork, prefab changes or Inspector setup.
- **Implementation** Four clickable rows with route numbers, readable status labels and a recessed selection. One Travel action and a short context line for controls, a lock reason or a travel error. The stop keeps ownership of all availability, input and travel rules.
- **Checks** Unity compiled with zero Console errors. Isolated Play Mode checks covered Quest 1, Map 2 and An's boss briefing gates, current stop and locked travel rejection, replay labels, movement on close, E, Esc, 1–3, Enter and the repeat-input guard. Completed live bus arrival, boarding, departure and loading into Map 1, Map 2 and FinalBoss. The normal save was unchanged.
- **Manual verification** See `tmp/bus-menu-locked.png` and `tmp/bus-menu-available.png`. At the campus stop, press E, click a route, inspect its status and choose Travel. Visual captures and keyboard were checked in Editor Play Mode. A separate pointer-input replay and standalone build were outside this check.
- **User review outcome** User requested an interactive map revision. Revised implementation deferred.

### 2.4 Interactive map revision

- **Status** COMPLETED
- **Review** [Interactive preview, capture and asset manifest](reviews/approved-assets/bus-map-2-4-review/README.md).
- **Implementation** The approved icons were imported under `Assets/Game/Content/Resources/UI/BusDestinations/` with point filtering, transparency and no mipmaps. `BusDestinationMenu` fits the existing background and uses artwork-relative anchors. Cleanup objectives use the production distribution. `HomeBusStop2D` rejects locked markers and shortcuts and preserves the original bus journey and scene rules. Removed the global Enter-to-travel shortcut so Travel is an explicit action.
- **Checks** Browser review passed. In isolated Unity Play Mode, verified the markers fit four aspect ratios, the active route chooses the highest available destination, locked selection is rejected, campus selection is allowed without travel, and objectives have the configured 5 and 6 enemies. Captured the live result in `tmp/bus-map-runtime.png`. The prior menu verified all three full travel routes. The revised Play Mode check did not replay all three full trips.
- **Marker readability follow-up** Enlarged markers, badges and click targets at their existing map anchors. Added contrast outlines and a gold selection edge. The Unity compiler accepted the update and geometry checks kept every hit area inside the map at five screen sizes. The running Play session was left open, so the new appearance has not been captured in Play Mode.
- **User review outcome** Approved to proceed to 3.1 after the marker readability follow-up.

### 3.1 EN/VI localization

- **Status** COMPLETED
- **Assets and files** Reused the Unity IMGUI font. Added `GameLocalization.cs` and the EN/VI catalog at `Assets/Game/Content/Resources/Localization/GameText.json`. Updated Settings in `GameFlowUI`, the shared button style and the player-facing HUD, dialogue, station, inventory, bus and comic renderers. No package, prefab or scene changes are required.
- **Implementation** English is the default. The language preference is separate from campaign data and shared by Title and Pause. Text is resolved on display, including dialogue, notices and item names. The opening comic trigger is still handled by Task 3.2.
- **Checks** Verified 402 entries (354 strings and 48 format templates), 81 static dialogue lines, placeholder parity, Vietnamese character coverage, representative dynamic prompts, English fallback, preference reload and byte-for-byte campaign integrity. Unity reported no compilation or Console errors. Both languages fit the measured dialogue and controls rectangles. Captured a Vietnamese caption during the active campus sequence in `tmp/localization-live-vi.png`.
- **Manual verification** Open Settings from Title and from Pause. Switch EN/VI, reopen the game, then check stations, quest dialogue and combat screens in both languages. The user's Play session stayed open. A fresh standalone restart and a full screen-by-screen visual pass were not performed.
- **User review outcome** User verified the result and approved proceeding to 3.2.

### 3.2 Opening comic trigger

- **Status** COMPLETED
- **Assets and files** Existing comic illustrations and timing. Changed `GameFlowUI`, `OpeningComicUI`, `OpeningComicDebugTools`, `FinalBatchCampaignVerification` and the localization catalog. No scene, prefab, save schema or Inspector changes.
- **Implementation** The confirmed character selection opens the comic with a one-shot completion. Finishing or skipping commits the new campaign and starts travel. Aborting the presentation discards the pending completion. Replaying from Title carries no campaign callback. The old first-launch key is removed by its exact name.
- **Checks** Unity compiled with no runtime Console errors. Isolated Play Mode checked launch with and without the legacy key, fresh male New Game with Skip, unconfirmed overwrite, title replay, Continue, interrupted and repeated starts, and completing all four pages before committing a female campaign. All three campus transitions completed. Normal campaign bytes and language/audio preferences were unchanged. The check drove the internal UI handlers and page clock, not a full mouse/keyboard replay. Vietnamese Next was captured in `tmp/comic-flow-vi.png`.
- **Manual verification** Start a fresh or replacement game from the title, select either student and watch the comic or press Esc. Use Continue from the title to load directly. The standalone Windows build was not rebuilt for this pass.
- **User review outcome** User verified the result and approved proceeding to 4.1.

### 4.1 Screen feedback on damage

- **Status** COMPLETED
- **Files and assets** `Player/PlayerHealth2D.cs`, `Presentation/PlayerHurtFeedback2D.cs` and `World/BossArena2D.cs`. No new artwork or scene edits.
- **Implementation** Shake only during the gameplay camera render. Reuse cleanup and boss bounds, restore the original view at the end of the render, and draw the red edges behind the HUD. Only accepted HP loss triggers the effect. The five serialized tuning fields are under **Player Health 2D → Hurt Feedback**.
- **Checks** Unity compiled with no Console errors. Isolated Play Mode exercised both students in all three combat maps using controlled damage. Checked actual URP camera offset and restoration, collision body position, unshifted input projection, clamping, armor-only blocks, invulnerability, repeated damage, pause, lethal hit and scene unload. The normal save was unchanged.
- **Manual verification** Take a hit in a cleanup map or the arena. The view should shake briefly and the screen edges should flash red while the HUD stays steady. See `tmp/hurt-feedback-live.png`. A standalone Windows run was not performed.
- **User review outcome** User verified the result and approved proceeding to 4.2.

### 2.5 Last remaining trash directional indicator

- **Assets** The field arrow draws the existing HCMUT cyan texture and uses its size and opacity. No production art files were added.
- **Implementation** One locator on the player in each cleanup scene. The locator refreshes from waste registration changes and objective events and preserves its target across movement. Inspector defaults are 2 items, a 56-pixel radius at 720p, and scale 1. Rotation follows the exact target angle. The campus arrow retains its existing eight-direction snap and bob.
- **Play Mode** Map 1 and Map 2 passed threshold, initial nearest selection, target lock, actual bag deposit, final hide, disable/re-enable, destruction, late spawn, reset and off-screen repaint checks. Map 2 reload created a fresh hidden locator, and the boss scene had no locator.
- **Remaining verification** The first campus test had story guidance suppressed. The editor subsequently had another Play Mode session running, so the live campus arrow check is still pending. Source review confirmed that the campus quest still calls its original drawing path. The normal save differed from the pre-test snapshot when rechecked, so save equivalence could not be confirmed. The combat tests ran with a save override.
- **User review** Approved on 2026-12-05.

### 4.2 Player SFX asset review

- **Status** COMPLETED.
- **Evidence** `GameFeedback` shares the hurt and defeat tone and has no walking cue. Existing event paths for player attack, collection, hurt and defeat were audited.
- **Assets and checks** [Manifest and review reel](reviews/approved-assets/player-sfx/README.md). Six approved mono PCM clips imported under `Assets/Game/Content/Resources/Audio/Player/`.
- **Files** `GameFeedback.cs`, `GameFlowUI.cs`, `PlayerMovement2D.cs`, `PlayerAttack2D.cs`, `PlayerCollect2D.cs`, `PlayerHealth2D.cs` and the EN/VI catalog. No scene or prefab edits.
- **Inspector defaults** Player Movement 2D → Footsteps, distance **0.45 world units** and minimum interval **0.12 s**. Settings defaults preserve the previous music and SFX gains when no separate preference exists.
- **Checks** Unity compiled with no Console errors. Isolated Play Mode verified all clip imports, idle/teleport silence, alternating steps with minimum timing, swing, pickup on deposit, hurt priority and a single defeat cue. Verified both independent audio controls and recreated the service to check preference reload. Restored the starting audio preferences and verified the normal save was unchanged.
- **Manual verification** Hear the sounds by walking, attacking, picking up trash, taking a hit and being defeated. Compare the two sliders and mute buttons in Title/Pause Settings. Editor playback was checked through the AudioSources. A standalone device listening pass was not run.
- **User review outcome** The user approved the integrated result on 2026-12-05.

#### 4.2 follow-up — Character hurt variants

- **Status** COMPLETED. User approved both WAVs, and both are now integrated.
- **Assets and checks** [Separate male and female WAVs and comparison reel](reviews/approved-assets/player-sfx/hurt-variants/README.md). Verified mono PCM format, distinct waveforms, timing, peak level and silent endpoints.
- **Integration** `PlayerHealth2D` passes the active student appearance to `GameFeedback` on nonfatal HP loss. The shared hurt clip remains available as a fallback.
- **Unity verification** Confirmed both mono 44.1 kHz imports and checked male → female → male playback and defeat priority on an isolated muted AudioSource in Play Mode. The user approved the integrated result on 2026-12-05.

### 5.1 Close-range shooting

- **Baseline** The minimum firing range returned before entering windup at 0.5 units. The elevated nozzle could otherwise put the target behind the shot origin.
- **Implementation** The spitter locks its aim at the player's collider center and uses its last facing when centers coincide. Warning and shot share the selected origin and direction. At normal range the nozzle remains the origin. When the muzzle would shoot backward, overlap the player at the feet, or launch through cover, the shot starts at the feet. Acid collision checks initial overlaps and swept contacts, filters the owner and triggers, and gives solid cover priority at equal distance.
- **Assets and balance** Existing warning and acid art reused. No new assets, scene edits, timing or balance changes. Maximum firing range remains 5.5 units and the windup remains 0.85 seconds.
- **Unity verification** 27 isolated attempts yielded 24 launched acid projectiles, 21 single player hits and 24 impacts. Tested overlap, four facings at 0.5, 1.29, 1.3, 2.5 and 5.5 units, solid cover at origin and along the path, muzzle obstruction after aim lock, dodge and targets beyond firing range. Both production spawners passed the close-range test with 5 damage, and boss scrap retained its own path. Restored the original Editor scene and confirmed the normal save matched its pre-test snapshot.
- **User review** Approved to proceed to 5.2.

### 5.2 Minimal ranged warning

- **Baseline** The previous cue used up to 64 dashes at 0.065 world units and 90% opacity, plus two white endpoint renderers.
- **Implementation** Use the existing cyan material and the 5.1 locked origin/direction and cover query. Keep each dash 0.18 units long with 0.30-unit spacing. Remove the endpoint and size the reusable dash pool to the enemy's configured range. The default 5.5-unit range uses 19 renderers. Width (0.04 units) and opacity (45%) are configurable under **Aim Warning** on `RangedEnemy2D`. The Map 2 EN/VI message now describes dashed aim lines.
- **Play Mode verification** On Map 2 and boss reinforcements, confirmed the partial dash stops at the projectile's cover distance, the warning and projectile align, and the line hides on pause, indicator disable, fire/recovery and death. A nonlethal hit kept the committed windup. Switching scenes removed the previous indicators. Renders at 800×450 and 1600×900 showed a visible cyan dashed line on both backgrounds. Test captures are in `tmp/ranged-warning-renders/`.
- **Session** The checks used the isolated save. Unity was back in normal Play Mode by the final state check, and the normal save differed from the pre-test snapshot at that point.
- **User review** Approved to proceed to 5.3.

### 5.3 Charged ranged burst

- **Implementation** Spitters chase, charge, fire a burst and recover. They stop walking during the attack, track the player for each upcoming shot and reuse the existing cyan warning and close-range muzzle logic. Per-shot projectile direction remains fixed. A committed burst still attempts its remaining shots when cover appears, and the existing projectile trace resolves those shots against the obstacle.
- **Inspector** Defaults are 1 s charge, 3 shots, 0.22 s interval and 1.6 s recovery. Projectile speed, attack/detection ranges and damage are unchanged. Existing firing art uses its recoil frame for 0.10 s per release, alongside the existing attack cue.
- **Verification** At the default 0.02 s physics step, stationary, moving, pause/resume and cover cases fired at 1.00, 1.22 and 1.44 s of unpaused time. Checked 1.6 s recovery, independent projectile directions, warning tracking, recoil sprite and cue playback via a muted test source. Owner death, player defeat and disabling the spitter canceled an active burst and removed its hazard. Production Map 2 and boss-reinforcement tests confirmed three near-range shots at 5 damage each and scene-unload cleanup. The normal campaign save matched its pre-test snapshot, and Unity returned to the original scene in Edit Mode.
- **User review** Approved to proceed to 6.5. Standalone device listening was not tested.

### 6.5 Boss warning design

- **Implementation** Stomp uses a red outline at the existing damage radius. Scrap shots use thin dashed cyan trajectory guides. Two violet rails mark the edges of each of the five laser hit lanes before the channel begins. Stroke and opacity are editable under **Attack Warning Visuals** on the boss.
- **Scope** Reused the warning material and generated meshes. Timings, damage, hitboxes, shot counts, phases and active laser art retain their current rules. A presentation-only test fed the fan renderer ten directions across 90° and confirmed that it displayed both outer lanes and three interior trajectories.
- **Verification** The production boss test passed 1,577 geometry, opacity and behavior assertions. It checked points immediately inside and outside the stomp boundary, three and five projectile directions, fan guides near arena edges, and five full-width laser hit lanes. Separate checks covered player defeat, boss defeat and scene unload. Inspected all three 960×540 renders in `tmp/boss-warning-renders/`. The normal save matched its pre-test snapshot, and Unity returned to the original scene in Edit Mode.
- **User review** Approved to proceed to 6.1. No standalone build was run.

### 6.1 Moving stomp

- **Implementation** The boss keeps moving during approach stomps. The red ring follows its collider center, and each impact samples that center once for both the existing landing effect and the player's collider test. The stomp sequence reuses the existing anticipation and landing frames and attack sound.
- **Tuning** The prefab exposes a 0.8 s impact interval, 0.25 s warning and 1.0 movement multiplier. The boss moves at 1.3 units/s, triggers within 2.5 units and deals 10 damage in a 3-unit radius. The existing three-second approach timer starts the scrap volley, allowing repeated stomps before a volley. Fan, wheel, transition and defeat clear any pending stomp.
- **Unity verification** 480 isolated production-scene assertions passed. At the 0.02 s fixed step, the first impact was 0.26 s after the warning appeared, with following impacts at 1.06, 1.86 and 2.66 s. The test stepped 2D physics and verified that the ring followed the boss, impact animation and sound coincided with damage, a 5-unit/s retreat from just inside the trigger range dodged, and invulnerability worked. Additional checks passed for boss defeat and scene unload. The normal save matched its pre-test snapshot, and Unity returned to the original scene in Edit Mode.
- **User review** The user approved the final revision. Standalone play and device listening were not tested.

#### 6.1 revision — Continuous stomp during pursuit

- **Implementation** Removed the 2.5-unit activation gate and made pursuit speed independent of the stomp pose. Pursuit and the stomp warning resume on the same tick that recovery ends, unless another attack or phase transition is due. The live collider center controls damage and the existing effect at impact.
- **Verification** Reproduced the missing warning at 6 units on the prior code. The revised production boss passed 935 isolated assertions. At both 2.4 and 6 units, impacts occurred at 0.26, 1.06, 1.86 and 2.66 s after the first warning appeared, with continuous 1.3-unit/s pursuit. Distant stomps caused no damage. Entering the new impact area from outside the original warning area caused exactly one hit. Pause, invulnerability, warning alignment, cues, fan/laser suspension, immediate resumption, defeat and scene unload passed. The normal save matched its pre-test snapshot.
- **User review** The user approved the final revision. Standalone play was not tested.

#### 6.1 balance — Reduced stomp radius

- **Implementation** Set **Stomp Radius** to 2 in the Inspector and the Scrap Overlord prefab. The production FinalBoss instance inherits that value. The ring, damage check and existing debris animation share this setting. The debris frames use a common ground pivot and scale so the peak visible debris reaches approximately 1.99 units at the default radius.
- **Unity verification** All 75 geometry and balance checks passed. Tested just inside and outside the 2-unit edge in four directions and at a temporary Inspector radius of 1.5. On the 2.4×0.95-unit boss footprint, an actual side punch connected at 2.35 units from the boss center while the player's collider stayed outside the stomp. The 935-assertion pursuit suite passed with the reduced radius. The normal save matched its pre-test snapshot.
- **User review** Approved to proceed to 6.3. Standalone play was not tested.

### 6.3 Laser and reinforcement phase preservation

- **Fix** Player defeat now clears both reinforcement waves along with boss attacks and warnings. Cleanup runs once per loss of the player and can run after physics stops.
- **Phase verification** The [boss phase check](Tools/Validation/boss-phase-check.cs) passed 156 assertions across 10 scenarios in isolated FinalBoss Play Mode. Verified exact HP thresholds, a hit crossing all three, the committed three-shot volley finishing before its phase transition, blocked-spawn retry, two summons per wave with Map 2 stats, and defeat cleanup. The laser warning/channel ran for 1.5/6 seconds with five 0.8-unit-wide spokes, a 60° sweep and the shared 0.75-second hit interval.
- **Scene and save** Leaving the production boss scene with live summons, warning meshes and a projectile removed all of them. The normal campaign save matched its pre-test snapshot.
- **Scope and review** The initial review covered the single volley. Task 6.2 repeated the commitment checks for the full barrage. User approved proceeding to 6.4.

### 6.4 Boss-only reinforcement tracking

- **Implementation** The boss's spawn factory enables arena-wide tracking for each summoned melee enemy and drum spitter. The same navigation and line-of-sight checks steer them around cover and gate attacks. The melee bite uses 1.35 units and the ranged burst uses 5.5. Map 2 actors retain their original 6/9-unit detection.
- **Unity verification** The baseline enemy idled at 18 units. After the change, all four summons pursued from 18 units and updated their direction when the player moved. In a physics simulation, both types routed around an intervening wall before attacking. Tested their 20 HP/5 damage, melee bite, three-shot burst, player-defeat cleanup and unload with both waves alive. The 49 checks on the six production Map 2 actors and the 156 Task 6.3 phase checks also passed. The normal save matched its pre-test snapshot.
- **User review** Approved to proceed to 6.2. Standalone play was not tested.

### 6.2 Sustained fan barrage

- **Implementation** The boss prepares for 1 s, stays stationary for a 5 s barrage and recovers for 1.6 s. The prefab exposes barrage duration, volley interval, spread and shot count. Ten volleys fire at 0.00–4.50 s, each at 0.50 s intervals, with ten projectiles spaced from −45° to +45°. Each volley samples live aim and restarts the existing firing pose and cue. Cyan guides mark the two outer shots and three interior lanes. Individual projectiles retain their launch direction, 4.5 units/s speed and 10 damage.
- **Unity verification** Checked 100 shots in both the production arena and a collision-free stress case, including angle spacing, warning, timing, aim tracking, recovery and pause. Neither stomp nor laser ran during the barrage. All 168 phase assertions passed, including 50% HP during warning, active barrage and recovery. Both defeat cases and scene unload cleared active hazards. The normal save matched its pre-test snapshot.
- **Performance** The controlled physics test peaked at 65 active projectiles with arena collisions and 90 before expiration in the collision-free case. The stress test's p95 combat work was 0.523 ms per step. Live Unity Editor profiling during the barrage showed p95 main-thread frame time of 1.96 ms and p95 allocation of 39,367 bytes per frame after caching the six shared scrap sprites, down from 44,405 bytes. These are measurements from this Editor session. Standalone performance was not tested.
- **User review** Approved to proceed to 4.3.

#### 6.2 Fan warning and projectile outline

- **Implementation** The prefab exposes the fan fill and boundary opacities, outline color and thickness, and optional glow opacity. The warning is a single filled sector with two outer dashed edges. Each shot uses its original scrap sprite and one of six shared outline meshes. Outline thickness uses the arena gameplay pixel scale. The FinalBoss instance inherits the prefab settings.
- **Unity verification** Passed 647 visual and scope assertions in the production arena and 168 phase and hazard assertions. The production arena and a collision-free stress fixture both fired ten volleys of ten shots at 0.50 s intervals with unchanged live aim, shot angles, speed, damage, radius, pause, and recovery. The campaign save matched its original snapshot byte for byte at the end.
- **Review** Local previews captured in the Unity Editor at 1280×720 under `tmp/boss-fan-visuals/`. The user approved the result on 2026-12-05.

#### 6.2 Fan barrage balance correction

- **Configuration** Projectile count changed from 10 to 7 and volley interval from 0.50 s to 0.75 s in `BossEnemy2D.cs` and `ScrapOverlord.prefab`. The 5 s barrage and 90° spread give seven volleys, 49 projectiles and 15° between adjacent shots. FinalBoss inherits all four fan settings from the prefab. The project contains no additional fan configuration assets, prefab variants or runtime assignments for these values.
- **Unity verification** 244 assertions passed on the actual FinalBoss instance in an isolated Play Mode session. The schedule was 0.00, 0.75, 1.50, 2.25, 3.00, 3.75 and 4.50 s with 0.01 s steps. With the production 0.02 s physics step, the three half-step volleys released on the next tick. Both runs counted 49 projectiles and verified their angles, speed, damage, collision radius and outline. All 168 boss phase regression assertions passed.
- **Review** The user approved the result on 2026-12-05.

### Ranged projectile visibility

- **Implementation** Toxic Drum Spitters and boss summons share the Acid Projectile Outline settings on `Map2CleanupArt.asset`. Both encounters create ranged enemies at runtime, so the common acid launch path applies the outline. Each frame reuses the existing acid sprite, one cached outline mesh and the shared warning material.
- **Verification** Passed 74 assertions across the three production combat scenes, including a render with and without the outline on each map. Map 1 uses a test-only spitter because the production encounter is melee-only. The ranged burst regression still fired at 1.00, 1.22 and 1.44 s and passed tracking, cover, pause and interruption checks. The boss fan regression still fired 49 outlined projectiles.
- **Review** Local Unity captures under `tmp/ranged-outline-renders/`. The user approved the result on 2026-12-05.

### 4.3 Original background music review

- **Candidate** [Campus Trail](reviews/approved-assets/background-music/README.md) uses a soft synth melody, plucked harmony, bass and light percussion. The folder includes the full track, the loop-boundary excerpt and the editable renderer.
- **Verification** The full loop is exactly 3,386,880 sample frames. The excerpt reproduces the join sample-for-sample. The waveform and slope were continuous across the join, true peak was −5.0 dBFS and repeated renders were byte-identical.
- **Asset review** User approved Campus Trail for integration.
- **Integration** Imported the approved WAV under `Assets/Game/Content/Resources/Audio/Music/`. `GameFeedback` loads it into the existing persistent, looping 2D music source. The synthesized loop is a fallback if the resource is missing.
- **Unity verification** Confirmed 44.1 kHz stereo PCM, 3,386,880 frames and 1,024 matching PCM samples around the seam. Observed two playback wraps and one continuous music source across Title, HCMUT, pause, actual bus loading into Map 2, FinalBoss and return to Title. Verified independent volume/mute, SFX playback, master-volume isolation and preference reload after audio service recreation. Restored the audio preferences and original Editor scene. The normal save matched the pre-test snapshot.
- **User review** The user approved the integrated result on 2026-12-05. Standalone playback was not tested.

### 12 Equipment & Armor Visual and Animation Audit

- **Scope** The two playable student models. All four weapon tiers, all three armor tiers, player-mounted action equipment and existing player animation states and directions.
- **Deliverables** [Offline HTML review](reviews/equipment_animation_audit/index.html), [package guide](reviews/equipment_animation_audit/README.md) and [visual findings](reviews/equipment_animation_audit/VISUAL_REVIEW.md). The package contains 335 extracted sprite entries, 32 original sheets, 5,024 staged Unity frame captures, side-by-side and per-model contact sheets, and 768 timed GIF sequences. Per-frame renderer data includes position, rotation, scale, pivot, flipping and draw order.
- **Verification** Checked local file links, source-sheet byte identity, and offline comparison, frame stepping, GIF selection and renderer details in Chromium. The normal campaign save matched its starting snapshot and Unity returned to a clean Edit Mode scene. Capture used production rendering with staged action clocks.
- [x] Equipment asset inventory, weapon sprite extraction, armor sprite extraction and icon extraction
- [x] Animation inventory, frame capture, contact sheet generation and animated previews
- [x] Equipment combination review, visual consistency analysis and offline report
- [ ] User review and approval

Add one record for the active task once its review begins.

- **Task ID and status**
- **Required assets and reuse assessment**
- **Generated asset files, purpose, method and approval status**
- **Modified scripts, scenes, prefabs and assets**
- **Implementation decisions and Inspector fields/defaults**
- **Automated and Editor test results**
- **Manual verification instructions and results**
- **Known issues, pending checks and dependencies**
- **User review outcome**
