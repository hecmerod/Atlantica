# Atlantica scripts

This folder is the battle architecture. This file is the architecture contract. New work follows the same layers, ownership, and event flow already used here. Agent workflow lives in `AGENTS.md`.

## Layout

Each domain lives in its own folder. Inside a domain, split by role:

```
Assets/Scripts/
  Battle/       session, starter, spawn, events
  Batallion/    battalion runtime and ScriptableObjects
  Camera/       hover, click, and orbit camera input
  Character/    runtime characters, actions, prefabs, ScriptableObjects
  Grid/         cells, occupancy queries, attack cells, cell views
  HUD/          selection HUD, timeline, and level-up card overlay
  Menu/         ESC menu, language picker, scene shortcuts, and shared scene pause
  Showcase/     battalion picker HUD, preview spawn, start fight
  Turn/         intents, enemy brain, fight resolution, fight animation
```

Showcase uses `Presentation/`, `Presentation/Helpers/`, and `Presentation/Events/`.

Role folders:

- `Core/` runtime data and pure logic
- `Core/Helpers/` static helpers that receive their arguments
- `Presentation/` MonoBehaviours, views, input, spawn
- `Presentation/Events/` static event classes
- `SO/` ScriptableObject authoring data

Put a new type in the domain it belongs to, then in the role folder that matches what it does.

## Layers

**ScriptableObjects** hold authored data: `CharacterSO`, `AllySO`, `EnemySO`, `BatallionSO`, `BatallionMemberSO`. They describe identity, stats, actions, and starting row/column. `AllySO` authors `Level` and `Experience`. `EnemySO` authors `ExperienceDropped`. `CharacterSO` does not author those fields.

**Core** holds runtime objects and rules: `Character`, `Ally`, `Summoned`, `Enemy`, `Life`, `Affliction`, `Burn`, `Doom`, `Action`, `Attack`, `Move`, `Heal`, `Guard`, `Summon`, `SummonMonster`, `Batallion`, `Grid`, `GridCell`, `Occupancy`, `BattleSide`, `BattlePhase`, `Intent`, `MoveIntent`, `CellAttackIntent`, `TelegraphedAttackIntent`, `ColumnAttackIntent`, `HealIntent`, `GuardIntent`, `SummonIntent`, `IdleIntent`, `BattleSession`, `Brain`, `AttackResolver`. `Attack` is abstract; `SimpleAttack`, `Vertical2Attack`, `Vertical3Attack`, `SidesAttack`, `TelegraphedAttack`, `ColumnAttack`, and `BurnAttack` are the concrete attacks. `Affliction` is abstract; `Burn` and `Doom` are the concrete afflictions. Each declares `TicksOn` (`AfflictionTick`: `PreBattle` or `PostBattle`). Tick lives on the subclass. `Heal`, `Guard`, and `Summon` are not `Attack`s. `Character` owns `Afflictions` and `Guarding`. `Character.ApplyAffliction` no-ops on null. Same `GetType()` refreshes `Turns`; if both are `Burn` it also copies `Value`. Otherwise it Adds. `TickAfflictions(when)` reverse-loops afflictions whose `TicksOn` matches `when`; when `SkipNextTick` is set it clears that flag and skips `Tick` once, otherwise calls `Tick`, then `RemoveAt` when `Turns <= 0`. Summon applies `Doom` with `SkipNextTick` so the summon round’s first PostBattle tick does not count. Character does not decrement or switch type. `Burn.Tick` calls `ReceiveDamage(Value)` when `IsAlive`, then `Turns--`. `Doom.Tick` decrements `Turns` then, when `Turns <= 0` and `Life.Current > 0`, `ReceiveDamage(Life.Current)`. `Ally` holds runtime `Level` and `Experience`. Ally start values come from `AllySO`. `Summoned` is a `Character` with no level or experience; Summon builds it from a monster `CharacterSO` and it fights on the ally grid (`Side()` is ally). `Enemy` holds `ExperienceDropped` copied from `EnemySO`. `Ally.GainExperience(amount)` ignores `amount <= 0`, adds to `Experience`, and while `Experience >= ExperienceHelper.ToNextLevel(Level)` subtracts that cost, increments `Level`, and raises `LevelChanged` once per increment. Presentation queues those raises, plays each level-up VFX, then shows that overlay one by one. `Character.ReceiveDamage` subtracts `Life.Current` then raises `LifeChanged` (`IsHeal` false) when the amount is greater than 0. `Character.ReceiveHeal` sets `Life.Current` to `Min(MaxValue, Current + amount)` and raises `LifeChanged` (`IsHeal` true) when the amount is greater than 0 (requested amount, including overheal). `BattleSession` holds the current intent list and `BattlePhase`. `Intent` is abstract and remains a Turn runtime type. `MoveIntent`, `CellAttackIntent`, `TelegraphedAttackIntent`, `ColumnAttackIntent`, `HealIntent`, `GuardIntent`, `SummonIntent`, and `IdleIntent` are the concrete intents. `Action.Execute` is the perform API. `Action.CanExecute` is the read-only miss check used before presentation.

Actions own legality, planning, and execution. Intents own `Affected`. `Action.Plan(actor, cell)` returns the matching `Intent` subclass. `Action.Plan(actor, cell, side)` defaults to that two-argument plan; `Heal` uses `side` to pick the living occupant. Action and Intent may read `BattleSession`. Helpers still receive their arguments. Views and animation stay in Presentation.

**Presentation** holds Unity objects: controllers, views, input, instantiation, and events. `AfflictionController` sits on a spawned `CharacterShared` child, not on the unit prefab root. It resolves `CharacterController` and the unit `Collider` with `GetComponentInParent`. It creates a runtime `SpriteRenderer` child (`AfflictionIcon`) with remaining turns at the bottom-right and polls `Character.Afflictions` in `LateUpdate`. Overlay shows the remaining affliction (first in the list) with `burnSprite` for `Burn` and `doomSprite` for `Doom`, and skips when `!IsAlive`. It does not subscribe to events. `LifeChangedController` sits on the same `CharacterShared` child, resolves the parent `CharacterController` and `Collider` the same way, and listens to `LifeChanged`. It filters to the parent character and spawns unparented world-space damage/heal floaters. After the floater, it also plays Guard or hit on a living view that is not yet presenting death: `!IsHeal`, `change.Character.IsAlive`, and `!DeathPresented`. It plays Guard when `change.Character.Guarding`, otherwise `Hit_Front`. `LevelChangedController` sits on that same `CharacterShared` child, resolves the parent `CharacterController` with `GetComponentInParent`, and listens to `LevelUpPresent`. It filters to the parent character and instantiates the level-up VFX unparented at the view position. `ShiningController` sits on that same `CharacterShared` child, resolves the parent `CharacterController` with `GetComponentInParent`, and listens to `IntentPreview`, `CellHover`, `CellSelection`, `ActionTargets`, `BattleStart`, `IntentResolve`, and `PlanificationBegin`. It finds the parent character’s cell and pulse-shines the `GridHighlightHelper` RGB on the mesh. Helper none and death turn shine off. `PlanificationBegin` also pulse-shines living allies for 2s with the highest incoming-hit rank from `TryGetThreatColor`; flash wins until expiry, then the helper. `StopImmediate` clears that window. `CharacterController.PlayDeath` only calls `StopImmediate`. `LifeBarController` shows the remaining affliction (first in the list) on the HUD life bar with `burnSprite` for `Burn` and `doomSprite` for `Doom`.

