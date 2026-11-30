# Android APK on your phone (no Android Studio)

You do **not** need Android Studio or a local Gradle build. Use your running site over the HTTPS tunnel and [PWA Builder](https://www.pwabuilder.com) to download an **APK file**.

## Fast path

```
scripts\get-apk-pwabuilder.cmd
```

It reminds you to start the tunnel, asks for your URL, and opens PWA Builder.

## Manual steps

1. **PC:** `scripts\run-web-installable.cmd` — leave the window open.
2. Copy `https://….trycloudflare.com` from the console.
3. **PC browser:** open [PWA Builder](https://www.pwabuilder.com) → paste the URL → **Start**.
4. When the report finishes: **Package For Stores** → **Android** → download the APK.
5. **Phone:** copy the `.apk` (USB, Drive, Telegram, etc.) → open → **Install** → open **SaigonBite** from the app list.
6. **While ordering:** keep the tunnel running on the PC. A new tunnel URL means a new APK build with that URL.

## Other options (still no Studio)

| Option | Install |
|--------|---------|
| **PWA Builder APK** (above) | `.apk` file |
| **Chrome Install app** | On the tunnel URL: **⋮ → Install app** (no file download) |

Both need the same HTTPS tunnel while you use the app.

## Android Studio zip (local APK)

From the full repo:

```
powershell -File scripts\package-android-for-studio.ps1
```

Unzip `dist\SaigonBite-AndroidStudio.zip` and read `ANDROID-STUDIO-SDK.txt` when the SDK wizard appears.

## Optional: build APK inside this repo

`SaigonBite.Android` + `scripts\build-apk-debug.cmd` only if you install the **Android SDK command-line tools** yourself (JDK 17 + SDK). That is **not** required if you use PWA Builder.

See [`docs/ANDROID-SDK-OPTIONAL.md`](ANDROID-SDK-OPTIONAL.md) only if you want a local Capacitor build.