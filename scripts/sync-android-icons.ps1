# Copy SaigonBite PWA icons into Android mipmap launcher assets.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$icon512 = Join-Path $repo 'SaigonBite.Web\wwwroot\icons\icon-512.png'
$gen = Join-Path $PSScriptRoot 'generate-pwa-icons.ps1'

if (-not (Test-Path $icon512)) {
    if (Test-Path $gen) { & $gen }
}
if (-not (Test-Path $icon512)) { throw "Missing $icon512 — run scripts\generate-pwa-icons.ps1" }

Add-Type -AssemblyName System.Drawing

function Save-ResizedIcon([string]$src, [int]$size, [string]$dest) {
    $bmp = [System.Drawing.Image]::FromFile((Resolve-Path $src))
  try {
    $out = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($out)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.DrawImage($bmp, 0, 0, $size, $size)
    $g.Dispose()
    $dir = Split-Path $dest -Parent
    if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    $out.Save($dest, [System.Drawing.Imaging.ImageFormat]::Png)
    $out.Dispose()
  } finally {
    $bmp.Dispose()
  }
}

$density = @{
    'mipmap-mdpi'    = 48
    'mipmap-hdpi'    = 72
    'mipmap-xhdpi'   = 96
    'mipmap-xxhdpi'  = 144
    'mipmap-xxxhdpi' = 192
}

$resRoot = Join-Path $repo 'SaigonBite.Android\android\app\src\main\res'
foreach ($folder in $density.Keys) {
    $px = $density[$folder]
    $base = Join-Path $resRoot $folder
    Save-ResizedIcon $icon512 $px (Join-Path $base 'ic_launcher.png')
    Save-ResizedIcon $icon512 $px (Join-Path $base 'ic_launcher_round.png')
    Save-ResizedIcon $icon512 $px (Join-Path $base 'ic_launcher_foreground.png')
}

$bg = Join-Path $resRoot 'values\ic_launcher_background.xml'
@'
<?xml version="1.0" encoding="utf-8"?>
<resources>
    <color name="ic_launcher_background">#D43B10</color>
</resources>
'@ | Set-Content -Encoding UTF8 $bg

Write-Host "Android launcher icons updated from icon-512.png"