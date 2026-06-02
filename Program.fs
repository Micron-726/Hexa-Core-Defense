module HexaCoreDefense.Program

open System
open Raylib_cs

// ---------- Window / layout constants ----------
// The game always draws into a 2560x1440 *logical* canvas (so all game
// coordinates stay constant). At startup we measure the monitor and, if
// 2560x1440 doesn't fit, we shrink the actual on-screen window and use a
// RenderTexture to scale the logical canvas down to it.
let screenWidth = 2560
let screenHeight = 1440
let gridCenterX = 880.0f
let gridCenterY = 720.0f
let hexSize = 48.0f      // outer (circumscribed) radius, flat-top
let gridRadius = 8       // rings 0..8 inclusive => 217 cells

// Filled in at startup once the monitor size is known.
let mutable actualWindowWidth = screenWidth
let mutable actualWindowHeight = screenHeight

// ---------- Balance config (loaded from config.yaml on startup) ----------
type BalanceConfig = {
    StartingGold: int
    CoreHP: int
    ArcherCost: int
    ArcherHP: int
    ArcherDamage: int
    ArcherRange: int
    ArcherSynergyBonus: float         // bonus damage per adjacent unit (first 4)
    ArcherSynergyBonusReduced: float  // reduced bonus per adjacent unit beyond 4
    ShieldCost: int
    ShieldHP: int
    ShieldDamage: int
    ShieldRange: int
    ShieldSynergyBonus: float         // bonus max-HP per adjacent unit (first 2)
    ShieldSynergyBonusReduced: float  // reduced bonus per adjacent unit beyond 2
    MageCost: int
    MageHP: int
    MageDamage: int
    MageRange: int
    MageAttackInterval: int
    GruntHP: int
    GruntDamage: int
    GruntReward: int
    RunnerHP: int
    RunnerDamage: int
    RunnerReward: int
    BossHP: int
    BossDamage: int
    BossReward: int
}

// v0.9 defaults: used when config.yaml is missing or a key is absent.
let defaultBalance = {
    StartingGold        = 200
    CoreHP              = 100
    ArcherCost                = 20
    ArcherHP                  = 55
    ArcherDamage              = 3
    ArcherRange               = 3
    ArcherSynergyBonus        = 0.50
    ArcherSynergyBonusReduced = 0.00
    ShieldCost                = 15
    ShieldHP                  = 130
    ShieldDamage              = 1
    ShieldRange               = 1
    ShieldSynergyBonus        = 0.06
    ShieldSynergyBonusReduced = 0.00
    MageCost            = 30
    MageHP              = 25
    MageDamage          = 6
    MageRange           = 5
    MageAttackInterval  = 150
    GruntHP             = 41
    GruntDamage         = 5
    GruntReward         = 7
    RunnerHP            = 25
    RunnerDamage        = 4
    RunnerReward        = 10
    BossHP              = 590
    BossDamage          = 8
    BossReward          = 58
}

let mutable balance = defaultBalance

// Tiny key/value parser for a flat YAML-ish config:
//   * one entry per line in `key: value` form
//   * lines beginning with '#' or empty lines are ignored
//   * inline `# ...` comments are stripped from values
let parseConfigFile (path: string) : Map<string, string> =
    if not (System.IO.File.Exists path) then Map.empty
    else
        System.IO.File.ReadAllLines path
        |> Array.choose (fun raw ->
            let line = raw.Trim()
            if line = "" || line.StartsWith("#") then None
            else
                let idx = line.IndexOf(':')
                if idx < 0 then None
                else
                    let k = line.Substring(0, idx).Trim()
                    let mutable v = line.Substring(idx + 1).Trim()
                    let cIdx = v.IndexOf('#')
                    if cIdx >= 0 then v <- v.Substring(0, cIdx).Trim()
                    if k = "" || v = "" then None else Some (k, v))
        |> Map.ofArray

let cfgInt   (m: Map<string,string>) (k: string) (d: int)   =
    match Map.tryFind k m with
    | Some v -> match System.Int32.TryParse v with true, n -> n | _ -> d
    | None -> d
let cfgFloat (m: Map<string,string>) (k: string) (d: float) =
    match Map.tryFind k m with
    | Some v ->
        match System.Double.TryParse(v, System.Globalization.NumberStyles.Float,
                                     System.Globalization.CultureInfo.InvariantCulture) with
        | true, n -> n
        | _ -> d
    | None -> d

// Try a few candidate paths so it works whether `dotnet run` runs from the
// project dir or from bin/Debug/net10.0.
let loadBalance () : BalanceConfig =
    let candidates =
        [ "config.yaml"
          System.IO.Path.Combine("..", "..", "..", "config.yaml") ]
    let path = candidates |> List.tryFind System.IO.File.Exists
    match path with
    | None ->
        printfn "[balance] config.yaml not found — using built-in defaults."
        defaultBalance
    | Some p ->
        let m = parseConfigFile p
        let cfg = {
            StartingGold        = cfgInt   m "starting_gold"             defaultBalance.StartingGold
            CoreHP              = cfgInt   m "core_hp"                   defaultBalance.CoreHP
            ArcherCost          = cfgInt   m "archer_cost"               defaultBalance.ArcherCost
            ArcherHP            = cfgInt   m "archer_hp"                 defaultBalance.ArcherHP
            ArcherDamage        = cfgInt   m "archer_damage"             defaultBalance.ArcherDamage
            ArcherRange         = cfgInt   m "archer_range"              defaultBalance.ArcherRange
            ArcherSynergyBonus  = cfgFloat m "archer_synergy_damage_bonus" defaultBalance.ArcherSynergyBonus
            ArcherSynergyBonusReduced = cfgFloat m "archer_synergy_damage_bonus_reduced" defaultBalance.ArcherSynergyBonusReduced
            ShieldCost          = cfgInt   m "shield_cost"               defaultBalance.ShieldCost
            ShieldHP            = cfgInt   m "shield_hp"                 defaultBalance.ShieldHP
            ShieldDamage        = cfgInt   m "shield_damage"             defaultBalance.ShieldDamage
            ShieldRange         = cfgInt   m "shield_range"              defaultBalance.ShieldRange
            ShieldSynergyBonus  = cfgFloat m "shield_synergy_hp_bonus"   defaultBalance.ShieldSynergyBonus
            ShieldSynergyBonusReduced = cfgFloat m "shield_synergy_hp_bonus_reduced" defaultBalance.ShieldSynergyBonusReduced
            MageCost            = cfgInt   m "mage_cost"                 defaultBalance.MageCost
            MageHP              = cfgInt   m "mage_hp"                   defaultBalance.MageHP
            MageDamage          = cfgInt   m "mage_damage"               defaultBalance.MageDamage
            MageRange           = cfgInt   m "mage_range"                defaultBalance.MageRange
            MageAttackInterval  = cfgInt   m "mage_attack_interval"      defaultBalance.MageAttackInterval
            GruntHP             = cfgInt   m "grunt_hp"                  defaultBalance.GruntHP
            GruntDamage         = cfgInt   m "grunt_damage"              defaultBalance.GruntDamage
            GruntReward         = cfgInt   m "grunt_reward"              defaultBalance.GruntReward
            RunnerHP            = cfgInt   m "runner_hp"                 defaultBalance.RunnerHP
            RunnerDamage        = cfgInt   m "runner_damage"             defaultBalance.RunnerDamage
            RunnerReward        = cfgInt   m "runner_reward"             defaultBalance.RunnerReward
            BossHP              = cfgInt   m "boss_hp"                   defaultBalance.BossHP
            BossDamage          = cfgInt   m "boss_damage"               defaultBalance.BossDamage
            BossReward          = cfgInt   m "boss_reward"               defaultBalance.BossReward
        }
        printfn "[balance] loaded %s — gold=%d archer=(%d/%d/%d, +%.0f%%) shield=(%d/%d/%d, +%.0f%%) grunt=(%d/%d, %d) runner=(%d/%d, %d) boss=(%d/%d, %d)"
            p cfg.StartingGold
            cfg.ArcherCost cfg.ArcherHP cfg.ArcherDamage (cfg.ArcherSynergyBonus * 100.0)
            cfg.ShieldCost cfg.ShieldHP cfg.ShieldDamage (cfg.ShieldSynergyBonus * 100.0)
            cfg.GruntHP cfg.GruntDamage cfg.GruntReward
            cfg.RunnerHP cfg.RunnerDamage cfg.RunnerReward
            cfg.BossHP cfg.BossDamage cfg.BossReward
        cfg

// ---------- Cube coordinates ----------
type Hex = { Q: int; R: int; S: int }

let mkHex q r =
    { Q = q; R = r; S = -q - r }

let hexDistance (a: Hex) (b: Hex) =
    max (max (abs (a.Q - b.Q)) (abs (a.R - b.R))) (abs (a.S - b.S))

// All hex cells within radius N of origin (cube coords)
let generateGrid (radius: int) : Hex list =
    [ for q in -radius .. radius do
        let rMin = max -radius (-q - radius)
        let rMax = min radius (-q + radius)
        for r in rMin .. rMax do
            yield mkHex q r ]

// ---------- Cube -> pixel (flat-top) ----------
// Reference: https://www.redblobgames.com/grids/hexagons/
// Flat-top: x = size * 3/2 * q
//           y = size * (sqrt(3)/2 * q + sqrt(3) * r)
let sqrt3 = sqrt 3.0 |> float32

let hexToPixel (h: Hex) : float32 * float32 =
    let x = hexSize * 1.5f * float32 h.Q
    let y = hexSize * (sqrt3 / 2.0f * float32 h.Q + sqrt3 * float32 h.R)
    (gridCenterX + x, gridCenterY + y)

// Pixel -> fractional cube (flat-top inverse of hexToPixel).
// q = (2/3) * x / size
// r = (-1/3 * x + sqrt(3)/3 * y) / size
let pixelToFractional (px: float32) (py: float32) : float * float * float =
    let x = float (px - gridCenterX)
    let y = float (py - gridCenterY)
    let size = float hexSize
    let q = (2.0 / 3.0) * x / size
    let r = (-1.0 / 3.0 * x + sqrt 3.0 / 3.0 * y) / size
    let s = -q - r
    (q, r, s)