`CharacterFactory.Create(CharacterSO)` builds the runtime `Ally` or `Enemy`, copies `Id`, `Life`, `Speed`, and the asset action list, copies `Level` and `Experience` from `AllySO` onto an `Ally`, and copies `ExperienceDropped` from `EnemySO` onto an `Enemy`. It does not copy afflictions. `CharacterFactory.CreateSummoned(CharacterSO)` builds a `Summoned` (null source returns null), copies `Id`, `Life` (`Current` = `MaxValue` = source life), `Speed`, and actions. It does not copy level, experience, or `ExperienceDropped`. Summon uses `CreateSummoned`. Runtime characters share those action instances, so actions stay stateless. The same runtime instance lives in `Batallion.Characters` and in the occupancy array. Prefab lookup matches `CharacterSO.Id` to `Character.Id`.

## Session ownership

`BattleSession` owns the current battle:

- `Allies` / `Enemies` (`Characters` living only; `Dead` on each battalion)
- `AllyGrid` / `EnemyGrid`
- `AllyOccupants` / `EnemyOccupants` (`Occupancy` with living and dead on the grid)
- current-turn `Intents`
- `Phase` (`BattlePhase`: `Planification`, `PreBattle`, `Battle`, `PostBattle`, `Review`)

`BattleSession.Set` creates the grids, builds runtime battalions, allocates occupancy, fills each cell from the ScriptableObject members, clears intents, and resets `Phase` to `Planification`. `FightController.SetPhase` is the only write path for battle presentation phase: it updates `BattleSession` and `Phase`. `PreBattleController` and `PostBattleController` call `FightController.SetPhase` only; they do not call `BattleSession.SetPhase` or `Phase.Set` directly.

`Batallion.RegisterDeath(character)` removes a dead unit from `Characters`, appends it to `Dead` (idempotent), and returns if the character is null or still alive.

`Batallion.HasLiving` is true when `Characters` still has members.

`BattleSide` is `Ally` or `Enemy`. `BattlePhase` is the turn sequence `Planification`, `PreBattle`, `Battle`, `PostBattle`, `Review`. `Character.Side()` returns the actor’s side. `BattleSession.Occupants(side)`, `BattleSession.Grid(side)`, and `BattleSession.Batallion(side)` return the matching session objects.

`BattleSession.RegisterDeath(character, side)` calls the matching battalion’s `RegisterDeath`. When `RegisterDeath` newly adds an `Enemy` to `Enemies.Dead` and that enemy’s `ExperienceDropped` is greater than 0, every living `Ally` in `Allies.Characters` calls `GainExperience` with that amount. Repeat `RegisterDeath` for the same corpse does not award again. Ally deaths do not award experience. Dead units stay on `Occupancy.All` until `Place` overwrites or clears. Death does not move anyone.

`BattleSession.RegisterDeathsFromOccupancy` scans `Occupancy.All` and registers roster death for every dead occupant. `FightController` calls it after each intent resolves.

`Occupancy` holds `All`, the reverse map, and cached cells. Writes go through `Place(row, column, character)`, not `All[row, column]`. `All` includes living and dead occupants. `FindCell(character, livingOnly)` is O(1) on the map. `livingOnly: false` is all (corpses). `livingOnly: true` is living (`IsAlive` on the mapped character). Do not use `Living` for `FindCell`. `Living` remains a spatial snapshot for legality, targeting, and `AttackResolver`. `OccupiedByHelper` is `Get` / `IsOccupied` only.

`BattleSession.SetIntents` replaces the intent list and sorts by speed, then allies before enemies. The sort is stable, so equal speed keeps insertion order. `BattleSession.ReplaceIntent` replaces the intent for that actor in place.

Row `0` is the front row. The ally grid is 3x3. The enemy grid size comes from `BattleSession.Set`.

`FillOccupiedBy` Places members. `Move.Execute` Places destination then origin (swap / empty). Dead units stay on `All` until `Place` overwrites or clears. Death does not write occupancy.

## Helpers

Helpers are static methods. The caller passes every value the helper needs.

`OccupiedByHelper` reads an occupancy array:

- `Get(occupants, row, column)`
- `IsOccupied(occupants, row, column)`

`AttackResolver.CellsToAttack(attack, characters)` returns legal target cells on the occupancy array it receives.

- Ranged: every occupant
- Melee: every occupant with no unit in front of it in the same column

`AttackResolver.CollateralHits(range, cell, characters)` returns collateral occupants for `range`. It does not include the main target. `AttackRange` values are `Single` `0`, `Vertical2` `1`, `Vertical3` `2`, `Side` `3`. `Vertical2` and `Vertical3` return living occupants behind `cell` in the same column. `Side` returns living occupants on each side of `cell` in the same row (`column ± 1`). `AttackResolver.FirstLivingInColumn` / `FirstLivingCellInColumn` read the frontmost living occupant in a column.

