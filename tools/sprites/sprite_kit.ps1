<#
Look at and check sprites while drawing them. Needs only Aseprite; never writes to the project.

  .\tools\sprites\sprite_kit.ps1 check                          every one-character walking sheet ($Name.png)
  .\tools\sprites\sprite_kit.ps1 check Poo
  .\tools\sprites\sprite_kit.ps1 preview Kolthor -With Cracen,Fidel   compare.png and walk.gif
  .\tools\sprites\sprite_kit.ps1 dump Kolthor                   the pixels as letters
  .\tools\sprites\sprite_kit.ps1 tile assets\tilesets\areas\sewer_terrain.png -X 0 -Y 1

A sprite is a name from assets/graphics/Characters (Poo finds $Poo.png), or a path to a .png or
.aseprite. Add #N for a character on an eight-character sheet: 'People1#2'.
Exit code 1 if a check fails or something goes wrong.
#>
param(
    [Parameter(Mandatory = $true, Position = 0)][ValidateSet('check', 'preview', 'dump', 'tile')][string]$Job,
    [Parameter(Position = 1)][string[]]$Sprite,
    [string[]]$With = @(),
    [string]$Out = (Join-Path $env:TEMP 'jrpgtour_sprites'),
    [int]$Scale = 5,
    [int]$X = 0,
    [int]$Y = 0
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$cast = Join-Path $root 'assets\graphics\Characters'

$aseprite = @($env:ASEPRITE, 'C:\Steam\steamapps\common\Aseprite\Aseprite.exe', 'D:\Steam\steamapps\common\Aseprite\Aseprite.exe',
    'C:\Program Files (x86)\Steam\steamapps\common\Aseprite\Aseprite.exe', 'C:\Program Files\Aseprite\Aseprite.exe') |
    Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
if (-not $aseprite) { throw 'Aseprite not found: set the ASEPRITE environment variable to Aseprite.exe' }

function Find-Sprite([string]$name) {
    $index = 0
    if ($name -match '^(.*)#([0-7])$') { $name = $Matches[1]; $index = $Matches[2] }
    foreach ($path in $name, (Join-Path $cast "`$$name.png"), (Join-Path $cast "$name.png")) {
        if (Test-Path -LiteralPath $path -PathType Leaf) { return "$((Resolve-Path -LiteralPath $path).Path)|$index" }
    }
    throw "No sprite called '$name'"
}

$Out = ($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)).TrimEnd('\')
if ("$Out\".StartsWith("$root\", [StringComparison]::OrdinalIgnoreCase)) { throw 'Choose an -Out folder outside the project: Godot would import the previews' }
New-Item -ItemType Directory -Force $Out | Out-Null
$list = $null
$params = @("job=$Job", "out=$Out", "scale=$Scale")

if ($Job -eq 'tile') {
    if (-not $Sprite) { throw 'Which tile sheet?' }
    $params += "src=$((Resolve-Path -LiteralPath $Sprite[0]).Path)", "x=$X", "y=$Y"
} else {
    # powershell -File passes a,b as one string, so split it here.
    $names = @(@($Sprite) + @($With) | Where-Object { $_ } | ForEach-Object { $_ -split ',' })
    if ($names) { $lines = @($names | ForEach-Object { Find-Sprite $_ }) }
    elseif ($Job -eq 'check') {
        $lines = @(Get-ChildItem -LiteralPath $cast -Filter '$*.png' | Where-Object { $_.Name -notlike '$!*' -and $_.Name -notlike '*_Attack.png' } |
            ForEach-Object { "$($_.FullName)|0" })
    } else { throw 'Which sprite?' }
    $list = [IO.Path]::GetTempFileName()
    [IO.File]::WriteAllLines($list, [string[]]$lines)
    $params += "list=$list"
}

# Aseprite is a windowed program: its output only comes through when redirected to a file.
$line = '-b'
foreach ($p in $params) { $line += " --script-param `"$p`"" }
$line += " --script `"$(Join-Path $PSScriptRoot 'sprite_kit.lua')`""
$log = [IO.Path]::GetTempFileName(); $errors = [IO.Path]::GetTempFileName()
try {
    Start-Process -FilePath $aseprite -ArgumentList $line -Wait -NoNewWindow -RedirectStandardOutput $log -RedirectStandardError $errors
    $text = @(Get-Content -LiteralPath $log, $errors)
} finally { Remove-Item -LiteralPath (@($log, $errors, $list) -ne $null) }
$text | Where-Object { $_ -ne 'KIT DONE' }
if ($Job -in 'preview', 'tile' -and $text -contains 'KIT DONE') { "Saved in $Out" }
if ($text -notcontains 'KIT DONE' -or $text -match '^FAIL') { exit 1 }
