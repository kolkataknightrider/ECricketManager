# Data sources & accuracy statement

Squads: real IPL 2026 squads after the **mini-auction, Abu Dhabi, 16 Dec 2025**
(25 players × 10 franchises = 250), compiled from multiple public reports
(Firstpost, India Today, India TV, News9/CNBC-TV18 auction coverage).
Auction fees for bought players use the published prices (e.g. Cameron Green
₹25.20 Cr, Matheesha Pathirana ₹18 Cr, Prashant Veer/Kartik Sharma ₹14.20 Cr,
Liam Livingstone ₹13 Cr).

Career statistics: aggregates compiled from public records. End-of-IPL-2026
figures verified via published all-time lists (e.g. Virat Kohli 9,336 runs /
283 matches; Rohit Sharma 7,329; KL Rahul 5,815; MS Dhoni 5,439; Yuzvendra
Chahal 233 wickets @ 8.05; Bhuvneshwar 226 @ 7.71; Narine 207 @ 6.79; Bumrah
187 @ 7.34; Rashid 179 @ 7.28; Jadeja 180 @ 7.71) and 2026-season award facts
(Orange Cap: Vaibhav Suryavanshi 776; Purple Cap: Kagiso Rabada 29; highest
score: KL Rahul 152; champion RCB). Other players use end-of-IPL-2025 public
figures. Where no verified public figure exists, the JSON stores `null` and the
UI shows "—" instead of inventing numbers.

League history screen: real 2026 season facts (final result, playoffs, points
table, awards) compiled Dec 2026 from public match reports (see README of
history_2026.json).

Scout ratings (1–5), ages and roles: editorial/game values used for gameplay
balance — clearly presented in-game as "Scout Rating", NOT as career statistics.
Ages are approximate as of the IPL 2026 season.

Captains per public 2026 reports; where unreported, the plausible incumbent is
used (editable in Team HQ). Vice-captains are in-game editable defaults.
Franchise salary cap: real 2026 cap was ₹125 Cr; the game default is ₹120 Cr
per product spec and is configurable in Settings (40–150 Cr slider).

**How to update data**: edit the JSONs directly, or regenerate via the included
generators in your own pipeline; `docs/TESTING_CHECKLIST.md` lists the validator
checks that re-run after any data edit.
