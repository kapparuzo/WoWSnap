param(
    [Parameter(Mandatory)][string]$ImagePath,
    [string]$AddonPath = "C:\Program Files (x86)\World of Warcraft\_forever_\Interface\AddOns\WoWSnap"
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$source = [Drawing.Image]::FromFile((Resolve-Path -LiteralPath $ImagePath).Path)
try {
    if ($source.Width -lt 1280 -or $source.Height -lt 720) { throw "Quelle kleiner als 1280 x 720." }
    $bitmap = [Drawing.Bitmap]::new(2048,1024,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
    try {
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        try {
            $graphics.Clear([Drawing.Color]::Black)
            $scale = [Math]::Min(1280.0/$source.Width,720.0/$source.Height)
            $width = [int]($source.Width*$scale)
            $height = [int]($source.Height*$scale)
            $graphics.DrawImage($source,[int]((1280-$width)/2),[int]((720-$height)/2),$width,$height)
        } finally { $graphics.Dispose() }
        $rect = [Drawing.Rectangle]::new(0,0,2048,1024)
        $bits = $bitmap.LockBits($rect,[Drawing.Imaging.ImageLockMode]::ReadOnly,$bitmap.PixelFormat)
        try {
            $bytes = [byte[]]::new(18+2048*1024*3)
            $bytes[2]=2
            $bytes[13]=8
            $bytes[15]=4
            $bytes[16]=24
            $bytes[17]=32
            [Runtime.InteropServices.Marshal]::Copy($bits.Scan0,$bytes,18,$bytes.Length-18)
        } finally { $bitmap.UnlockBits($bits) }
    } finally { $bitmap.Dispose() }
} finally { $source.Dispose() }
$id = [guid]::NewGuid().ToString("N")
$dir = Join-Path $AddonPath "Incoming"
[IO.Directory]::CreateDirectory($dir) | Out-Null
$tmp = Join-Path $dir "$id.tmp"
[IO.File]::WriteAllBytes($tmp,$bytes)
[IO.File]::Move($tmp,(Join-Path $dir "$id.tga"))
"/wowsnap testbild $id"
