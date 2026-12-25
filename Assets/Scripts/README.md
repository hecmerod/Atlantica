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
  HUD/          selection HUD and timeline
  Menu/         ESC menu, language picker, scene shortcuts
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

**ScriptableObjects** hold authored data: `CharacterSO`, `AllySO`, `EnemySO`, `BatallionSO`, `BatallionMemberSO`. They describe identity, stats, actions, and starting row/column.

**Core** holds runtime objects and rules: `Character`, `Ally`, `Enemy`, `Life`, `Attack`, `Move`, `Skill`, `Batallion`, `Grid`, `GridCell`, `Intent`, `BattleSession`, `Brain`, `AttackResolver`. `Attack` is abstract; `SimpleAttack`, `Vertical2Attack`, and `Vertical3Attack` are the concrete attacks. `BattleSession` holds the current intent list. `Intent` remains a Turn runtime type. `Action.Execute` is the perform API.

**Presentation** holds Unity objects: controllers, views, input, instantiation, and events.

`CharacterFactory.Create(CharacterSO)` builds the runtime `Ally` or `Enemy`. The same runtime instance lives in `Batallion.Characters` and in the occupancy array. Prefab lookup matches `CharacterSO.Id` to `Character.Id`.

## Session ownership

`BattleSession` owns the current battle:

- `Allies` / `Enemies`
- `AllyGrid` / `EnemyGrid`
- `AllyOccupants` / `EnemyOccupants`
- current-turn `Intents`

`BattleSession.Set` creates the grids, builds runtime battalions, allocates occupancy, fills each cell from the ScriptableObject members, and clears intents.

`BattleSession.Occupants(isEnemy)` returns the matching occupancy array.

Occupancy is `Character[,]`. Row `0` is the front row. The ally grid is 3x3. The enemy grid size comes from `BattleSession.Set`.

Write occupancy on `BattleSession` or on the array the caller already holds. Clear a dead unit with `occupants[row, column] = null`. `Move.Execute` writes the occupancy array it receives (`ownOccupants`).

## Helpers

Helpers are static methods. The caller passes every value the helper needs.

`OccupiedByHelper` reads an occupancy array:

- `Get(occupants, row, column)`
- `IsOccupied(occupants, row, column)`
- `FindCell(occupants, character)`

`AttackResolver.CellsToAttack(attack, characters)` returns legal target cells on the occupancy array it receives.

- Ranged: every living occupant
- Melee: every living occupant with no living unit in front of it in the same column

`Action.Execute(actor, destination, ownOccupants, opposingOccupants)` is the perform entry. `FightController` passes `BattleSession` occupancy arrays and does not resolve attacks or moves itself.

`Attack.Execute` looks up the opposing occupant at `Destination`, misses if that cell is empty or dead, then applies `SimpleAttack` / `Vertical2Attack` / `Vertical3Attack` damage. Those still receive `(target, occupants)` internally. `SimpleAttack` damages only the target. `Vertical2Attack` and `Vertical3Attack` damage the target, then call `AttackResolver.CollateralDamage(attack, target, characters)` and damage each returned `CollateralTarget.Character`. Vertical attacks still use `AttackResolver.CollateralDamage`. `CollateralDamage` returns only the characters behind the main target, never the target itself, as `List<CollateralTarget>` with the living character and its `Distance` in rows from the target: `Vertical2` scans up to distance `1`, `Vertical3` up to distance `2`. `CollateralDamage` also has a `(target, characters, maxDistance)` overload used by the range wrapper.

`Move.Execute` writes `ownOccupants` as today and returns whether occupancy changed.

`Skill.Execute` is a no-op stub.

`MoveResolver` reads an occupancy array:

- `CellsToMove(actor, occupants)` returns every in-bounds cell except the actor’s current cell, where the occupant is null or living
- `IsLegalDestination(actor, destination, occupants)` is true when the destination is in `CellsToMove`

