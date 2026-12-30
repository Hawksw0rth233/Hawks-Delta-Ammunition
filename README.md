# Hawks's Delta Ammo

Hawks's Delta Ammo 1.0.0 adds 42 loads for a total of 49 across 17 calibers. Peacekeeper sells each round, and the Workbench has recipes for every load. Find boxes alongside comparable ammunition in raids and encounter bots carrying the new rounds, including with APBS. Dragon’s Breath throws sparks in flight, CINDER inflicts burns, and TTV and TIV can trigger a blast on repeated hits. F12 lets you tune effects, bot ammunition and boxed loot. Fika hosts control explosive mode and effect strength.

[Browse the complete ammunition guide with round and box previews](Ammunition.md)

Version 1.0.0 targets SPT 5.0.x. The SPT 4.1.x build remains at 0.1.9.

## Building from source

Use the .NET 10 SDK. Set SPTRoot to the matching game directory. FikaCore defaults to BepInEx/plugins/Fika/Fika.Core.dll under that directory. Set FikaCore to a separate matching reference if needed.

| Target | Source | Build command |
| --- | --- | --- |
| SPT 4.1.6–4.1.7 | Client, Server, Fika | `./build.ps1 -SptMajor 4` |
| SPT 5.0.x | SPT5/Client, SPT5/Server, SPT5/Fika | `./build.ps1 -SptMajor 5` |

The 4.1.x client requires the .NET Framework 4.7.2 targeting pack.

The script compiles all three assemblies. The game, its libraries and the art bundles are excluded from the source tree. Use the bundles from the matching release. Models and textures originate from Delta Force. All third-party assets remain the property of their respective owners.
