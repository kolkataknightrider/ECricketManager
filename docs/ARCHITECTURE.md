# ECricket Manager™ — Architecture

## Principles
- **Code-first Unity project**: scenes and UI are generated in code
  (`Assets/Editor/SceneFactory.cs`, `UIFactory.cs`) → no fragile hand-authored
  scene YAML, no prefabs to break, instant onboarding.
- **Data-driven**: every tunable (teams, players, shots, deliveries, commentary,
  strings, rules) lives in JSON under `Assets/Data/Resources/ECricket/`.
- **Simulation ≠ presentation**: the deterministic `MatchEngine` decides every
  ball; `Match3D`/`BallPhysics` present it. Replays and fast-sim stay consistent.
- **Determinism**: `Rng` (seeded System.Random wrapper) powers matches, auctions
  and schedules → reproducible games, testable in the editor validator.

## Module graph
```
Core (GameDatabase, GameManager, SeasonState, SaveSystem, SettingsManager,
      Localizer, MiniJson, EventBus, GameConfig, Rng)
  ▲
Match (MatchEngine → ShotLibrary / DeliveryLibrary / FieldingEngine / MatchAI
       / MatchSim / BallPhysics; Match3D scene; ManualBatting / ManualBowling;
       TossUI / TossSystem)
  ▲
Management (SquadManager, XIManager, TransferManager, ContractManager,
            FormFitnessSystem, AITeamManager, SeasonEngine, MatchSetup)
  ▲
Auction (AuctionManager → AuctionState / BiddingAI; AuctionRoom3D + AuctionUI)
  ▲
Presentation (StadiumBuilder, CrowdSystem, PlayerAvatar, AvatarAnimator,
              CameraDirector, ReplaySystem, CelebrationSystem,
              CheerleaderSquad, UmpireRig, UIFactory)
  ▲
Audio (ProceduralAudioBank, AudioDirector, CommentaryEngine)
  ▲
UI (MainMenuUI, ManageUI [Squad/XI/Trade], SeasonUI, SettingsUI, MatchHUD,
    MatchEndUI, PlayerCardUI)
```

## Key flows
**Career start** → MainMenuUI bootstraps managers → New Career (pick franchise)
→ SeasonState.Create (70-game schedule) → Auction scene (real squads kept, or
full league auction with top-6 retentions) → Season hub.

**User match** → SeasonUI → MatchSetup.FromFixture (XI + bowler pools + venue
pitch) → TossSystem (UI call + decision) → MatchEngine loop:
`NextBall(input, ai)` per ball with ManualBatting/ManualBowling when the user's
side is in manual mode (switchable per side at any moment from the HUD) →
presentation (avatars, ball path, crowd, commentary) → `SeasonEngine.
CommitUserMatch` (table, season stats, form/fitness, round sim for the 9 AI
fixtures, playoff progression) → autosave.

**Playoffs** → Q1 (1v2) → Eliminator (3v4) → Q2 → Final → champion + trophy
celebration → next-season rollover (contracts expire → auction pool forms).

## Android specifics
- Landscape-locked, min API 24, IL2CPP, ARM64+ARMv7 (set by bootstrap).
- Legacy Input Manager (touch + editor mouse fallback).
- Performance mode: shadow-less lighting, reduced crowd count, smaller stands,
  cheaper camera work; quality tiers switch live URP assets at runtime.

## Extending to other formats / leagues (future updates)
- **ODI/Test/T20I**: `GameConfig.OversPerInnings` is a single constant; add
  innings count + follow-on flags to `MatchConfig`; `MatchEngine` already
  supports target chases and per-over phase logic.
- **International teams / World Cup**: add rows to `teams.json` (teams are just
  id/name/venue/colours/roster) and a new `SeasonState` variant with group
  stage + knockouts (playoff API already generic).
- **Other T20 leagues**: copy `players.json` sections with new team ids;
  auction, contracts and trades are league-agnostic.
- **Career mode across years**: `SeasonEngine.StartNewSeason` already rolls
  contracts, form/fitness and schedule; persist multi-year history via SaveData.
