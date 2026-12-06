# Game data and balance

Implemented values checked against source on 2026-11-02. This replaces earlier provisional values in historical plans. See [gameplay](gameplay.md) for interaction rules. Serialized scene/prefab settings can override component defaults; check the production configuration before retuning.

## Player and equipment

| Property | Current value/rule |
| --- | --- |
| Starting HP | 5 |
| Unarmed base damage | 1; a preserved legacy attack bonus may add to unarmed damage |
| Maximum HP | Base + permanent apple bonus + any preserved legacy health-upgrade bonus |
| Golden apple | +1 permanent maximum HP, no implicit current-HP healing |
| Diamond apple | +5 permanent maximum HP, no implicit current-HP healing |
| Armor block | One charge blocks one enemy attack regardless of its damage |
| Protection after armor block | 1 second; further hits during protection do not consume another charge |
| Armor refill | End of run, including defeat; no regeneration during the run |
| Equipping/replacing | Preserves ownership; swapping does not refill spent armor |

| Weapon | ID | Damage | Attack |
| --- | --- | ---: | --- |
| Plastic tube | `plastic-tube` | 2 | Melee swing |
| Recycle broom | `recycle-broom` | 5 | Melee swing |
| Mighty sword | `mighty-sword` | 10 | Melee swing |
| Air gun | `air-gun` | 10 | Straight ranged projectile |

| Armor | ID | Charges | Additional effect |
| --- | --- | ---: | --- |
| Plastic armor | `plastic-armor` | 1 | None |
| Metal armor | `metal-armor` | 2 | None |
| Energy armor | `energy-armor` | 3 | Reflects the blocked attack's full incoming damage to its enemy source |

Armor protection applies to enemy attacks. Acid bypasses equipment charges/reflection and uses its own shared exposure cooldown. Legacy `VirtualArmor` and treatment stock remain compatible with old saves; current bins do not generate those old reward types.

Sources: [EquipmentRules](../Assets/Game/Code/Runtime/Inventory/EquipmentRules.cs), [PlayerHealth2D](../Assets/Game/Code/Runtime/Player/PlayerHealth2D.cs), [PrototypeRunState](../Assets/Game/Code/Runtime/Persistence/PrototypeRunState.cs).

## Recipes and knowledge

P = recycled plastic, A = aluminum foil, B = battery, G = gear. These abbreviations document the table; the crafting UI uses quantity + material icons.

| Output | P | A | B | G | One-time recipe unlock (points) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Plastic tube | 1 | 1 | 0 | 0 | 0 — already known |
| Recycle broom | 2 | 1 | 0 | 0 | 10 |
| Mighty sword | 2 | 3 | 0 | 0 | 20 |
| Air gun | 5 | 5 | 2 | 2 | 40 |
| Plastic armor | 2 | 0 | 0 | 0 | 10 |
| Metal armor | 3 | 2 | 0 | 0 | 20 |
| Energy armor | 0 | 5 | 2 | 1 | 40 |
| Autosorting machine | 2 | 2 | 1 | 1 | None — Quest 6 material hand-in to Châu |

Learning a recipe does not supply materials. Crafting exchanges the exact ingredients for one output. The autosorter is excluded from the forge list. Default forge settings: +10% per accepted hammer strike, at least 0.1 seconds between strikes, −12 percentage points per real second between strikes. Because progress decays, ten leisurely clicks are not guaranteed to finish. Ingredients are committed only at successful completion.

Canonical material IDs: `recycled-plastic`, `aluminum-foil`, `battery`, `gear`.

Sources: [CraftingRecipes](../Assets/Game/Code/Runtime/Inventory/CraftingRecipes.cs), [CraftingStation2D](../Assets/Game/Code/Runtime/Stations/CraftingStation2D.cs), [MaterialTransactions](../Assets/Game/Code/Runtime/Inventory/MaterialTransactions.cs).

## Recycling rewards

| Bin | Category | Threshold | Output |
| --- | --- | --- | --- |
| Grey / trash icon | Other Waste | Each correctly sorted item | 1 recycling point; no fill bar |
| Blue / recycling icon | Recyclable | 10 correctly sorted items | 1 recycled plastic or 1 aluminum foil, 50/50 |
| Green / leaf icon | Organic / Food | 10 correctly sorted items | 1 fertilizer |
| Yellow / hazard icon | Hazardous | 10 correctly sorted items | 1 battery or 1 gear, 50/50 |

Three fill counters reset per full bin. Pending payouts persist until delivered; blocked capacity must not lose an earned reward or reroll a queued material. Other Waste points and recipe purchases are separate from material quantities. Autosort uses the same sorting/reward rules on up to five displayed records per press, then replenishes the display.

Reward amounts/chances are configurable through `RecyclingRewardRules` (current catalog values match the table). Sources: [rules](../Assets/Game/Code/Runtime/Inventory/RecyclingRewardRules.cs), [state](../Assets/Game/Code/Runtime/Persistence/PrototypeRunState.cs).

## Magical tree and inventory limits

| Property | Value |
| --- | --- |
| Initial cleaning | Hold E for 3 seconds, one saved restoration |
| Fertilizer use | One per completed application |
| Applications 1–9 | One golden apple each |
| Application 10 | Diamond upgrade and first diamond apple |
| Further applications | One diamond apple each |
| Upgrade display | Blue bar; no numeric text |
| Visible bag grid | 3 × 10 slots per bag; independent scrolling |
| Displayed stack | 999; overflow forms another displayed stack |
| Recycling loose-item display | Up to 5 records |
| Backpack storage guard | Up to 1,000,000 per item identity; not a 999 total ownership cap |

