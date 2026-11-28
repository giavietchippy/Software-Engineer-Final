# SaigonBite.Android (optional)

Capacitor shell `com.saigonbite.app` for a **local** debug APK. **You do not need this folder** if you use PWA Builder.

## Recommended: no SDK on your PC

```
scripts\get-apk-pwabuilder.cmd
```

See [`docs/ANDROID-APK.md`](../docs/ANDROID-APK.md).

## Only if you install the Android SDK yourself

1. `scripts\run-web-installable.cmd` — copy tunnel URL into `capacitor.config.json` → `server.url`
2. `scripts\build-apk-debug.cmd`

Requires JDK 17 and Android SDK (command-line tools). **Not** Android Studio. Details: [`docs/ANDROID-SDK-OPTIONAL.md`](../docs/ANDROID-SDK-OPTIONAL.md).