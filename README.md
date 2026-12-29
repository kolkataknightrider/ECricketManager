# ECricket Manager™ — IPL Edition (Unity 3D + C# + URP → Android APK)

Premium 3D cricket management game: **complete Unity source project** with real
IPL 2026 squads, a 3D auction room, full team management, ball-by-ball match
simulation with manual/AI modes, broadcast presentation and career progression.

---

## ⚠️ Honest status note (read first)

**This repository contains the complete Unity project + C# source. It does NOT
contain a pre-compiled APK**, because compiling a Unity APK requires the Unity
Editor + Android Build Support (JDK / Android SDK / NDK / IL2CPP toolchain),
which cannot run inside this chat sandbox. **No fake APK or fake download link
is provided.** Building the APK on your machine takes ~10 minutes and is fully
automated by the included Editor script — see [docs/BUILD_ANDROID.md](docs/BUILD_ANDROID.md).

Everything in the code, data and systems layers is real and complete:

| Layer | Status |
|---|---|
| Unity C# source (62 scripts, URP-ready) | ✅ Complete |
| Real IPL 2026 squads (250 players, post-auction Dec 16 2025) | ✅ Real public data |
| Real career stats (verified aggregates, see docs/DATA_SOURCES.md) | ✅ Verified where public; "—" where not |
| 168 named batting shots → 220+ selectable execution variants | ✅ Data-driven |
| 30 delivery types (swing/seam/spin/yorker/bouncer/slower) | ✅ Data-driven |
| 3D auction room (auctioneer, 10 team tables, gavel, live bidding) | ✅ Procedural 3D |
| Match engine (ball-by-ball, free hits, extras, run-outs, POTM) | ✅ Deterministic, tested by DataValidator |
| Manual batting (8 zones × 3 variants + timing meter) & manual bowling | ✅ Touch UI |
| Manual ↔ AI mode switch mid-match | ✅ HUD buttons |
| Commentary engine EN + Hinglish (anti-repetition) | ✅ Text + optional voice clip drop-in |
| Procedural audio (crowd, roar, bat, stumps, gavel) | ✅ Runtime DSP — no audio files needed |
| Season / playoffs / points table / Orange & Purple Cap / save-load | ✅ |
| Realistic **photoreal** player models, official team logos, player photos | ⚠️ Require licensed art assets — pipeline + drop-in paths provided (see docs/ASSETS_AND_LICENSING.md). Bundled rigs are stylized procedural figures |

---

## 📱 No PC? Phone-only build → [docs/BUILD_ON_PHONE.md](docs/BUILD_ON_PHONE.md)
**Unity Build Automation (official Unity cloud)** or **GitHub Actions** compile
the APK for you from your phone browser. The project ships pre-wired CI
(`Assets/Editor/CiPipeline.cs` + `.github/workflows/android-apk.yml`).

## Quick start (Unity on a PC → APK)

1. Install **Unity Hub** and **Unity 6000.3 LTS** (project pinned to `6000.3.26f1`)
   with modules: *Android Build Support + OpenJDK + Android SDK & NDK Tools*.
2. Open this project folder in Unity Hub (project type: Unity 6000.3).
3. Menu: **ECricket → 1. Setup Project (URP + Android)** — installs/creates the
   URP pipeline assets and configures Android (landscape, IL2CPP, ARM64).
4. Menu: **ECricket → 2. Build All Scenes** — generates all 5 scenes & build settings.
5. Menu: **ECricket → 3. Verify Project (Data Tests)** — runs the automated
   data/engine test suite (squads, shots, commentary coverage, full AI match,
   season schedule, fast sim).
6. Menu: **ECricket → 4. Build Android APK** → save `ECricketManager.apk`.
7. Copy the APK to your Android phone → enable "Install unknown apps" → install. Done.

Full details & CLI build: [docs/BUILD_ANDROID.md](docs/BUILD_ANDROID.md)