`HudLocale` looks up HUD label text from the Unity Localization table collection `HUD` in `Assets/Localization/HUD`. Keys are `Attack`, `Move`, `Skill`, `Fight`, `Pending`, and `Wait`. `Text(string)` takes a key directly; `Text(ActionType)` and `Text(IntentAction)` map the enum name to the matching key. `HudController` applies the action button and Fight labels, `TimelineSlotController` applies the action label, and `ShowcaseHudController` applies the Showcase Fight label. All three listen to `LocalizationSettings.SelectedLocaleChanged` and reapply their labels live so changing the language from the overlay updates the current scene without reloading.

`MenuLocale` looks up menu text from the Unity Localization table collection `Menu` in `Assets/Localization/Menu`. Keys are `Title`, `Language`, `Close`, `Locale.en`, and `Locale.es`.

`MenuShortcut` is created once at runtime with `DontDestroyOnLoad`. Escape toggles the overlay in any scene. Opening captures `Time.timeScale`, sets it to `0`, disables the active scene’s camera input controllers (`CameraController`, `ClickController`, `HoverController`) and scene `EventSystem`, and shows the persistent menu. GameObjects, renderers, camera, and gameplay MonoBehaviours stay enabled so the camera keeps rendering and coroutine/playback state is preserved; time-based playback pauses on `Time.timeScale = 0` and resumes where it stopped when closing re-enables those behaviours and restores `Time.timeScale`. `MenuController` builds the persistent menu canvas and its own persistent `EventSystem` (scene event systems are disabled while the menu is open), lists `LocalizationSettings.Instance.AvailableLocales`, writes `LocalizationSettings.SelectedLocale` when a language is chosen, and refreshes on `LocalizationSettings.SelectedLocaleChanged`. Its Close button calls `MenuShortcut.CloseMenu`.

`ActionLocale` looks up action details text from the Unity Localization table collection `Actions`. `ActionType` is the lookup key (`Attack`, `Move`, `Skill` in `Character/Core/Enums`, matching the `Action` subclasses). English is the project locale. Spanish exists. Locale comes from `LocalizationSettings.SelectedLocale`; there is no `Language` enum.

- `Text(type, attack)` returns the localized details string. Attack interpolates the `Attack` instance (damage, melee vs ranged targeting, range) through Smart String keys in the same table. Move and Skill ignore `attack`
- `TypeOf(action)` maps an `Attack` / `Move` / `Skill` instance to `ActionType`

`Intent` holds IntentAction `Action`, runtime `Action` `CharacterAction`, `Actor`, `Destination`, `Order`, and `IsEnemy`. It does not store Target. Pending and Wait have null `CharacterAction` and null `Destination`. Attack stores the actor’s Attack and the planned cell. Move stores the actor’s Move and the destination cell.

The attack target is the living occupant of `Destination` on the opposing occupancy array, read at preview, block, and perform time with `OccupiedByHelper.Get`.

`Brain.Decide` builds enemy intents from the battalion list, attack cells, and occupancy. `Brain.Decide` stores the chosen attack cell on `Intent.Destination` and the enemy Attack on `CharacterAction`.

`IntentTargetHelper` derives attack targets from Destination occupancy, including collateral.

Presentation stays in Turn/Grid Presentation: attack clips, move travel, view Place, death playback.

`IntentComparison` sorts by speed, then allies before enemies, then order.

`GridHelper` converts row/column to world position. `GetStandPosition` is the stand height used by spawn, Place, and move travel.

`MoveTravelHelper.TryGetTravel` returns the actor stand positions and the living destination occupant for a move.

`FindCharacterView` looks up views. `Find` matches a living or dead character. `FindAllDeadAtCell` returns every dead view whose `DeathPresented` is true and whose current `Row`/`Column` match a cell, because occupancy no longer records a corpse.

`FindPrefab` and `BatallionHelpers` look up by id or cell.

`InstantiateBatallion` spawns unit views. The four-arg method reads `BattleSession` occupants for Battle. The `BatallionSO` overload builds a local occupancy array from battalion members and does not read or write `BattleSession`.

`LoadBatallions.FromFolder(folder)` returns every `BatallionSO` in `Assets/Assets/Batallions/Allies` or `Enemies`. The caller passes the folder path.

