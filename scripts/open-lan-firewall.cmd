@echo off
:: Allow inbound TCP 5170 for SaigonBite LAN (development). Requires Administrator.
netsh advfirewall firewall delete rule name="SaigonBite LAN HTTP" >nul 2>&1
netsh advfirewall firewall add rule name="SaigonBite LAN HTTP" dir=in action=allow protocol=TCP localport=5170
if errorlevel 1 (
  echo Failed. Right-click this file and choose "Run as administrator".
  exit /b 1
)
echo Firewall rule added for TCP port 5170.
exit /b 0