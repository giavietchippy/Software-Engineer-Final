param(
    [Parameter(Mandatory = $true)]
    [string]$Url
)

$ErrorActionPreference = 'Stop'
$Url = $Url.Trim().TrimEnd('/')
if ($Url -notmatch '^https://') { throw 'URL must start with https://' }

$configPath = Join-Path (Split-Path -Parent $PSScriptRoot) 'SaigonBite.Android\capacitor.config.json'
$json = Get-Content -Raw -LiteralPath $configPath | ConvertFrom-Json
if (-not $json.server) { $json | Add-Member -NotePropertyName server -NotePropertyValue (@{}) }
$json.server | Add-Member -NotePropertyName url -NotePropertyValue $Url -Force
$json.server | Add-Member -NotePropertyName cleartext -NotePropertyValue $true -Force

$out = @{
    appId = $json.appId
    appName = $json.appName
    webDir = $json.webDir
    server = @{ url = $Url; cleartext = $true }
}
$out | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 -LiteralPath $configPath
Write-Host "capacitor.config.json server.url = $Url"