// Round fractional cube coords to nearest integer cube cell.
let cubeRound (qf: float) (rf: float) (sf: float) : Hex =
    let mutable q = round qf
    let mutable r = round rf
    let mutable s = round sf
    let dq = abs (q - qf)
    let dr = abs (r - rf)
    let ds = abs (s - sf)
    if dq > dr && dq > ds then q <- -r - s
    elif dr > ds then r <- -q - s
    else s <- -q - r
    mkHex (int q) (int r)

let pixelToHex (px: float32) (py: float32) : Hex =
    let qf, rf, sf = pixelToFractional px py
    cubeRound qf rf sf

// ---------- Region classification by ring index ----------
// ring 0       : Core
// ring 1..3    : Placement (friendly units can be placed here)
// ring 4..7    : Path (enemies walk through, no placement)
// ring gridRadius (8) : Spawn zone
let placementMaxRing = 3
let spawnRing = gridRadius

let isPlaceableCell (h: Hex) =
    let r = hexDistance h (mkHex 0 0)
    r >= 1 && r <= placementMaxRing

let fillColorOf (h: Hex) : Color =
    let r = hexDistance h (mkHex 0 0)
    if r = 0 then
        Color(255uy, 215uy, 0uy, 255uy)                       // core: gold
    elif r <= placementMaxRing then
        // Placement rings: soft teal-green gradient to stand out as friendly zone.
        // ring 1 brightest (R=120, G=210, B=170), darker outward.
        let g = byte (210 - (r - 1) * 20)
        let b = byte (170 - (r - 1) * 15)
        Color(120uy, g, b, 255uy)
    elif r < spawnRing then
        // Path rings: mid grey gradient (160 -> 115).
        let v = byte (160 - (r - (placementMaxRing + 1)) * 15)
        Color(v, v, v, 255uy)
    else
        Color(90uy, 60uy, 120uy, 255uy)                       // spawn: dark purple

// ---------- Hex polygon ----------
// Flat-top hex corner i (i=0..5): angle = 60° * i  (in degrees)
let hexCorners (cx: float32) (cy: float32) : System.Numerics.Vector2[] =
    [| for i in 0 .. 5 ->
        let angleDeg = 60.0f * float32 i
        let angleRad = angleDeg * MathF.PI / 180.0f
        System.Numerics.Vector2(
            cx + hexSize * MathF.Cos angleRad,
            cy + hexSize * MathF.Sin angleRad) |]

let drawHex (cell: Hex) =
    let cx, cy = hexToPixel cell
    let corners = hexCorners cx cy
    Raylib.DrawPoly(
        System.Numerics.Vector2(cx, cy),
        6,
        hexSize,
        0.0f,
        fillColorOf cell)
    for i in 0 .. 5 do
        let p1 = corners.[i]
        let p2 = corners.[(i + 1) % 6]
        Raylib.DrawLineEx(p1, p2, 1.0f, Color(60uy, 60uy, 60uy, 255uy))

let drawHexOutline (cell: Hex) (thickness: float32) (color: Color) =
    let cx, cy = hexToPixel cell
    let corners = hexCorners cx cy
    for i in 0 .. 5 do
        let p1 = corners.[i]
        let p2 = corners.[(i + 1) % 6]
        Raylib.DrawLineEx(p1, p2, thickness, color)

// ---------- Neighbors + BFS ----------
// Six cube directions (flat-top neighbor offsets are the same as pointy-top).
let cubeDirections =
    [| mkHex  1  0
       mkHex  1 -1
       mkHex  0 -1
       mkHex -1  0
       mkHex -1  1
       mkHex  0  1 |]

let neighbors (h: Hex) : Hex[] =
    cubeDirections |> Array.map (fun d -> mkHex (h.Q + d.Q) (h.R + d.R))

// Boss area attack: a 4-cell rhombus extending from `targetCell` away from
// `fromCell`. Shape (in the attack direction d):
//   targetCell ; targetCell+e1 ; targetCell+e2 ; targetCell+d
// where e1/e2 are d rotated +-60deg and e1+e2 = d. So it's a 1-2-1 diamond
// that lets the boss hit units standing BEHIND whatever it is attacking.
// Each cell is paired with a damage fraction — the shockwave weakens with
// distance: front 100%, mid sides 55%, far cell 30%.
let bossAoeCells (fromCell: Hex) (targetCell: Hex) : (Hex * float)[] =
    let dq = targetCell.Q - fromCell.Q
    let dr = targetCell.R - fromCell.R
    match cubeDirections |> Array.tryFindIndex (fun c -> c.Q = dq && c.R = dr) with
    | None -> [| (targetCell, 1.0) |]
    | Some di ->
        let off (i: int) = cubeDirections.[((i % 6) + 6) % 6]
        let add (a: Hex) (b: Hex) = mkHex (a.Q + b.Q) (a.R + b.R)
        [| (targetCell, 1.0)
           (add targetCell (off (di + 1)), 0.55)
           (add targetCell (off (di + 5)), 0.55)
           (add targetCell (off di), 0.30) |]

// BFS from start to goal across cells in `cells`. Returns the path
// including start and goal (or empty if unreachable).
let bfsPath (cells: Set<Hex>) (start: Hex) (goal: Hex) : Hex list =
    if start = goal then [ start ]
    else
        let parent = System.Collections.Generic.Dictionary<Hex, Hex>()
        let visited = System.Collections.Generic.HashSet<Hex>()
        let queue = System.Collections.Generic.Queue<Hex>()
        visited.Add(start) |> ignore
        queue.Enqueue(start)
        let mutable found = false
        while not found && queue.Count > 0 do
            let cur = queue.Dequeue()
            if cur = goal then found <- true
            else
                for nb in neighbors cur do
                    if Set.contains nb cells && not (visited.Contains nb) then
                        visited.Add(nb) |> ignore
                        parent.[nb] <- cur
                        queue.Enqueue(nb)
        if not found then []
        else
            let rec walk acc node =
                if node = start then start :: acc
                else walk (node :: acc) parent.[node]
            walk [] goal

// ---------- Enemy ----------
type EnemyKind = Grunt | Runner | Boss

// Enemies use greedy movement: each step they walk to the neighbouring cell
// closest to their goal (the core, or an aggroing shield). PrevCell holds the
// cell they just left, for smooth render interpolation.
type Enemy = {
    mutable Cell: Hex
    mutable PrevCell: Hex
    Kind: EnemyKind
    mutable LastMoveFrame: int
    mutable LastAttackFrame: int
    mutable HP: int
    MaxHP: int             // baked at spawn (for HP bars)
    Damage: int            // baked at spawn (base * stat-mult)
    Reward: int            // baked at spawn (base * stat-mult)
    SpawnFrame: int
    mutable StunFrames: int   // > 0 = cannot move/attack this frame
    mutable LungeFrames: int  // attack-lunge animation counter
    mutable LungeDX: float32  // normalized lunge direction
    mutable LungeDY: float32
}

// Enemy attack-lunge animation (same idea as the shield's lunge).
let enemyLungePeakFrames = 18
let enemyLungeMaxPx = 20.0f

let enemyMaxHP kind =
    match kind with
    | Grunt  -> balance.GruntHP
    | Runner -> balance.RunnerHP
    | Boss   -> balance.BossHP

let enemyDamage kind =
    match kind with
    | Grunt  -> balance.GruntDamage
    | Runner -> balance.RunnerDamage
    | Boss   -> balance.BossDamage

let enemyMoveInterval kind =
    match kind with
    | Grunt  -> 48
    | Runner -> 24
    | Boss   -> 72    // boss moves slower than the rest

let enemyAttackInterval kind =
    match kind with
    | Grunt  -> 60
    | Runner -> 38   // fast mover, fast attacker
    | Boss   -> 60

let enemyReward kind =
    match kind with
    | Grunt  -> balance.GruntReward
    | Runner -> balance.RunnerReward
    | Boss   -> balance.BossReward

let enemyColor kind =
    match kind with
    | Grunt  -> Color(200uy, 60uy, 60uy, 255uy)    // red
    | Runner -> Color(230uy, 140uy, 40uy, 255uy)   // orange
    | Boss   -> Color(150uy, 30uy, 180uy, 255uy)   // dark purple

// Enemy sprites (loaded at startup; fall back to circles if missing).
let mutable gruntTexture = Texture2D()
let mutable hasGruntTexture = false
let mutable runnerTexture = Texture2D()
let mutable hasRunnerTexture = false
let mutable bossTexture = Texture2D()
let mutable hasBossTexture = false

let drawEnemyAt (e: Enemy) (bx: float32) (by: float32) =
    // Attack-lunge offset: bump toward the lunge direction (0 -> peak -> 0).
    let cx, cy =
        if e.LungeFrames > 0 then
            let t = float32 (enemyLungePeakFrames - e.LungeFrames)
                    / float32 enemyLungePeakFrames
            let bump = MathF.Sin(t * MathF.PI) * enemyLungeMaxPx
            (bx + e.LungeDX * bump, by + e.LungeDY * bump)
        else
            (bx, by)
    let texOpt =
        match e.Kind with
        | Grunt  -> if hasGruntTexture  then Some gruntTexture  else None
        | Runner -> if hasRunnerTexture then Some runnerTexture else None
        | Boss   -> if hasBossTexture   then Some bossTexture   else None
    match texOpt with
    | Some tex ->
        let size = match e.Kind with
                   | Boss -> hexSize * 1.8f
                   | _ -> hexSize * 1.25f
        let src = Rectangle(0.0f, 0.0f, float32 tex.Width, float32 tex.Height)
        let dst = Rectangle(cx, cy, size, size)
        let origin = System.Numerics.Vector2(size / 2.0f, size / 2.0f)
        Raylib.DrawTexturePro(tex, src, dst, origin, 0.0f, Color.White)
    | None ->
        let radius =
            match e.Kind with
            | Boss -> hexSize * 0.70f
            | _ -> hexSize * 0.45f
        Raylib.DrawCircleV(System.Numerics.Vector2(cx, cy), radius, enemyColor e.Kind)
        if e.Kind = Boss then
            Raylib.DrawCircleLinesV(System.Numerics.Vector2(cx, cy), radius,
                                    Color(255uy, 200uy, 230uy, 255uy))

// ---------- Friendly units ----------
type UnitType = Archer | Shield | Mage

type Unit = {
    Cell: Hex
    Kind: UnitType
    mutable HP: int
    mutable LastAttackFrame: int
    mutable FacingDeg: float32   // 0 = texture's native orientation (down)
    mutable LungeFrames: int     // counts down each frame after an attack
}