`Action.Execute(intent)` is the perform entry. `FightController` calls it on resolve. `Action.CanExecute(intent)` uses the same miss rules as `Execute` and does not write damage or occupancy. `Attack.Execute` calls `ApplyHit(intent.Target, Damage)`. `ApplyHit` and `ApplyAffliction` are the only attack paths that call `GuardHelper.Intercept`. `CellAttackIntent.Target` is the living occupant of the cell, then `Intercept(character)`; if that cell has no living occupant, `Intercept(cell)` and the closest living guardian in front takes the hit. It still misses when that cell is empty and no such guardian exists. `Attack.CanExecute` is true when `Intent.Target` is non-null. `SimpleAttack` damages only the main target. Vertical and side attacks call base, then pass each collateral occupant to `ApplyHit`, and skip a null or already-damaged hit. Splits stay `D` then `D/2`, `D`/`D`/`D/2`, and full `Damage` per side. Vertical and side miss stay the base main-target miss. If the planned cell is empty and a guardian intercepts, the guardian takes the main hit and collateral still does not run, because `CollateralHits` requires a living occupant on that cell. `TelegraphedAttack` stores the occupant and the planned cell. If the stored target is alive and still on the grid, follow that character, then `Intercept(character)`. If the stored target is dead, gone, or the stored cell is illegal, resolve the miss cell (`FindCell(stored, livingOnly: false)`, else the planned cell) and `Intercept(missCell)`. A guarding character in front of that cell takes the hit. A non-guarding blocker still causes a miss. Public `Cell` stays null when the stored target is dead. `TelegraphedAttack.CanExecute` is true when `Target` is non-null and either the stored cell is still legal or `Target` is not the stored tracked occupant. `TelegraphedAttack.Execute` calls `ApplyHit` after that `CanExecute`. `ColumnAttack.MainTarget` is the frontmost living occupant and does not intercept. `Execute` calls `ApplyHit`. `ColumnAttack.CanExecute` is true when that front living occupant exists. An empty column still misses. `ColumnAttackIntent.Affected` calls `Intercept`. `BurnAttack.Execute` calls `ApplyAffliction(intent.Target, new Burn { Turns = Turns, Value = Damage })` and does not call `ReceiveDamage`. Tick damage stays on `TickAfflictions`. `Affected` is no longer an `Action` API. `Heal.LegalCells` is every living occupant on `AllyOccupants.Living` and `EnemyOccupants.Living` (duplicate `GridCell` values are allowed). `Heal.Plan(actor, cell, side)` stores that living occupant in `HealIntent`. `Heal.CanExecute` is true when `Intent.Target` is non-null. `Heal.Execute` calls `ReceiveHeal(Amount)`. `Guard.LegalCells` is `occupancy.FindCell(actor, livingOnly: true)`. `Guard.Plan` returns `GuardIntent`. `Guard.CanExecute` is true when the actor is alive. `Guard.Execute` returns that result and does not write occupancy. Success sets `actor.Guarding`. Failure does not. `Summon.LegalCells` is `GridHelper.NotOccupiedCells` on `Occupants(actor.Side()).All`. `Summon.Plan` returns `SummonIntent`. `Summon.CanExecute` is true when the actor is alive, the cell is still legal, occupancy exists, and `SummonMonsterHelper.Character(monster)` is non-null. `Summon.Execute` calls `CreateSummoned` with that ScriptableObject, adds the unit to `Batallion(side).Characters`, and `Place`s it, then `ApplyAffliction(new Doom { Turns = turns })`. It does not tick Doom that frame. It does not `SetIntents` for the summoned unit this round. Occupancy is the cap. `Summon` does not store a `CharacterSO`.

`GuardHelper.Intercept(character, occupancy)` intercepts attacks aimed at a living occupant behind a living Guard. The caller passes `Occupancy`, not `.Living`. Null `character` stays null. Null `occupancy` returns `character`. If `occupancy.FindCell(character, livingOnly: true)` is null, return `character`. Otherwise scan `occupancy.All` with the same guardian rules as the cell overload. If several qualify, pick the largest row in front. Otherwise return `character`. `GuardHelper.Intercept(cell, occupancy)` is used when the intended occupant is missing. Null `cell` or null `occupancy` returns null. Scan `occupancy.All` against that cell. Keep a candidate only when it is non-null, alive, `Guarding`, `FindCell(guardian, livingOnly: true)` is non-null, the same column as the cell, a strictly smaller row, and `OccupiedByHelper.Get` on `occupancy.All` at that cell is still that guardian. If several qualify, pick the largest row in front. Otherwise return null. It does not return a living occupant of `cell`. Both overloads share one candidate scan, do not read `BattleSession` or intents, and still require the guardian to be alive. `Redirect`, `IsGuarding`, and `GuardIntent.Executed` are gone. Planned Guard does not intercept until `Execute` sets `Guarding`. `FightController.Begin` clears `Guarding` on both battalions’ `Characters` and `Dead`, then `ClearIntents`, before new intents. Death does not clear `Guarding`.

`Move.CanExecute` uses the same false cases as `Move.Execute` without writing occupancy. `Move.Execute` Places destination then origin (swap / empty) and returns whether occupancy changed.

`MoveResolver` reads `Occupancy`:

- `CellsToMove(actor, occupancy)` uses `FindCell(actor, livingOnly: false)` and iterates `occupancy.All`. It returns every in-bounds cell except the actor’s current cell, including occupied cells. Empty cells clear the origin. Occupied cells swap: living partner or dead occupant moves to the origin.

`HudLocale` looks up HUD label text from the Unity Localization table collection `HUD` in `Assets/Localization/HUD`. Keys are `Attack`, `Move`, `Skill`, `Fight`, `Continue`, `Pending`, `Wait`, `SimpleAttack`, `Vertical2Attack`, `Vertical3Attack`, `SidesAttack`, `TelegraphedAttack`, `ColumnAttack`, `BurnAttack`, `Heal`, `Guard`, and `Summon`. `Text(string)` takes a key directly. Action buttons use the action `NameKey`. `TimelineSlotController` uses `Pending`, the planned action `NameKey`, or `Wait`. `HudController` applies the Fight or Continue label, and `ShowcaseHudController` applies the Showcase Fight label. Those controllers listen to `LocalizationSettings.SelectedLocaleChanged` and reapply their labels live so changing the language from the overlay updates the current scene without reloading.

`MenuLocale` looks up menu text from the Unity Localization table collection `Menu` in `Assets/Localization/Menu`. Keys are `Title`, `Language`, `Close`, `Locale.en`, and `Locale.es`.

`MenuShortcut` is created once at runtime with `DontDestroyOnLoad`. Escape toggles the overlay in any scene only when the level-up overlay is not presenting. Opening and closing go through `ScenePause`. `MenuController` builds the persistent menu canvas and its own persistent `EventSystem` (scene event systems are disabled while the menu is open), lists `LocalizationSettings.Instance.AvailableLocales`, writes `LocalizationSettings.SelectedLocale` when a language is chosen, and refreshes on `LocalizationSettings.SelectedLocaleChanged`. Its Close button calls `MenuShortcut.CloseMenu`.

`ScenePause` lives on the same `DontDestroyOnLoad` menu host. `Pause` increments holders. The first holder captures `Time.timeScale`, sets it to `0`, and disables the active scene’s camera input controllers (`CameraController`, `ClickController`, `HoverController`) and scene `EventSystem`. Later holders do not recapture `timeScale`. `Resume` decrements holders. The last holder re-enables those captured behaviours and restores the captured `timeScale`. GameObjects, renderers, camera, and gameplay MonoBehaviours stay enabled so the camera keeps rendering and coroutine/playback state is preserved; time-based playback pauses on `Time.timeScale = 0` and resumes where it stopped. The menu and the level-up overlay both call `ScenePause`. The overlay `EventSystem` is enabled only after pause.

`ActionLocale` looks up action details text from the Unity Localization table collection `Actions`. English is the project locale. Spanish exists. Locale comes from `LocalizationSettings.SelectedLocale`; there is no `Language` enum.