`CharacterAnimationHelper` plays an `Animator` state or a legacy `Animation` clip and returns the clip length used for presentation timing.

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
| `AttackClick` | Attack button | none |
| `SkillClick` | Skill button | none |
| `MoveClick` | Move button | none |
| `FightClick` | Fight button | none |
| `AllyBatallionClick` | `ShowcaseBatallionSlotController` | clicked ally `BatallionSO` |
| `EnemyBatallionClick` | `ShowcaseBatallionSlotController` | clicked enemy `BatallionSO` |
| `ShowcaseFightClick` | Showcase Fight button | none |
| `TimelineHover` | `TimelineSlotController` | hovered `Intent` |
| `ActionHover` | `ActionButtonController` | hovered `ActionType` |
| `TimelineClick` | `TimelineSlotController` | clicked `Intent` |
| `BattleStart` | `BattleInstantiator` | battle finished spawning |
| `TurnBegin` | `FightController` | next planning turn |
| `FightBegin` | `FightController` | resolution started |
| `FightPresent` | `FightController` | presentation scheduling started |
| `IntentPlay` | `AnimationController` | intent being presented |
| `IntentResolve` | `AnimationController` | intent about to execute |
| `PresentationEnd` | `AnimationController` | presentation scheduling finished |
| `FightEnd` | `FightController` | resolution finished |

### State events

| Event | Written by | Readers |
| --- | --- | --- |
| `CharacterSelection` | `HudController` | timeline slots |
| `CellSelection` | `HudController` | `GridCellController` |
| `AttackTargets` | `HudController` | grid cells, `FightController`, `HudController` |
| `MoveTargets` | `HudController` | grid cells, `FightController`, `HudController` |
| `IntentPreview` | `TimelineController`, `FightController`, `AnimationController` | grid cells |
| `FightController.Changed` | `FightController` after intent writes, and when `IsFighting` flips | timeline, fight button. The list itself is read from `BattleSession.Intents` |
| `AllyBatallionSelection` | `ShowcaseHudController` | showcase slots, `ShowcaseInstantiator`, fight button |
| `EnemyBatallionSelection` | `ShowcaseHudController` | showcase slots, `ShowcaseInstantiator`, fight button |

`CellClick.Consume()` and `CharacterClick.Consume()` mark a click as handled after an attack target or a move destination is assigned, so HUD selection stays on the ally and `CellSelection` can clear.

## Who raises, who listens

Input sources only raise events.

- `HoverController` sets or clears `CellHover`
- `ClickController` raises `CharacterClick`, `CellClick`, or `WorldClick`
- HUD buttons raise `AttackClick`, `SkillClick`, `MoveClick`
- Fight button raises `FightClick`
- Timeline slots raise `TimelineHover` and `TimelineClick`
- Action buttons raise `ActionHover`
- `BattleInstantiator` raises `BattleStart`
- Showcase slots raise `AllyBatallionClick` / `EnemyBatallionClick`
- Showcase Fight button raises `ShowcaseFightClick` (not `FightClick`)

Only controllers subscribe.

`HudController`

- `CellHover`: if the hovered cell has a living occupant (`OccupiedByHelper.Get` on `BattleSession.Occupants(cell.IsEnemy)`), present that character’s HUD (life bar; buttons if Ally) without writing `CharacterSelection`, `CellSelection`, or targets. When hover is empty or cleared, present `CharacterSelection.Current` if set, else hide HUD visuals
- `CellClick`: on a completed attack-target or move-destination click, clear `CellSelection`; otherwise write `CellSelection` for the clicked cell, then select the occupant, or hide on an empty cell
- `CharacterClick`: on a completed attack-target or move-destination click, clear `CellSelection` and keep HUD selection on the ally; otherwise write `CellSelection` for that character’s cell, then select the clicked character
- `WorldClick`: hide and clear `CellSelection`
- `AttackClick`: compute targets, clear `MoveTargets`, and raise `AttackTargets.Show`
- `MoveClick`: compute ally destinations, clear `AttackTargets`, and raise `MoveTargets.Show`
- `AttackTargets.Changed` / `MoveTargets.Changed`: Attack button selected while `AttackTargets.IsActive`, Move button selected while `MoveTargets.IsActive`
- `ActionHover`: show the details panel (a `Details` child on each action button in `Battle.unity`, wired on `HudController`) filled from the presented character when one is shown, otherwise `CharacterSelection.Current`, and `ActionLocale`; hide when cleared. `Hide()` also `ActionHover.Clear()` so the panel cannot stick when the buttons deactivate; presenting a non-ally or no occupant also clears it
- `FightBegin`: hide and clear `CellSelection`
- `IntentResolve`: refresh life on the presented character
- `TimelineClick`: if the intent is an ally, `Show(intent.Actor)`

