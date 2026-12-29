# Building the ECricket Manager™ APK (real, from source)

## A. Requirements (one-time, ~30 min)
1. **Unity Hub**: https://unity.com/download
2. **Unity 6000.3 LTS** — install version `6000.3.26f1` (or any 6000.3.x; Unity will
   offer a one-click upgrade if your patch differs) with these modules ticked:
   - ✅ Android Build Support
   - ✅ OpenJDK
   - ✅ Android SDK & NDK Tools
3. An Android phone (Android 7.0 / API 24+) for testing. No device needed to build.

## B. Open & configure (2 minutes)
1. Unity Hub → **Add** → select this project folder (`ECricketManager`) → open with Unity 6000.3.
2. If a version-mismatch dialog appears, choose the installed 6000.3.x — the project upgrades cleanly.
3. Menu **ECricket → 1. Setup Project (URP + Android)**.
   - Installs `com.unity.render-pipelines.universal` if missing (needs internet on first run).
   - Creates 4 URP quality assets in `Assets/Settings`.
   - Sets: Landscape orientation, Linear colour space, IL2CPP, ARM64+ARMv7,
     min SDK 24 / target SDK 34, package `com.ecricket.manager`, legacy touch input.

## C. Generate scenes (one click)
4. Menu **ECricket → 2. Build All Scenes** — creates
   `Assets/Scenes/{MainMenu,Auction,Manage,Season,Match}.unity` and fills Build Settings.
5. *(Recommended)* Menu **ECricket → 3. Verify Project (Data Tests)** — the automated
   test suite logs PASS/FAIL per system to the Console and shows a dialog summary.

## D. Build the APK
6. Menu **ECricket → 4. Build Android APK** → pick output path → wait (first IL2CPP
   build takes 5–15 min). Result: `ECricketManager.apk`.
   - Or use **File → Build Settings → Android → Switch Platform → Build** if you prefer.
7. Install: copy the APK to your phone, tap it, allow "install unknown apps" → install → play.

## E. CLI / CI build (optional)
```bash
# Windows example (adjust paths)
"C:\Program Files\Unity\Hub\Editor\6000.3.26f1\Editor\Unity.exe" ^
  -batchmode -quit ^
  -projectPath C:\path\to\ECricketManager ^
  -executeMethod ECricket.EditorTools.BuildAndroid.BuildApk ^
  -logFile build.log
# Output: <project>/Builds/ECricketManager.apk
```
On macOS use `Unity.app/Contents/MacOS/Unity`; on Linux `Unity`.

## F. AAB for Google Play
In Build Settings choose **App Bundle (AAB)**, or CLI
`-executeMethod ...BuildApk` after changing the extension/location to `.aab`.
Play requires AAB + 64-bit (already configured: ARM64 included).

## G. Troubleshooting
| Symptom | Fix |
|---|---|
| `Missing com.unity.render-pipelines.universal` | Menu 1 installs it; or Package Manager → Install "Universal RP" |
| APK installs but crashes on start | Ensure menu 2 (scenes) ran; check `adb logcat` |
| Build fails at Gradle | Reinstall "Android SDK & NDK Tools + OpenJDK" via Hub; delete `Library/` and reopen |
| Touch input dead | Menu 1 sets legacy input; verify Project Settings → Player → Active Input Handling = Input Manager (Old) |
| IL2CPP errors | Ensure ARM64+ARMv7 selected; update Unity patch version |

## H. Signed release build
1. Edit → Project Settings → Player → Publishing Settings → Create new keystore.
2. Tick **Custom Keystore**, enter passwords.
3. Build as above → the APK/AAB is signed and Play-ready.
