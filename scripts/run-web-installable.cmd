@echo off
setlocal
cd /d "%~dp0\.."
set DOTNET_ROLL_FORWARD=Major
set SAIGONBITE_LAN=1
set SAIGONBITE_LAN_AUTO_BASE_URL=1

where cloudflared >nul 2>&1
if errorlevel 1 (
  echo.
  echo cloudflared is required for HTTPS ^(real Install app on phone^).
  echo Install it, then run this script again:
  echo   winget install --id Cloudflare.cloudflared
  echo.
  exit /b 1
)

echo.
echo [1/2] Starting SaigonBite in the background...
start "SaigonBite Web" /MIN cmd /c "set DOTNET_ROLL_FORWARD=Major&& set SAIGONBITE_LAN=1&& set SAIGONBITE_LAN_AUTO_BASE_URL=1&& dotnet run --project SaigonBite.Web --launch-profile https"

echo      Waiting for http://127.0.0.1:5170 ...
set /a tries=0
:waitloop
set /a tries+=1
if %tries% gtr 90 (
  echo Timed out. Check the "SaigonBite Web" window for errors.
  exit /b 1
)
powershell -NoProfile -Command "try { $r = Invoke-WebRequest -Uri 'http://127.0.0.1:5170' -UseBasicParsing -TimeoutSec 3; exit 0 } catch { exit 1 }" >nul 2>&1
if errorlevel 1 (
  timeout /t 2 /nobreak >nul
  goto waitloop
)

echo.
echo [2/2] HTTPS tunnel — copy the https://....trycloudflare.com URL to your phone ONLY.
echo       Do NOT use 192.168.x.x for install. Chrome: Install app.
echo       After tunnel starts: scripts\rebuild-phone-apk.cmd ^(paste this URL — fixes icon + APK link^)
echo       APK without Android Studio: scripts\get-apk-pwabuilder.cmd
echo       After install: Android = swipe up, app list, SaigonBite ^(may NOT be on home screen^).
echo       iPhone = last home screen page. Restarting this tunnel needs reinstall.
echo       Keep this window open. Closing stops the HTTPS link.
echo.
cloudflared tunnel --url http://127.0.0.1:5170
exit /b %errorlevel%