`FightController`

- `BattleStart` / `TurnBegin`: build intents onto `BattleSession`, then raise `Changed`
- `CellClick`: if attack targeting is active and the cell is a legal enemy, store the ally attack intent on `BattleSession` and raise `Changed`; if move targeting is active and the cell is a legal ally destination, store the ally move intent on `BattleSession` and raise `Changed`
- `CharacterClick`: if attack targeting is active and the character is a legal enemy, store the ally attack intent on `BattleSession` and raise `Changed`; if move targeting is active and the character is a legal ally, store the ally move intent on `BattleSession` and raise `Changed`
- `FightClick`: start resolution when every intent is ready. Set resolving/`IsFighting`, raise `Changed`, refresh, raise `FightBegin`, clear `IntentPreview`, then raise `FightPresent`
- `IntentResolve`: execute `CharacterAction`, miss if the planned attack cell has no living occupant, refresh views after a successful move, Place displaced corpses at the mover origin when that origin occupancy is empty, and clear dead occupancy while leaving views active. After `IntentResolve`, `FightController` calls `intent.CharacterAction.Execute(...)`. After a successful move it refreshes views and Places displaced corpses. `ClearDead` still clears dead occupancy and leaves views active.
- `PresentationEnd`: clear `IntentPreview`, raise `FightEnd`, then `TurnBegin` if both sides still have living units

`AnimationController` lives in `Turn/Presentation` because it owns fight presentation scheduling. `CharacterController` plays attack and death through the prefab `Animator` (`Attack` / `Death` / `Idle` on layer 0) when one is present, otherwise through legacy `Animation` clips on `Body`. It interpolates the prefab root for move travel.

- `FightPresent`: copy `BattleSession.Intents` and schedule presentation
- start each living intent 0.4s after the previous start so unrelated presentations can overlap. An intent starts only when no still-executing intent targets that actor
- skip a dead or null actor with no `IntentPlay` or `IntentResolve`
- on start: show `IntentPreview`, raise `IntentPlay`, play the actor prefab attack clip when it exists, otherwise wait 0.4s. A Move interpolates the actor root from the origin cell to the destination cell over 0.4s. A swap starts the living partner traveling destination to origin in the same window. If the destination has no living partner, every laying corpse view on that cell also travels destination to origin in the same window and stays in the death pose
- when presentation ends: `ResetBodyPose` if an attack clip played (legacy: restore `Body` local pose; Animator: crossfade to `Idle`); finish actor, partner, and corpse move travel when those views exist
- raise `IntentResolve` after that presentation and after every earlier intent has resolved or been skipped
- after `IntentResolve`, play death on newly dead views, hold the laying pose, and wait for the clip before the next intent start and before `PresentationEnd`
- after every intent has resolved or been skipped: raise `PresentationEnd`

`GridCellController`

- the ritual circle has one colour per state; it fades from its current colour to the state colour and returns to the translucent white idle colour when no state applies
- `CellHover`: white hover circle; yellow (same as actor preview) when the hovered cell is attackable or movable; an aura of particles in the circle’s current colour rises from the cell while it is hovered
- `CellSelection.Changed`: persistent blue selected circle
- `AttackTargets.Changed`: red attackable circle; when attack targeting is active and the hovered cell is a legal attack target, cells of collateral targets returned by `AttackResolver.CollateralDamage` turn purple
- `MoveTargets.Changed`: green movable circle
- `IntentPreview.Changed`: actor and target preview circle colours; a Move destination previews on the actor’s own grid, including empty cells; an Attack destination previews on the opposing grid, including empty cells; attack collateral targets preview purple

