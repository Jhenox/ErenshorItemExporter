# Erenshor Item Exporter

A native [Lunaris](https://github.com/search?q=Erenshor+Lunaris&type=repositories) mod for **Erenshor** that exports the game's item database to a JSON file.

**Version:** 0.1.0  
**Author:** Jhenox  
**Mod Loader:** Lunaris

## Overview

Erenshor Item Exporter extracts item definitions from the game's internal item database and saves them in a structured JSON format for use by external tools.

The exporter runs automatically when Erenshor initializes its item database. No commands or additional in-game interaction are required.

The exported catalog includes:

- Item identifiers and names
- Equipment slots and weapon types
- Item levels and values
- Health, armor, mana, and weapon statistics
- Primary attributes and resistances
- Item descriptions and lore
- Stackable, unique, rare, relic, and trading restriction flags

The exporter does not modify the game's item database.

## Requirements

- Erenshor (Windows PC)
- Lunaris mod loader

This mod is designed for Lunaris. Thunderstore and BepInEx installations are not supported.

## Installation

1. Install Lunaris for Erenshor.
2. Download `ErenshorItemExporter.dll` from the latest GitHub release.
3. Copy the DLL into your Erenshor `plugins` directory:

   ```text
   C:\Program Files (x86)\Steam\steamapps\common\Erenshor\plugins\
   ```

4. Launch Erenshor.

The exporter will run automatically when the item database initializes, including at the character selection screen.

No configuration files are required.

## Exported JSON

The exporter writes the catalog to Unity's persistent data directory.

On Windows, the default location is:

```text
%USERPROFILE%\AppData\LocalLow\Burgee Media\Erenshor\ErenshorItemCatalog.json
```

The JSON contains a schema version, UTC export timestamp, item count, and an array of item definitions.

Example (abbreviated):

```json
{
  "SchemaVersion": 1,
  "ExportedAtUtc": "2026-11-07T20:00:00Z",
  "ItemCount": 1537,
  "Items": [
    {
      "Id": "EXAMPLE_ID",
      "ItemName": "Example Item",
      "RequiredSlot": "ExampleSlot",
      "WeaponType": "ExampleWeaponType",
      "ItemLevel": 10,
      "ItemValue": 100
    }
  ]
}
```

The example is illustrative; actual values and available items depend on the installed game version.

The catalog is regenerated when the exporter runs in a new game session, replacing the previous file.

## Building from Source

The project was developed using Visual Studio Community and targets .NET Framework 4.8.1.

Dependencies:

- Lunaris.dll
- Assembly-CSharp.dll
- UnityEngine.CoreModule.dll
- UnityEngine.JSONSerializeModule.dll
- Lib.Harmony 2.4.3 (NuGet)

The game and Lunaris assemblies are available from a local Erenshor installation. Developers may need to adjust the assembly reference paths in the project file to match their installation.

Open the `.csproj` file in Visual Studio, restore NuGet packages, and build using the Release configuration.

The resulting DLL can be installed directly into the Erenshor `plugins` directory.

## Compatibility

- **Mod loader:** Lunaris
- **Platform:** Windows
- **Game:** Erenshor
- **Plugin version:** 0.1.0

The exported JSON is intended for external analysis, item cataloging, and inventory-management tools.

## Disclaimer

This is an unofficial community mod and is not affiliated with or endorsed by the developers of Erenshor.
