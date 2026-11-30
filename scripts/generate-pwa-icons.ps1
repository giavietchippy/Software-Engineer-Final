Add-Type -AssemblyName System.Drawing

function Save-Icon([int]$size, [string]$path) {
  $bmp = New-Object System.Drawing.Bitmap $size, $size
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
  $g.Clear([System.Drawing.Color]::FromArgb(255, 212, 59, 16))
  $fontSize = [Math]::Max(18, [int]($size * 0.28))
  $font = New-Object System.Drawing.Font ([System.Drawing.FontFamily]::GenericSansSerif, ([single]$fontSize), [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
  $white = [System.Drawing.Brushes]::White
  $sf = New-Object System.Drawing.StringFormat
  $sf.Alignment = [System.Drawing.StringAlignment]::Center
  $sf.LineAlignment = [System.Drawing.StringAlignment]::Center
  $rect = New-Object System.Drawing.RectangleF 0, 0, $size, $size
  $g.DrawString('SB', $font, $white, $rect, $sf)
  $font.Dispose()
  $g.Dispose()
  $dir = Split-Path $path -Parent
  if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
  $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
  $bmp.Dispose()
}

$root = Join-Path $PSScriptRoot '..\SaigonBite.Web\wwwroot\icons'
if (-not (Test-Path $root)) { New-Item -ItemType Directory -Path $root -Force | Out-Null }
$root = (Resolve-Path $root).Path

Save-Icon 192 (Join-Path $root 'icon-192.png')
Save-Icon 512 (Join-Path $root 'icon-512.png')
Save-Icon 180 (Join-Path $root 'apple-touch-icon.png')
Write-Host "Icons written to $root"