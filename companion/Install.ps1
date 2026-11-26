param([string]$AddonRoot="C:\Program Files (x86)\World of Warcraft\_forever_\Interface\AddOns")
$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot 'peer.json'
if (!(Test-Path -LiteralPath $source)) {throw 'Persönliche peer.json neben Install.ps1 legen.'}
$config=Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
if ([int]$config.peer -lt 1 -or [int]$config.peer -gt 254 -or $config.token -notmatch '^[0-9a-f]{64}$'){throw 'Ungültige peer.json'}
if (!(Test-Path -LiteralPath $AddonRoot)){throw 'Forever AddOns-Ordner fehlt. -AddonRoot angeben.'}
$app=Join-Path $env:LOCALAPPDATA 'WoWSnap'
New-Item -ItemType Directory $app -Force | Out-Null
Copy-Item "$PSScriptRoot\WoWSnap.exe","$PSScriptRoot\Update-Addon.ps1",$source -Destination $app -Force
Copy-Item "$PSScriptRoot\WoWSnap" -Destination $AddonRoot -Recurse -Force
[IO.File]::WriteAllText((Join-Path $AddonRoot 'WoWSnap\Peer.lua'),"WoWSnapRelayPeer = $([int]$config.peer)")
[IO.File]::WriteAllText((Join-Path $app 'addon-path.txt'),(Join-Path (Resolve-Path $AddonRoot).Path 'WoWSnap'))
if(Test-Path "$PSScriptRoot\repository.txt"){Copy-Item "$PSScriptRoot\repository.txt" $app -Force}
$exe=Join-Path $app 'WoWSnap.exe'
$link=(New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'WoWSnap.lnk'))
$link.TargetPath=$exe
$link.Save()
Write-Host "Installiert. WoWSnap über die Desktop-Verknüpfung starten und WoW einmal neu laden."
