# Gameplay

Current implementation snapshot: 2026-11-02. See [game data](game-data.md) for numbers, [story and dialogue](story-and-dialogue.md) for conversations and [code guide](code-guide.md) for implementation paths. Older plans are development history and may describe replaced mechanics.

## Game loop

Recycle Knight is a single-player, top-down 2D recycling adventure set around HCMUT. Choose the male or female student, meet the campus volunteers, travel to polluted areas, defeat trash monsters and collect their waste. Return to campus to sort trash, earn materials, forge equipment and restore the magical tree. Progress through two cleanup maps to the final boss and ending comic.

Both students share gameplay rules and equipment. Their modular artwork provides down, up and right views; left mirrors right. Facing follows movement and is retained while idle. The unselected student accompanies the initial campus arrival and stays at the park after meeting An.

## Controls

Choose **English** or **Tiếng Việt** in Settings from the title screen or pause menu. The interface switches immediately and remembers the choice the next time you open the game.

Settings also has master volume, plus separate volume and mute controls for sound effects and music. The original background track, *Campus Trail*, loops through menus, travel and gameplay. Footsteps follow the distance the student walks. Attacks, deposited trash, health loss and defeat each have their own cue. The male and female students have distinct sounds when they lose health and survive the hit.

| Input | Action |
| --- | --- |
| W/A/S/D | Move |
| Left mouse / Space | Punch or use the equipped melee weapon/air gun in the facing direction |
| Right mouse | Collect nearby trash; near the restored magical tree, apply fertilizer |
| E | Talk/interact; return after a completed cleanup; open inventory at home when away from interactions |
| Hold E near polluted tree | Clean it once; three seconds of cleaning required |
| E / Esc / Close | Close the relevant inventory/station menu |
| Enter / E / Space in dialogue | Reveal the current line, then advance |
| Esc in normal gameplay | Pause |
| 1/2/3 in bus menu | Select an unlocked destination; click Travel to confirm |
| H | Use an existing legacy treatment charge, if owned; current organic recycling produces fertilizer instead |

Nearby conversations and stations take priority over inventory. Inventory is home-only; it cannot open in Map 1, Map 2 or the boss arena. Menus pause/block gameplay. Dialogue, boarding and loading own input while active; the same E press must not open two interfaces.

## Campus activities

### Recycling

An introduces the station in Quest 2. Drag each loose trash item through the open top of the bag into its matching bin. Up to five items appear at once, using the same sprite variants as the pickups. Older saves without variant information use the saved name and category to choose a sprite. Items do not overlap; dragging can push other items, while the bag sides/bottom contain them. Correct sorting replenishes the display from remaining stock. Wrong drops preserve the item.

The grey bin grants recycling points immediately. Blue, green and yellow bins fill over ten items and produce their category's material or fertilizer. See [reward tables](game-data.md#recycling-rewards). Output icons replace explanatory paragraphs; An teaches the rules.

After Châu builds the autosorter in Quest 6, **Auto Sort** sorts the currently displayed batch of up to five items. The next batch then appears. Press again to sort it; this is not continuous automatic processing. Capacity-blocked items/rewards must remain available rather than disappear.

### Crafting and equipment

Châu teaches the workbench in Quest 5. Select a recipe; the selected button is dark grey and recessed. The details show its icon, required quantities/material icons and damage or armor capacity. The plastic tube recipe is already known. Spend recycling points once to learn other equipment recipes; materials are required for each crafted copy.

Drag materials from the four-type bag onto the table. Hovering over the table shows a hammer cursor. Repeated clicks raise the forging gauge, which decays between strikes. Reach green to complete the craft. Switching recipes, clearing the table or closing does not consume reserved ingredients; materials are committed only when crafting succeeds.

Open inventory away from nearby interactions, select the weapon or armor and click its matching slot to equip. Equipment stays owned when replaced. Armor inventory icons show a chestplate; equipped visuals replace the torso and hair with chestplate and helmet modules.

The autosorter is a Quest 6 hand-in/build project, not a workbench recipe or interactable platform purchase. Give Châu its materials; she walks to the platform, kneels and hammers to construct it, explains it and returns.

### Magical tree

Quest 4 introduces Bình and the polluted tree beside B4. Hold E nearby to clean it once. After restoration, stand close and right-click to use one fertilizer from owned stock; the player performs a fertilizing arm animation and an apple goes directly to the Backpack.

Applications 1–9 yield golden apples. Application 10 upgrades the tree to diamond and yields the first diamond apple; subsequent applications yield diamond apples. A blue bar shows upgrade progress without text or numbers. Eating apples from inventory permanently increases maximum HP: golden +1, diamond +5. They do not refill damaged current HP.

### Inventory and HUD

Inventory shows the selected student, HP/damage/armor, weapon and armor slots, and separate Trash Bag and Backpack grids. Each grid has 3 rows × 10 columns visible with independent vertical scrolling. Identical displayed stacks cap at 999, then overflow to another stack; 30 visible slots is not the storage limit. Trash records retain their individual identities for recycling.