- `Text(action)` returns the localized details string. An `Attack` starts with the localized `NameKey` (`SimpleAttack`, `Vertical2Attack`, `Vertical3Attack`, `SidesAttack`, `TelegraphedAttack`, `ColumnAttack`, `BurnAttack`), then interpolates damage, melee vs ranged targeting, and a type-specific logic line (`Attack.Logic.*`, including `Attack.Logic.Burn`). Other actions look up `NameKey` (`Move`, `Heal`, `Guard`, `Summon`). `Title(action)` is the first non-empty line of `Text`. `Body(action)` is the remaining lines after that title, skipping one leading blank. Same Actions keys; no extra locale keys.

`Intent` is abstract and holds runtime `Action`, `Actor`, `Side`, and `TargetGrid`. `TargetGrid` is virtual. `IdleIntent` is Pending and Wait: `Target` and `Cell` are null and `Affected` is empty. `MoveIntent` stores the destination cell; `Target` is the occupant of that cell on `TargetsEnemyGrid`, and `Affected` is the occupant of that cell on the actor's own grid. `CellAttackIntent` stores the planned cell; `Target` is the living occupant of that cell on the opposing grid, then `Intercept(character)`, else `Intercept(cell)`, and `Affected` is that target plus `Intercept` unique collateral hits from `CollateralHits` (behind or beside, depending on `Range`). `TelegraphedAttackIntent` stores the occupant of the clicked cell and the planned cell. `Tracked` is that stored occupant. `Cell` follows that character while alive and stays null when the stored target is dead. `Affected` is the unique intercepted hits when the stored cell is still legal; otherwise `[Target]` when `Target` is a miss-intercept guardian. `ColumnAttackIntent.Cell` is the clicked cell and `Affected` calls `Intercept` on the frontmost living occupant in that column. An empty column still misses. `HealIntent` stores the occupant; `Target` is that character while alive else null, `Cell` is `Occupants(target.Side()).FindCell(target, livingOnly: false)`, and `Affected` is `[Target]` or empty. `HealIntent.TargetGrid` is `target.Side()` when a target is stored, otherwise the base grid. `GuardIntent` targets the actor while alive; `Cell` is `Occupants(Actor.Side()).FindCell(Actor, livingOnly: false)`, `Affected` is `[Target]` or empty, and `TargetGrid` is `Actor.Side()`. `SummonIntent` stores the destination cell; `Target` is the living occupant of that cell on `Occupants(Actor.Side()).Living` (null before `Execute`, the summoned ally after `Place`), `Affected` is `[Target]` or empty, and `TargetGrid` is `Actor.Side()`. `IsPending` is true when an ally has no action. A null action on an enemy is Wait. `TargetsEnemyGrid` asks the action which grid the cell is on. Ally `Heal` is not an `Attack`, so `TargetsEnemyGrid` is false. `ActionTargets.Contains(cell, side)` for `Heal` is true when `cell` is in `Cells` and `Occupants(side).Living` has a living occupant there; it does not use `TargetsEnemyGrid`. Other actions still require the action’s target grid to match `side`.

Cell-based attack targets are the living occupant of `Cell` on the opposing occupancy array, then `Intercept(character)`, or `Intercept(cell)` when that cell has no living occupant, read at preview, block, and perform time. `TelegraphedAttack` follows a living stored target still on the grid, then `Intercept(character)`. A dead, gone, or illegal stored target resolves the miss cell and `Intercept(missCell)`. A guarding character in front of that cell takes the hit. A non-guarding blocker still causes a miss. Public `Cell` stays null when the stored target is dead.

`Brain.Decide` builds enemy intents from each enemy’s action list. It uses the first `Attack` that has a legal cell, picks one of those cells at random, and stores `attack.Plan(enemy, cell)`. Enemies never move and do not choose `Heal`, `Guard`, or `Summon`. An enemy with no legal attack waits. `Brain.Decide` is still Attack-only.

`GridHelper` converts row/column to world position. `GetStandPosition` is the stand height used by spawn, Place, and move travel. `NotOccupiedCells(occupants)` returns empty in-bounds cells via `OccupiedByHelper.IsOccupied`; null occupants empty list.

`GridHighlightHelper` is presentation-only. It owns every non-idle ritual-circle tint and its priority. Callers pass occupancy and event payloads; it does not subscribe or read `BattleSession`. False is idle/none. `TryGetThreatColor(ally, intents, out color)` ranks incoming Attack hits purple > red > orange (`TelegraphedColor`, `AttackColor`, `CollateralColor`) without reading the session. `GridCellController` still paints idle/empty alpha. `ShiningController` shines the same RGB (ignore alpha); idle/empty translucent white is no shine.

`MoveTravelHelper.TryGetTravel(intent, occupancy, grid, ...)` uses `FindCell(intent.Actor, livingOnly: false)` and `Get` on `occupancy.All`. It returns the actor stand positions and the living destination occupant for a move.

`FindCharacterView` looks up views. `Find` matches a living or dead character. `FindAllDeadAtCell` returns dead views at a cell for move presentation when a corpse is not yet displaced in the view layer.

`FindPrefab` and `BatallionHelpers` look up by id or cell. `FindActionIcon.Find(action, icons)` matches `action.NameKey` to an `ActionIcon` row (`nameKey` + `Sprite`) and returns that sprite, or null.

`ActionDetailsPanel.Show(details, action, icons, host, below)` fills the panel `Icon` (`Image`), `Title` (`Text`), and body `details` from `ActionLocale` and `FindActionIcon` using the caller-passed icon list, then reparents below `host` when asked. `Hide` deactivates and can reparent home.

`InstantiateBatallion` spawns unit views and attaches `CharacterShared` (`AfflictionController`, `LifeChangedController`, `LevelChangedController`, `ShiningController`) unless the unit already has one. The Battle overload reads `BattleSession` occupants. The `BatallionSO` overload builds a local occupancy array from battalion members and does not read or write `BattleSession`. `SpawnOne` is the public single-unit spawn (FindPrefab, stand position, side rotation, Instantiate under the given root, AttachCharacterShared, Setup). `BattleInstantiator` exposes `CharacterPrefabs` and `CharacterShared` for mid-fight summon spawn.

`LoadBatallions.FromFolder(folder)` returns every `BatallionSO` in `Assets/Assets/Batallions/Allies` or `Enemies`. The caller passes the folder path.

`ExperienceHelper.ToNextLevel(level)` always returns `1` (`level` is unused).

