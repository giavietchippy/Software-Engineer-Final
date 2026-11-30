# Creates dist\SaigonBite-AndroidStudio.zip for Android Studio (no node_modules / build junk).
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$src = Join-Path $repo 'SaigonBite.Android'
$dist = Join-Path $repo 'dist'
$zip = Join-Path $dist 'SaigonBite-AndroidStudio.zip'
$stage = Join-Path $env:TEMP "SaigonBite-AndroidStudio-$(Get-Random)"

if (-not (Test-Path $src)) {
    Write-Error "Missing $src"
}

$excludeDir = @(
    'node_modules', '.gradle', 'build', 'capacitor-cordova-android-plugins\build'
)

function Copy-Tree {
    param($From, $To, $Relative = '')
    Get-ChildItem -LiteralPath $From -Force | ForEach-Object {
        $rel = if ($Relative) { "$Relative\$($_.Name)" } else { $_.Name }
        $skip = $false
        foreach ($ex in $excludeDir) {
            if ($rel -like $ex -or $rel -like "*\$ex" -or $rel -like "$ex\*" -or $rel -like "*\$ex\*") {
                $skip = $true
                break
            }
        }
        if ($_.Name -eq 'local.properties') { return }
        if ($skip) { return }
        $dest = Join-Path $To $_.Name
        if ($_.PSIsContainer) {
            New-Item -ItemType Directory -Force -Path $dest | Out-Null
            Copy-Tree -From $_.FullName -To $dest -Relative $rel
        } else {
            Copy-Item -LiteralPath $_.FullName -Destination $dest -Force
        }
    }
}

Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path (Join-Path $stage 'SaigonBite.Android') | Out-Null
Copy-Tree -From $src -To (Join-Path $stage 'SaigonBite.Android')

$readme = @"
SaigonBite Android Studio package
=================================

1. Install Android Studio → first setup → choose STANDARD.
2. Read SaigonBite.Android\ANDROID-STUDIO-SDK.txt (SDK wizard answers).
3. npm install  (in SaigonBite.Android — needs Node.js from nodejs.org)
4. Set server.url in capacitor.config.json to your trycloudflare HTTPS URL.
5. npx cap sync android
6. Android Studio: Open folder  SaigonBite.Android\android
7. Build → Build APK(s) → app-debug.apk on phone

"@
$readme | Set-Content -Encoding UTF8 (Join-Path $stage 'READ-ME-FIRST.txt')

New-Item -ItemType Directory -Force -Path $dist | Out-Null
Remove-Item -LiteralPath $zip -Force -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal

Remove-Item -LiteralPath $stage -Recurse -Force
Write-Host "Created: $zip"
Write-Host ("Size: {0:N2} MB" -f ((Get-Item $zip).Length / 1MB))