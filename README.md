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

The full requirements specification is in `requirement_document.pdf`
in this folder. Differences from the proposal-stage requirements (and
the reasons for each change) are listed at the bottom of this file
under "Changes from the Proposal".

## Gameplay Demo

A short gameplay video is here:

`<YOUTUBE_LINK_HERE>`

(Replace this placeholder with the actual YouTube URL once the video
is uploaded.)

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

The proposal `requirement_document.pdf` (in this folder) described a
smaller scope. The final game is significantly larger, but every
change was driven by a concrete reason — usually playtesting (the
proposal balance was either trivially easy or trivially hard) or a
feature that did not feel good in practice once tried.

| # | Original requirement | Final implementation | Justification |
|---|----------------------|----------------------|---------------|
| 1 | 1280×720 window (req. 1) | 2560×1440 window | The proposal grid had 91 cells (radius 5); after playtesting we needed more room to make placement feel tactical. Increasing to radius 8 (217 cells) only made sense with a larger window. The right info panel also grew to display the level / XP / boss bar and the upgrade tiers. |
| 2 | Grid radius 0–5 (91 cells), placement rings 1–2, spawn ring 5 (req. 2) | Radius 0–8 (217 cells), placement rings 1–3, spawn ring 8 | Same reason — the small map made shield walls trivial and the game finished too fast. A bigger map makes the archer's range and the mage's range both meaningful, and enemies travel long enough to be killed before reaching the core. |
| 3 | 2 unit kinds: Archer, Shield (req. 4, 5) | 3 unit kinds: Archer, Shield, Mage | A third class was added so the level-up cards have meaningful choice across four classes (Archer / Shield / Mage / Core). With only Archer and Shield, upgrade picks were trivial. The Mage occupies the "expensive, very high DMG, slow" niche. |
| 4 | Starting gold 100; Shield costs 25, Archer 20 (req. 3, 4) | Starting gold 250 (config); Shield 15, Archer 20, Mage 30 | The original numbers made the early game punishing without ever feeling difficult later — players got 1 archer and held until wave 4. Increasing starting gold and dropping the Shield cost made early defense possible; the new Mage's high cost (30) preserves the gold-as-resource tension. |
| 5 | Archer synergy `floor(4 × (1 + 0.25 × N))` DMG; Shield synergy `floor(60 × (1 + 0.10 × N))` HP; uncapped (up to 6 adjacent) (req. 8) | Archer +50% DMG per adjacent, Shield +6% max HP per adjacent, both capped at the first 2 adjacent | Uncapped 6-stack synergy let an archer pyramid one-shot bosses. The cap of 2 keeps the synergy meaningful without scaling out of control. The archer bonus per neighbour was increased to compensate for the cap. |
| 6 | Grunt HP 23, DMG 4, reward 5; Runner HP 12, DMG 3, reward 7 (req. 10) | Grunt HP 41, DMG 5, reward 7; Runner HP 25, DMG 4, reward 10 | Stats were rebalanced together with the new bigger map, more unit kinds, exponential wave scaling, and the level-up system. The numbers are now externalized to `config.yaml` so they can be re-tuned without recompiling. |
| 7 | No Boss enemy | Boss enemy (HP 590, DMG 8, reward 58) appears as the last slot of every 10th wave | The proposal's wave 10 was just "more grunts and runners," which made the climactic wave feel anticlimactic. The Boss gives wave 10 a distinct final-wave threat with mechanics (4-cell rhombus AoE with damage falloff, knockback / stun immunity, large HP) that force the player to use their upgrades. |
| 8 | One mode (10 waves → Victory) | Two modes: 10-Stage (Victory after wave 10) and Infinite (loops 1–10, +1.5× stats per loop) | The 10-stage run is over once mastered. Infinite mode gives long-term replay value while reusing the same wave / spawn / scaling code — the only added piece is the per-loop multiplier. |
| 9 | Enemy stats constant across waves (req. 10 has fixed Grunt/Runner stats) | Enemy HP and DMG scale as `1.24^(b-1)` per wave inside a loop (capped at b=8 for wave-10 jobmobs; boss uses b=9). Infinite mode multiplies by 1.5× per loop on top of that. | A flat-stat ten-wave run is over by wave 3 once the player has two archers. Exponential scaling forces continuous adaptation. The wave-10 jobmob dip exists so the player can focus on the boss rather than the swarm. The per-loop 1.5× was chosen by playtest (5.59× was too brutal, 2.0× too steep, 1.5× lined up with the player's intuitive read of the UI multiplier). |
| 10 | BFS shortest-path movement computed once at spawn (req. 11) | Greedy per-step movement (each move, pick the in-grid neighbour with smallest hex distance to the goal) | The fixed BFS path could not handle shield aggro. With aggro (and tier-2 aggro range), enemies need to re-target dynamically — greedy stepping handles both "walk toward core" and "walk toward an aggroing shield" with one mechanism. Greedy also lets the boss naturally route around shield walls instead of getting stuck. |
| 11 | Snap-to-cell movement | Smooth interpolation between previous and current cells | Snapping looked jerky once enemies were larger sprites. Storing `PrevCell` and lerping over the move interval keeps the logic cell-based but presentation smooth. |
| 12 | Instant damage on attack (no projectiles, no animations) | Archers fire arrow rectangles, Mages fire fireballs with an explosion impact; Shields and enemies play a short lunge animation on attack | The proposal looked static — nothing on the screen moved between cell-snaps. Adding projectiles and lunges made hits readable without changing the damage model (damage is still applied at fire-time; the visuals are decorative). |
| 13 | Units rendered as colored circles (req. 10) | Units and enemies rendered as PNG sprites loaded from `assets/`, falling back to circles if a file is missing | I wanted the game to look more like a real tower defense. The fallback path is kept so the project still runs if a PNG is missing or fails to load. |
| 14 | Enemy attack period fixed at 60 frames (req. 11, 12) | Enemy attack interval differs by kind: Grunt 60 f, Runner 38 f (fast-attacker as well), Boss 60 f; enemies also have a "lunge" animation on attack | A single fixed 60-frame attack period made every enemy feel the same. Per-kind intervals (especially making Runners hit fast) give each enemy a distinct role beyond just HP and move speed. |
| 15 | No level / XP system | XP per kill, level-up cards with 4 classes × 3 tiers each (Archer / Shield / Mage / Core), 9 cards picked in a typical 10-stage run | The proposal had no progression — once an Archer was placed, nothing about it changed. The card system gives the player a meaningful pick every couple of waves and tightens the gold economy (you keep the same units longer and upgrade them instead of replacing). |
| 16 | No Core upgrades | Core tier cards (max HP, EMP pulse, EMP stun) | Treating the Core as a fourth "class" lets the player buy defensive utility when offensive cards aren't tempting. The EMP is also a partial counter to swarm waves where placement alone isn't enough. |
| 17 | Wave-clear bonus `N × 5` gold (req. 15) | `12 + N × 3` gold + per-kill reward scaling | The original formula gave too little gold mid-late game (wave 5 = 25 gold ≈ a single shield). The new formula keeps early waves cheap (`12+3=15` for wave 1) while still scaling. Per-kill reward also scales in Infinite mode so players can afford units against tougher enemies. |
| 18 | UI: only wave / gold / core HP on the right panel (req. 16) | Adds top XP bar with `Lv` and `XP x/y`, Boss HP bar (when boss alive), selected-unit info, tier readout, mode name, and the current stat multiplier | The new systems (modes, levels, tiers, scaling, boss) each needed visible feedback or the player couldn't plan around them. |
| 19 | All balance values hardcoded | `config.yaml` loaded on startup with sensible fallbacks | I re-tuned numbers many times during development. A single edit-and-rerun file made this practical and lets reviewers experiment too. |
| 20 | Attack interval displayed as frames (e.g. "CD 120f") | Displayed in seconds (e.g. "CD 2.0 s") | "120f" required the reader to remember the game is 60 FPS. Seconds are immediately readable. |
| 21 | Shield current HP not updated when synergy raises its max via a new neighbour | When a new shield is placed, adjacent existing shields' current HP is scaled proportionally to the new max (preserves HP ratio) | Without this, freshly placed shields could show e.g. "165/174" even though they had just been placed. Selling and re-placing a single unit still gives a full-HP new unit (intended healing mechanic). |
| 22 | Game state: `Playing / Victory / GameOver` only | Adds `Menu` and `CardPick` states; restart split into `R` (same mode) and `M` (main menu) (req. 17) | Required by the two-mode start menu and the level-up card flow. The other end-screen behavior is preserved. |

### Requirements that were planned and are implemented

All proposal requirements that survived rebalancing are implemented in
the current build — placement-only-in-rings-1-to-3 (now rings 1-3
instead of 1-2 per item 2 above), left-click to place / select, `S` to
sell with 50% refund, `SPACE` to start a wave, `R` from the end screens
(now also `M` per item 22), `ESC` to quit, enemy-blocks-unit-then-attacks
behavior, core-takes-damage, yellow synergy outline, white selection
outline, red Core HP text when HP ≤ 30, and `GAME OVER - Reached Wave
[N]` / `VICTORY! All 10 waves cleared.` end-screen messages.

### Requirements that were planned and are not implemented

None. Every behavior listed in the original proposal is present in the
final game, only with the changed numbers / scope listed in the table
above.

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
