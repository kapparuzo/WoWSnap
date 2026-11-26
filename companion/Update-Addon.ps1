param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9-]+/[A-Za-z0-9_.-]+$')][string]$Repository,[version]$AppVersion)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
try {
    [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
    $pathFile=Join-Path $PSScriptRoot 'addon-path.txt'
    $dest=if(Test-Path $pathFile){(Get-Content $pathFile -Raw).Trim()}else{"${env:ProgramFiles(x86)}\World of Warcraft\_forever_\Interface\AddOns\WoWSnap"}
    $toc=Join-Path $dest 'WoWSnap.toc'
    if(!(Test-Path -LiteralPath $toc)){throw 'Addon-Pfad fehlt. Bitte Install.ps1 erneut ausführen.'}
    $release=Invoke-RestMethod "https://api.github.com/repos/$Repository/releases/latest" -Headers @{'User-Agent'='WoWSnap-Update'}
    if($release.tag_name -notmatch '^v(\d+\.\d+\.\d+)$'){throw 'Release-Tag muss vX.Y.Z entsprechen.'}
    $version=[version]$Matches[1]
    $installed=[regex]::Match([IO.File]::ReadAllText($toc),'(?m)^## Version:\s*([\d.]+)').Groups[1].Value
    $updateAddon=(!$installed -or [version]$installed -lt $version)
    $updateApp=(!$AppVersion -or $AppVersion -lt $version)
    if(!$updateAddon -and !$updateApp){"App und Addon sind aktuell.";exit 0}
    $asset=@($release.assets | Where-Object name -ceq 'WoWSnap-Windows.zip')
    if($asset.Count -ne 1){throw 'Das Release enthält kein eindeutiges WoWSnap-Windows.zip.'}
    $temp=Join-Path ([IO.Path]::GetTempPath()) ('WoWSnapUpdate-'+[guid]::NewGuid())
    [IO.Directory]::CreateDirectory($temp) | Out-Null
    $archive=Join-Path $temp 'release.zip'
    Invoke-WebRequest $asset[0].browser_download_url -UseBasicParsing -OutFile $archive
    if($asset[0].digest -and ('sha256:'+(Get-FileHash $archive).Hash.ToLowerInvariant()) -cne $asset[0].digest){throw 'Prüfsumme des Downloads stimmt nicht.'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip=[IO.Compression.ZipFile]::OpenRead($archive)
    $files=@('Bindings.xml','Bridge.lua','Core.lua','Import.html','WoWSnap.toc')
    try {
        foreach($name in ($files + @("WoWSnap.exe","Update-Addon.ps1"))){
            $assetName=if($files -contains $name){"WoWSnap/$name"}else{$name}
            $entry=@($zip.Entries | Where-Object {$_.FullName.Replace('\','/') -ceq $assetName})
            if($entry.Count -ne 1){throw "Release unvollständig: $name"}
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry[0],(Join-Path $temp $name))
        }
    } finally {$zip.Dispose()}
    if([IO.File]::ReadAllText((Join-Path $temp 'WoWSnap.toc')) -notmatch "(?m)^## Version:\s*$([regex]::Escape($version.ToString()))\s*$"){throw 'Version im Paket stimmt nicht mit dem Release überein.'}
    $backup=Join-Path $temp 'backup'
    [IO.Directory]::CreateDirectory($backup) | Out-Null
    $binary=Join-Path $temp 'WoWSnap.exe'
    if([Reflection.AssemblyName]::GetAssemblyName($binary).Version.ToString(3) -ne $version.ToString()){throw 'App-Version stimmt nicht mit dem Release überein.'}
    $targets=@{}
    if($updateAddon){foreach($name in $files){$targets[$name]=Join-Path $dest $name}}
    if($updateApp){
        $exe=Join-Path $PSScriptRoot "WoWSnap-$version.exe"
        $targets['WoWSnap.exe']=$exe
        $targets['Update-Addon.ps1']=Join-Path $PSScriptRoot 'Update-Addon.ps1'
    }
    $changed=@()
    try {
        foreach($name in $targets.Keys){
            $target=$targets[$name]
            if(Test-Path -LiteralPath $target){Copy-Item -LiteralPath $target -Destination (Join-Path $backup $name)}
            $changed+=$name
            Copy-Item -LiteralPath (Join-Path $temp $name) -Destination $target -Force
        }
        if($updateApp){
            $shortcut=(New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'WoWSnap.lnk'))
            $shortcut.TargetPath=$exe
            $shortcut.Save()
        }
    } catch {
        foreach($name in $changed){
            $old=Join-Path $backup $name
            if(Test-Path $old){Copy-Item $old $targets[$name] -Force}
            elseif(Test-Path $targets[$name]){Remove-Item -LiteralPath $targets[$name]}
        }
        throw
    }
    if($updateApp -and $AppVersion){"RESTART $version";exit 0}
    if($updateApp){"WoWSnap $version installiert. App beenden und über die Desktop-Verknüpfung starten.";exit 0}
    "Addon $version installiert. In WoW einmal /reload eingeben."
} catch {Write-Output ("Update fehlgeschlagen: "+$_.Exception.Message);exit 1}
finally {if($temp -and (Test-Path -LiteralPath $temp)){foreach($f in [IO.Directory]::GetFiles($temp)){[IO.File]::Delete($f)};if($backup -and [IO.Directory]::Exists($backup)){foreach($f in [IO.Directory]::GetFiles($backup)){[IO.File]::Delete($f)};[IO.Directory]::Delete($backup)};[IO.Directory]::Delete($temp)}}
