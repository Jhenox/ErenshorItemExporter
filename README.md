# Erenshor Data Exporter

A **Lunaris mod for Erenshor** that exports game database definitions to JSON files for use with external tools, analysis, and reference catalogs.

Originally an **Erenshor Item Exporter**, the expanded exporter now supports **items, spells, skills, and ascensions**. The source identifies the plugin as **Erenshor Data Exporter** (version `0.2.0` in the provided expanded source).

## Features

The plugin reads Erenshor's in-memory game databases after they initialize and writes four JSON catalogs:

| Output file | Contents |
| --- | --- |
| `ErenshorItemCatalog.json` | Item definitions, equipment requirements, statistics, effects, restrictions, and related IDs |
| `ErenshorSpellCatalog.json` | Spell definitions, class availability, requirements, costs, effects, and mechanics |
| `ErenshorSkillCatalog.json` | Skill definitions, class level requirements, effects, and usage conditions |
| `ErenshorAscensionCatalog.json` | Ascension definitions, rank limits, class restrictions, and stat/ability bonuses |

The exporter writes **definitions**, not characters' current inventory, equipped items, learned abilities, or save-game progress. It does not edit save data.

## Exported data

### Items

The expanded item export preserves the original item fields and adds details useful for inspecting equipment and building item catalogs.

- **Identity and classification:** `Id`, `ItemName`, `RequiredSlot`, `WeaponType`, `ItemLevel`, `Classes`, `Shield`, `IsBow`, `IsWand`.
- **Economy and restrictions:** `ItemValue`, `Stackable`, `Unique`, `RareItem`, `NoTradeNoDestroy`, `PlayerCannotSell`, `Relic`, `Disposable`, `SimPlayersCantGet`.
- **Equipment statistics:** `HP`, `AC`, `Mana`, `WeaponDmg`, `WeaponDly`, `Str`, `End`, `Dex`, `Agi`, `Int`, `Wis`, `Cha`, `Res`, `MR`, `ER`, `PR`, `VR`.
- **Descriptions and effects:** `Lore`, `TeachSpellId`, `TeachSkillId`, `ItemEffectOnClickId`, `MustBeEquippedToClick`, `WeaponProcOnHitId`, `WeaponProcChance`, `ItemSkillUseId`, `SpellCastTime`, `AuraId`, `WornEffectId`, `WandEffectId`, `WandProcChance`, `BowEffectId`, `BowProcChance`.

References to spells, skills, auras, and effects are exported as **IDs**, rather than serialized Unity objects. The catalog contains base item definitions; quality-specific Blessed, Ascended, or Improved statistics are not precomputed in the export.

### Spells

Includes spell IDs and names, `UsedBy` classes, spell type and line, required level, descriptions, mana costs, charge times, cooldowns, duration, range, damage and healing values, stat modifiers, resistances, targeting rules, status effects, crowd-control flags, and additional spell mechanics.

### Skills

Includes skill IDs, names and descriptions, cooldowns, per-class required levels, skill power and effects, targeting, weapon or positional requirements (such as two-handed weapons, bows, shields, or dual wielding), and SimPlayer-related usage flags.

### Ascensions

Includes ascension IDs, names, descriptions, `MaxRank`, class usage, SimPlayer weighting, and bonuses such as health, mana, defenses, resistances, critical chances, cooldown reductions, and class-specific enhancements.

## Installation

1. Install **Lunaris** for your Erenshor installation.
2. Build the exporter against the same **Lunaris, Harmony, UnityEngine, and Erenshor `Assembly-CSharp`** references used by the working project.
3. Copy the compiled exporter DLL to the appropriate Lunaris plugin location for your installation.
4. Launch Erenshor and allow the item, spell, and skill databases to initialize.
5. Check the Lunaris/game log for export messages and verify the JSON files were created.

> **Updating from the original item-only exporter:** Replace the contents of the existing `Plugin.cs` with the expanded exporter source. Do **not** add the expanded source alongside the old `Plugin.cs`: both define a plugin entry point and overlapping Harmony patches. Back up the original source and JSON catalogs first.

## Output location and format

The files are written to Unity's `Application.persistentDataPath` for Erenshor, using UTF-8 JSON.

Each catalog contains metadata including a schema version, UTC export timestamp, record count, and an array of records. The array names are:

| Catalog | JSON array |
| --- | --- |
| Items | `Items` |
| Spells | `Spells` |
| Skills | `Skills` |
| Ascensions | `Ascensions` |

The exporter writes the catalogs when the corresponding databases initialize. **Existing files with the same names are overwritten** on a successful export, so preserve copies if needed.

## Example uses

- Search and compare equipment by slot, item level, class restrictions, or statistics.
- Identify level-42 equipment and inspect item value or selling restrictions.
- Build searchable spell, skill, and ascension references.
- Join item effect IDs with exported spell and skill definitions.
- Supply reference data to external utilities such as an Erenshor Guild Organizer or Bank Organizer. These are separate tools, not part of this mod.

## Notes and limitations

- The exporter depends on Erenshor's current database types and fields; game updates may require recompiling or adjusting the source.
- Exported item statistics are **base definitions**; in-game enchantment/quality calculations are applied elsewhere by the game.
- A zero `ItemValue` alone does not establish an item's origin or all restrictions on selling it.
- The provided expanded source was marked experimental and had not been independently compiled or run in the original development environment. Verify behavior against your installed Erenshor and Lunaris versions.

## Development

The mod is written in C# and uses Lunaris and Harmony patches on the game's database initialization methods (`ItemDatabase.Start`, `SpellDB.Start`, and `SkillDB.Start`). It serializes selected data to JSON without changing the databases or save files.

This is a community utility and is not affiliated with the Erenshor developers.
