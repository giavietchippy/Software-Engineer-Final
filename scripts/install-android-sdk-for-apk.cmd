@echo off
echo Installing Android SDK for local APK builds ^(no Android Studio app needed^).
echo This downloads Google command-line tools ^(~150MB^) plus API 34.
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install-android-sdk-for-apk.ps1"
echo.
pause