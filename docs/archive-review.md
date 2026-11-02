# Documentation archive review

Prepared 2026-11-02. New current documentation is linked from [README](../README.md). **No historical plans, reviews, source files or reports were deleted or relocated in this documentation pass.**

## Keep as the current entry set

- Root `README.md` and `docs/current/README.md`.
- `docs/gameplay.md`, `game-data.md`, `story-and-dialogue.md`, `code-guide.md`, `testing.md` and this review list.
- `AGENTS.md` and `DESIGN.md` as development guidance. Their chronological notes still contain historical rules; use current documentation/source for present behavior.
- Required debug/verification guides and evidence while release acceptance remains open.

## Candidates for a later archive pass

| Existing material | Suggested treatment | Reason to retain/review first |
| --- | --- | --- |
| `docs/superpowers/plans` | Archive completed plans after confirming current guides cover their final implementation | Includes approved dialogue/stage directions, user decisions and unfinished acceptance items |
| `docs/art` | Separate historical concepts/reviews from current handoff/verification documents; archive only reviewed history | Art review pages can include large candidate PNGs and important import/pivot recipes; some handoffs are linked by current docs |
| `docs/reports` | Preserve latest final-batch/refactor/reference receipts until acceptance is finished; older repeated captures may be archived | Migration GUID/reference checks and evidence links depend on these records |
| `docs` older setup/prototype/assignment notes | Mark historical or archive once replacement coverage is confirmed | Old paths, counts and mechanics are often superseded |
| `ReviewForDeletion` (if restored from the earlier local archive) | Keep outside Assets for explicit deletion review | This directory is not present in the current workspace. Earlier refactor reports describe its original `.meta` files, restoration packages and manifests; do not assume those recovery files are available here |
| `Backups`, `tmp`, `Builds` | Keep local; exclude from source Git | Generated/recovery output is not required for a clean source checkout |

## Safe cleanup sequence

1. Review the new current guides and correct any missing material.
2. Inventory historical files, incoming links and any scripts that read them. Keep required source/importers/asset metadata active.
3. Move approved history as one indexed archive with an old-to-new path manifest; update remaining links and verification commands.
4. Run documentation link/reference checks and the relevant clean-clone checks. Preserve outstanding release acceptance in `testing.md` even if its original plan is archived.
5. Delete only after the archive is reviewed and deletion is explicitly authorized.

The new `.gitignore` excludes Unity caches, local builds/backups, temporary output and any restored outside-Assets retirement archive. It deliberately does not ignore all of `docs/art` or `docs/reports`: decide which evidence/reviews to publish before the first Git commit. Check large generated files separately and consider Git LFS for retained large binary assets. Asset ownership/licensing and a repository license still need review; this documentation does not grant reuse rights.

This pass does not initialize Git, create a remote or push/publish anything.
