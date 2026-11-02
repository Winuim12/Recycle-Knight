# Recycle Knight

A single-player, top-down 2D recycling adventure made with **Unity 6000.4.7f1**, C# and URP 2D. Play as an HCMUT student, clean polluted areas, fight trash monsters and turn collected waste into equipment that helps restore the environment.

## Play loop

Meet An, Bình and Châu at the HCMUT campus. Take the bus to two procedurally generated cleanup areas, collect waste and return to sort it. Craft recycled weapons/armor, restore a magical tree for permanent health upgrades, and face the final trash-pile boss. Both male and female students are playable. The campaign includes tutorial quests, dialogue, opening/ending comics and local saves.

## Open the source project

1. Install **Unity 6000.4.7f1** using Unity Hub. Add Windows build support if you intend to export for Windows.
2. Open this repository's root folder in Unity. Allow package restore and asset import to finish.
3. Open [Assets/Game/Scenes/TitleMenu.unity](Assets/Game/Scenes/TitleMenu.unity), then press Play.

Commit `Assets` with its `.meta` files, `Packages` and `ProjectSettings`. Unity regenerates `Library`; it is not part of the source checkout. The repository does not include a prebuilt player by default.

## Controls

| Input | Action |
| --- | --- |
| W/A/S/D | Move |
| Left-click / Space | Attack with fists or equipped weapon |
| Right-click | Collect trash; fertilize a restored tree when nearby |
| E | Talk/interact; open inventory at home away from interactions; return after cleanup |
| Hold E at polluted tree | Clean it |
| E / Esc | Close the active station/inventory menu |
| Enter / E / Space in dialogue | Reveal/advance dialogue |
| Esc in normal play | Pause |

Inventory is available only on the home map. Nearby station/NPC interactions take priority. Collected trash is retained on defeat; successful clears are required for later map gates.

## Documentation

| Guide | Contents |
| --- | --- |
| [Gameplay](docs/gameplay.md) | Controls, game loop, stations, inventory, quests, maps, victory and defeat |
| [Game data](docs/game-data.md) | Player/enemy stats, equipment, recipes, unlock costs, recycling rewards and population tables |
| [Story and dialogue](docs/story-and-dialogue.md) | Comic sequences, cast, implemented quest dialogue and stage directions |
| [Code guide](docs/code-guide.md) | Folder structure, scenes, key C# systems, saves and safe editing conventions |
| [Testing and builds](docs/testing.md) | Debug menus, verification entry points, Windows export and outstanding acceptance checks |
| [Archive review](docs/archive-review.md) | What to keep and what to review before retiring old plans/art/reports |

The guides describe the implementation as of **2026-11-02**. Historical plans/reviews may contain superseded values. Runtime code and production asset settings are the source of truth when behavior changes; update the guides alongside them.

## Project layout

```text
Assets/Game/
  Code/Runtime/       # Feature-organized gameplay systems
  Code/Editor/        # Required importers, diagnostics and verification
  Content/           # Art, prefabs, materials, shaders and Resources catalogs
  Scenes/            # TitleMenu, HCMUTHome, PrototypeMap, PrototypeMap2, FinalBoss
  Settings/          # Rendering/input settings
Packages/            # Package manifest and lock file
ProjectSettings/     # Unity project configuration
Tools/Validation/    # Maintained CLI verification/build entry files
docs/                # Current guides and historical material awaiting review
```

Local builds, backups, caches and any restored `ReviewForDeletion` archive are ignored by Git. No historical documents were deleted during the documentation pass. Review retained large art/reports and asset licensing before publishing; this project does not yet declare a reuse license.

## Verification status

Automated campaign integration, combat/economy/tree, animation, presentation, scene-reference and direct-entry checks passed. The recorded non-development Windows candidate is about **412 MB** with zero build errors/warnings. A complete player-controlled standalone acceptance pass remains open, including a shutdown warning investigation; the game is not yet certified release-ready. See the [verification report](docs/art/final-batch-verification-01.md) and [testing guide](docs/testing.md).