// Loaded once at startup, used by drawUnit. Texture2D() is a zero-id struct,
// safe to keep until we actually load. has*Texture gates the draw path.
let mutable archerTexture = Texture2D()
let mutable hasArcherTexture = false
let mutable shieldTexture = Texture2D()
let mutable hasShieldTexture = false
let mutable mageTexture = Texture2D()
let mutable hasMageTexture = false

// Shield's lunge animation length (frames). Shield cooldown is 120f,
// so the lunge always finishes well before the next attack.
let shieldLungePeakFrames = 24
let shieldLungeMaxPx = 18.0f

// ---------- Upgrade tiers (set by level-up card picks) ----------
// 0 = not picked, 1..3 = applied tiers. All reset by resetGame.
type ClassKey = ACls | SCls | MCls | CCls

let mutable archerTier = 0
let mutable shieldTier = 0
let mutable mageTier   = 0
let mutable coreTier   = 0

// Wave-time clock (used by timed upgrade effects). Only ticks during
// gameState=Playing && phase=Wave so rest/menu/cardpick don't advance it.
let mutable waveTime = 0

// Archer T3: every 10s of wave time, attack speed is doubled for 1.5s.
let archerRapidActive () =
    archerTier >= 3 && (waveTime % 600) < 90

// Shield T2: aggro reaches 2 cells (default 1 = adjacent). Enemies within
// this range walk to the shield and attack it once adjacent.
let shieldAggroRange () = if shieldTier >= 2 then 2 else 1

// Card definitions (Title + short description shown on the card).
type UpgradeCard = {
    Class: ClassKey
    Tier: int
    Title: string
    Desc: string
}

let cardForTier (cls: ClassKey) (tier: int) : UpgradeCard option =
    let mk t d = Some { Class = cls; Tier = tier; Title = t; Desc = d }
    match cls, tier with
    | ACls, 1 -> mk "Archer I"  "Damage +1"
    | ACls, 2 -> mk "Archer II" "Range +1"
    | ACls, 3 -> mk "Archer III" "Every 10s: 2x atk speed for 1.5s"
    | SCls, 1 -> mk "Shield I"  "Max HP +20%"
    | SCls, 2 -> mk "Shield II" "Aggro range -> 2 cells"
    | SCls, 3 -> mk "Shield III" "Attack pushes target back 1 cell"
    | MCls, 1 -> mk "Mage I"    "Damage +2"
    | MCls, 2 -> mk "Mage II"   "Attack speed +33%"
    | MCls, 3 -> mk "Mage III"  "Splash 50% dmg in 1-cell radius"
    | CCls, 1 -> mk "Core I"    "Max HP +15"
    | CCls, 2 -> mk "Core II"   "EMP pulse every 10s: damages enemies"
    | CCls, 3 -> mk "Core III"  "EMP cd 15s, also stuns 0.5s"
    | _ -> None

let unitCost kind =
    match kind with
    | Archer -> balance.ArcherCost
    | Shield -> balance.ShieldCost
    | Mage   -> balance.MageCost

// Tier effects fold in here so synergy / display / attack all see the bumps.
let unitMaxHP kind =
    match kind with
    | Archer -> balance.ArcherHP
    | Shield ->
        // T1: +20% max HP.
        if shieldTier >= 1 then balance.ShieldHP * 12 / 10 else balance.ShieldHP
    | Mage   -> balance.MageHP

let unitDamage kind =
    match kind with
    | Archer -> balance.ArcherDamage + (if archerTier >= 1 then 1 else 0)  // T1: +1
    | Shield -> balance.ShieldDamage
    | Mage   -> balance.MageDamage + (if mageTier >= 1 then 2 else 0)      // T1: +2

let unitRange kind =
    match kind with
    | Archer -> balance.ArcherRange + (if archerTier >= 2 then 1 else 0)  // T2: +1
    | Shield -> balance.ShieldRange
    | Mage   -> balance.MageRange

// Mage T2 (atk speed +50%) drops interval 180 -> 120. Archer rapid-fire (T3)
// is applied at the call site since it's a timed burst, not a permanent buff.
let unitAttackInterval kind =
    match kind with
    | Archer -> 60
    | Shield -> 120
    | Mage   ->
        // T2: attack speed +33% (interval x3/4).
        let baseI = balance.MageAttackInterval
        if mageTier >= 2 then baseI * 3 / 4 else baseI

let unitColor kind =
    match kind with
    | Archer -> Color(70uy, 130uy, 220uy, 255uy)   // blue
    | Shield -> Color(80uy, 180uy, 100uy, 255uy)   // green
    | Mage   -> Color(180uy, 90uy, 200uy, 255uy)   // purple

let unitName kind =
    match kind with
    | Archer -> "Archer"
    | Shield -> "Shield"
    | Mage   -> "Mage"

let drawUnit (u: Unit) =
    let bx, by = hexToPixel u.Cell
    // Shield's lunge: offset draw position toward FacingDeg by a sin-shaped
    // bump (0 -> peak -> 0) over `shieldLungePeakFrames` frames.
    let cx, cy =
        if u.Kind = Shield && u.LungeFrames > 0 then
            let t = float32 (shieldLungePeakFrames - u.LungeFrames)
                    / float32 shieldLungePeakFrames           // 0 .. 1
            let bump = MathF.Sin(t * MathF.PI) * shieldLungeMaxPx
            // FacingDeg is rotation from "down" (texture's native), so the
            // actual world heading in radians is (FacingDeg + 90deg).
            let rad = (u.FacingDeg + 90.0f) * MathF.PI / 180.0f
            (bx + MathF.Cos(rad) * bump, by + MathF.Sin(rad) * bump)
        else
            (bx, by)
    let drawSprite (tex: Texture2D) (sizeMult: float32) =
        let size = hexSize * sizeMult
        let src = Rectangle(0.0f, 0.0f, float32 tex.Width, float32 tex.Height)
        let dst = Rectangle(cx, cy, size, size)
        let origin = System.Numerics.Vector2(size / 2.0f, size / 2.0f)
        Raylib.DrawTexturePro(tex, src, dst, origin, u.FacingDeg, Color.White)
    match u.Kind with
    | Archer when hasArcherTexture -> drawSprite archerTexture 1.5f
    | Shield when hasShieldTexture -> drawSprite shieldTexture 1.5f
    | Mage   when hasMageTexture   -> drawSprite mageTexture 1.5f
    | _ ->
        Raylib.DrawCircleV(
            System.Numerics.Vector2(cx, cy),
            hexSize * 0.55f,
            unitColor u.Kind)

// ---------- Projectiles (visual only) ----------
// Spawned when an Archer or Mage fires. Each frame they advance toward their
// target; once within `Speed` pixels the projectile is removed. Damage is
// applied at fire time (logic stays cell-based) — this is purely visual.
type ProjKind = Arrow | Fireball

type Projectile = {
    mutable Pos: System.Numerics.Vector2
    Target: Enemy
    Speed: float32   // pixels per frame
    Kind: ProjKind
    Big: bool        // fireball: spawn a large explosion on arrival (Mage T3)
}

let arrowSpeed = 14.0f
let arrowLengthPx = 22.0f
let arrowThicknessPx = 4.0f
let fireballSpeed = 9.0f

// Short-lived expanding circle, spawned when a fireball lands.
type Explosion = {
    Pos: System.Numerics.Vector2
    mutable Age: int
    Life: int
    MaxRadius: float32
}

// Short-lived blue overlay on the cells of a boss area attack.
// Each cell carries its damage fraction so the overlay can fade with it.
type BossBlast = {
    Cells: (Hex * float)[]
    mutable Age: int
    Life: int
}

// ---------- Wave / mode config ----------
type Phase = Rest | Wave
type GameState = Menu | Playing | CardPick | Victory | GameOver
type GameMode = TenStage | Infinite

// In infinite mode the wave number cycles through 1..10 for spawn rules.
let baseWaveOf (n: int) = ((n - 1) % 10) + 1

// 10-stage scaling: each wave +24% on the last (w1 x1.00, w5 x2.44, w8 x4.51,
// w9 x5.59). Wave 10's jobmobs are capped at wave 8 so the boss can be the
// highlight; the boss itself uses wave 9's multiplier.
let intraStatBonusAt (effWave: int) = 1.24 ** float (effWave - 1)

let intraWaveStatBonus (n: int) =
    let b = baseWaveOf n
    intraStatBonusAt (if b >= 10 then 8 else b)

let bossIntraWaveStatBonus (n: int) =
    let b = baseWaveOf n
    intraStatBonusAt (if b >= 10 then 9 else b)

// Infinite scaling: replays the 10-stage curve (same 1.24/wave, same wave-10
// dip, same wave-10 boss strength) and multiplies the whole thing by 1.5x
// each completed loop. wave 11 dips back below wave 10 then rebuilds, with
// each loop's peak strictly 1.5x the previous (loop 1 peak ~5.6, loop 2
// peak ~8.4, loop 3 peak ~12.6, ...).
let infiniteLoopMult = 1.5

let infiniteLoopFactor (n: int) =
    let loopIdx = (n - 1) / 10
    infiniteLoopMult ** float loopIdx

// HP / damage multiplier for regular enemies.
let waveStatMult (mode: GameMode) (n: int) =
    match mode with
    | TenStage -> intraWaveStatBonus n
    | Infinite -> intraWaveStatBonus n * infiniteLoopFactor n

// HP / damage multiplier for the boss (a notch tougher than the wave's jobmobs).
let bossStatMult (mode: GameMode) (n: int) =
    match mode with
    | TenStage -> bossIntraWaveStatBonus n
    | Infinite -> bossIntraWaveStatBonus n * infiniteLoopFactor n

// Kill-reward multiplier. 10-stage grows gently within the run; infinite uses
// the SAME gentle within-loop growth and only multiplies by the loop factor —
// not the full stat curve — so gold rises with difficulty but doesn't flood.
let intraWaveRewardBonus (n: int) = 1.0 + 0.03 * float (baseWaveOf n - 1)

let waveRewardMult (mode: GameMode) (n: int) =
    match mode with
    | TenStage -> intraWaveRewardBonus n
    | Infinite -> intraWaveRewardBonus n * infiniteLoopFactor n

// Wave N has 5 + 2N regular enemies. Every 10th wave (10, 20, 30, ...) gets
// one extra slot at the end which is filled by a Boss.
let waveTotalEnemies (n: int) =
    let b = baseWaveOf n
    let baseCount = 5 + 2 * b
    if b = 10 then baseCount + 1 else baseCount