`SummonMonsterHelper.Id(monster)` maps `SkeletonSoldier` → `skeleton_soldier`, `SkeletonSoldierBow` → `skeleton_soldier_bow`, `SkeletonSoldierSpear` → `skeleton_soldier_spear`, `SkeletonSoldierScythe` → `skeleton_soldier_scythe`, and `_` → `""`. `SummonMonsterHelper.Character(monster)` returns null when that id is empty; otherwise the first `Resources.FindObjectsOfTypeAll<CharacterSO>()` whose `Id` matches, else null. `FindObjectsOfTypeAll` is the load path.

`CharacterAnimationHelper` plays `Animator` states on layer 0 and returns the clip length used for presentation timing. There is no legacy `Animation` path. It stays argument-only.

Helpers:

- take the arrays and objects they need as parameters
- return values
- stay free of event subscriptions
- stay free of HUD, fight, and selection calls

Controllers and session code read `BattleSession`, then pass those values into helpers.

## Events

Every player input and every game-flow step is a static event class. Battle events live under `Battle/Presentation/Events/`. Showcase picker events live under `Showcase/Presentation/Events/`.

Shape:

- current payload when the event has state
- `Changed` for state that stays until the next set/clear
- `Raised` for a click or a one-shot flow step
- `Set` / `Clear` / `Raise` as the write API
- `[NoAutoStaticsCleanup]`
- `public static partial class`

The project has its own `Action` class. A parameterless event uses `event System.Action`. A typed event uses `Action<T>`.

### Input and flow events

| Event | Raised by | Payload |
| --- | --- | --- |
| `CellHover` | `HoverController` | hovered `GridCellController` |
| `CellClick` | `ClickController` | clicked `GridCellController` |
| `CharacterClick` | `ClickController` | clicked `CharacterController` |
| `WorldClick` | `ClickController` | click that hit neither character nor cell |
| `ActionClick` | Action button | clicked `Action` |
| `FightClick` | Fight button | none. `Planification` starts the sequence; `Review` continues |
| `PlanificationBegin` | `FightController` | none (after intents exist) |
| `AllyBatallionClick` | `ShowcaseBatallionSlotController` | clicked ally `BatallionSO` |
| `EnemyBatallionClick` | `ShowcaseBatallionSlotController` | clicked enemy `BatallionSO` |
| `ShowcaseFightClick` | Showcase Fight button | none |
| `TimelineHover` | `TimelineSlotController` | hovered `Intent` |
| `TimelineClick` | `TimelineSlotController` | clicked `Intent` |
| `BattleStart` | `BattleInstantiator` | battle finished spawning |
| `TurnBegin` | `FightController` | next Planification turn |
| `FightBegin` | `FightController` | resolution started |
| `FightPresent` | `FightController` | presentation scheduling started |
| `IntentPlay` | `AnimationController` | intent being presented |
| `IntentResolve` | `AnimationController` | intent about to execute |
| `LifeChanged` | `Character.ReceiveDamage`, `Character.ReceiveHeal` | `Change` (`Character`, `Amount`, `IsHeal`) when amount > 0 |
| `LevelChanged` | `Ally.GainExperience` | `Change` (`Character`, `Level`) once per level increment |
| `LevelUpPresent` | `LevelUpController` | `Change` (`Character`, `Level`) when that queued level-up starts presenting |
| `LevelUpCardClick` | level-up card buttons | card index |
| `PresentationEnd` | `AnimationController` | presentation scheduling finished |
| `FightEnd` | `FightController` | resolution finished |

### State events

| Event | Written by | Readers |
| --- | --- | --- |
| `CharacterSelection` | `HudController` | timeline slots |
| `CellSelection` | `HudController` | `GridCellController`, `ShiningController` |
| `ActionTargets` | `HudController` | grid cells, `FightController`, action buttons, `ShiningController` |
| `IntentPreview` | `TimelineController`, `FightController`, `AnimationController` | grid cells, `ShiningController`. `Current` is the shown intent; `Show` sets it, `Clear` sets null |
| `Phase` | `FightController` | `HudController` Fight/Continue label, `FightController.Refresh` |
| `FightController.Changed` | `FightController` after intent writes, when `IsFighting` flips, and after phase writes | timeline, fight button. The list itself is read from `BattleSession.Intents` |
| `AllyBatallionSelection` | `ShowcaseHudController` | showcase slots, `ShowcaseInstantiator`, fight button |
| `EnemyBatallionSelection` | `ShowcaseHudController` | showcase slots, `ShowcaseInstantiator`, fight button |

`CellClick.Consume()` and `CharacterClick.Consume()` mark a click as handled after an action target is assigned, so HUD selection stays on the ally and `CellSelection` can clear.

## Who raises, who listens

Input sources only raise events.

- `HoverController` sets or clears `CellHover`
- `ClickController` raises `CharacterClick`, `CellClick`, or `WorldClick`
- Action buttons raise `ActionClick`
- Fight button raises `FightClick`
- Timeline slots raise `TimelineHover` and `TimelineClick`
- `Character.ReceiveDamage` / `Character.ReceiveHeal` raise `LifeChanged` when the amount is greater than 0
- `Ally.GainExperience` raises `LevelChanged` once per level increment
- `LevelUpController` raises `LevelUpPresent` when it starts the next queued level-up
- Level-up card buttons raise `LevelUpCardClick`
- `FightController.Begin` after SetIntents and `Changed` raises `PlanificationBegin`
- `BattleInstantiator` raises `BattleStart`
- Showcase slots raise `AllyBatallionClick` / `EnemyBatallionClick`
- Showcase Fight button raises `ShowcaseFightClick` (not `FightClick`)

Only controllers subscribe.

`HudController`

- `CellHover`: if the hovered cell has a living occupant (`OccupiedByHelper.Get` on `BattleSession.Occupants(cell.Side).Living`), present that character’s HUD (life bar; buttons if ally-side (`Ally` or `Summoned`) and `BattleSession.Phase` is `Planification`) without writing `CharacterSelection`, `CellSelection`, or targets. When hover is empty or cleared, present `CharacterSelection.Current` if set, else hide HUD visuals. Hover life-bar presentation stays available outside `Planification`
- Action buttons show the selected ally-side unit’s actions when one is selected, and the hovered ally-side unit’s actions only when none is selected. Action buttons stay hidden unless `BattleSession.Phase` is `Planification`, including `Review`
- `CellClick`: only in `Planification`. On a completed action-target click, clear `CellSelection`; otherwise write `CellSelection` for the clicked cell, then select the occupant, or hide on an empty cell
- `CharacterClick`: only in `Planification`. On a completed action-target click, clear `CellSelection` and keep HUD selection on the ally-side unit; otherwise write `CellSelection` for that character’s cell, then select the clicked character
- `WorldClick`: only in `Planification`. Hide and clear `CellSelection`
- `ActionClick`: only in `Planification`. If the selected ally owns the action, call `FightController.PlanAction(selected, action)`. `Guard` stores `Plan` on the actor’s current cell and does not enter cell targeting. Other actions call `ActionTargets.Show` with `action.LegalCells(selected)`.
- `FightBegin`: hide and clear `CellSelection`
- `IntentResolve`: refresh life and affliction overlay via existing Refresh
- `TimelineClick`: only in `Planification`. If the intent is an ally, `Show(intent.Actor)`
- `Phase.Changed` and locale changes: apply `Fight` in `Planification` and `Continue` in `Review`

