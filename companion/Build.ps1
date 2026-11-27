$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
$versionFile=Join-Path ([IO.Path]::GetTempPath()) ("WoWSnapVersion-"+[guid]::NewGuid()+".cs")
try {
    $version=[regex]::Match((Get-Content ../addon/WoWSnap/WoWSnap.toc -Raw),'(?m)^## Version:\s*(\d+\.\d+\.\d+)').Groups[1].Value
    [IO.File]::WriteAllText($versionFile,('[assembly:System.Reflection.AssemblyVersion("'+$version+'.0")]'))
    $resources=@(Get-ChildItem ../addon/WoWSnap -File | ForEach-Object {"/resource:$($_.FullName),install.$($_.Name)"})
    $resources+=@('/resource:Install.ps1,install.Install.ps1','/resource:Update-Addon.ps1,install.Update-Addon.ps1')
    & "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:winexe /out:WoWSnap.exe /r:System.Net.Http.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll WoWSnap.cs Dashboard.cs SetupWindow.cs InboxPanel.cs $versionFile @resources
    if($LASTEXITCODE){throw 'Kompilierung fehlgeschlagen'}
} finally {[IO.File]::Delete($versionFile);Pop-Location}
