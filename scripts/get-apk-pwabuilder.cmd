@echo off
setlocal
cd /d "%~dp0\.."

echo.
echo === SaigonBite APK without Android Studio ===
echo.
echo 1. On this PC, start the site with HTTPS ^(keep the window open^):
echo      scripts\run-web-installable.cmd
echo.
echo 2. Copy the https://....trycloudflare.com URL from that window.
echo.
set /p "TUNNEL=Paste tunnel URL here: "
if "%TUNNEL%"=="" (
  echo No URL entered.
  goto :end
)

echo %TUNNEL%| findstr /i "https:// trycloudflare.com" >nul
if errorlevel 1 (
  echo That does not look like a trycloudflare HTTPS link. Use run-web-installable.cmd first.
  goto :end
)

echo.
echo 3. Opening PWA Builder in your browser...
echo    Wait for the report, then: Package For Stores - Android - download APK
echo    Copy the .apk to your phone and install ^(allow unknown sources if asked^).
echo.
echo 4. While using the app, keep run-web-installable.cmd running on the PC.
echo    If you restart the tunnel, build a new APK with the new URL.
echo.

set "ENC=%TUNNEL%"
set "ENC=%ENC: =%"
powershell -NoProfile -Command "Start-Process ('https://www.pwabuilder.com/?url=' + [uri]::EscapeDataString('%TUNNEL%'))"

echo Browser opened. Full steps: docs\ANDROID-APK.md
echo.

:end
pause