`FightController`

- owns the turn sequence `Planification` → `PreBattle` → `Battle` → `PostBattle` → `Review` and exposes `SetPhase`, `NotifyChanged`, `StartBattle`, `PlanAction`, and `Refresh` for phase controllers
- `PlanAction(actor, action)` stores `Guard` immediately on the actor’s current cell and returns true; other actions open `ActionTargets` and return false. `HudController` clears selection when `PlanAction` returns true.
- `IsFighting` stays true only during `Battle` resolution (`FightBegin` through `PresentationEnd`)
- `BattleStart` / `TurnBegin`: `Begin` clears `Guarding` on both battalions’ `Characters` and `Dead` with `ClearIntents`, enters `Planification`, builds intents onto `BattleSession`, then raises `Changed`, then `PlanificationBegin`
- `CellClick`: only in `Planification`. If action targeting is active and the cell is legal for that action, store `Action.Plan(actor, cell, side)` on `BattleSession` and raise `Changed`
- `CharacterClick`: only in `Planification`. If action targeting is active and the character’s cell is legal for that action, store `Action.Plan(actor, cell, side)` on `BattleSession` and raise `Changed`
- `FightClick`: in `Planification` when every intent is ready, delegate to `PreBattleController.Enter`. In `Review`, raise `TurnBegin`. Ignore other phases
- `StartBattle`: set resolving/`IsFighting`, enter `Battle`, raise `Changed`, refresh, raise `FightBegin`, clear `IntentPreview`, then raise `FightPresent`
- `IntentResolve`: execute `Action`. A miss still applies no damage. Refresh views after a successful move, Place displaced corpses at the mover origin when that origin occupancy is empty, and clear dead occupancy while leaving views active. After a successful move it refreshes views and Places displaced corpses. After a successful `Summon`, spawn one view through `InstantiateBatallion.SpawnOne` (BattleInstantiator `[0]`, actor view parent as the Allies root, occupant after Place). `RegisterDeathsFromOccupancy` registers dead occupants and leaves views active. `LevelChanged` only enqueues. After death wait, each queued level-up plays that character's VFX unpaused, then pauses the scene for that overlay; fight presentation continues only after the queue is empty.
- `PresentationEnd`: clear `IntentPreview`, raise `FightEnd`, raise `Changed`, then delegate to `PostBattleController.Enter`
- Fight button: show in `Planification` when ready and both sides live; show in `Review` when both sides live; hide in `PreBattle`, `Battle`, `PostBattle`, and when a side has no living units

`PreBattleController`

- `Enter`: set `PreBattle` through `FightController.SetPhase`, tick `AfflictionTick.PreBattle` on both living rosters (`PreBattleController.TickRoster`), call `BattleSession.RegisterDeathsFromOccupancy`, then call `FightController.StartBattle`

`PostBattleController`

- `Enter`: set `PostBattle` through `FightController.SetPhase`, tick `AfflictionTick.PostBattle` on both living rosters, call `BattleSession.RegisterDeathsFromOccupancy`. If both sides still have living units, set `Review`, call `FightController.NotifyChanged`, and `FightController.Refresh`. If a side is wiped, `Refresh` only so the fight button hides and the turn stops

`AnimationController` lives in `Turn/Presentation` because it owns fight presentation scheduling. `CharacterController` plays `Attack`, `Guard`, `Death`, `Hit_Front` (`PlayHit`), and `Idle` on the prefab `Animator` (layer 0). Move travel interpolates the prefab root. `ResetBodyPose` only crossfades `Idle`. `AnimationController` does not wait on hit, the same as floaters.

- `FightPresent`: copy `BattleSession.Intents` and schedule presentation
- start each living intent only after the previous presentation has finished or been skipped, and 0.6s after the previous start. An intent starts only when no still-executing intent’s `Affected` contains that actor, and not while `DeathWaitUntil` is in the future
- skip a dead or null actor with no `IntentPlay` or `IntentResolve`
- on start: show `IntentPreview`, raise `IntentPlay`. If the action cannot execute, skip the attack clip and move travel and wait 0.6s. Otherwise play the actor prefab Guard clip when the action is `Guard` and a clip exists, play the attack clip when the action is `Attack`, `Heal`, or `Summon` and a clip exists, otherwise wait 0.6s. Do not play Attack for Guard. A Move interpolates the actor root from the origin cell to the destination cell over 0.6s. A swap starts the living partner traveling destination to origin in the same window. If the destination has no living partner, every laying corpse view on that cell also travels destination to origin in the same window and stays in the death pose
- when presentation ends: `ResetBodyPose` if an attack clip played (crossfade to `Idle`); finish actor, partner, and corpse move travel when those views exist
- raise `IntentResolve` at `AttackImpactNormalizedTime` of the attack clip when `Attack`/`Heal`/`Guard`/`Summon` played a clip with duration greater than 0; otherwise when the presentation wait ends (move, miss, no clip, duration 0). Do not wait for clip finish. After every earlier intent has resolved or been skipped
- clip finish `ResetBodyPose` stays at full clip length; do not cut the attack clip
- after `IntentResolve`, play death on newly dead views, hold the laying pose, and wait for the clip before the next intent start and before `PresentationEnd`
- waits on the level-up queue at present start, after death wait, and before `PresentationEnd`. Does not start the next intent while the queue is busy. Starts the next queued level-up, then waits unpaused until `VfxReadyTime` so that level-up VFX can finish before the overlay
- after every intent has resolved or been skipped, remaining started presentations have finished, death wait is done, and the level-up queue is empty: raise `PresentationEnd`. Do not raise `PresentationEnd` while a started clip is still playing or while a level-up overlay is queued or presenting

`LifeChangedController`

- `LifeChanged`: same spawn rules; red `TextMesh` when `IsHeal` is false, `Color.green` when true. Overlapping hits still overlap. `OnDisable` destroys leftovers. After the floater, the same living-damage gate (`!IsHeal`, still alive, `!DeathPresented`) plays `PlayGuard` when `change.Character.Guarding`, otherwise `PlayHit` (`Hit_Front`). Does not yield or wait on the clip.

`LevelChangedController`

- `LevelUpPresent`: filters to the parent character. Instantiates the serialized level-up prefab unparented at the view position, applies additive Diffuse/Glow materials, plays Animator state `LevelUp` via `CharacterAnimationHelper` when a clip and controller exist at speed 2 (~1.06s), and SmoothStep-eases additive intensity in over 0.12s and out over 0.18s. Destroys the instance when that duration ends. Plays only for the current queued level-up. Overlays do not start from this controller. `OnDisable` destroys leftovers.

