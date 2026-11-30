# Installs Android SDK cmdline tools + API 34 (no Android Studio IDE required).
$ErrorActionPreference = 'Stop'

$sdk = Join-Path $env:LOCALAPPDATA 'Android\Sdk'
$latest = Join-Path $sdk 'cmdline-tools\latest'
$sdkmanager = Join-Path $latest 'bin\sdkmanager.bat'

function Find-SdkManager {
    if (Test-Path $sdkmanager) { return $sdkmanager }
    $found = Get-ChildItem -Path $sdk -Recurse -Filter 'sdkmanager.bat' -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($found) { return $found.FullName }
    return $null
}

if (-not (Find-SdkManager)) {
    Write-Host "Downloading Android SDK command-line tools..."
    New-Item -ItemType Directory -Force -Path (Join-Path $sdk 'cmdline-tools') | Out-Null
    $zip = Join-Path $env:TEMP 'android-cmdline-tools.zip'
    $url = 'https://dl.google.com/android/repository/commandlinetools-win-11076708_latest.zip'
    Invoke-WebRequest -Uri $url -OutFile $zip -UseBasicParsing
    $stage = Join-Path $env:TEMP 'android-cmdline-tools'
    Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
    Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force
    New-Item -ItemType Directory -Force -Path $latest | Out-Null
    Copy-Item -Path (Join-Path $stage 'cmdline-tools\*') -Destination $latest -Recurse -Force
    Remove-Item $zip, $stage -Recurse -Force -ErrorAction SilentlyContinue
    if (-not (Test-Path $sdkmanager)) { throw "sdkmanager install failed" }
    Write-Host "Command-line tools installed."
}

$sm = Find-SdkManager
Write-Host "Using: $sm"
Write-Host "Accepting licenses..."
$yes = ('y' + "`n") * 40
$yes | & $sm --licenses | Out-Null

Write-Host "Installing Android SDK Platform 34 and Build-Tools 34..."
& $sm 'platforms;android-34' 'build-tools;34.0.0' 'platform-tools'

$localProps = Join-Path (Split-Path -Parent $PSScriptRoot) 'SaigonBite.Android\android\local.properties'
$sdkEsc = $sdk -replace '\\', '\\\\'
"sdk.dir=$sdkEsc" | Set-Content -Encoding ASCII -LiteralPath $localProps
Write-Host "Done. SDK at $sdk"
Write-Host "Run: scripts\rebuild-phone-apk.cmd"