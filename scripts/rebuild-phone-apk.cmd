@echo off
setlocal
cd /d "%~dp0\.."
echo.
echo Rebuild APK for the Install app button ^(icon + current Cloudflare URL^).
echo.
echo 1. Start scripts\run-web-installable.cmd if not running.
echo 2. Paste the CURRENT https://....trycloudflare.com URL below ^(old APKs keep the old URL^).
echo.
set /p "TUNNEL=HTTPS tunnel URL: "
if "%TUNNEL%"=="" (
  echo No URL entered.
  pause
  exit /b 1
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0update-apk-tunnel-url.ps1" -Url "%TUNNEL%"
if errorlevel 1 exit /b 1

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0sync-android-icons.ps1"
if errorlevel 1 exit /b 1

set "REBUILD_PHONE_APK=1"
call "%~dp0build-apk-debug.cmd"
echo.
echo Uninstall the old SaigonBite on the phone, then download again from Install app.
pause