`LevelUpController`

- `LevelChanged`: enqueue the change. Does not play VFX or pause in this handler
- owns the FIFO of level-ups and presents one at a time: dequeue, raise `LevelUpPresent`, record `VfxReadyTime`, wait unpaused for that VFX, then pause and show three blank cards with its own `EventSystem`
- if the character view is missing, skip VFX and still show that level-up's cards
- pause and resume go through `ScenePause`. Show pauses then activates the overlay; hide deactivates the overlay then resumes
- `LevelUpCardClick`: hide the overlay, resume, then start the next queued level-up if one remains
- `BattleStart`: clear the FIFO
- `OnDisable`: hide the overlay, clear the FIFO, and resume if this controller still holds a pause

`ShiningController`

- `IntentPreview`, `CellHover`, `CellSelection`, `ActionTargets`, `BattleStart`, `IntentResolve`, `PlanificationBegin`: resolve the parent character’s cell (`FindCell` living or dead) and call `GridHighlightHelper.TryGetColor` with the same occupancy and event payloads as the circle. True pulse-shines that RGB (ignore alpha), interpolating emission at the circle fade speed with a very subtle pulse whose phase starts at min when that shine starts (not `Time.time`). Helper none or `DeathPresented` / missing view or cell turns shine off (envelope to 0). `PlanificationBegin` shines living allies for 1s via `TryGetThreatColor` (highest incoming-hit rank) with SmoothStep ease-in then ease-out and no pulse; flash wins until expiry, then the helper. `StopImmediate` clears the flash window. Does not listen to `CharacterSelection`. Skips `SpriteRenderer` and `CharacterShared` children. `StopImmediate` on disable and when death presentation starts. `CharacterController.PlayDeath` only calls `StopImmediate`

`GridCellController`

- the ritual circle has one colour per state. `GridHighlightHelper` picks every non-idle tint; the circle fades to that colour and returns to translucent white idle (`IdleColor`) when the helper returns false. An unoccupied idle cell uses a lower `EmptyAlpha`; selected, target, hover, and preview colours stay the helper colour. Occupancy is read from `BattleSession.Occupants(side)` on `BattleStart` and `IntentResolve` and passed into the helper
- `CellHover`: white hover circle; yellow when the hovered cell is a legal action target; an aura of particles in the circle’s current colour rises from the cell while it is hovered. Occupied hover also shines the occupant
- `CellSelection.Changed`: persistent blue selected circle
- `CharacterSelection.Changed`: when the selected living character occupies this cell, the ritual rotates slowly on Y with a SmoothStep ease-in; when that character is unselected (or the selection leaves this cell), the ritual returns to its rest yaw along the shortest path, faster, with a SmoothStep ease-in-out. Spin only; not used for colour or shine
- `ActionTargets.Changed`: red when the active action targets opponents, purple when that action is `TelegraphedAttack`, green when it targets the actor’s own side; when targeting is active and the hovered cell is legal, other cells in `Action.Plan(...).Affected` turn orange; a hovered `ColumnAttackIntent` tints the rest of that opposing column a softer red and the front living cell (`Affected[0]`) attack-red
- `IntentPreview.Changed`: actor cell uses a soft low-alpha gold preview (not solid yellow) and the cell aura plays while that preview is shown; target preview circle colours; a Move destination previews on the actor’s own grid, including empty cells; an Attack destination previews on the opposing grid, including empty cells; other characters in `Intent.Affected` preview orange; a `TelegraphedAttackIntent` destination is purple; a `ColumnAttackIntent` tints every opposing cell in `intent.Cell.Column` a softer red and the front living cell (`Affected[0]`) attack-red; a `GuardIntent` still greens cells behind in-column (`row > actor`) on the actor’s grid (same as Move), including empty cells. Preview payload is `IntentPreview.Current`

`TimelineController`

- on enable, show `BattleSession.Intents`
- `FightController.Changed`: refresh slots
- `TimelineHover`: show or clear `IntentPreview`. `MovePreviewArrowController` draws a wide grey floor ribbon from the actor stand position to the destination cell stand position only for `MoveIntent`; when `MoveIntent.Affected` has the destination occupant, a second ribbon on the other side of the path returns that occupant to the origin. A Move does not use a target view, so the arrow tip does not shift. A null `Cell` draws no arrow. `Review` uses this same hover path to inspect resolved intents
- owns the shared action `Details` panel and icon list used when a timeline slot is hovered

`TimelineSlotController`

- pointer enter/exit raises `TimelineHover` and shows the shared `Details` panel (`ActionDetailsPanel` + `ActionLocale` from the planned action, icon from `TimelineController.Icons`) below the slot when the intent has an action. Pending and Wait show no panel
- pointer click raises `TimelineClick`
- `CharacterSelection.Changed`: slot color; selected ally blue, created ally intent green, created ally intent blue after that slot is clicked, enemy intents red
- `IntentResolve`: fade the matching slot when that intent resolves (impact for Attack/Heal/Guard/Summon clips, otherwise when the presentation wait ends); if the intent has an action and `CanExecute` is false, show the slot’s Miss child. `Show` keeps played fade and the Miss cross when the same `Intent` instance is shown again, so `Review` refresh does not wipe the battle record. A different intent restores full opacity and hides the cross

`ActionButtonController`

- owns its click, label, details panel, icon list, highlight, and language refresh
- pointer click raises `ActionClick` with its action
- pointer enter/exit shows or hides its own `Details` child
- hovering a `Guard` button raises the same `IntentPreview` as a `GuardIntent` on the timeline for that button’s ally owner; pointer exit restores `TimelineHover.Current` when a timeline slot is still hovered, otherwise clears `IntentPreview`
- highlight is red when `ActionTargets.Action` is its action and the action targets opponents, green when it targets the actor’s own side

`ShowcaseHudController`

- on enable, load every `BatallionSO` from the Allies and Enemies folders and instantiate one slot button per asset
- `AllyBatallionClick` / `EnemyBatallionClick`: write the matching selection
- `AllyBatallionSelection` / `EnemyBatallionSelection`: show the Fight button when both Current are set
- `ShowcaseFightClick`: `BattleSession.Set` with the selected pair, then load `Battle`

`ShowcaseInstantiator`

- `AllyBatallionSelection` / `EnemyBatallionSelection`: destroy that side’s previous grid and unit roots, then spawn preview grids and idle units from the `BatallionSO`. Does not raise `BattleStart` or call `BattleSession.Set`

`ShowcaseBatallionSlotController`

- pointer click raises `AllyBatallionClick` or `EnemyBatallionClick`
- `*BatallionSelection.Changed`: selected slot ally blue / enemy red; others gray

