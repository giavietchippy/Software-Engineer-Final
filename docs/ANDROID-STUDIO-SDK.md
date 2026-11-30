# Android Studio: what to pick for SDK

You only need this once per PC.

## Install Android Studio

1. [developer.android.com/studio](https://developer.android.com/studio) → download Windows installer.
2. Setup wizard → **Standard**.
3. SDK location → leave default (`%LOCALAPPDATA%\Android\Sdk`).
4. Finish downloads and **accept licenses** if prompted.

**Standard** already installs the SDK Android Studio needs. You are not configuring SaigonBite in that wizard.

## Open SaigonBite

After unzipping `SaigonBite-AndroidStudio.zip`:

```
File → Open → …\SaigonBite.Android\android
```

Not the `node_modules` folder, not the repo root—only the **`android`** folder.

## Gradle JDK

**Settings → Build, Execution, Deployment → Build Tools → Gradle → Gradle JDK**

Choose **17** (Embedded JDK 17, Microsoft OpenJDK 17, or “jbr-17”). Avoid **25**.

This project sets JDK 17 in `android/gradle.properties`.

## Missing SDK / API 34

**Settings → Languages & Frameworks → Android SDK**

| Tab | Enable |
|-----|--------|
| **SDK Platforms** | **Android 14.0 (API 34)** |
| **SDK Tools** | Android SDK Build-Tools, Platform-Tools, Command-line Tools |

**Apply** and wait for downloads.

## Tunnel URL before APK

Edit `capacitor.config.json` in the unzipped folder (parent of `android`):

```json
"server": {
  "url": "https://YOUR-ID.trycloudflare.com"
}
```

From `scripts\run-web-installable.cmd` on the PC that runs the site.

Then in `SaigonBite.Android`:

```
npm install
npx cap sync android
```

Build APK in Studio: **Build → Build APK(s)**.

## Create the zip again

From the full repo:

```
powershell -File scripts\package-android-for-studio.ps1
```

Output: `dist\SaigonBite-AndroidStudio.zip`