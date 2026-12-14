# Ultimate Changes 2.1

Live editor for Super Fantasy Kingdom 0.8.075 on Windows x64.

**[Download the Windows ZIP with BepInEx](https://github.com/Sparco6/SFK-UltimateChanges/releases/download/v2.1.0/UltimateChanges-2.1-Windows-x64.zip)**

![Overview](Screenshots/01-Overview.jpg)

## Install

1. Close the game and back up your saves.
2. In Steam, right-click Super Fantasy Kingdom and choose **Manage → Browse local files**.
3. Extract the Windows ZIP beside Super Fantasy Kingdom.exe. The BepInEx folder and winhttp.dll belong next to the executable.
4. Launch the game and press **Insert**. Load a kingdom for run-specific fields.

Already using BepInEx 5 x64? Copy only the UltimateChanges plugin folder into BepInEx/plugins and merge the supplied Preloader.Entrypoint settings into your BepInEx.cfg.

## Play

Search a category, enter a value and click **Apply**. **Lock** keeps supported values in place. Press **Insert** to close. The simulation continues while the menu is open.

- Edit kingdom level, Glory and map stars.
- Adjust resources, time, unit stats, storage and quest progress.
- Toggle faster workers, faster production, evening work, roads without Glory requirements and Skip Intro.
- Freeze the clock while units keep moving.

[Kingdom](Screenshots/02-Kingdom.jpg) · [Profile](Screenshots/03-Profile.jpg)

English is the default. For Czech, set `Language = cs` under `[Interface]` in `BepInEx/config/local.sfk.ultimatechanges.cfg` and restart. Reset map stars by setting the matching Kingdom entry under MapStars to -1 with the game closed.

The first field edit backs up disk saves to UltimateChanges-Backups. Undo restores values but cannot rewind gameplay. To remove the mod, close the game and move UltimateChanges.dll outside BepInEx/plugins. Saved changes persist.

[Field coverage](ct-coverage.csv) lists static matches against the older Cheat Engine table. Availability varies by object. Individual edits have not all been tested.

## Build

With BepInEx 5.4.23.6 installed, run PowerShell from the repository root using your game path.

```powershell
.\src\build.ps1 -GamePath 'C:\Games\Super Fantasy Kingdom'
```

Copy src/UltimateChanges.dll to BepInEx/plugins/UltimateChanges and use the release package’s Preloader.Entrypoint settings.

## Credits

Unofficial community project inspired by BabyGroot’s Super Fantasy Kingdom.CT. Evening work adapted from [ButternCream’s No Breaks](https://github.com/ButternCream/SFK-Mods) under the [MIT license](SFK-Mods-LICENSE.txt). The ZIP includes [BepInEx](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6), dependency notices and UnityDoorstop source.
