@echo off
cd /d "%~dp0\.."
set DOTNET_ROLL_FORWARD=Major
set SAIGONBITE_LAN=1
set SAIGONBITE_LAN_AUTO_BASE_URL=1
echo.
echo Starting SaigonBite (this PC + phones on same Wi-Fi^)...
echo   PC browser:  https://localhost:7122  or  http://localhost:5170
echo   Phone:       use the "Open on phone" URL from the console (http://YOUR-IP:5170^)
echo   If the phone cannot connect: run scripts\open-lan-firewall.cmd as Administrator.
echo   For the real "Install app" button: scripts\run-web-installable.cmd ^(HTTPS tunnel^).
echo   Press Ctrl+C to stop. "Now listening on" means the server is running.
echo.
dotnet run --project SaigonBite.Web --launch-profile https
exit /b %errorlevel%