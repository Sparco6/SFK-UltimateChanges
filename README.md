# Ultimate Changes 4.0 | Community playtest | Windows x64

[Download the Windows ZIP with BepInEx 5.4.23.6](https://github.com/Sparco6/SFK-UltimateChanges/releases/download/v4.0.1/UltimateChanges-4.0-Build2-Windows-x64.zip)

Back up your saves and start with a spare profile. Built against Super Fantasy Kingdom 0.8.075. Offline checks passed. Live combat, payouts and save transitions still need playtesting.

## Getting started

1. Close the game. In Steam, open Manage → Browse local files.
2. Extract the ZIP contents next to Super Fantasy Kingdom.exe. If BepInEx 5 x64 is already installed, copy only BepInEx/plugins/UltimateChanges and merge the supplied Preloader.Entrypoint settings into BepInEx/config/BepInEx.cfg.
3. Launch through Steam. Press Insert for rules, language and the live editor. Try Evolution Mode, then Training Grounds → Specializations during daylight. Your first promotion locks the path.
4. To uninstall, close the game and move UltimateChanges.dll outside BepInEx/plugins. Saved changes can persist. Keep your backups and the UC4 run files in BepInEx/config.

## Build 2 changes since v4.0.0

- All 56 ranked units now get three blue stars after gold, with a unique ability at the third blue star.
- The Human kingdom gains ten connected building plots unlocked between 1,100 and 1,900 fame.
- The five-tier Workers' Lodge adds three workers per tier.
- Four new annexes add daily food and happiness, item crafting, reward rerolls and gear enchantments.
- Run rewards can now include a random item or relic.
- Royal University, the Advanced Blacksmith and the Academy gain new production, healing and combat effects.
- Castle storage upgrades to 64 and 128 now use the native upgrade panel.
- Recruitment now uses the captured monster's appearance and training previews explain specialization effects.
- The live editor adds crown controls and a confirmation step for unlocking all quest units.
- The resource bar, building placement and keyboard handling have been adjusted.

## What to try

- Combine daily rewards, Boss Rush and other campaign modes. Recruit monsters and try 16 specializations across three attack groups.
- Build eight small facilities, ten annexes and eight large buildings. Large buildings use the four native tabs and material costs.
- Try decrees, expeditions, the treasury, university research, spells and the daily arena. Arena duels are simulated. Spirits and turrets are temporary combat effects.
- Check the income icon beside each building name. Each standalone facility contributes one unit at morning collection. Annexes keep the host's income.

| Income | Buildings |
| --- | --- |
| Coins | Advanced Blacksmith, Warehouse, Monster Laboratory, Royal Bank, Royal University |
| Faith | Alchemist, Academy, Necromancer Tower, Wizard Tower, Grand Cathedral, Ancient Portal |
| Happiness | Monster Barracks, Training Grounds, Grand Marketplace, Gladiator Arena, Workers' Lodge |

## Feedback

[Report an issue](https://github.com/Sparco6/SFK-UltimateChanges/issues) with your game version, kingdom, day, enabled modes, what you expected and steps to reproduce. Mention whether the issue appeared after loading a save.

## Build

With BepInEx 5.4.23.6 installed, run PowerShell from the repository root using your game path.

```powershell
.\src\build.ps1 -GamePath 'C:\Games\Super Fantasy Kingdom'
```

Copy src/UltimateChanges.dll to BepInEx/plugins/UltimateChanges and use the release package’s Preloader.Entrypoint settings.

## Credits

Unofficial community project inspired by BabyGroot’s Super Fantasy Kingdom.CT. Evening work adapted from [ButternCream’s No Breaks](https://github.com/ButternCream/SFK-Mods) under the [MIT license](SFK-Mods-LICENSE.txt). The ZIP includes [BepInEx](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6), dependency notices and UnityDoorstop source.

