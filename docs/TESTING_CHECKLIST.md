# Testing — automated suite + manual QA checklist

## Automated (run in Editor: ECricket → 3. Verify Project (Data Tests))
1. Database loads (250 players / 10 teams / 168 shots / 30 deliveries).
2. Squad sizes per real IPL (25 each).
3. Shot library ≥150 named (≥450 selectable variants at runtime).
4. Delivery library ≥25.
5. Commentary coverage: all 30 engine events present in EN + Hinglish.
6. XI validation sweep for all 10 teams (11 players, ≤4 overseas, keeper).
7. **Full AI-vs-AI match smoke test** — deterministic seed, must finish with a
   result summary and fall-of-wickets entries.
8. Season schedule: 70 league games, exactly 14 per team.
9. Fast-sim smoke test (MatchSim).
10. Save path writability (persistentDataPath).

## Manual QA (device) — before each release build
- [ ] Cold install → first launch < 5 s to Main Menu (loading text visible).
- [ ] New career → team select → auction (bid, pass, sold, unsold) → season hub.
- [ ] Full league auction mode: retentions respected, purse never negative, squads never >25.
- [ ] Play a match: toss UI, manual bowling meters, manual batting timing, AI mode toggle per side mid-over.
- [ ] Wicket → umpire signal + replay + commentary; six → crowd burst + cheer routine + camera shake.
- [ ] Innings break screen; chase win, defending win, tie path (super-over flagged).
- [ ] Scorecard popup data matches score bug.
- [ ] Match end → result + POTM → season table updated; NRR changes.
- [ ] Sim-to-next-match advances a full matchday of 5 fixtures.
- [ ] Playoffs: Q1 → EL → Q2 → Final sequencing; trophy celebration on user win.
- [ ] Season end → next season → contracts expired → auction pool forms.
- [ ] Trades: AI accepts/declines sensibly; rosters/purse update; window closes at playoffs.
- [ ] Contracts: renewal charges purse; expiry releases player at season end.
- [ ] Form/fitness: drop after matches, injuries appear below 40 fitness, bench players recover.
- [ ] Settings: quality tiers visibly change; FPS cap applied; volumes; EN↔Hinglish flips all UI + commentary; ball trail toggles; performance mode cuts crowd/shadows.
- [ ] Save slot 1 + autosave: kill app mid-season → Continue restores season/table/roster/settings.
- [ ] 30/60/120 FPS options hold on mid-range device (performance mode).
- [ ] Landscape rotation lock; no UI clipping on 16:9, 19.5:9 and 4:3 tablets.
