# Unity license note (GitHub Actions route)

Old .alf -> manual-activation flow is discontinued by Unity. Current supported
route used by this repo's workflow (`android-apk.yml`):

- Add just TWO repo secrets: `UNITY_EMAIL` + `UNITY_PASSWORD`
  (any free Unity Personal account — activation happens directly inside the
  Unity docker container via Unity.Licensing.Client --activate-ulf
  --include-personal; no .ulf file and no desktop Unity Hub needed).
- Secret settings page:
  https://github.com/kolkataknightrider/ECricketManager/settings/secrets/actions

Alternative with zero secrets: Unity Build Automation (cloud.unity.com) —
see docs/BUILD_ON_PHONE.md (Path A), Build Method:
`ECricket.EditorTools.CiPipeline.BuildApk`.