// Probability that any given enemy in wave N is a Grunt.
let waveGruntProb (n: int) =
    let b = baseWaveOf n
    if b <= 4 then 1.0
    elif b <= 9 then 0.7
    else 0.5

let spawnInterval = 60
let tenStageMaxWave = 10

// ---------- Synergy ----------
// Number of friendly units of the same kind adjacent to `u` (excluding `u`).
let adjacentSameCount (units: ResizeArray<Unit>) (u: Unit) : int =
    let nbs = neighbors u.Cell |> Set.ofArray
    let mutable n = 0
    for other in units do
        if not (System.Object.ReferenceEquals(other, u))
           && other.Kind = u.Kind
           && Set.contains other.Cell nbs
        then n <- n + 1
    n

// Diminishing-returns synergy multiplier. The first `synergyFullCount`
// adjacent units each grant `fullBonus`; any beyond that grant `reducedBonus`.
// Cap at 2: a 6-neighbor cluster is rarely achievable in practice, and the
// previous cap of 4 made archer stacking too strong.
let synergyFullCount = 2

let synergyMultiplier (fullBonus: float) (reducedBonus: float) (adj: int) : float =
    let full = min adj synergyFullCount
    let extra = max 0 (adj - synergyFullCount)
    1.0 + fullBonus * float full + reducedBonus * float extra

// Effective damage (Archer scales with synergy; Shield/Mage do not).
let unitEffectiveDamage (units: ResizeArray<Unit>) (u: Unit) : int =
    match u.Kind with
    | Archer ->
        let adj = adjacentSameCount units u
        let mult = synergyMultiplier balance.ArcherSynergyBonus balance.ArcherSynergyBonusReduced adj
        int (floor (float (unitDamage Archer) * mult))
    | Shield -> unitDamage Shield
    | Mage   -> unitDamage Mage

// Effective max HP (Shield scales with synergy; Archer/Mage do not).
let unitEffectiveMaxHP (units: ResizeArray<Unit>) (u: Unit) : int =
    match u.Kind with
    | Shield ->
        let adj = adjacentSameCount units u
        let mult = synergyMultiplier balance.ShieldSynergyBonus balance.ShieldSynergyBonusReduced adj
        int (floor (float (unitMaxHP Shield) * mult))
    | Archer -> unitMaxHP Archer
    | Mage   -> unitMaxHP Mage