## What's inside

```
Assets/
  Scripts/            62 C# scripts — Core, DataModel, Auction, Management,
                      Match, Presentation, Audio, UI
  Editor/             Bootstrap, SceneFactory, BuildAndroid, DataValidator
  Data/Resources/     teams.json, players.json (250 real players),
                      shots.json (168), deliveries.json (30),
                      commentary_en.json + commentary_hinglish.json (223 lines),
                      strings_en.json + strings_hinglish.json (173 keys),
                      history_2026.json (real IPL 2026 season facts)
  Shaders/            GPU-instanced animated crowd shader (URP)
  StreamingAssets/    Commentary voice drop-in folder
docs/                 Build, licensing, architecture, data sources, testing
```

## Feature map (per product spec)

- **Auction**: 3D room, auctioneer + gavel, 10 franchise tables & reps, live lot
  figure on stage, bid ladder, purse rules, sold/unsold, record-bid commentary,
  configurable budget (default ₹120 Cr; real 2026 cap ₹125 Cr), full-league
  auction mode or continue with real squads.
- **Team management**: squad (release/retain), contracts & renewals, trades with
  AI valuation, budget/purse, playing XI (4-overseas rule, keeper), impact
  player, captain/vice-captain, form/fitness/injuries, AI franchises run by AI.
- **Gameplay**: 168 named shots × execution variants, timing-based manual batting,
  delivery + line/length + power-meter manual bowling, swing/seam/spin physics
  presentation, fielding presets & dismissals (bowled/caught/LBW/run-out/
  stumped/caught-behind), free hits, wides/no-balls, innings break, target chase.
- **Presentation**: procedural stadium, GPU-instanced animated crowd, broadcast
  score bug, wicket/boundary replays (orbit cam + ball trail), six/four camera &
  crowd bursts, cheerleader routine, trophy celebration, toss ceremony, umpire
  signals, cinematic intro flyover.
- **Modes**: Manual, AI, and per-side mid-match switching from the HUD.
- **Settings**: graphics 4 tiers (runtime URP switching), FPS cap, volumes,
  commentary male/female + volume, language EN/Hinglish, white ball trail ON/OFF,
  performance mode, camera shake, sim speed, auction budget.
- **Career**: season with 70 league games, playoffs (Q1/EL/Q2/F), champion +
  trophy, next-season rollover, contracts, 3 save slots + autosave, tournament
  leaderboards, real IPL 2026 history screen.
- **Future-ready architecture**: format-neutral MatchConfig/MatchEngine (OversPerInnings
  is a constant — set 50 for ODI, multi-day via engine extension points), data-driven
  teams/players, `docs/ARCHITECTURE.md` explains the international/World Cup extension path.

## Controls (touch)

- Menus/UI: tap.
- Manual bowling: pick delivery → pick line/length square → tap to lock the power meter → BOWL.
- Manual batting: pick zone + variant → when the ball is released the timing bar
  runs — tap anywhere near the green zone to time your shot.
- HUD: switch Bat/Bowl between Manual and AI any time; scorecard; camera; exit.

## Verification & quality

- `ECricket → 3. Verify Project` runs automated checks (documented in
  docs/TESTING_CHECKLIST.md), including a complete deterministic AI-vs-AI match
  and schedule validation.
- No fake statistics: career stats are real public data; where a player's verified
  numbers are unavailable the UI shows "—" and gameplay uses the in-game scout
  rating (clearly labelled as a game rating, not a stat). See docs/DATA_SOURCES.md.

## Trademark & licensing notice

"ECricket Manager™" and this codebase are yours to build on. IPL, franchise
names, logos and player photos are third-party IP: this project uses factual
data (names, public career stats) and original/neutral visual branding. If you
plan a commercial release, secure the appropriate licences (see
docs/ASSETS_AND_LICENSING.md) before shipping official logos/photos/audio.
