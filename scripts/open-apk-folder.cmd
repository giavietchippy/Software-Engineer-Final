@echo off
set "DIR=%~dp0..\SaigonBite.Android\android\app\build\outputs\apk"
if not exist "%DIR%" (
  echo Folder does not exist yet — APK was not built.
  echo %DIR%
  echo.
  echo Use Android Studio: Build - Build APK^(s^)
  echo Or: scripts\build-apk-debug.cmd
  pause
  exit /b 1
)
start "" explorer "%DIR%"
exit /b 0