# Unity license note (for GitHub Actions / GameCI builds)

The old .alf -> license.unity3d.com/manual flow is **discontinued by Unity**
(GameCI's request-activation-file action now errors: "no longer supported").

Current supported routes to run the GameCI APK build:

1. **Unity Build Automation (recommended for phone-only users)** — no license
   file needed at all. See docs/BUILD_ON_PHONE.md (Path A). Build Method:
   `ECricket.EditorTools.CiPipeline.BuildApk`.

2. **GameCI Actions route** — activate a free Unity Personal license in
   Unity Hub on any computer once (Windows/Mac/Linux), copy
   `Unity_lic.ulf`, then add repo secrets:
   - `UNITY_LICENSE` = full contents of the .ulf
   - `UNITY_EMAIL`   = Unity account email
   - `UNITY_PASSWORD`= Unity account password
   Then re-run the "Android APK Build" workflow. The pipeline is verified to
   run through checkout/cache/setup and stops only at license activation
   until these secrets exist.
