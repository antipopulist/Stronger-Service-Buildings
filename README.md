# Stronger Service Buildings

![Academy icon](icon.png)

A BepInEx 5 mod for **Against the Storm** that expands service-building bonuses. Built against game version **1.11.5R**.

All listed service-building passive effects require full staffing. Existing bonuses are retained, including Bath House's Good Health. Only Bath House's Regular Baths (slower leaving) is replaced. New bonuses apply once per building type: normal and upgraded (Holy/Hallowed) copies share the same bonus.

## Bonuses

| Building | New effect | Bonus |
| --- | --- | --- |
| Academy | Lessons of the Wilds | +3 percentage points of global double-production chance per completed dangerous glade event and +5 per forbidden event, retroactively. Glade events are worked 40% faster. |
| Bath House | Restorative Waters | +75% time between breaks and double Resolve from fulfilled clothing needs. Keeps Good Health; replaces Regular Baths (slower leaving). |
| Clan Hall | — | Existing bonuses retained; no new bonus. |
| Feast Hall | Bountiful Tables | +50% complex food yield. Villagers with 2 / 3+ complex food needs fulfilled receive +50% / +100% time between breaks and +3 / +6 Resolve. |
| Forum | Stoke the Flame | +100% Woodcutter's Camp yield and +50% fuel production. |
| Guild House | — | Existing bonuses retained; no new bonus. |
| Market | Fruits of the Land | +100% yield from farms, Greenhouses and Clay Pits. |
| Monastery | Purifying Rites | +1 Global Resolve per 20 blightrot cysts burned in the settlement, retroactively. |
| Tavern | A Welcoming Hearth | Newcomers travel 50% faster and bring twice as many goods. Villager hostility becomes a reduction equal to half its usual value. |
| Tea Doctor | Nourishing Remedies | Villagers with 2 / 3+ complex food needs fulfilled gain +15 / +30 percentage points of double-production chance. |
| Temple | — | Existing bonuses retained; no new bonus. |

The game version used for development contains Holy Market, Holy Guild House and Holy Temple. Their existing upgraded effects are retained.

### Calculation details

- Bonuses switch off when no eligible copy is finished, awake and fully staffed.
- The 3+ food tier replaces the 2-food tier; they do not stack.
- Bath House and Feast Hall interval bonuses add together: +75% and +100% produce 275% of the otherwise calculated interval.
- Production yield bonuses add to the game's production factor. Normal integer rounding applies.
- Forum increases both wood and successful bonus-resource drops from woodcutting. It does not increase bonus-drop probability. Its separate fuel bonus is not added again to Woodcutter's Camps.
- Working 40% faster means dividing event work time by 1.4. Newcomers traveling 50% faster means multiplying their travel rate by 1.5.
- The Tavern goods bonus is calculated when newcomer groups are generated.
- Press **F9** in a settlement to show or hide the staffing/bonus status panel.

## Install

Requires Against the Storm and a working **BepInEx 5** installation. ATS API is optional; the overhaul does not reference it.

1. Close the game.
2. Extract the release ZIP into the game directory, or into the active r2modman profile directory. The resulting path should be `BepInEx/plugins/ServiceOverhaul/Reman.ServiceOverhaul.dll`.
3. Launch through your normal modded Steam/r2modman setup.

This is a manually installed DLL and will not appear as a managed entry in r2modman's Installed list. Remove its folder while the game is closed to uninstall. Keep a pre-mod save backup when testing an existing settlement; uninstalling is not a guaranteed rollback of changes already saved.

## Build

On Windows, install a .NET SDK and the **.NET Framework 4.7.2 targeting pack**. The acceptance-check project uses **.NET 10**. Supply paths to your own installed game and BepInEx files; game assemblies and third-party binaries are not included in this repository.

```powershell
.\scripts\build.ps1 -GamePath 'D:\SteamLibrary\steamapps\common\Against the Storm'
```

If BepInEx is installed only in a mod-manager profile, supply its BepInEx directory:

```powershell
.\scripts\build.ps1 -GamePath 'D:\SteamLibrary\steamapps\common\Against the Storm' -BepInExPath 'C:\path\to\profile\BepInEx'
```

Build and prepare a ZIP for a GitHub Release:

```powershell
.\scripts\build.ps1 -GamePath 'D:\SteamLibrary\steamapps\common\Against the Storm' -Package
```

The script writes the package to `dist/StrongerServiceBuildings-1.0.0.zip`. This is a manual-install package, not a Thunderstore submission package.

Run the acceptance checks:

```powershell
dotnet run --project tests/ServiceOverhaul.Tests -c Release
```

## Validation status

The plugin compiles, loads in game version 1.11.5R, and configures all 14 service models. Automated checks cover staffing boundaries, model-name aliases, food classification and selected bonus calculations. They do not run Unity or prove every Harmony patch's gameplay behavior.

Full settlement, save/reload and compatibility testing remains in progress. See [TESTING.md](TESTING.md) before marking a public release stable. A menu-camera NullReferenceException was observed during development; its cause has not been established.

## Publishing this repository

This folder is a local Git repository on the `main` branch with no remote or commits yet. Add it as an existing repository in your Git client, review the files, create the first commit, and publish it to your GitHub account. Attach the ZIP from `dist` to a GitHub Release if you want a ready-to-install download.

No source license has been selected yet. Add your preferred license before inviting others to reuse or redistribute the code. The game and its assets belong to their respective owners; this is an unofficial community mod.


