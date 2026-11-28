# Optional: local Capacitor APK (no Android Studio IDE)

Most people should use **`scripts\get-apk-pwabuilder.cmd`** instead.

If you still want `app-debug.apk` from this repo without installing Android Studio:

1. Install **JDK 17:** `winget install Microsoft.OpenJDK.17`
2. Install **Android SDK command-line tools only** from [Android command-line tools](https://developer.android.com/studio#command-line-tools-only) (not the full Studio installer).
3. Unzip into `%LOCALAPPDATA%\Android\Sdk\cmdline-tools\latest\`
4. Run `sdkmanager --licenses` and `sdkmanager "platforms;android-34" "build-tools;34.0.0"`
5. Create `SaigonBite.Android\android\local.properties` with `sdk.dir=...` (see `local.properties.example`).
6. Set `server.url` in `capacitor.config.json`, then `scripts\build-apk-debug.cmd`.

Output: `SaigonBite.Android\android\app\build\outputs\apk\debug\app-debug.apk`