// ---------- Main ----------
[<EntryPoint>]
let main _argv =
    balance <- loadBalance ()
    Raylib.InitWindow(screenWidth, screenHeight, "Hexa Core Defense")
    Raylib.SetTargetFPS(60)

    // If the monitor can't fit a 2560x1440 window (most laptops, including
    // 13"-14" MacBooks at default scaling), shrink the actual window to fit
    // while keeping a 16:9 aspect so the letterbox stays invisible. The game
    // continues to render at 2560x1440 into a RenderTexture; that texture is
    // then blitted to the actual window size each frame.
    let monIdx = Raylib.GetCurrentMonitor()
    let monW = Raylib.GetMonitorWidth(monIdx)
    let monH = Raylib.GetMonitorHeight(monIdx)
    if monW > 0 && monH > 0 then
        let availW = float32 monW * 0.92f
        let availH = float32 monH * 0.88f   // leave room for menu bar / dock
        let sx = availW / float32 screenWidth
        let sy = availH / float32 screenHeight
        let s = min 1.0f (min sx sy)
        if s < 1.0f then
            actualWindowWidth <- int (float32 screenWidth * s)
            actualWindowHeight <- int (float32 screenHeight * s)
            Raylib.SetWindowSize(actualWindowWidth, actualWindowHeight)
            Raylib.SetWindowPosition(
                max 0 ((monW - actualWindowWidth) / 2),
                max 40 ((monH - actualWindowHeight) / 2))
            printfn "[window] monitor %dx%d -> window %dx%d (scale %.2f)"
                monW monH actualWindowWidth actualWindowHeight s

    let renderTarget = Raylib.LoadRenderTexture(screenWidth, screenHeight)

    // Load textures after InitWindow (Raylib requires a live GL context).
    // Try a few paths so it works whether `dotnet run` runs from the project
    // dir or from bin/Debug/net10.0.
    let textureCandidates (name: string) =
        [ "assets/" + name
          System.IO.Path.Combine("..", "..", "..", "assets", name) ]
    let tryLoadTex (name: string) : (Texture2D * bool) =
        match textureCandidates name |> List.tryFind System.IO.File.Exists with
        | Some p ->
            let t = Raylib.LoadTexture(p)
            printfn "[texture] loaded %s (%dx%d)" p t.Width t.Height
            (t, true)
        | None ->
            printfn "[texture] assets/%s not found — falling back to a circle." name
            (Texture2D(), false)
    let (a, aOk) = tryLoadTex "archer.png"
    archerTexture <- a
    hasArcherTexture <- aOk
    let (s, sOk) = tryLoadTex "shield.png"
    shieldTexture <- s
    hasShieldTexture <- sOk
    let (m, mOk) = tryLoadTex "wizard.png"
    mageTexture <- m
    hasMageTexture <- mOk
    let (g, gOk) = tryLoadTex "grunt.png"
    gruntTexture <- g
    hasGruntTexture <- gOk
    let (r, rOk) = tryLoadTex "runner.png"
    runnerTexture <- r
    hasRunnerTexture <- rOk
    let (b, bOk) = tryLoadTex "boss.png"
    bossTexture <- b
    hasBossTexture <- bOk

    let grid = generateGrid gridRadius
    let gridSet = Set.ofList grid
    let core = mkHex 0 0
    let spawnCells =
        grid |> List.filter (fun c -> hexDistance c core = gridRadius) |> List.toArray
    printfn "Generated %d hex cells (expected 91). Spawn cells: %d." (List.length grid) spawnCells.Length

    let rng = Random()
    let mutable frame = 0
    let enemies = ResizeArray<Enemy>()
    let units = ResizeArray<Unit>()
    let projectiles = ResizeArray<Projectile>()
    let explosions = ResizeArray<Explosion>()
    let bossBlasts = ResizeArray<BossBlast>()

    // ---- XP / level (gained only from enemy kills) ----
    // Thresholds tuned so a 10-wave run reaches level 10 (9 cards picked)
    // just before the wave-10 boss spawns. Level 11 is deliberately out of
    // reach in a single 10-stage run (cumulative 970 XP vs ~930 available).
    // Levels 11-12 are only reachable in infinite mode (last 3 cards): kept
    // gentle so the player can pick them up within a couple of loops.
    let xpThresholds = [| 30; 40; 55; 70; 80; 90; 100; 110; 115; 280; 180; 220 |]
    let xpToNext lvl =
        if lvl - 1 < xpThresholds.Length then xpThresholds.[lvl - 1] else 999999
    let xpPerKill kind =
        match kind with
        | Grunt -> 5
        | Runner -> 7
        | Boss -> 50
    let mutable xp = 0
    let mutable level = 1

    // ---- Card pick state ----
    let mutable cards : UpgradeCard[] = [||]
    // Number of pending level-ups queued (rare: boss kill that crosses 2 levels)
    let mutable pendingLevelUps = 0

    let allCardsAvailable () =
        [| ACls, archerTier; SCls, shieldTier; MCls, mageTier; CCls, coreTier |]
        |> Array.choose (fun (cls, t) ->
            if t < 3 then cardForTier cls (t + 1) else None)

    let generateCards () : UpgradeCard[] =
        let avail = allCardsAvailable ()
        // Fisher-Yates shuffle, then take up to 3
        let arr = Array.copy avail
        for i in arr.Length - 1 .. -1 .. 1 do
            let j = rng.Next(i + 1)
            let tmp = arr.[i]
            arr.[i] <- arr.[j]
            arr.[j] <- tmp
        if arr.Length > 3 then arr.[0..2] else arr

    // ---- EMP wave (Core T2 unlocks it; T3 stuns) ----
    let mutable coreMaxHP = balance.CoreHP
    let mutable coreHP = balance.CoreHP
    let empWaveSpeedPx = 6.0f
    // EMP pulse damage. Tuned against a single T3 unit's accumulated damage
    // over the 10s cooldown (T3 archer ~46, T3 mage ~43) — set a bit below it.
    let empWaveDamage = 40
    let empWaveStunFrames () = if coreTier >= 3 then 60 else 0   // 1.0s stun
    let empWaveCooldown () = if coreTier >= 3 then 900 else 600  // 15s vs 10s
    let mutable empLastSpawnTime = 0
    // Active EMP rings: (current radius px, set of enemy refs already hit).
    let empRings = ResizeArray<float32 * System.Collections.Generic.HashSet<Enemy>>()

    // Wave-time clock — ticks only in active Wave phase (not Rest/Menu/Card).
    let mutable waveTime = 0

    // Smooth render position for an enemy: linearly interpolates between the
    // cell it just left (PrevCell) and the current cell over `enemyMoveInterval`
    // frames since the last move. Logic stays cell-based; this is visual only.
    let enemyRenderPos (e: Enemy) : float32 * float32 =
        let interval = float32 (enemyMoveInterval e.Kind)
        let t = min 1.0f (float32 (frame - e.LastMoveFrame) / interval)
        let px, py = hexToPixel e.PrevCell
        let cx, cy = hexToPixel e.Cell
        (px + (cx - px) * t, py + (cy - py) * t)
    let mutable gold = balance.StartingGold
    let mutable selectedKind : UnitType option = None
    let mutable selectedUnit : Unit option = None
    let mutable phase = Rest
    let mutable gameState = Menu
    let mutable gameMode = TenStage
    let mutable waveNumber = 1
    let mutable spawnedThisWave = 0
    let mutable waveStartFrame = 0
    let mutable lastReachedWave = 0  // highest wave the player reached (for end screens)

    let unitAt (cell: Hex) =
        units |> Seq.tryFind (fun u -> u.Cell = cell)

    let resetGame () =
        enemies.Clear()
        units.Clear()
        projectiles.Clear()
        explosions.Clear()
        bossBlasts.Clear()
        empRings.Clear()
        gold <- balance.StartingGold
        // Reset all tier upgrades (must come BEFORE coreMaxHP reset so the
        // T1 bonus is dropped).
        archerTier <- 0
        shieldTier <- 0
        mageTier   <- 0
        coreTier   <- 0
        coreMaxHP <- balance.CoreHP
        coreHP    <- balance.CoreHP
        xp <- 0
        level <- 1
        cards <- [||]
        pendingLevelUps <- 0
        waveTime <- 0
        empLastSpawnTime <- 0
        selectedKind <- None
        selectedUnit <- None
        phase <- Rest
        gameState <- Playing
        waveNumber <- 1
        spawnedThisWave <- 0
        waveStartFrame <- frame
        lastReachedWave <- 0

    // ---- Level-up plumbing ----
    let applyUpgrade (c: UpgradeCard) =
        match c.Class with
        | ACls -> archerTier <- c.Tier
        | SCls ->
            shieldTier <- c.Tier
            // Heal existing shields up to new effective max on T1 (HP+).
            if c.Tier = 1 then
                for u in units do
                    if u.Kind = Shield then
                        u.HP <- unitEffectiveMaxHP units u
        | MCls -> mageTier <- c.Tier
        | CCls ->
            coreTier <- c.Tier
            if c.Tier = 1 then
                coreMaxHP <- balance.CoreHP + 15
                coreHP <- min (coreHP + 15) coreMaxHP

    let openNextCardOrResume () =
        if pendingLevelUps > 0 then
            pendingLevelUps <- pendingLevelUps - 1
            level <- level + 1
            cards <- generateCards ()
            if cards.Length = 0 then
                gameState <- Playing
            else
                gameState <- CardPick
        else
            gameState <- Playing

    // Try to spend XP into levels; opens the first card pick if any are due.
    let consumeXP () =
        let mutable any = false
        while xp >= xpToNext level + (if any then 0 else 0) && xpThresholds.Length >= level do
            // Only deduct/queue if there's at least one upgrade still available.
            if (allCardsAvailable ()).Length = 0 then
                xp <- xpToNext level   // cap XP so the bar stops at full
                ()
            else
                xp <- xp - xpToNext level
                pendingLevelUps <- pendingLevelUps + 1
                any <- true
        if any && gameState = Playing then openNextCardOrResume ()

    let spawnEnemy (kind: EnemyKind) =
        let start = spawnCells.[rng.Next(spawnCells.Length)]
        // Bake scaling at spawn time so each enemy keeps its wave's multipliers
        // even after the next wave starts. Stats scale steeply; reward grows
        // only gently with the wave. The boss scales on its own (tougher) curve.
        let sMult =
            if kind = Boss then bossStatMult gameMode waveNumber
            else waveStatMult gameMode waveNumber
        let rMult = waveRewardMult gameMode waveNumber
        let scaleStat (x: int) = int (round (float x * sMult))
        let e = {
            Cell = start
            PrevCell = start
            Kind = kind
            // Backdate LastMoveFrame by one full move interval so the
            // enemy steps off immediately instead of pausing on spawn.
            LastMoveFrame = frame - enemyMoveInterval kind
            LastAttackFrame = frame
            HP = scaleStat (enemyMaxHP kind)
            MaxHP = scaleStat (enemyMaxHP kind)
            Damage = scaleStat (enemyDamage kind)
            Reward = int (round (float (enemyReward kind) * rMult))
            SpawnFrame = frame
            StunFrames = 0
            LungeFrames = 0
            LungeDX = 0.0f
            LungeDY = 0.0f }
        enemies.Add(e)

    while not (CBool.op_Implicit (Raylib.WindowShouldClose())) do
        // Mouse in window pixels -> map back to the logical 2560x1440 space.
        let rawMouse = Raylib.GetMousePosition()
        let mouseScaleX = float32 screenWidth / float32 actualWindowWidth
        let mouseScaleY = float32 screenHeight / float32 actualWindowHeight
        let mousePos =
            System.Numerics.Vector2(
                rawMouse.X * mouseScaleX,
                rawMouse.Y * mouseScaleY)
        let hovered = pixelToHex mousePos.X mousePos.Y
        let hoveredOpt =
            if Set.contains hovered gridSet then Some hovered else None

        // ---- Input ----
        match gameState with
        | Menu ->
            if Raylib.IsKeyPressed(KeyboardKey.One) |> CBool.op_Implicit then
                gameMode <- TenStage
                resetGame ()
            elif Raylib.IsKeyPressed(KeyboardKey.Two) |> CBool.op_Implicit then
                gameMode <- Infinite
                resetGame ()
        | CardPick ->
            // 1/2/3 pick. Click-pick handled below in input branch.
            let pick i =
                if i < cards.Length then
                    applyUpgrade cards.[i]
                    cards <- [||]
                    openNextCardOrResume ()
            if Raylib.IsKeyPressed(KeyboardKey.One) |> CBool.op_Implicit then pick 0
            elif Raylib.IsKeyPressed(KeyboardKey.Two) |> CBool.op_Implicit then pick 1
            elif Raylib.IsKeyPressed(KeyboardKey.Three) |> CBool.op_Implicit then pick 2
        | Playing ->
            if phase = Rest then
                // Toggle placement mode (re-press cancels). Selecting a kind
                // also clears any selected unit.
                if Raylib.IsKeyPressed(KeyboardKey.One) |> CBool.op_Implicit then
                    selectedKind <- if selectedKind = Some Archer then None else Some Archer
                    if selectedKind.IsSome then selectedUnit <- None
                if Raylib.IsKeyPressed(KeyboardKey.Two) |> CBool.op_Implicit then
                    selectedKind <- if selectedKind = Some Shield then None else Some Shield
                    if selectedKind.IsSome then selectedUnit <- None
                if Raylib.IsKeyPressed(KeyboardKey.Three) |> CBool.op_Implicit then
                    selectedKind <- if selectedKind = Some Mage then None else Some Mage
                    if selectedKind.IsSome then selectedUnit <- None
                // Sell selected unit (50% refund, floor)
                if Raylib.IsKeyPressed(KeyboardKey.S) |> CBool.op_Implicit then
                    match selectedUnit with
                    | Some u ->
                        gold <- gold + unitCost u.Kind / 2
                        units.Remove(u) |> ignore
                        selectedUnit <- None
                    | None -> ()
                // Left-click: pick existing unit > place > deselect
                if Raylib.IsMouseButtonPressed(MouseButton.Left) |> CBool.op_Implicit then
                    match hoveredOpt with
                    | Some cell ->
                        match unitAt cell with
                        | Some existing ->
                            selectedUnit <- Some existing
                        | None ->
                            match selectedKind with
                            | Some kind when isPlaceableCell cell
                                             && gold >= unitCost kind ->
                                let u = {
                                    Cell = cell
                                    Kind = kind
                                    HP = unitMaxHP kind
                                    LastAttackFrame = frame
                                    FacingDeg = 0.0f
                                    LungeFrames = 0 }
                                // Snapshot adjacent shields' effective max BEFORE
                                // adding the new unit. After it's added their max
                                // grows from synergy, so we scale their current HP
                                // by the SAME ratio (new/old) — a full-HP shield
                                // stays full, a damaged shield keeps its %.
                                let nbSet = neighbors cell |> Set.ofArray
                                let oldShieldMaxes =
                                    if kind = Shield then
                                        units
                                        |> Seq.filter (fun o -> o.Kind = Shield
                                                                && Set.contains o.Cell nbSet)
                                        |> Seq.map (fun o -> o, unitEffectiveMaxHP units o)
                                        |> Seq.toArray
                                    else [||]
                                units.Add(u)
                                if kind = Shield then
                                    u.HP <- unitEffectiveMaxHP units u
                                    for (o, oldMax) in oldShieldMaxes do
                                        let newMax = unitEffectiveMaxHP units o
                                        if newMax > oldMax && oldMax > 0 then
                                            let scaled =
                                                int (round (float o.HP * float newMax
                                                            / float oldMax))
                                            o.HP <- min newMax scaled
                                gold <- gold - unitCost kind
                            | _ ->
                                selectedUnit <- None
                    | None -> ()
                // Start the next wave
                if Raylib.IsKeyPressed(KeyboardKey.Space) |> CBool.op_Implicit then
                    phase <- Wave
                    spawnedThisWave <- 0
                    waveStartFrame <- frame
                    selectedKind <- None
                    selectedUnit <- None
            else
                // During a wave: clicking a unit still selects it for info
                // (read-only — no placing, no selling).
                if Raylib.IsMouseButtonPressed(MouseButton.Left) |> CBool.op_Implicit then
                    match hoveredOpt with
                    | Some cell ->
                        match unitAt cell with
                        | Some existing -> selectedUnit <- Some existing
                        | None -> selectedUnit <- None
                    | None -> selectedUnit <- None
        | Victory | GameOver ->
            if Raylib.IsKeyPressed(KeyboardKey.R) |> CBool.op_Implicit then
                resetGame ()
            elif Raylib.IsKeyPressed(KeyboardKey.M) |> CBool.op_Implicit then
                resetGame ()
                gameState <- Menu

        // ---- Update: wave auto-spawn ----
        if gameState = Playing && phase = Wave then
            let total = waveTotalEnemies waveNumber
            let baseN = baseWaveOf waveNumber
            while spawnedThisWave < total
                  && frame - waveStartFrame >= spawnedThisWave * spawnInterval do
                // Every 10th wave's final slot is the Boss. Otherwise pick by ratio.
                let kind =
                    if baseN = 10 && spawnedThisWave = total - 1 then Boss
                    elif rng.NextDouble() < waveGruntProb waveNumber then Grunt
                    else Runner
                spawnEnemy kind
                spawnedThisWave <- spawnedThisWave + 1

        // ---- Update: enemy movement + attack ----
        // Each enemy greedily walks toward a goal cell and attacks whatever
        // unit is in the way. A shield within the shield's aggro range pulls
        // the enemy: the enemy walks to it and attacks it once adjacent.
        // Enemy attack range is always 1 (must be adjacent to hit).
        // Priority each frame:
        //   1. shield within aggro range -> walk to it, attack when adjacent
        //   2. otherwise walk toward the core; attack any unit blocking the way
        //   3. at the core (distance 1) -> attack the core
        if gameState = Playing then
            let aggroR = shieldAggroRange ()
            // Nearest shield within aggro range of `cell`, if any.
            let nearestAggroShield (cell: Hex) : Unit option =
                let mutable best : Unit option = None
                let mutable bestD = System.Int32.MaxValue
                for u in units do
                    if u.Kind = Shield then
                        let d = hexDistance cell u.Cell
                        if d <= aggroR && d < bestD then
                            bestD <- d
                            best <- Some u
                best
            // Greedy step: the in-grid neighbour of `fromCell` closest to
            // `target`. When heading for the core, the core cell itself is
            // excluded (enemies attack it from range 1, never stand on it).
            let stepToward (fromCell: Hex) (target: Hex) (avoidCore: bool) : Hex =
                neighbors fromCell
                |> Array.filter (fun nb ->
                    Set.contains nb gridSet && not (avoidCore && nb = core))
                |> Array.minBy (fun nb -> hexDistance nb target)
            // Aim an enemy's lunge animation toward a target cell.
            let aimLunge (e: Enemy) (targetCell: Hex) =
                let ex, ey = hexToPixel e.Cell
                let tx, ty = hexToPixel targetCell
                let dx = tx - ex
                let dy = ty - ey
                let len = MathF.Sqrt(dx * dx + dy * dy)
                if len > 0.001f then
                    e.LungeDX <- dx / len
                    e.LungeDY <- dy / len
                    e.LungeFrames <- enemyLungePeakFrames
            let canAttack (e: Enemy) =
                frame - e.LastAttackFrame >= enemyAttackInterval e.Kind
            let moveTo (e: Enemy) (cell: Hex) =
                if frame - e.LastMoveFrame >= enemyMoveInterval e.Kind then
                    e.PrevCell <- e.Cell
                    e.Cell <- cell
                    e.LastMoveFrame <- frame
            // Resolve an enemy attack on `targetCell`. The Boss hits a 4-cell
            // rhombus (so it can damage units behind a shield wall) with the
            // damage weakening toward the back; every other enemy hits only
            // the target cell at full damage.
            let attackCell (e: Enemy) (targetCell: Hex) =
                e.LastAttackFrame <- frame
                aimLunge e targetCell
                let cells =
                    if e.Kind = Boss then bossAoeCells e.Cell targetCell
                    else [| (targetCell, 1.0) |]
                for (c, frac) in cells do
                    let dmg = max 1 (int (round (float e.Damage * frac)))
                    if c = core then coreHP <- coreHP - dmg
                    match unitAt c with
                    | Some u -> u.HP <- u.HP - dmg
                    | None -> ()
                if e.Kind = Boss then
                    bossBlasts.Add({ Cells = cells; Age = 0; Life = 20 })
            for e in enemies do
                if e.LungeFrames > 0 then e.LungeFrames <- e.LungeFrames - 1
                if e.StunFrames > 0 then
                    e.StunFrames <- e.StunFrames - 1
                else
                    match nearestAggroShield e.Cell with
                    | Some s when hexDistance e.Cell s.Cell <= 1 ->
                        // Adjacent to an aggroing shield -> attack it.
                        if canAttack e then attackCell e s.Cell
                    | Some s ->
                        // Aggroed but not adjacent -> walk toward the shield.
                        let next = stepToward e.Cell s.Cell false
                        match unitAt next with
                        | Some blocker ->
                            if canAttack e then attackCell e blocker.Cell
                        | None -> moveTo e next
                    | None ->
                        if hexDistance e.Cell core <= 1 then
                            // At the core ring -> attack the core.
                            if canAttack e then attackCell e core
                        else
                            let next = stepToward e.Cell core true
                            match unitAt next with
                            | Some blocker ->
                                if canAttack e then attackCell e blocker.Cell
                            | None -> moveTo e next

        // ---- Update: unit attack + facing ----
        // Facing is updated every frame (not just on attack) so units visibly
        // track their target between shots. Shields decrement their lunge
        // counter here too.
        if gameState = Playing then
            for u in units do
                if u.LungeFrames > 0 then u.LungeFrames <- u.LungeFrames - 1
                let range = unitRange u.Kind
                let candidates =
                    enemies
                    |> Seq.filter (fun e -> e.HP > 0 && hexDistance u.Cell e.Cell <= range)
                    |> Seq.toArray
                if candidates.Length > 0 then
                    let target =
                        candidates
                        |> Array.minBy (fun e -> hexDistance e.Cell core, e.SpawnFrame)
                    // Face the target (texture's native facing is down/+y,
                    // so we subtract 90deg from atan2 in screen coords).
                    let ux, uy = hexToPixel u.Cell
                    let tx, ty = enemyRenderPos target
                    let rad = MathF.Atan2(ty - uy, tx - ux)
                    u.FacingDeg <- (rad * 180.0f / MathF.PI) - 90.0f
                    // Effective cooldown — Archer T3 rapid fire halves it during burst.
                    let baseInterval = unitAttackInterval u.Kind
                    let actualInterval =
                        if u.Kind = Archer && archerRapidActive () then
                            max 1 (baseInterval / 2)
                        else baseInterval
                    if frame - u.LastAttackFrame >= actualInterval then
                        let dmg = unitEffectiveDamage units u
                        target.HP <- target.HP - dmg
                        u.LastAttackFrame <- frame
                        match u.Kind with
                        | Archer ->
                            // Spawn an arrow from the archer toward the target.
                            projectiles.Add({
                                Pos = System.Numerics.Vector2(ux, uy)
                                Target = target
                                Speed = arrowSpeed
                                Kind = Arrow
                                Big = false })
                        | Shield ->
                            u.LungeFrames <- shieldLungePeakFrames
                            // T3: knock the target one cell away from the core.
                            // The Boss is immune to knockback.
                            if shieldTier >= 3 && target.Kind <> Boss then
                                let away =
                                    neighbors target.Cell
                                    |> Array.filter (fun nb -> Set.contains nb gridSet)
                                    |> Array.maxBy (fun nb -> hexDistance nb core)
                                target.PrevCell <- target.Cell
                                target.Cell <- away
                                target.LastMoveFrame <- frame
                        | Mage ->
                            // Spawn a fireball; Big = T3 (lands with a wide blast).
                            projectiles.Add({
                                Pos = System.Numerics.Vector2(ux, uy)
                                Target = target
                                Speed = fireballSpeed
                                Kind = Fireball
                                Big = mageTier >= 3 })
                            // T3: 50% splash to enemies within 1 cell of target.
                            if mageTier >= 3 then
                                let splashDmg = dmg / 2
                                if splashDmg > 0 then
                                    for other in enemies do
                                        if other.HP > 0
                                           && not (System.Object.ReferenceEquals(other, target))
                                           && hexDistance other.Cell target.Cell <= 1 then
                                            other.HP <- other.HP - splashDmg

        // ---- Update: projectiles + explosions ----
        // Projectiles seek their target each frame. They despawn either when
        // the target dies or when they arrive. A fireball spawns an explosion
        // where it ends.
        if gameState = Playing then
            let endProjectile (p: Projectile) =
                if p.Kind = Fireball then
                    let maxR = if p.Big then hexSize * 2.3f else hexSize * 0.95f
                    explosions.Add({ Pos = p.Pos; Age = 0; Life = 18; MaxRadius = maxR })
            let mutable pi = 0
            while pi < projectiles.Count do
                let p = projectiles.[pi]
                if p.Target.HP <= 0 then
                    endProjectile p
                    projectiles.RemoveAt(pi)
                else
                    let tx, ty = enemyRenderPos p.Target
                    let dx = tx - p.Pos.X
                    let dy = ty - p.Pos.Y
                    let dist = MathF.Sqrt(dx * dx + dy * dy)
                    if dist <= p.Speed then
                        endProjectile p
                        projectiles.RemoveAt(pi)
                    else
                        let nx = dx / dist
                        let ny = dy / dist
                        p.Pos <- System.Numerics.Vector2(
                            p.Pos.X + nx * p.Speed,
                            p.Pos.Y + ny * p.Speed)
                        pi <- pi + 1
            // Age out explosions.
            let mutable ei = 0
            while ei < explosions.Count do
                let ex = explosions.[ei]
                ex.Age <- ex.Age + 1
                if ex.Age >= ex.Life then explosions.RemoveAt(ei)
                else ei <- ei + 1
            // Age out boss-blast overlays.
            let mutable bi = 0
            while bi < bossBlasts.Count do
                let b = bossBlasts.[bi]
                b.Age <- b.Age + 1
                if b.Age >= b.Life then bossBlasts.RemoveAt(bi)
                else bi <- bi + 1

        // ---- Death cleanup ----
        // Track if any XP was added so we only call consumeXP once per frame.
        let mutable xpGained = 0
        let mutable i = 0
        while i < enemies.Count do
            if enemies.[i].HP <= 0 then
                gold <- gold + enemies.[i].Reward
                xpGained <- xpGained + xpPerKill enemies.[i].Kind
                enemies.RemoveAt(i)
            else i <- i + 1
        if xpGained > 0 then
            xp <- xp + xpGained
            consumeXP ()

        // ---- Wave-time clock + EMP ----
        // waveTime only advances during the actual fighting (Wave phase, not
        // Rest / Menu / CardPick), so timed upgrades pause when the player
        // is shopping or picking cards.
        if gameState = Playing && phase = Wave then
            waveTime <- waveTime + 1
            // Spawn an EMP ring on cooldown if Core T2+ is unlocked.
            if coreTier >= 2 then
                let cd = empWaveCooldown ()
                if waveTime - empLastSpawnTime >= cd then
                    empLastSpawnTime <- waveTime
                    empRings.Add((0.0f, System.Collections.Generic.HashSet<Enemy>()))
        // Advance + apply existing EMP rings (regardless of phase so they
        // finish their travel after a wave ends mid-pulse).
        if gameState = Playing && empRings.Count > 0 then
            let cx, cy = hexToPixel core
            let mutable ri = 0
            // Map "extent" = distance from core to the furthest grid cell.
            let maxR = float32 gridRadius * hexSize * 1.5f + hexSize
            while ri < empRings.Count do
                let r, hit = empRings.[ri]
                let r' = r + empWaveSpeedPx
                // Damage any enemy whose distance to core is within the ring
                // band and that hasn't been hit yet.
                for e in enemies do
                    if e.HP > 0 && not (hit.Contains e) then
                        let ex, ey = enemyRenderPos e
                        let d = MathF.Sqrt((ex - cx) * (ex - cx) + (ey - cy) * (ey - cy))
                        if d <= r' && d >= r then
                            e.HP <- e.HP - empWaveDamage
                            // The Boss is immune to stun.
                            let s = empWaveStunFrames ()
                            if s > 0 && e.Kind <> Boss then
                                e.StunFrames <- max e.StunFrames s
                            hit.Add(e) |> ignore
                if r' > maxR then
                    empRings.RemoveAt(ri)
                else
                    empRings.[ri] <- (r', hit)
                    ri <- ri + 1
        units.RemoveAll(System.Predicate<Unit>(fun u -> u.HP <= 0)) |> ignore
        // Drop the selected reference if that unit died.
        match selectedUnit with
        | Some u when not (units.Contains u) -> selectedUnit <- None
        | _ -> ()

        // ---- Synergy: cap shield HP if effective max shrank ----
        for u in units do
            if u.Kind = Shield then
                let newMax = unitEffectiveMaxHP units u
                if u.HP > newMax then u.HP <- newMax

        // ---- Wave clear / game-end transitions ----
        if gameState = Playing then
            if coreHP <= 0 then
                gameState <- GameOver
                lastReachedWave <- waveNumber
            elif phase = Wave
                 && spawnedThisWave >= waveTotalEnemies waveNumber
                 && enemies.Count = 0 then
                // Wave-clear bonus: flat base + gentle per-wave growth.
                gold <- gold + 12 + waveNumber * 3
                match gameMode with
                | TenStage when waveNumber >= tenStageMaxWave ->
                    gameState <- Victory
                    lastReachedWave <- tenStageMaxWave
                | _ ->
                    waveNumber <- waveNumber + 1
                    phase <- Rest

        // Draw into the 2560x1440 logical canvas.
        Raylib.BeginTextureMode(renderTarget)

        match gameState with
        | Menu ->
            // ---- Start menu ----
            Raylib.ClearBackground(Color(18uy, 20uy, 30uy, 255uy))
            let cx = screenWidth / 2
            let cy = screenHeight / 2
            let title = "HEXA CORE DEFENSE"
            let tw = Raylib.MeasureText(title, 128)
            Raylib.DrawText(title, cx - tw / 2, cy - 320, 128, Color.Gold)

            let m1 = "[1] 10-Stage Mode"
            let m2 = "[2] Infinite Mode"
            let w1 = Raylib.MeasureText(m1, 72)
            let w2 = Raylib.MeasureText(m2, 72)
            Raylib.DrawText(m1, cx - w1 / 2, cy - 50, 72,
                            Color(160uy, 220uy, 255uy, 255uy))
            Raylib.DrawText(m2, cx - w2 / 2, cy + 50, 72,
                            Color(255uy, 200uy, 160uy, 255uy))

            let d1 = "Clear all 10 waves — ends with a Boss on Wave 10."
            let d2 = "Endless cycle of waves 1-10; enemies +30% stats per loop."
            let dw1 = Raylib.MeasureText(d1, 32)
            let dw2 = Raylib.MeasureText(d2, 32)
            Raylib.DrawText(d1, cx - dw1 / 2, cy + 170, 32, Color.LightGray)
            Raylib.DrawText(d2, cx - dw2 / 2, cy + 220, 32, Color.LightGray)

            let hint = "Press 1 or 2 to begin   |   ESC to quit"
            let hw = Raylib.MeasureText(hint, 36)
            Raylib.DrawText(hint, cx - hw / 2, cy + 320, 36, Color.RayWhite)
        | _ ->
            Raylib.ClearBackground(Color(30uy, 30uy, 35uy, 255uy))

            for cell in grid do
                drawHex cell

            match hoveredOpt with
            | Some cell ->
                drawHexOutline cell 2.0f (Color(200uy, 200uy, 200uy, 255uy))
            | None -> ()

            for u in units do
                drawUnit u
                if adjacentSameCount units u >= 1 then
                    drawHexOutline u.Cell 2.0f (Color(255uy, 255uy, 0uy, 255uy))

            // Selected-unit white outline (drawn over synergy outline)
            match selectedUnit with
            | Some u -> drawHexOutline u.Cell 2.0f Color.White
            | None -> ()

            for e in enemies do
                let cx, cy = enemyRenderPos e
                drawEnemyAt e cx cy
                // Stun indicator
                if e.StunFrames > 0 then
                    Raylib.DrawCircleLinesV(System.Numerics.Vector2(cx, cy),
                                            hexSize * 0.55f,
                                            Color(120uy, 200uy, 255uy, 255uy))

            // EMP rings — concentric expanding circles centered on the core.
            for (r, _) in empRings do
                let ccx, ccy = hexToPixel core
                Raylib.DrawCircleLinesV(System.Numerics.Vector2(ccx, ccy), r,
                                        Color(100uy, 200uy, 255uy, 220uy))
                Raylib.DrawCircleLinesV(System.Numerics.Vector2(ccx, ccy), r - 2.0f,
                                        Color(100uy, 200uy, 255uy, 150uy))

            // Projectiles — arrows are thin rectangles, fireballs are glowing
            // circles.
            for p in projectiles do
                match p.Kind with
                | Arrow ->
                    let tx, ty = enemyRenderPos p.Target
                    let rad = MathF.Atan2(ty - p.Pos.Y, tx - p.Pos.X)
                    let angleDeg = rad * 180.0f / MathF.PI
                    let rect = Rectangle(p.Pos.X, p.Pos.Y, arrowLengthPx, arrowThicknessPx)
                    let origin = System.Numerics.Vector2(arrowLengthPx / 2.0f, arrowThicknessPx / 2.0f)
                    Raylib.DrawRectanglePro(rect, origin, angleDeg,
                                            Color(230uy, 230uy, 210uy, 255uy))
                | Fireball ->
                    Raylib.DrawCircleV(p.Pos, hexSize * 0.30f,
                                       Color(255uy, 110uy, 30uy, 255uy))
                    Raylib.DrawCircleV(p.Pos, hexSize * 0.17f,
                                       Color(255uy, 235uy, 150uy, 255uy))

            // Explosions — expanding circle that fades out.
            for ex in explosions do
                let t = float32 ex.Age / float32 ex.Life
                let r = ex.MaxRadius * t
                let fade = 1.0f - t
                let aFill = byte (int (150.0f * fade))
                let aRing = byte (int (255.0f * fade))
                Raylib.DrawCircleV(ex.Pos, r, Color(255uy, 140uy, 40uy, aFill))
                Raylib.DrawCircleLinesV(ex.Pos, r, Color(255uy, 220uy, 120uy, aRing))

            // Boss area-attack — blue overlay on the rhombus cells; cells
            // taking weaker shockwave damage are drawn fainter.
            for b in bossBlasts do
                let fade = 1.0f - float32 b.Age / float32 b.Life
                for (c, frac) in b.Cells do
                    let intensity = fade * (0.35f + 0.65f * float32 frac)
                    let aFill = byte (int (140.0f * intensity))
                    let aEdge = byte (int (255.0f * intensity))
                    let cx, cy = hexToPixel c
                    Raylib.DrawPoly(System.Numerics.Vector2(cx, cy), 6, hexSize, 0.0f,
                                    Color(70uy, 150uy, 255uy, aFill))
                    drawHexOutline c 3.0f (Color(120uy, 200uy, 255uy, aEdge))

            // ---- XP / Level bar (top of screen) ----
            let barX = 40
            let barY = 28
            let barW = 1680
            let barH = 48
            let lvLabel = sprintf "Lv %d" level
            Raylib.DrawText(lvLabel, barX, barY + 4, 40, Color.RayWhite)
            let labelW = Raylib.MeasureText(lvLabel, 40) + 24
            let fillX = barX + labelW
            let fillW = barW - labelW
            Raylib.DrawRectangle(fillX, barY, fillW, barH, Color(40uy, 40uy, 60uy, 220uy))
            let need = xpToNext level
            let prog = if need <= 0 then 0.0f else float32 xp / float32 need
            let prog = min 1.0f (max 0.0f prog)
            let pw = int (float32 fillW * prog)
            Raylib.DrawRectangle(fillX, barY, pw, barH, Color(120uy, 220uy, 160uy, 255uy))
            Raylib.DrawRectangleLines(fillX, barY, fillW, barH, Color.RayWhite)
            let xpText = sprintf "XP %d / %d" xp need
            let xtw = Raylib.MeasureText(xpText, 32)
            Raylib.DrawText(xpText, fillX + fillW / 2 - xtw / 2, barY + 8, 32, Color.RayWhite)

            // ---- Boss HP bar (just below the XP bar, only while a boss lives) ----
            match enemies |> Seq.tryFind (fun e -> e.Kind = Boss) with
            | Some boss ->
                let bbY = barY + barH + 12
                let bbH = 44
                let bLabel = "BOSS"
                Raylib.DrawText(bLabel, barX, bbY + 4, 38, Color(255uy, 110uy, 150uy, 255uy))
                let bLabelW = Raylib.MeasureText(bLabel, 38) + 24
                let bfX = barX + bLabelW
                let bfW = barW - bLabelW
                Raylib.DrawRectangle(bfX, bbY, bfW, bbH, Color(50uy, 25uy, 35uy, 220uy))
                let bossFrac =
                    min 1.0f (max 0.0f (float32 boss.HP / float32 (max 1 boss.MaxHP)))
                Raylib.DrawRectangle(bfX, bbY, int (float32 bfW * bossFrac), bbH,
                                     Color(220uy, 60uy, 90uy, 255uy))
                Raylib.DrawRectangleLines(bfX, bbY, bfW, bbH, Color.RayWhite)
                let bHpText = sprintf "%d / %d" (max 0 boss.HP) boss.MaxHP
                let bhw = Raylib.MeasureText(bHpText, 30)
                Raylib.DrawText(bHpText, bfX + bfW / 2 - bhw / 2, bbY + 7, 30, Color.RayWhite)
            | None -> ()

            // ---- Info panel (right side) ----
            let panelX = 1800
            let modeName =
                match gameMode with
                | TenStage -> "10-Stage"
                | Infinite -> "Infinite"
            Raylib.DrawText(sprintf "Hexa Core Defense [%s]" modeName,
                            panelX, 110, 38, Color.RayWhite)
            let mult = waveStatMult gameMode waveNumber
            let multTag = sprintf " (enemy +%.0f%%)" ((mult - 1.0) * 100.0)
            let waveLabel =
                match gameMode with
                | TenStage -> sprintf "Wave: %d / %d%s" waveNumber tenStageMaxWave multTag
                | Infinite -> sprintf "Wave: %d%s" waveNumber multTag
            Raylib.DrawText(waveLabel, panelX, 168, 34, Color.RayWhite)
            Raylib.DrawText(sprintf "Gold: %d" gold, panelX, 214, 34, Color.Gold)
            Raylib.DrawText(sprintf "Core HP: %d / %d" coreHP coreMaxHP,
                            panelX, 260, 34,
                            if coreHP <= 30 then Color.Red else Color.RayWhite)
            let phaseLabel =
                match phase with
                | Rest -> "Phase: Rest"
                | Wave ->
                    let total = waveTotalEnemies waveNumber
                    sprintf "Phase: Wave (%d/%d, alive %d)"
                            spawnedThisWave total enemies.Count
            Raylib.DrawText(phaseLabel, panelX, 306, 30, Color.LightGray)

            let modeText =
                match selectedKind with
                | None -> "Mode: (none)"
                | Some k -> sprintf "Mode: place %s (cost %d)" (unitName k) (unitCost k)
            Raylib.DrawText(modeText, panelX, 348, 30, Color.LightGray)

            // Selected-unit details, or — when placing — the unit's info card.
            match selectedUnit with
            | Some u ->
                let adj = adjacentSameCount units u
                let maxHP = unitEffectiveMaxHP units u
                let dmg = unitEffectiveDamage units u
                Raylib.DrawText(sprintf "[%s] selected" (unitName u.Kind),
                                panelX, 412, 34, Color.White)
                Raylib.DrawText(sprintf "HP: %d / %d" u.HP maxHP,
                                panelX, 456, 30, Color.LightGray)
                Raylib.DrawText(sprintf "DMG %d  RNG %d  CD %.1fs"
                                        dmg (unitRange u.Kind)
                                        (float (unitAttackInterval u.Kind) / 60.0),
                                panelX, 494, 30, Color.LightGray)
                Raylib.DrawText(sprintf "Adjacent same kind: %d" adj,
                                panelX, 532, 30, Color.LightGray)
                if phase = Rest then
                    Raylib.DrawText(sprintf "[S] Sell for %d gold" (unitCost u.Kind / 2),
                                    panelX, 570, 30, Color.LightGray)
                else
                    Raylib.DrawText("(selling disabled during wave)",
                                    panelX, 570, 26, Color(150uy, 150uy, 150uy, 255uy))
            | None ->
                match selectedKind with
                | Some k ->
                    Raylib.DrawText(sprintf "[%s]  cost %d" (unitName k) (unitCost k),
                                    panelX, 412, 34, Color.White)
                    Raylib.DrawText(sprintf "HP %d  DMG %d  RNG %d  CD %.1fs"
                                            (unitMaxHP k) (unitDamage k)
                                            (unitRange k)
                                            (float (unitAttackInterval k) / 60.0),
                                    panelX, 456, 28, Color.LightGray)
                    let descLines =
                        match k with
                        | Archer ->
                            [ sprintf "Synergy: each adjacent archer"
                              sprintf "  gives +%.0f%% DMG (up to %d)."
                                      (balance.ArcherSynergyBonus * 100.0) synergyFullCount
                              "Ranged single-target attacker." ]
                        | Shield ->
                            [ sprintf "Synergy: each adjacent shield"
                              sprintf "  gives +%.0f%% max HP (up to %d)."
                                      (balance.ShieldSynergyBonus * 100.0) synergyFullCount
                              "Aggro: enemies within 1 cell"
                              "  come attack it (tank/blocker)." ]
                        | Mage ->
                            [ "Very high DMG, long range,"
                              "  slow attack. No synergy."
                              "Single-target (splash at Mage III)." ]
                    descLines |> List.iteri (fun i line ->
                        Raylib.DrawText(line, panelX, 496 + i * 32, 26, Color.LightGray))
                | None -> ()

            // Tier readout (so the player can see what's been picked).
            Raylib.DrawText("Upgrades:", panelX, 640, 32, Color.RayWhite)
            Raylib.DrawText(sprintf "Archer T%d   Shield T%d" archerTier shieldTier,
                            panelX, 682, 28, Color.LightGray)
            Raylib.DrawText(sprintf "Mage  T%d   Core  T%d" mageTier coreTier,
                            panelX, 718, 28, Color.LightGray)

            // Controls
            Raylib.DrawText("Controls:", panelX, 790, 32, Color.RayWhite)
            Raylib.DrawText("[1] Archer [2] Shield [3] Mage", panelX, 832, 28, Color.LightGray)
            Raylib.DrawText("[LMB] Place / Select",   panelX, 870, 28, Color.LightGray)
            Raylib.DrawText("[S] Sell selected",      panelX, 908, 28, Color.LightGray)
            Raylib.DrawText("[SPACE] Start wave",     panelX, 946, 28, Color.LightGray)
            Raylib.DrawText("[ESC] Quit",             panelX, 984, 28, Color.LightGray)

            // Phase prompt + end / card screens (centered over the grid area)
            let centerX = int gridCenterX
            match gameState with
            | Playing when phase = Rest ->
                let msg = sprintf "Press SPACE to start Wave %d" waveNumber
                let w = Raylib.MeasureText(msg, 52)
                Raylib.DrawText(msg, centerX - w / 2, screenHeight - 110, 52, Color.RayWhite)
            | CardPick ->
                // Dim background overlay so cards stand out.
                Raylib.DrawRectangle(0, 0, screenWidth, screenHeight,
                                     Color(0uy, 0uy, 0uy, 180uy))
                let title = sprintf "Level %d — Pick an upgrade" level
                let tw = Raylib.MeasureText(title, 68)
                Raylib.DrawText(title, screenWidth / 2 - tw / 2, 170, 68, Color.Gold)
                // Card layout
                let cardW = 460
                let cardH = 540
                let gap = 56
                let totalW = cards.Length * cardW + (max 0 (cards.Length - 1)) * gap
                let cardY = screenHeight / 2 - cardH / 2
                let firstX = screenWidth / 2 - totalW / 2
                for idx in 0 .. cards.Length - 1 do
                    let c = cards.[idx]
                    let x = firstX + idx * (cardW + gap)
                    let bg = Color(40uy, 45uy, 70uy, 240uy)
                    Raylib.DrawRectangle(x, cardY, cardW, cardH, bg)
                    Raylib.DrawRectangleLines(x, cardY, cardW, cardH, Color.RayWhite)
                    let keyLabel = sprintf "[%d]" (idx + 1)
                    Raylib.DrawText(keyLabel, x + 24, cardY + 20, 40, Color.Gold)
                    Raylib.DrawText(c.Title, x + 24, cardY + 80, 50, Color.RayWhite)
                    Raylib.DrawText(sprintf "Tier %d" c.Tier,
                                    x + 24, cardY + 150, 32, Color.LightGray)
                    // Word-wrap-lite: split on spaces into ~20-char lines.
                    let words = c.Desc.Split(' ')
                    let lines = ResizeArray<string>()
                    let mutable cur = ""
                    for w in words do
                        if cur.Length + w.Length + 1 > 20 then
                            lines.Add(cur)
                            cur <- w
                        else
                            cur <- if cur = "" then w else cur + " " + w
                    if cur <> "" then lines.Add(cur)
                    for li in 0 .. lines.Count - 1 do
                        Raylib.DrawText(lines.[li], x + 24, cardY + 230 + li * 44,
                                        34, Color.RayWhite)
                    // Click to pick.
                    if Raylib.IsMouseButtonPressed(MouseButton.Left) |> CBool.op_Implicit then
                        let mx = int mousePos.X
                        let my = int mousePos.Y
                        if mx >= x && mx < x + cardW && my >= cardY && my < cardY + cardH then
                            applyUpgrade c
                            cards <- [||]
                            openNextCardOrResume ()
                let hint = "Press 1 / 2 / 3 or click a card"
                let hw = Raylib.MeasureText(hint, 36)
                Raylib.DrawText(hint, screenWidth / 2 - hw / 2,
                                cardY + cardH + 40, 36, Color.LightGray)
            | Victory ->
                let m1 = "VICTORY! All 10 waves cleared."
                let m2 = "[R] Restart   [M] Main Menu"
                let w1 = Raylib.MeasureText(m1, 80)
                let w2 = Raylib.MeasureText(m2, 48)
                Raylib.DrawRectangle(0, screenHeight / 2 - 160, screenWidth, 340,
                                     Color(0uy, 0uy, 0uy, 200uy))
                Raylib.DrawText(m1, centerX - w1 / 2, screenHeight / 2 - 90, 80, Color.Gold)
                Raylib.DrawText(m2, centerX - w2 / 2, screenHeight / 2 + 30, 48, Color.RayWhite)
            | GameOver ->
                let m1 = sprintf "GAME OVER - Reached Wave %d" lastReachedWave
                let m2 = "[R] Restart   [M] Main Menu"
                let w1 = Raylib.MeasureText(m1, 80)
                let w2 = Raylib.MeasureText(m2, 48)
                Raylib.DrawRectangle(0, screenHeight / 2 - 160, screenWidth, 340,
                                     Color(0uy, 0uy, 0uy, 200uy))
                Raylib.DrawText(m1, centerX - w1 / 2, screenHeight / 2 - 90, 80, Color.Red)
                Raylib.DrawText(m2, centerX - w2 / 2, screenHeight / 2 + 30, 48, Color.RayWhite)
            | _ -> ()

        Raylib.EndTextureMode()

        // Blit the logical canvas to the actual window, scaled to fit.
        // The src rect uses a negative height to flip the Y-axis — Raylib
        // RenderTextures are bottom-up in OpenGL, so a positive height would
        // draw the scene upside down.
        Raylib.BeginDrawing()
        Raylib.ClearBackground(Color.Black)
        let src = Rectangle(0.0f, 0.0f, float32 screenWidth, -float32 screenHeight)
        let dst =
            Rectangle(0.0f, 0.0f,
                      float32 actualWindowWidth,
                      float32 actualWindowHeight)
        Raylib.DrawTexturePro(renderTarget.Texture, src, dst,
                              System.Numerics.Vector2.Zero, 0.0f, Color.White)
        Raylib.EndDrawing()
        frame <- frame + 1

    if hasArcherTexture then Raylib.UnloadTexture(archerTexture)
    if hasShieldTexture then Raylib.UnloadTexture(shieldTexture)
    if hasMageTexture   then Raylib.UnloadTexture(mageTexture)
    if hasGruntTexture  then Raylib.UnloadTexture(gruntTexture)
    if hasRunnerTexture then Raylib.UnloadTexture(runnerTexture)
    if hasBossTexture   then Raylib.UnloadTexture(bossTexture)
    Raylib.UnloadRenderTexture(renderTarget)
    Raylib.CloseWindow()
    0
