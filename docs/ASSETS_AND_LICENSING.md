# Assets, art & licensing — what ships, what you must license

This project is **code-first**: all 3D content is generated procedurally at
runtime, so the game is fully playable with zero external assets. Below is the
honest map of what is included vs what needs licensed/purchased art for a
premium photoreal finish, and exactly where the code consumes such assets.

## ✅ Shipped with the project (original, no licensing needed)
- Procedural stadium (outfield, pitch, creases, stumps, stands, floodlights,
  sightscreens, ad boards, boundary rope) — `StadiumBuilder.cs`
- GPU-instanced animated crowd + custom URP instancing shader — `CrowdSystem.cs`, `Shaders/CrowdInstanced.shader`
- Stylized procedural player figures with per-player height/build/skin-tone
  variation and franchise kit colours — `PlayerAvatar.cs`
- Code-driven animation library (batting swings per shot family, pace/spin
  bowling actions, fielding, keeping, umpire signals, celebrations, cheer
  routine, auctioneer gavel) — `AvatarAnimator.cs`
- Runtime-synthesised audio (crowd bed, roars, applause, bat strikes, stumps,
  gavel, UI clicks) — `ProceduralAudioBank.cs` (no audio files, no licences)
- 3D auction room (stage, big screen, 10 franchise tables & representatives) — `AuctionRoom3D.cs`
- Team colour identity from `teams.json` (colours are factual brand colours;
  logos themselves are NOT included)

## ⚠️ Requires licensed assets for a "premium realistic" release
| Asset | Where the code consumes it | Suggested sources |
|---|---|---|
| **Photoreal player models + animations** | Replace `PlayerAvatar.Build` with your FBX rig factory (single hook); animations map onto `AvatarAnimator` track names | Unity Asset Store cricket packs, Synty/character packs, Mixamo (check licence) |
| **Official team logos** | Drop `Assets/Resources/Logos/{TEAM}.png` (e.g. `CSK.png`) — add an Image to UI headers; 3D board textures via `StadiumBuilder` | BCCI/franchise licence required for official logos |
| **Player photos** | `Assets/Resources/PlayerPhotos/{playerId}.png` → auto-loads in the Player Card (IDs: `players.json`) | Getty/Associated Press licence, or franchise media kits |
| **Commentary voice audio** | `Assets/Resources/Commentary/{en|hi}/{event}_{index}.ogg` (naming in `Assets/StreamingAssets/Commentary/README.txt`) | Record your own, purchase VO, or licensed TTS output |
| **Stadium textures/crowd photos** | Not referenced yet; upgrade `StadiumBuilder` materials | CC0 textures (ambientCG), licensed packs |

**IP notice**: "IPL", franchise names, logos, player images and BCCI media are
third-party IP. Factual data (player names, public career statistics, match
results) is not copyrightable and is used as data. Official logos/photos/audio
**must be licensed before a commercial release**. This project ships none of them.

## Data files you can edit freely
`Assets/Data/Resources/ECricket/*.json` — teams, players, shots, deliveries,
commentary, UI strings, history. Everything gameplay-related is data-driven.