An item identity includes its ID, kind and variant. Trash presentation grouping must not discard duplicate underlying records. Golden/diamond apples and fertilizer are saved counters exposed through inventory presentation.

Sources: [MagicalTree2D](../Assets/Game/Code/Runtime/Stations/MagicalTree2D.cs), [InventoryStorage](../Assets/Game/Code/Runtime/Inventory/InventoryStorage.cs), [InventoryViewData](../Assets/Game/Code/Runtime/Inventory/InventoryViewData.cs).

## Enemy and map population

| Encounter | HP | Damage | Ground trash | Enemies | Trash dropped per enemy | Allowed trash |
| --- | ---: | ---: | --- | --- | --- | --- |
| Map 1 | 10 | 3 | Random 10–15 inclusive | 5 melee | Random 1–2 inclusive | Other, organic, recyclable |
| Map 2 | 20 | 5 | Random 15–20 inclusive | 3 melee + 3 ranged | Random 2–4 inclusive | All four categories |
| Tutorial practice monster | 1 | Map 1 attack rules | Guided pickup substitutes the first item | Substitutes the first Map 1 enemy | Uses its reserved drop manifest | Map 1 categories |
| Boss | 200 | 10 per slam/projectile/beam hit | No cleanup goal | Boss + threshold summons | No summon drops | Not applicable |
| Boss summons | 20 | 5 | None | Two melee at 75%, two ranged at 25% | None | Not applicable |

The tutorial does not add a sixth normal objective enemy: the first reserved enemy slot is used for the practice monster. Total finite trash depends on ground and drop rolls. The seeded manifest separates terrain, population and drop generation. Normal new visits change that destination's seed independently; first Map 1 tutorial uses 1701.

Melee enemies are legged trash-bag monsters with a bite warning. Toxic Drum Spitters charge for 1 second, fire three acid shots 0.22 seconds apart, then recover for 1.6 seconds. The cyan dashes track the aim for the upcoming shot and stop at cover. Each launched projectile keeps its direction and has a crisp red outline, including shots from boss summons. Spitters can start a burst from overlap up to 5.5 units away, using the upper nozzle at normal distance and a lower origin when the player is too close for that nozzle. Monster hit feedback flashes their current art rather than replacing directional animation.

Sources: [ProceduralCleanupLayout](../Assets/Game/Code/Runtime/World/ProceduralCleanupLayout.cs), [ProceduralCleanupMap2D](../Assets/Game/Code/Runtime/World/ProceduralCleanupMap2D.cs), [EnemyWasteDrop2D](../Assets/Game/Code/Runtime/Combat/EnemyWasteDrop2D.cs).

## Acid and boss attacks

Acid uses displayed restoration progress for both visuals and damage. Multiple pools/re-entry share one player exposure cooldown; crossing their boundary cannot bypass it.

| Restoration | Pool damage |
| --- | --- |
| Below 50% | 2 per exposure tick (one-second exposure cadence) |
| 50% to below 80% | 1 per exposure tick |
| 80% or higher | 0; clean water |

| Boss event | Rule |
| --- | --- |
| Moving stomp | During pursuit, the boss moves at 1.3 units/s and stomps every 0.8 seconds regardless of player distance. The red ring follows the boss during the 0.25-second warning. The ring, debris effect and damage use a 2-unit radius around the boss's current center. The stomp deals 10 damage on contact. |
| Scrap barrage | After 3 seconds of approach, the boss prepares for 1 second, fires seven volleys at 0.75-second intervals during a 5-second barrage and recovers for 1.6 seconds. Each volley re-aims and sends seven projectiles across a 90° fan at 15° spacing, 4.5 units/s and 10 damage each. A cyan sector at 15% opacity previews the spread, with two dashed outer boundaries at 25%. Scrap projectiles keep their sprites and have a crisp red outline. |
| At or below 75% HP (150) | Spawn two Map 2 melee enemies once |
| At or below 50% HP (100) | Unlock five-spoke wheel, preserving any committed attack first |
| Wheel | Violet rails outline five rays 72° apart; starts at the boss's current footprint, with a 1.5-second warning, 6-second active channel and 60° total sweep |
| Beam damage | 10 with shared 0.75-second beam cooldown; overlapping spokes do not multiply damage in that window |
| At or below 25% HP (50) | Spawn two Map 2 ranged enemies once |
| Victory | Save boss defeat, clear summons/projectiles/beams, allow collapse/restoration, then ending access |
| Player defeat | Clear summons, projectiles, beams and attack warnings, including when physics is paused |

Summoned enemies track the player throughout the arena and follow their normal paths around obstacles. They begin an attack only with a clear path and within their normal combat range. Standard Map 2 enemies start chasing within 6 units for melee and 9 units for ranged. Boss victory depends on the boss, not on clearing summoned enemies. Sources: [BossEnemy2D](../Assets/Game/Code/Runtime/Combat/BossEnemy2D.cs), [BossReinforcements2D](../Assets/Game/Code/Runtime/Combat/BossReinforcements2D.cs), [AcidPool2D](../Assets/Game/Code/Runtime/World/AcidPool2D.cs). Related helper components are listed in the [code guide](code-guide.md).