Home HUD shows compact recycling points and unsorted-trash counts above quest guidance. Cleanup/boss HUD shows health, armor and numeric enemy/trash indicators. The upper-right minimap shows the player; home adds stations, bus and NPCs, combat maps add enemies/boss/reinforcements. Trash is not marked on the minimap. On Map 1 and Map 2, a cyan arrow beside the player appears when one or two available trash items remain. It locks onto the nearest item at activation, switches after the target is collected or becomes unavailable, and disappears when all trash is collected. Editor debug statistics are optional, not the normal release HUD.

Losing HP briefly shakes the gameplay view and flashes a translucent red border. The HUD stays steady, and a hit fully absorbed by armor uses the armor feedback.

The boss arena renders across the full window beneath the compact HUD and minimap. The Scrap Overlord health bar sits at the top center and marks the melee summons at 75% HP, the laser phase at 50% HP and the ranged summons at 25% HP. Its following camera retains the 6-unit base half-height, narrow-window adjustment and arena bounds clamp.

The Home minimap uses flat colors and outlines for campus roads, paths, buildings and the football pitch. On all four minimaps, north appears above the map. A cyan dot marks the player, and outlined squares and dots distinguish landmarks, NPCs and enemies. Hover over a marker to see its name. Active quest targets use eight-direction arrows around the player, with arrows spaced apart when targets share a direction. The quest panel still shows the objective text. When an interaction prompt appears, it takes the place of that target's arrow.

## Maps, completion and defeat

| Area | Behavior |
| --- | --- |
| HCMUTHome | Authored modular campus with buildings, park, field, bus and stations. Outdoor traffic gives a small harmless nudge, with no health/item penalty. |
| PrototypeMap (Map 1) | Seeded cleanup area with melee enemies and three trash categories. First tutorial uses seed 1701 and a 1 HP practice enemy; later visits vary. |
| PrototypeMap2 (Map 2) | Seeded cleanup area with melee/ranged enemies, all four trash categories and acid pools. |
| FinalBoss | Open square arena. Defeat the giant trash-pile boss; its summoned enemies are not separate cleanup requirements. |

Cleanup success requires defeating every objective enemy and collecting all finite trash, including monster drops. Pending drops prevent an early completion. Pollution gradually clears as the objectives progress. In Map 2, the pool artwork and bubbles show the transition from acid to diluted acid and then harmless water.

Press E after success to return. On defeat, the collapse animation finishes before **Return home** appears; there is no Retry button. Collected trash is retained even after defeat, but defeat does not count as a successful map clear. Equipment armor charges refill at the end of a run, including defeat. Re-entering a destination begins a new visit rather than resuming an exact mid-combat scene.

At the bus stop, select a destination on the illustrated route map. The campus pin shows your current stop, a check marks a completed destination and a padlock marks a destination you cannot select yet. Eligible field destinations can also be selected with 1, 2 or 3. The panel below the map shows the selected destination and its objective. Click Travel to board.

The bus enters from the bottom of the vertical street, stops for the student to board and departs north. Player control is blocked until travel/loading completes.

## Quest progression and unlocks

| Quest | Trigger and objective | Result |
| --- | --- | --- |
| 1 | Arrive on campus, talk to An in the park, travel to Map 1 and follow movement/pickup/combat teaching | Completing An's first conversation unlocks Map 1; no inventory lesson here |
| 2 | Return from the first Map 1 run, even defeat; talk to An, follow her to recycling and learn sorting/inventory | Recycling becomes available; An stays at the bins |
| 3 | Return after the second Map 1 run; follow An to meet Bình and Châu | Tree and crafting guidance become available; An returns alone to recycling |
| 4 | Help Bình clean the tree, fertilize it and learn apple benefits | Repeatable fertilizing and permanent-HP rewards; can progress alongside Quest 5 |
| 5 | Help Châu learn the workbench and forge equipment | Equipment lesson; if necessary, guidance points back to successfully clearing Map 1 |
| 6 | Quest 3 introductions and Quest 5 finished, plus a successful Map 1 clear | Supply Châu's autosorter materials and watch construction; no recipe-point charge |
| 7 | After Quest 6 completes, follow navigation to the bus and successfully clear Map 2 | Records Map 2 success |
| 8 | After Map 2 success, talk to An about the boss | Briefing unlocks boss travel and navigation points to the bus; defeat boss for ending |

Map 2 travel unlocks when Quest 6 **becomes available**, not only after the machine is finished. Quest 7's dedicated navigation appears after Quest 6 completes. Earlier earned access is preserved when compatible legacy saves migrate.

## Saving and presentation

Campaign progress is saved at quest checkpoints, banking and resource/equipment changes. Continue resumes safely at campus. New Game requires confirmation before replacing an existing campaign. A backup save supports recovery; current save data does not represent an exact procedural encounter snapshot.

The game opens at the title menu. Every New Game plays the opening comic after any overwrite confirmation and character selection. Finish the comic or press Esc to skip and start the new campaign. Continue loads the saved campaign directly. Opening Comic on the title replays the art independently. After boss victory, E leads to the ending comic, thank-you/recycling message and campus return. See [story and dialogue](story-and-dialogue.md).

The game uses its own art with light-grey panels, black text, beveled buttons and recessed slots/bars. Solid scenery uses footprint colliders, depth sorting and conditional fading when it hides the player. This preserves collision while making upper artwork more transparent.
