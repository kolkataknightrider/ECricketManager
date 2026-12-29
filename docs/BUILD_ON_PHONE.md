# 📱 Building the real APK — 100% phone-only guide

You don't need a PC. Two **free cloud services compile the Unity project into a
real, installable APK** for you, and both are controlled entirely from your
phone's browser. The project is pre-wired for both: `Assets/Editor/CiPipeline.cs`
runs validation → setup → scenes → APK automatically in any headless cloud build.

---

## ⭐ Path A (RECOMMENDED for phone-only): Unity Build Automation (official Unity cloud)

**No license file needed, no GitHub Actions knowledge needed.** Unity's own
cloud build service. Free tier includes build minutes for standard targets
(Android included; historically 200 min/month — check current terms at
unity.com/pricing).

### One-time setup (~15 minutes, phone browser)
1. **Download the project zip** from this chat to your phone (Files app).
2. **Create a GitHub account** (github.com/signup) — free.
3. **Create an empty repository**: github.com → + (top right) → New repository →
   name it `ecricket-manager` → Public or Private → Create.
4. **Upload the project files** — pick one method:
   - **Method 1 — GitHub web upload**: open your new repo → *Add file → Upload
     files* → upload the contents of the `ECricketManager` folder
     (the folders `Assets`, `Packages`, `ProjectSettings`, `docs`, `.github`
     and `README.md` must end up at the repo root).
   - **Method 2 — GitHub Codespaces (most reliable on phones)**:
     repo page → green **Code** button → **Codespaces** tab → *Create codespace*.
     In the browser editor: upload the zip (Explorer panel → right-click →
     *Upload…*), then paste in the terminal:
     ```bash
     unzip -q ECricketManager_UnitySource.zip && mv ECricketManager/* ECricketManager/.[!.]* . 2>/dev/null; rm -rf ECricketManager; git add -A && git commit -m "ECricket Manager source" && git push
     ```
     (Codespaces is pre-logged-in; no credentials to type.)
5. **Create your Unity ID + Personal license**: id.unity.com → sign up (free) →
   subscription auto-includes the free **Personal** license.
6. **Connect Build Automation**: cloud.unity.com → sign in → create an
   **organization** (free) → open **DevOps → Build Automation** → *Add project* →
   connect GitHub → select `ecricket-manager` → branch `main`.
7. **Create a build target**:
   - Platform: **Android**
   - Unity version: **6000.3.26f1** (or the nearest 6000.3.x it offers —
     if you pick a different patch, edit `ProjectSettings/ProjectVersion.txt`
     in GitHub to match it, e.g. change the line to `version: 6000.3.25f1`)
   - Build type: **APK**
   - **Advanced options → Build Method (executeMethod):**
     `ECricket.EditorTools.CiPipeline.BuildApk`   ← important!
8. **Start build.** First build: ~30–60 min (downloads + IL2CPP). Subsequent
   builds are faster (cached).

### Get the APK
Build Automation → your build → **Artifacts** → download `ECricketManager.apk`
→ open it on your phone → allow "install unknown apps" when prompted → **install
and play**. That's a real Unity Android build, debug-signed, installable as-is.

---

## 🔁 Path B (alternative): GitHub Actions + GameCI

Fully automated builds on GitHub's free runners (2,000 free min/month). The
workflow is already in the project: `.github/workflows/android-apk.yml`.

1. Upload the repo (step 4 above).
2. Add **Unity license secrets** — this is the one step that normally needs a
   desktop (Unity Hub generates the Personal license file `.ulf`):
   - Repo → Settings → Secrets and variables → Actions → add:
     - `UNITY_LICENSE` — full contents of `Unity_lic.ulf`
     - `UNITY_EMAIL` — your Unity account email
     - `UNITY_PASSWORD` — your Unity account password
     - (Professional/Pro users may instead use `UNITY_SERIAL`)
   - **No desktop at all?** Use **Path A** instead — it needs no license file.
3. Actions tab → *Android APK Build* → **Run workflow** → wait → download the
   **ECricketManager-APK** artifact → unzip → install.
4. Optional: push a tag (e.g. `v1.0`) → the workflow also attaches the APK to a
   GitHub **Release** → a permanent download link on your repo's Releases page.

---

## ✅ "Android compatibility testing" — what runs automatically
Every cloud build executes the project's test suite **before** compiling
(`ECricket → 3. Verify Project` logic, visible in the build log):
- database integrity (250 players / 10 teams / 168 shots / 30 deliveries)
- squad sizes (25 per team), XI rules (≤4 overseas, keeper present) for all teams
- commentary coverage (30 events × EN + Hinglish)
- **a full AI-vs-AI match smoke test** (must produce a valid result)
- schedule check (70 league games, 14 per team), fast-sim, save-path checks

On-device QA checklist: `docs/TESTING_CHECKLIST.md`.

## 🔧 Troubleshooting
| Problem | Fix |
|---|---|
| Build Automation: "unsupported editor version" | Set the target's Unity version to one it offers; edit `ProjectSettings/ProjectVersion.txt` on GitHub to match |
| Actions: `unityci/editor:...-6000.3.26f1-android-3` image missing | In the workflow replace `unityVersion: auto` with `unityVersion: <available version>` or add `customImage: unityci/editor:ubuntu-<ver>-android-3`; or change ProjectVersion.txt to that version |
| Actions: license error 20110 / serial invalid | Personal licenses need the `.ulf` route (Path B step 2) — or just use Path A |
| Build fails on first IL2CPP | Re-run once (Library cache warm); free-tier concurrency limits can queue you |
| APK won't install | It's debug-signed (installable). If you downloaded via Actions, unzip the artifact first — the artifact contains the `.apk` |
| Want Play Store later | Rebuild with your own keystore (Build Settings / Build Automation signing) |

## Account note (why these steps are yours)
The two sign-ups (GitHub + Unity) and the build button press are the only steps
I cannot do for you — they're personal accounts/logins handled on Unity's and
GitHub's servers, outside my workspace. Everything inside the project
(code, CI wiring, validation, build method) is already done.
