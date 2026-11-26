$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    & "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:winexe /out:WoWSnap.exe /r:System.Net.Http.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll WoWSnap.cs Dashboard.cs
    if($LASTEXITCODE){throw 'Kompilierung fehlgeschlagen'}
} finally {Pop-Location}
