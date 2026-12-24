# Hawks's Delta Ammunition

Seven Delta Force ammunition types for SPT 4.1.6–4.1.7 and 5.0.0, with loose rounds, 50-round boxes, Peacekeeper offers and workbench recipes.

| Cartridge | Peacekeeper | Effect |
| --- | --- | --- |
| .300 Blackout V SUB | II | Head hits temporarily impair hearing. |
| .300 Blackout BCP SUB | III | Head and chest hits temporarily impair hearing. |
| .300 Blackout TTV | IV | Four hits in three seconds cause light bleeding. Eight in six seconds cause heavy bleeding. |
| 5.56x45mm M855A1 APC+ | IV | Increased armor damage. |
| 5.8x42mm DVC12 +P | IV | Briefly slows targets and disrupts aim. Requires standard DVC12, supplied by WTT Content Backport on 4.1.x. |
| 9x19mm CT | III | Direct limb hits deal 1.75× damage. Transferred damage gets no bonus. |
| 9x19mm 7N30 | IV | 50 penetration, 40 damage and +15 recoil. |

[Round and box previews, prices and stats](Ammunition.md)

## Installation

Choose the **0.1.9** archive matching your SPT version from [Releases](https://github.com/Hawksw0rth233/Hawks-Delta-Ammunition/releases/latest). Extract into the SPT root alongside BepInEx and SPT_Runtime. Keep the Fika .bytes file beside the client DLL. It contains the optional Fika adapter and loads only when Fika is present. Install the same client files on each participating machine.

## F12 settings

- **TTV → Explosive TTV** is off by default. Turn it on to replace both bleeding thresholds with one small blast on the fourth hit within three seconds. The maximum damage is twice the cartridge damage and falls to zero at two metres. Fika uses the host’s mode.
- **AI → Use Delta ammunition** is off by default. Restart the SPT server after changing it. Only the server machine’s preference affects bot generation.

## Server settings

In `bot-ammo.json`, leave `enabled` at `null` to follow the local F12 setting. Set it to `true` or `false` for a server override. A missing client configuration defaults to off.

Role weights are fractions of the donor round’s weight. For example, 0.15 adds weight 15 alongside a donor weighted 100. If that round is missing, the highest existing non-Delta weight in the same caliber is used. Zero excludes a role. APBS applies the minimum tier as well. Only the working tables are extended and existing entries retain their weights.

DVC12 +P requires the standard DVC12 template. If the 5.8×42 pool is missing, eligible roles get standard DVC12 alongside +P. Weapon selection remains with the bot generator.

## Building from source

Use the .NET 10 SDK. Set SPTRoot to the matching game directory. FikaCore defaults to BepInEx/plugins/Fika/Fika.Core.dll under that directory. Set FikaCore to a separate matching reference if needed.

| Target | Source | Build command |
| --- | --- | --- |
| SPT 4.1.6–4.1.7 | Client, Server, Fika | `./build.ps1 -SptMajor 4` |
| SPT 5.0.0 | SPT5/Client, SPT5/Server, SPT5/Fika | `./build.ps1 -SptMajor 5` |

The 4.1.x client requires the .NET Framework 4.7.2 targeting pack.

The script compiles all three assemblies. The game, its libraries and the art bundles are excluded from the source tree. Use the bundles from the matching release. Models and textures originate from Delta Force. All third-party assets remain the property of their respective owners.