`TimelineController`

- on enable, show `BattleSession.Intents`
- `FightController.Changed`: refresh slots
- `TimelineHover`: show or clear `IntentPreview`; `IntentPreviewArrowController` draws a tapered parabolic yellow arrow from actor chest to target
- owns the shared action `Details` panel used when a timeline slot is hovered

`TimelineSlotController`

- pointer enter/exit raises `TimelineHover` and shows the shared `Details` panel (`ActionDetailsPanel` + `ActionLocale` from the intent actor) below the slot when the intent action is Attack, Move, or Skill. Pending and Wait show no panel
- pointer click raises `TimelineClick`
- `CharacterSelection.Changed`: slot color; selected ally blue, created ally intent green, created ally intent blue after that slot is clicked, enemy intents red
- `IntentPlay`: fade the matching slot after that intent’s presentation starts; `Show` restores full opacity

`ActionButtonController`

- pointer enter/exit raises `ActionHover`

`SkillClick` is raised even while that action is still a stub.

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
3. `FightController` builds ally pending intents and enemy intents from `Brain` onto `BattleSession`, sorts them, and raises `Changed`.
4. The player selects an ally, chooses Attack and clicks a legal enemy cell or character, or chooses Move and clicks a legal ally cell or character.
5. Fight starts when every intent has an action. `FightController` raises `FightBegin`, then `FightPresent`. `AnimationController` starts each living intent 0.4s after the previous start so unrelated animations can overlap. An intent waits if a still-executing intent targets its actor. Each start previews the intent, raises `IntentPlay`, and plays the actor prefab attack clip or programmatic move travel from the origin cell to the destination cell. A swap starts both views together. A move onto a corpse cell starts the laying corpse traveling destination to origin in the same window. `IntentResolve` runs after that presentation and in speed order. Damage applies on resolve. After a successful move, living occupants are Placed from occupancy, and displaced corpse views are Placed at the mover origin. Corpse displacement is visual/view state; occupancy stays empty for the corpse. `ClearDead` clears occupancy and leaves views active. After `IntentResolve`, `AnimationController` plays death on newly dead views and waits for the clip. Dead views stay laying, every child renderer fades transparent, with the root collider off. Then `PresentationEnd` and `FightEnd`. Attack intents resolve through `Attack.Execute` against planned-cell occupancy on the opposing grid; vertical attacks also damage living occupants behind that cell in the same column.
6. If both sides still have living units, `TurnBegin` starts the next planning turn.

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

Read with `OccupiedByHelper.Get(BattleSession.Occupants(isEnemy), row, column)` from a controller or session method. Write on the occupancy array `BattleSession` owns.

### New character

1. Create an `AllySO` or `EnemySO`.
2. Add it to a `BatallionSO` with row and column.
3. Map the same `CharacterSO` to a prefab on `BattleInstantiator`.
4. Keep runtime identity on `Character.Id`.
5. Wire prefab presentation:
   - **Allies**: legacy `Animation` on the root with a `Body` child; assign attack, move, and death clips on `CharacterController`. Move clip stays unused by fight presentation; move travel lerps the root.
   - **Metin2 enemies**: `Animator` with `Idle`, `Attack`, and `Death` states; assign the matching FBX clips on `EnemyController` for duration; root `CapsuleCollider`. See `Assets/Assets/Enemies/Metin2/README.md`. Death plays after `IntentResolve` and holds the laying pose.

### New controller reaction

Subscribe in `OnEnable`, unsubscribe in `OnDisable`, and keep the handler on the controller that owns that reaction.

## Naming

- Runtime types: `Character`, `Batallion`, `Intent`
- Authoring types: `CharacterSO`, `BatallionSO`
- Views: `GridCellController`, `HudController`, `ActionButtonController`, `FightController`, `AnimationController`
- Events: noun for the input or state, `Changed` or `Raised`
- Helpers: `SomethingHelper` or a clear static verb class such as `AttackResolver`

Use `FindObjectsByType<T>()` without a sort mode.
