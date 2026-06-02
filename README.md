# Hexa Core Defense

A real-time tower-defense game built with F# and .NET 10, played on a
217-cell flat-top hex grid. Defend the central Core from waves of
enemies by placing Archers, Shields, and Mages around it. Killing
enemies earns gold and XP — XP levels up the player and offers a
3-card choice that permanently upgrades one of four classes
(Archer / Shield / Mage / Core) along three tiers.

Two modes are included:
- 10-Stage — clear all 10 waves; the boss appears on wave 10.
- Infinite — wave 1–10 loops forever; every loop the enemy stats are
  multiplied by 1.5×, and a boss appears every 10th wave.

The original proposal-stage requirements are in `requirement_document.pdf`
in this folder. As permitted by the project specification §4.2 ("If you
wish to change your requirements document after your proposal
submission, record the changes in your README.md file and explain why
those changes were made"), all subsequent changes are recorded with
justifications in the **Changes from the Proposal** section at the
bottom of this file. The PDF together with that change log forms the
final amended requirements; the implementation is faithful to every
item in the resulting specification.

## Gameplay Demo

A short gameplay video is here:

https://youtu.be/Pu2v1fwgDCI

## Getting Started

### Prerequisites

- .NET 10 SDK (includes the F# compiler — no separate F# install is
  needed).
  - Download: https://dotnet.microsoft.com/download/dotnet/10.0
  - Verify after install: `dotnet --version` should print `10.x.x`.
- An internet connection on the very first build, so NuGet can fetch
  the `Raylib-cs` package referenced by the project. After that, the
  game runs offline.

No separate Raylib install is needed. `Raylib-cs` is declared as a
NuGet package in `HexaCoreDefense.fsproj`; the first `dotnet build` /
`dotnet run` will fetch the native Raylib binaries for your platform
automatically.

### Run

From inside the `HexaCoreDefense` folder, on any OS:

```
dotnet run
```

The first run takes ~30–60 seconds while NuGet downloads `Raylib-cs`.
Subsequent runs start in a few seconds.

### Build only (no run)

```
dotnet build
```

## How to Play

### Main menu

```
HEXA CORE DEFENSE
[1] 10-Stage Mode   — clear all 10 waves; ends with a Boss on Wave 10
[2] Infinite Mode   — endless cycle of waves 1–10; enemies grow each loop
Press 1 or 2 to begin   |   ESC to quit
```

### The grid

- Ring 0 (center, gold): the Core. Defend it.
- Rings 1–3 (teal-green gradient): the only cells where you can place
  units.
- Rings 4–7 (grey gradient): path that enemies walk through.
- Ring 8 (purple): enemy spawn zone.

### Phases

The game alternates between Rest (place / sell units, plan) and Wave
(enemies spawn, fight). During the Rest Phase, `Press SPACE to start
Wave N` is shown at the bottom of the screen.

### Controls

| Key | Where | What it does |
|-----|-------|--------------|
| `1` / `2` / `3` | Rest | Toggle placement mode for Archer / Shield / Mage |
| `Left-click` empty cell | Rest, placement mode | Place a unit (deducts gold) |
| `Left-click` a unit | Anywhere | Select the unit (shows stats in the right panel) |
| `S` | Rest, with a unit selected | Sell the selected unit (50% refund, floor) |
| `SPACE` | Rest | Start the next wave |
| `1` / `2` / `3` *or* click a card | CardPick | Pick that upgrade card |
| `R` | Victory / GameOver | Restart in the same mode |
| `M` | Victory / GameOver | Return to the main menu |
| `ESC` | Anywhere | Quit |

### Units

| Unit | Cost | HP | DMG | Range | CD | Synergy / Notes |
|------|------|----|-----|-------|----|------------------|
| Archer | 20 | 55 | 3 | 3 | 1.0 s | +50% DMG per adjacent Archer (up to 2) |
| Shield | 15 | 130 | 1 | 1 | 2.0 s | +6% max HP per adjacent Shield (up to 2). Aggro: enemies within 1 cell come attack it (T2 → 2 cells). |
| Mage | 30 | 25 | 6 | 5 | 2.5 s | No synergy. Slow, very high single-target damage. |

### Enemies

| Enemy | HP | DMG | Reward | Move | Notes |
|-------|----|-----|--------|------|-------|
| Grunt | 41 | 5 | 7 | 48 f | Standard. Red. |
| Runner | 25 | 4 | 10 | 24 f | Twice as fast as Grunt. Orange. |
| Boss | 590 | 8 | 58 | 72 f | Wave 10 only (and every 10th in Infinite). Hits a 4-cell rhombus AoE (front 100% / sides 55% / back 30%). Immune to knockback and stun. |

All numbers above are base stats and are scaled by the wave's
difficulty multiplier — see "Changes from the Proposal" item 9 for the
formula. They can also be edited in `config.yaml` without recompiling.

### Level-up cards (upgrades)

| Class | Tier I | Tier II | Tier III |
|-------|--------|---------|----------|
| Archer | DMG +1 | Range +1 | Every 10 s: 2× atk speed for 1.5 s |
| Shield | Max HP +20% | Aggro range → 2 cells | Attack knocks the target 1 cell back (not boss) |
| Mage   | DMG +2 | Atk speed +33% | Splash 50% damage to enemies within 1 cell |
| Core   | Max HP +15 | EMP pulse every 10 s (40 dmg) | EMP cd 15 s, also stuns 1.0 s |

Each level-up offers 3 random cards from the next available tiers
(only classes still below tier 3 contribute). A 10-Stage run typically
gets nine cards (level 10 just before the wave-10 boss); the remaining
three are obtainable in Infinite mode.

### Tweaking balance

Open `config.yaml` (next to the executable) and edit any value, then
re-run `dotnet run`. Useful keys: `starting_gold`, `core_hp`,
`archer_*`, `shield_*`, `mage_*`, `grunt_*`, `runner_*`, `boss_*`.
Lines starting with `#` and inline `# ...` comments are ignored.

## Project Structure

```
HexaCoreDefense/
├── HexaCoreDefense.fsproj   # .NET 10 / F# project file (Raylib-cs ref)
├── Program.fs               # the whole game (single-file)
├── config.yaml              # editable balance values
├── assets/                  # PNG sprites for units and enemies
│   ├── archer.png
│   ├── shield.png
│   ├── wizard.png
│   ├── grunt.png
│   ├── runner.png
│   └── boss.png
├── requirement_document.pdf # original proposal-stage requirements
├── .gitignore
└── README.md                # ← you are here
```

## Changes from the Proposal

Project specification §4.2 says: *"If you wish to change your
requirements document after your proposal submission, record the
changes in your README.md file and explain why those changes were
made."* This section is that change log. Together with the unchanged
items of `requirement_document.pdf`, it forms the **final amended
requirements** against which faithfulness should be evaluated.

There are two kinds of differences from the proposal:
- **(A) Amendments** — items where the proposal explicitly specified
  a value or behavior that the final game changes. The original
  wording is shown alongside the final implementation, with the reason
  for the change.
- **(B) Additions** — features the proposal did not specify at all.
  These do not contradict any proposal requirement; they extend the
  game without violating it.

A direct one-line-per-requirement checklist of the 18 PDF requirements
and their status is in **Proposal Requirements Checklist** further
down.

### (A) Amendments to proposal requirements

| # | Original (PDF req.) | Final implementation | Justification |
|---|---------------------|----------------------|---------------|
| A1 | 1280×720 window (req. 1) | 2560×1440 logical canvas (auto-scaled to a smaller window if the monitor is too small — game coords unchanged) | The 1280×720 window was sized for the original 91-cell grid; once the grid was rebalanced (A2), the window had to scale up to keep hex cells readable and to fit the additions to the right info panel (B9). Note the 2560×1440 figure is the *logical* canvas — on smaller monitors the actual window is shrunk uniformly so the game still fits any display. |
| A2 | Grid radius 0–5 (91 cells), placement rings 1–2, spawn ring 5 (req. 2) | Grid radius 0–8 (217 cells), placement rings 1–3, spawn ring 8 | Playtesting the proposal-sized grid showed enemies could not reach the Core: a single Archer at ring 1 with range 3 covered most of the map, and the game ended by wave 3 with no real player decisions. Enlarging the grid creates a meaningful enemy travel distance, makes Archer's range 3 a tradeoff (still useful but not all-covering), and gives Mage's range 5 room to matter. The extra placement ring (3) lets the player position behind a front line. |
| A3 | Starting gold 100 (req. 3) | Starting gold 250 (config default; editable in `config.yaml`) | At 100 gold with the original costs (req. 4: Shield 25 / Archer 20), the opening was forced: 5 archers or 4 shields, no remaining gold to react. Playtests showed every run starting identically. Raising to 250 makes the opening choice meaningful and leaves room for an emergency placement in the first few waves. |
| A4 | Shield cost 25, Archer cost 20, sell refund "10 gold for Archer, 12 for Shield" (req. 4, 7) | Shield cost 15 (sell 7), Archer cost 20 (sell 10), Mage 30 (sell 15 — from B1) | At cost 25 Shield was strictly worse than Archer for gold-per-DPS and players almost never bought one, defeating the synergy mechanic (req. 8 / A5). Reducing Shield to 15 made it a real choice: cheaper than Archer, lower DPS, but tanky and synergy-friendly. The sell refund formula (50% rounded down) is unchanged; the integer values shifted with the new costs. |
| A5 | Archer DMG `floor(4 × (1 + 0.25 × N))`; Shield max HP `floor(60 × (1 + 0.10 × N))`; N up to 6 (req. 8) | Archer +50% DMG per adjacent Archer, Shield +6% max HP per adjacent Shield, both **capped at the first 2 adjacent** (3rd+ adjacent grants nothing); base values changed (Archer DMG 3, Shield max HP 130) | Uncapped 6-stack synergy let a hexagonal Archer pyramid one-shot the boss. Capping at 2 keeps synergy strong but bounded; the per-neighbor bonus was raised (25%→50% Archer) to keep typical 2-neighbor stacks similar in power. The yellow active-synergy outline (req. 8) is preserved. |
| A6 | Grunt HP 23, DMG 4, reward 5; Runner HP 12, DMG 3, reward 7 (req. 10) | Grunt HP 41, DMG 5, reward 7; Runner HP 25, DMG 4, reward 10 (config defaults; tunable in `config.yaml` per B10) | The original numbers were calibrated to the original 91-cell grid and 2-unit roster. After A2 (bigger grid) and B1/B2 (Mage + Boss), enemy stats were rebalanced together with the new wave-scaling (A7). Spawn ratios and per-wave count (req. 9, 10) are unchanged. |
| A7 | Enemy stats constant across all waves (implicit in req. 10) | Per-wave multiplier `1.24^(b-1)` applied to HP and DMG (capped at b=8 for the wave-10 jobmobs; boss uses b=9). Infinite mode multiplies by 1.5× per completed loop on top. | Constant stats meant whichever 2 archers cleared wave 3 also cleared wave 10 — the 10-wave format had no actual progression. Exponential scaling makes each wave a different problem. The wave-10 jobmob dip exists so the player's attention can be on the boss (B2) rather than the swarm. |
| A8 | Enemies rendered as red/orange circles; req. 10 says "displayed as a red circle / orange circle" | Enemies and units rendered as PNG sprites from `assets/`; circles remain as the fallback when a file is missing | The circle rendering was a placeholder for a console-style game. PNG sprites (AI-generated, see LLM section) make readability and theming much better. The fallback path is kept so the game still runs without any of the PNG files. |
| A9 | BFS shortest-path computed once at spawn (req. 11) | Greedy per-step movement: each move, the enemy picks the in-grid neighbour with the smallest hex distance to its current goal (Core, or aggroing Shield) | Required by Shield's "aggro" behavior (also explicit in B7 Shield II). A frozen BFS path cannot re-target when the player places a Shield mid-wave; greedy stepping unifies "walk to Core" and "walk to Shield" with one rule. The "stop and attack a unit blocking the way" clause (req. 11) is preserved unchanged. |
| A10 | Enemy attack interval 60 frames for both kinds (req. 11, 12) | Per-kind attack interval: Grunt 60 f, Runner 38 f (fast attacker as well), Boss 60 f | A fixed 60-frame interval made Runners just "faster Grunts" — they sprinted in but then attacked at the same rate. Per-kind intervals give each enemy a distinct combat role. Frequency choices: Runner attacks ~58% faster than Grunt, matching its faster movement; Boss stays at 60 f because its damage is already huge. |
| A11 | Wave-clear bonus `N × 5` gold (req. 15) | Wave-clear bonus `12 + N × 3` gold; in Infinite mode the per-kill reward also scales with the difficulty multiplier | At N×5 the wave-1 bonus was 5 gold (useless), wave-10 bonus was 50 gold (a single Mage). Curve was too steep at top and too flat at bottom. The new `12 + 3N` gives a useful 15 gold for wave 1 and 42 for wave 10. The Infinite per-kill reward scaling is required because A7's per-loop 1.5× multiplier makes enemies tankier and the player needs proportional gold income to keep up. |
| A12 | End-screen `R` restarts the game (req. 17, 18) | End-screen `R` restarts in the same mode; `M` returns to the main menu | The main menu (B3) requires a way to return to it from end screens. `R`'s behavior is identical to the proposal (full state reset; restart from wave 1). `M` is purely additive and is mentioned on the end screen so the player knows about it. |

### (B) Additions not present in the proposal

| # | Addition | Why it was added |
|---|----------|------------------|
| B1 | Third unit kind: **Mage** (cost 30, HP 25, DMG 6, range 5, CD 2.5 s) | The level-up card system (B6) needed four classes for variety (Archer / Shield / Mage / Core). Mage occupies the "expensive, slow, very high single-target DMG" niche, distinct from Archer (fast cheap DPS) and Shield (tanky support). |
| B2 | Third enemy kind: **Boss** (HP 590, DMG 8, reward 58), appears as the last slot of every 10th wave | The proposal's wave 10 was just "more grunts/runners," with no climactic threat. The Boss provides a real win-condition: it has a 4-cell rhombus AoE attack with damage falloff (front 100% / sides 55% / back 30%) and is immune to knockback and stun, so the player must use their upgrades. |
| B3 | Start **menu** state with mode selection (`1` = 10-Stage, `2` = Infinite) | Required by B4 (the existence of a second mode). The menu is also useful as a "back to start" target — see A12. |
| B4 | **Infinite mode**: cycles waves 1–10 forever; per-loop stat multiplier ×1.5 | The 10-stage run is one-and-done. Infinite mode adds replay value while reusing the same wave/spawn/scaling code — only the per-loop multiplier and "no Victory condition" are new. The 1.5× was picked by playtest (5.59× and 2.0× were both too steep, 1.5× matches the player's intuitive read of the UI multiplier). |
| B5 | **Smooth interpolation** of enemy on-screen position between previous and current cells (over the move interval) | Cell-snap movement looked jerky once enemies were larger sprites (A8). The logic stays cell-based — interpolation is presentation-only — so it does not affect any cell-based combat rule. |
| B6 | **Projectiles and animations**: Archer arrow rectangles, Mage fireballs with explosion impacts; Shield and enemy lunge animations on attack | The proposal applied damage instantly with no visual indication. Adding projectiles and lunges makes hits readable; damage is still applied at fire-time (no in-flight collision logic), so the damage model is unchanged. |
| B7 | **Level / XP system** with **upgrade cards**: kills grant XP, level-up draws 3 cards from the next available tiers of the 4 classes (Archer / Shield / Mage / Core), player picks one to permanently strengthen that class. 9 cards in a typical 10-stage run; 12 total (3 tiers × 4 classes). | The proposal had no progression — once placed, an Archer never changed. The card system creates meaningful decisions every couple of waves and tightens the gold economy (upgrade an existing unit instead of replacing it). |
| B8 | **Core upgrades** as a fourth "class" in the card pool: Core I (max HP +15), Core II (EMP pulse every 10 s, 40 dmg in expanding ring), Core III (EMP cd 15 s, also stuns 1.0 s) | Lets the player choose defensive utility when offensive cards are less tempting. EMP is also a partial counter to swarm waves where placement alone isn't enough. |
| B9 | **UI extras**: top XP bar (`Lv N`, `XP x / y`), Boss HP bar shown when a Boss is alive, selected-unit detail in the right panel, tier readout (`Archer T#`, etc.), mode name, current enemy-stat multiplier | Each of these displays is a readout for a new system (B4, B7, B2). The proposal's minimum panel (wave / gold / core HP, req. 16) is preserved as a subset. |
| B10 | **`config.yaml`-driven balance**: starting gold, Core HP, and every unit/enemy base stat is loaded from `config.yaml` on startup, with built-in defaults as fallback | Made re-tuning practical during playtesting (edit-and-rerun without recompiling); also lets a reviewer experiment with the balance without touching the F# source. |
| B11 | Attack-interval display in **seconds** (e.g. `CD 2.0 s`) instead of frames | UI polish; the player should not have to remember "60 FPS" to interpret stat readouts. |
| B12 | When a new Shield is placed, adjacent existing Shields' current HP is **rescaled proportionally** to their new (synergy-increased) max HP | Without this, freshly placed Shields could display e.g. "165/174" even though they had been placed at full HP. Selling and re-placing a single Shield still produces a full-HP new unit (intended). |

### Proposal Requirements Checklist

Each numbered requirement from `requirement_document.pdf`, with its
status in the final game. "Implemented as written" means the proposal's
behavior is present verbatim. "Amended (Ax)" means the behavior is
present in the form documented in the (A) row referenced.

| Req. | Status | Notes |
|------|--------|-------|
| 1 | **Amended (A1)** | F#, .NET 10, Raylib-cs all as written; 60 FPS preserved; window changed |
| 2 | **Amended (A2)** | Larger grid; same left-grid / right-panel layout; same ring → region mapping (Core / placement / path / spawn) |
| 3 | Partly amended (A3 — gold only) | Core HP 100/100, wave 1/10, Rest Phase, `Press SPACE to start Wave [N]` prompt: implemented as written |
| 4 | Partly amended (A4 — Shield cost only) | Archer cost 20 as written; `1`/`2` mode toggles as written (now also `3` for B1) |
| 5 | Implemented as written | Click empty cell at radius 1–3 (3 added per A2) places a unit and deducts gold; insufficient gold or invalid cell is ignored |
| 6 | Implemented as written | White outline on selection; panel shows kind, HP, DMG, range, attack interval, synergy info, sell price (interval is now in seconds per B11) |
| 7 | Implemented as written | `S` removes selected unit; 50% refund rounded down (now 10 / 7 / 15 due to A4 + B1) |
| 8 | **Amended (A5)** | Same yellow synergy outline (RGB 255, 255, 0); formula changed |
| 9 | Implemented as written | `SPACE` starts the wave; `5 + 2N` enemies; 60-frame spawn interval; first enemy spawns immediately at a random spawn-zone cell (plus B2 Boss as +1 every 10th wave) |
| 10 | **Amended (A6, A7, A8)** | Spawn ratios as written (100% / 70-30 / 50-50); stats and rendering changed; Boss added (B2) |
| 11 | **Amended (A9, A10)** | Greedy movement instead of BFS; per-kind attack interval; "stops at unit and attacks every interval" clause preserved |
| 12 | Implemented as written | Enemy adjacent to Core stays and attacks the Core every attack interval (interval now per-kind per A10) |
| 13 | Implemented as written | Each frame each unit picks the in-range living enemy closest to Core (ties broken by earliest spawn) and shoots at its attack interval; ranges (Archer 3, Shield 1) preserved; synergy-adjusted damage applied (A5 formula) |
| 14 | Implemented as written | HP ≤ 0 removes immediately; kill reward gold granted on death |
| 15 | **Amended (A11)** | Wave-clear bonus formula changed; rest of behavior (clear when all spawned and all dead → +1 wave → Rest Phase) as written |
| 16 | Implemented as written | Right panel shows `Wave: N / 10`, `Gold: X`, `Core HP: X / 100` (red when ≤30), current phase, current placement mode — all preserved as a subset; additions per B9 |
| 17 | Implemented as written | `GAME OVER - Reached Wave [N]` shown when Core HP ≤ 0; `VICTORY! All 10 waves cleared.` shown on 10-Stage wave 10 clear; `R` resets and restarts (now also `M` per A12) |
| 18 | Implemented as written | Placement / selling / unit-selection / `SPACE` are Rest-phase only; `R` only on end screens; `ESC` quits from any state (the proposal's "ignored during wave" was kept — except that unit-selection during Wave is now allowed read-only for info, which does not affect game state) |

### Summary

Every numbered proposal requirement (1–18) is present in the final
game in the form documented above. Amendments are tracked in table
(A) with concrete justifications; additions in table (B) extend the
game without contradicting any proposal requirement. Nothing from the
proposal was removed.

## Use of LLM (required disclosure per project spec §7)

I used an AI assistant during development. The game design — modes,
units, unit roles, synergy mechanic, the upgrade-card system, the boss
AoE shape, the difficulty curve and every balance number — is mine,
and I wrote this README and the requirements document myself. The AI
was used as a coding partner: I described what I wanted (in Korean and
English), it produced F# code, I read the diffs, ran the game between
rounds, decided what needed to change, and prompted accordingly. I
also reviewed and edited parts of the F# code directly when the
generated code was close but not what I wanted — small tweaks to
constants, UI strings, color values, and a couple of branches in the
input-handling block.

### What I used the AI for

- Translating my design / behavior descriptions into F# code. I had
  used F# in coursework before, but this was my first time using the
  Raylib game library, so I leaned on the AI for unfamiliar API.
- Looking up Raylib (Raylib-cs binding) functions — `LoadTexture` /
  `DrawTexturePro` for rotated sprites, `DrawRectanglePro` for the
  arrow projectile, `DrawPoly` for hex fills, and the
  `CBool.op_Implicit` conversion that Raylib-cs requires for its
  `bool`-returning calls.
- Hex math — converting between flat-top cube coordinates and pixel
  coordinates, the `cubeRound` rounding routine, and computing the
  4-cell rhombus shape used for the boss's AoE.
- Mechanical refactoring — every time I changed a mechanic (e.g.
  replacing BFS path-following with greedy step-by-step movement, or
  adding a `PrevCell` field to the `Enemy` record), several call sites
  needed updating to compile. The AI handled these mechanical edits
  faster than I could.
- Generating the unit and enemy sprite images themselves. The PNG
  files in `assets/` (archer, shield, wizard, grunt, runner, boss)
  were produced with an AI image generator and then dropped into the
  project; the in-game sprite-loading code uses them as-is via
  `LoadTexture`.

### What I had to manually correct or re-prompt

- Adding a field to an F# record without updating every construction
  site. When I asked the AI to add `MaxHP`, `Damage`, and `Reward`
  fields to the `Enemy` record (so each enemy could bake its
  difficulty-scaled stats at spawn time), the first attempt added the
  fields but missed at least one record-construction site. The build
  failed with `No assignment given for field`. I had to ask it to grep
  for the constructor and fix every site. The same kind of mistake
  happened across at least four separate refactors (`PrevCell`,
  `FacingDeg`, `LungeFrames`, `StunFrames`, the boss-AoE typing
  change).
- Balance numbers. Every balance pass took several rounds of
  prompting. The AI's initial guess was almost always wrong — for
  example, my first prompt for "infinite mode that gets harder per
  loop" returned a `+30% per loop` additive bonus, which actually made
  wave 11 *weaker* than wave 10. The next attempt swung the other way
  to `5.59× per loop`, making wave 11 a sudden 8× difficulty spike.
  The AI could compute the math correctly, but only I could decide
  whether the resulting curve felt good. The same back-and-forth
  happened for archer damage (4 → 2 → 1 → 3), shield HP, mage cooldown,
  XP thresholds, and the final infinite-mode loop bonus (5.59 → 2.0 →
  1.5).
- The "shield with stale HP" bug. After fully upgrading Shield and
  re-placing some, I noticed a freshly placed shield showed e.g.
  "165/174" instead of "174/174". The AI's first reading was that the
  code was correct (the new unit's HP *was* set to its new effective
  max). The actual bug was that *adjacent existing shields* didn't
  have their HP rescaled when their max grew from the new neighbour's
  synergy. I had to point this out, and then explain a second time
  that "selling and re-placing should fully heal" is intended (so the
  proportional scaling needed to go on *other* shields, not on the new
  one). It took two rounds of clarification.
- Debug output left behind. The AI left a `printfn "Spawned ..."` in
  the enemy-spawn function, which spammed the terminal during play. I
  had to ask it to remove that line.
- UI strings. The first version displayed the attack interval as
  `"CD 120f"` (frames) — a developer's notation, not a player's. I
  had to point this out and ask for seconds.

### What the AI was not able to do well

The single thing the AI was consistently bad at was judging whether a
piece of balance or UX felt good without my running the game in
between. It could write any curve I described, but it could not tell
me whether wave 12 at 9× difficulty was acceptable. Every balance
change involved at least one round where I played the build, noticed
the actual problem (gold piling up, wave 11 too weak, boss too slow,
XP cost too high), reported it specifically, and asked for a targeted
fix. The AI's first guesses at "reasonable" numbers (starting gold,
XP thresholds, the per-loop multiplier) were sometimes off by a factor
of 10.

It also tended to over-engineer when not stopped. Without explicit
instruction it would add fallbacks, retry loops, or "future-proofing"
code for things that could not happen. A typical example: when adding
the per-loop bonus, its first version split the formula into three
helper functions across two layers of indirection; I asked for the
single-line version that ended up in `Program.fs`.

Finally, it was poor at noticing inconsistencies between what I had
just said and what was already in the codebase. I had to manually
spot-check that older comments and strings matched the new behavior
after each refactor.

The final code, every design choice, this README, and the requirements
document are my responsibility.
