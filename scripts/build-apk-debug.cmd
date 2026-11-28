@echo off
setlocal EnableDelayedExpansion
cd /d "%~dp0\.."

set "SDK_ROOT=%LOCALAPPDATA%\Android\Sdk"
set "HAVE_SDK=0"
if exist "%SDK_ROOT%\platforms\android-34\android.jar" set "HAVE_SDK=1"
if "%HAVE_SDK%"=="0" if exist "%SDK_ROOT%\platforms\android-34" set "HAVE_SDK=1"
if "%HAVE_SDK%"=="0" (
  echo Android SDK Platform 34 is not installed.
  if /i "%REBUILD_PHONE_APK%"=="1" (
    echo.
    echo Run once:  scripts\install-android-sdk-for-apk.cmd
    echo Then run:  scripts\rebuild-phone-apk.cmd
    echo.
    echo Or in Android Studio: SDK Manager - Android 14 ^(API 34^) - Apply.
  ) else (
    echo No local SDK: scripts\get-apk-pwabuilder.cmd
    echo Or install SDK: scripts\install-android-sdk-for-apk.cmd
  )
  goto :fail
)

set "LOGDIR=%~dp0..\build-logs"
if not exist "%LOGDIR%" mkdir "%LOGDIR%"
set "LOG=%LOGDIR%\apk-build-last.log"
echo. > "%LOG%"
echo === SaigonBite APK build %DATE% %TIME% ===>> "%LOG%"
echo Log also saved to: %LOG%
echo.

if not "%SAIGONBITE_TUNNEL_URL%"=="" (
  powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0update-apk-tunnel-url.ps1" -Url "%SAIGONBITE_TUNNEL_URL%"
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0sync-android-icons.ps1"

set "CONFIG=SaigonBite.Android\capacitor.config.json"
findstr /C:"REPLACE-WITH-YOUR" "%CONFIG%" >nul
if not errorlevel 1 (
  echo Edit %CONFIG% — set server.url to your https://....trycloudflare.com URL
  echo ^(from scripts\run-web-installable.cmd^), then run this script again.
  goto :fail
)

echo Syncing Capacitor...
cd SaigonBite.Android
call npx cap sync android
if errorlevel 1 (
  echo Capacitor sync failed.
  goto :fail
)

set "JAVA_HOME=C:\Program Files\Microsoft\jdk-17.0.21.102-hotspot"
if not exist "%JAVA_HOME%\bin\java.exe" (
  echo Install JDK 17: winget install Microsoft.OpenJDK.17
  goto :fail
)

if not exist "android\local.properties" (
  if exist "%LOCALAPPDATA%\Android\Sdk" (
    echo sdk.dir=%LOCALAPPDATA:\=\\%\Android\Sdk> android\local.properties
  ) else (
    echo Android SDK not found. Use get-apk-pwabuilder.cmd instead.
    goto :fail
  )
)

cd android
echo Running Gradle assembleDebug — can take several minutes. Output below:
echo.
call gradlew.bat assembleDebug --no-daemon
set "GRADLE_EXIT=!ERRORLEVEL!"
if not "!GRADLE_EXIT!"=="0" (
  echo.
  echo Gradle failed ^(exit !GRADLE_EXIT!^). Re-running once to save details to log...
  call gradlew.bat assembleDebug --no-daemon --stacktrace >> "%LOG%" 2>&1
  echo --- last 30 lines of %LOG% ---
  powershell -NoProfile -Command "Get-Content -LiteralPath '%LOG%' -Tail 30"
  echo --- end ---
  goto :fail
)

set "APK=app\build\outputs\apk\debug\app-debug.apk"
set "WEBDL=%~dp0..\SaigonBite.Web\wwwroot\downloads"
if exist "%APK%" (
  if not exist "%WEBDL%" mkdir "%WEBDL%"
  copy /y "%APK%" "%WEBDL%\saigonbite.apk" >nul
  echo Phone Install button now serves: SaigonBite.Web\wwwroot\downloads\saigonbite.apk
)
echo.
echo BUILD OK
echo APK: %CD%\%APK%
if exist "%APK%" start "" explorer /select,"%CD%\%APK%"
echo.
pause
exit /b 0

:fail
echo.
echo *** BUILD FAILED ***
echo Use scripts\get-apk-pwabuilder.cmd for APK without Android Studio or local SDK.
echo Open log: %LOG%
echo.
pause
exit /b 1