## Battle flow

1. Showcase picker selects battalions; Fight calls `BattleSession.Set` then loads `Battle`. Alternate: Overworld `BattleStarter` still does the same with its serialized pair.
2. `BattleInstantiator` spawns grids and units, then raises `BattleStart`.
3. `FightController.Begin` clears `Guarding` on both battalions’ `Characters` and `Dead` with `ClearIntents`, enters `Planification`, builds ally pending intents and enemy intents from `Brain` onto `BattleSession`, sorts them, raises `Changed`, then raises `PlanificationBegin`.
4. In `Planification` the player selects an ally, chooses an action, and clicks a legal cell or character for that action. The Fight button starts the sequence when every intent has an action.
5. `PreBattleController` sets `PreBattle`, ticks `PreBattle` afflictions (e.g. `Burn`) on both living rosters, registers deaths from occupancy, then calls `StartBattle`. `Battle` raises `FightBegin`, then `FightPresent`. PreBattle affliction XP is drained at the start of presentation. `AnimationController` starts each living intent only after the previous presentation has finished or been skipped, and 0.6s after the previous start, so the miss check matches later `Execute`. An intent waits if a still-executing intent’s `Affected` contains its actor, or while death wait is active. Each start previews the intent and raises `IntentPlay`. A missed intent shows a cross on its timeline slot when it resolves. A miss skips the attack clip and move travel and still waits 0.6s. A hit plays the actor prefab Guard clip, attack clip, or programmatic move travel from the origin cell to the destination cell. A swap starts both views together. A move onto a corpse cell starts the laying corpse traveling destination to origin in the same window. `IntentResolve` runs at `AttackImpactNormalizedTime` of an Attack/Heal/Guard/Summon clip with duration greater than 0, otherwise when the presentation wait ends (move, miss, no clip, duration 0), and in speed order. Damage applies on resolve while the actor can still be in Attack. Clip finish `ResetBodyPose` stays at full clip length. After a `BurnAttack` resolve, `AfflictionController` shows the remaining affliction with `burnSprite` for `Burn` and `doomSprite` for `Doom`; PreBattle tick or death hides it. After a successful `Summon`, `FightController` spawns the summoned view at `IntentResolve`. After a successful move, living occupants are Placed from occupancy, and displaced corpse views are Placed at the mover origin. Corpse displacement is visual/view state; occupancy stays empty for the corpse. `RegisterDeathsFromOccupancy` registers dead occupants and leaves views active. `GainExperience` from those deaths may raise `LevelChanged`; `LevelUpController` enqueues each raise and does not play VFX yet. After `IntentResolve`, `AnimationController` plays death on newly dead views and waits for the clip. Dead views stay laying, every child renderer fades transparent, with the root collider off. After death wait, each queued level-up plays that character's VFX unpaused via `LevelUpPresent`, then pauses the scene for that overlay; fight presentation continues only after the queue is empty. Then `PresentationEnd` (after remaining started presentations finish, death wait, and the level-up queue) and `FightEnd`. Escape is ignored while a level-up overlay is presenting.
6. `PostBattleController` sets `PostBattle`, ticks `PostBattle` afflictions (e.g. `Doom`) on both living rosters, and registers deaths from occupancy. If a side is wiped, the fight button hides and the turn stops. If both sides still have living units, it enters `Review`, keeps the resolved intents on the timeline so the player can hover them, and shows `Continue` on the Fight button. Continue raises `TurnBegin`, which rebuilds pending and enemy intents and returns to `Planification`.

Play verification for this feature starts from Showcase. Overworld remains a valid alternate start.

## How to implement new work

### New player input

1. Add a static event class next to the existing ones.
2. Raise it from the input source only.
3. Subscribe from the controller that owns the reaction.
4. If the reaction changes shared state, write that state through the matching state event.

### New helper

1. Put it in the domain `Core/Helpers/` or `Presentation/Helpers/` folder.
2. Pass every array, character, and grid the method needs.
3. Return the result.
4. Leave event subscription and session reads to controllers.

### New occupancy read or write

New occupancy write: `Place`. New character-to-cell read: `occupancy.FindCell`. Cell contents: `OccupiedByHelper.Get` on `All` or `Living`.

### New action

1. Subclass `Action` or `Attack`.
2. Add it to the character’s action list.
3. Optionally set `nameKey`.
4. Add any new `nameKey` to the HUD and Actions tables in English and Spanish.
5. `Plan` must return the matching `Intent` subclass. `BurnAttack` uses `CellAttackIntent`. `Heal` uses `HealIntent`. `Guard` uses `GuardIntent`. `Summon` uses `SummonIntent`.
6. A new visualization or targeting rule gets a new `Intent` child only when `MoveIntent`, `CellAttackIntent`, `TelegraphedAttackIntent`, `ColumnAttackIntent`, `HealIntent`, `GuardIntent`, or `SummonIntent` cannot express it.

### New character

1. Create an `AllySO` or `EnemySO` (`Healer` is an `AllySO` with `SimpleAttack`, `Heal`, and `Move`. `Witch` is an `AllySO` with `SimpleAttack`, `Summon`, and `Move`).
2. Add it to a `BatallionSO` with row and column.
3. Map the same `CharacterSO` to a prefab on `BattleInstantiator`.
4. Keep runtime identity on `Character.Id`.
5. Wire prefab presentation (allies and enemies use the same contract): `Animator` with `Idle`, `Attack`, `Death`, and `Hit_Front` on layer 0; the tank also has `Guard` (Skill_Geomgyeong) with `guardClip` on `AllyController`. Assign matching FBX clips on `AllyController` or `EnemyController` for duration (`hitClip` for `Hit_Front`); root `CapsuleCollider`. Move clip stays unused by fight presentation; move travel lerps the root. Death plays after `IntentResolve` and holds the laying pose. Do not add `AfflictionController`; spawn attaches `CharacterShared`. See `Assets/Assets/Enemies/Metin2/README.md` and `Assets/Assets/Allies/Metin2/README.md`.

### New controller reaction

Subscribe in `OnEnable`, unsubscribe in `OnDisable`, and keep the handler on the controller that owns that reaction.

## Naming

- Runtime types: `Character`, `Batallion`, `Intent`
- Authoring types: `CharacterSO`, `BatallionSO`
- Views: `GridCellController`, `HudController`, `ActionButtonController`, `FightController`, `PreBattleController`, `PostBattleController`, `AnimationController`, `AfflictionController`, `LifeChangedController`, `LevelChangedController`, `ShiningController`, `LevelUpController`
- Events: noun for the input or state, `Changed` or `Raised`
- Helpers: `SomethingHelper` or a clear static verb class such as `AttackResolver`, `ExperienceHelper`

Use `FindObjectsByType<T>()` without a sort mode.
