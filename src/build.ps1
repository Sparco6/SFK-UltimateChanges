param([Parameter(Mandatory)][string]$GamePath)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GamePath 'Super Fantasy Kingdom_Data\Managed'
$core = Join-Path $GamePath 'BepInEx\core'
$references = @('Assembly-CSharp.dll','FMODUnity.dll','Newtonsoft.Json.dll','System.IO.Compression.dll','UnityEngine.dll','UnityEngine.CoreModule.dll','UnityEngine.UI.dll','UnityEngine.Physics2DModule.dll','UnityEngine.IMGUIModule.dll','Unity.TextMeshPro.dll','Unity.Localization.dll','UnityEngine.ScreenCaptureModule.dll','UnityEngine.UIModule.dll','UnityEngine.TextRenderingModule.dll','UnityEngine.InputLegacyModule.dll','Unity.InputSystem.dll','netstandard.dll') | ForEach-Object { '/reference:' + (Join-Path $managed $_) }
$references += '/reference:' + (Join-Path $core 'BepInEx.dll')
$references += '/reference:' + (Join-Path $core '0Harmony.dll')
$sources = @('UltimateChanges.cs','Cheats.cs','LiveEditor.cs','MenuV2.cs','MenuInputShield.cs','CampaignProfile.cs','CampaignRules.cs','CampaignRuntime.cs','CampaignMenu.cs','Expedition.cs','Recruitment.cs','Modes.cs','Elements.cs','Districts.cs','Logistics.cs','KingdomArt.cs','City.cs','Grand.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /target:library ('/out:' + (Join-Path $PSScriptRoot 'UltimateChanges.dll')) $references $sources
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'UltimateChanges.dll') | Select-Object Hash






