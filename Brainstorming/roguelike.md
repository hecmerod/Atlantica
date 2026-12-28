# Atlantica — Roguelike Design

Status: first-pass design for the run layer on top of the grid battles.

Scope of the first version:

- a branching node map where every node is a battle and the last node is the boss
- EXP and leveling
- persistent party HP
- a 3-card reward after each won battle: new skill / skill upgrade / stat upgrade

Events, shops, camp, elites, recruiting, and other node types come later (see [§8](#8-out-of-scope-for-the-first-version)).

---

## 1. Core loop

```
New run (starter party, level 1, full HP)
  └─ Map: pick one of the connected next nodes
      └─ Battle (existing flow: Planification → Battle → Review, seen through to the wipe)
          ├─ During the battle: each enemy killed grants EXP to every living ally.
          │  Each ally has its own EXP and level; an ally that reaches its next level
          │  levels up immediately, mid-battle.
          ├─ Defeat (all allies dead) → Run over → New run
          └─ Victory: Back to the map
  └─ Boss defeated → Run complete
```

A run is one party, one generated map, and the upgrades collected along the way. It ends when the boss dies or the whole party does.

---

## 2. Map

### 2.1 Structure

- Layered graph, read bottom to top.
- Battle layers `0 … L-1`, then a single boss layer `L`.
- Each battle layer has 2–3 nodes (2–3 typical).
- The player's current node connects to 1–2 nodes of the next layer; only those connected nodes are selectable. The first layer is fully selectable (the run's opening choice).
- Every node in layer `i+1` has at least one incoming edge from layer `i` (no unreachable nodes).
- The boss layer has one node and every node in layer `L-1` connects to it.
- The whole map is generated at run start from a seed.

```
                                ┌──────────┐
                                │   BOSS   │
                                └────▲─────┘
                          ┌──────────┴──────────┐
                     ┌────┴────┐           ┌────┴────┐      layer L-1
                     │ Battle  │           │ Battle  │
                     └────▲────┘           └────▲────┘
                ┌─────────┴──────┐     ┌───────┴────────┐
                │ Battle │ Battle│     │ Battle │ Battle│  layer L-2
                └────▲───┴───▲────┘     └───▲────┴───▲────┘
                     │       │              │        │
                     │       ...  (more battle layers)
                     │
                ┌────┴────┐      ┌─────────┐
                │ Battle  │      │ Battle  │              layer 0
                └────▲────┘      └────▲────┘
                     └────────┬───────┘
                              │
                        start of run
```

### 2.2 Node states

A node is rendered as: unvisited/blocked, reachable (selectable), current, visited. Clicking a reachable node starts its battle. The path walked so far stays marked.

### 2.3 Node types

| Node | Description |
| --- | --- |
| Battle | Fights a battalion from the depth-appropriate enemy pool. |
| Boss | Final fight. Dedicated boss battalion. Always the last layer. |

Reserved for later (the map generator, node data, and map UI should leave room for them without rework): Elite, Event, Shop, Camp, Treasure, Recruit.

### 2.4 Enemy pool by depth

Enemy content is existing `BatallionSO` assets under `Assets/Assets/Batallions/Enemies`:
  Batallions need to be rethinked and create news

- Do not repeat the same battalion on consecutive nodes; prefer not to repeat within the same layer.
- Difficulty rises through the pool first. Per-layer stat scaling is a fallback if the pool is too small.

### 2.5 Map size

First pass: **6 battle layers + boss** (7 fights), 2–3 nodes per layer. This is a tuning knob.

- Three pools per map, two fights per pool

### 2.6 Generator outline (not implemented yet)

1. Seed a random generator.
2. For each battle layer pick 2–4 nodes.
3. For each node in layer `i`, connect it to 1–2 nodes in layer `i+1`, then ensure every node in `i+1` has at least one incoming edge.
4. Connect all nodes of layer `L-1` to the boss node.
5. Assign each battle node an enemy battalion from the depth pool.

---

## 3. Party and persistence

The run owns the party. The same characters play every battle of the run, and their state persists between battles.

Per ally, the run stores:

- identity (`CharacterSO` id / class, e.g. Archer, Lancer, Healer, Warrior)
- level
- experience (EXP toward the next level) — tracked per character
- max life and current life
- speed
- actions: base actions + skills learned from cards + skill upgrades from cards
- stat upgrades picked from cards

Rules:

- **Positions**: the party keeps its authored grid positions from the starting battalion for now. Rearranging formation is a later feature.
- **HP carries over**: current life at the end of a battle is the starting life of the next one.
- **Per-character EXP**: each ally has its own EXP and level. EXP is gained from each enemy killed, during the battle — not from winning the battle (see [§4](#4-exp-and-leveling)).
- **Death**: an ally that dies is dead for the rest of the run (permadeath — proposed, see open questions). With no recruiting in the first version the party can only shrink. If every ally is dead, the run is over.
- **Battle setup**: the battle is built from the run's party, not from an authored ally `BatallionSO`. Levels, skills and upgrades travel with each character into the battle.

### Starter party

First pass: To be defined

### After a won battle — order of operations

Level ups already happened during the battle as enemies died, so they are not a separate step here.

1. Battle ends (all enemies dead, at least one ally alive).
2. Party state is saved back to the run; the player returns to the map.

---

## 4. EXP and leveling

**Decided:**

- Experience is **per character** — every ally tracks its own EXP and level.
- EXP is gained **from each enemy killed, not per battle won**. The award happens when the enemy dies, during the battle.
- Levels and upgrades travel with the character into battle (the run party, not the authored assets, is what each battle loads).

First-pass concretization:

- **Award**: when an enemy dies, every living ally gains EXP. Flat first pass: **1 EXP per enemy killed** (no enemy-specific values yet; no last-hit credit — the whole living party shares each kill).
- **Per character**: each ally accumulates its own EXP toward its own next level. Levels can drift apart — e.g. an ally that is dead misses the kills for the rest of that battle, and later additions (recruiting at different levels) will diverge too.
- **Threshold**: level `N → N+1` needs `N` kills.

  | Level | Total kills |
  | --- | --- |
  | 2 | 1 |
  | 3 | 3 |
  | 4 | 6 |
  | 5 | 10 |
  | 6 | 15 |
  | 7 | 21 |
  | 8 | 28 |

  A typical 8-battle run (≈30 kills) ends around level 8.
- **Timing**: the level up happens immediately when the threshold is crossed — mid-battle, during the same resolution that killed the enemy. The battle carries on with the new stats.
- **Level gain (first pass)**: **+1 max life**, and +1 current life with it (so a mid-battle level up also heals 1). Tunable. Option to consider later: +1 attack damage every 3 levels.
- **Dead allies** do not gain EXP or levels.
- **Feedback**: level up feedback during the battle, and a per-character level / EXP summary on the result screen (e.g. "Archer — Lv 4, 2/4 EXP").
- A lost battle still awarded EXP for the kills it got, but the run is over (defeat), so it has no effect.

The EXP per kill and the thresholds are tuning knobs; the per-character EXP system itself does not change if they are retuned.

---

## 5. Card rewards

After every won battle the player is shown **3 cards** and picks **1**. The chosen upgrade is added to the chosen ally in the run party and is part of what every following battle loads — new skills show up as actions, upgraded skills use the new numbers, stat upgrades change the character's stats. Cards come in three categories:

| Category | What it does | Examples |
| --- | --- | --- |
| **New skill** | Adds an `Action` to the ally's action list. Usable every battle from then on, one action per turn as usual. | Warrior learns `ColumnAttack`; Archer learns `BurnAttack`; Healer learns `TelegraphedAttack` |
| **Skill upgrade** | Improves an action the ally already owns. | `Vertical2Attack` → `Vertical3Attack`; `BurnAttack` +1 turn; `Heal` +2; `SimpleAttack` +1 damage; melee → ranged (`mode`) on an attack |
| **Stat upgrade ("specs")** | Permanent boost to one ally's stats. | +2 max life; +1 speed; +1 damage on all attacks; +1 heal amount |

### Offer rules (first pass)

- Exactly 3 cards, **one from each category** when possible. If a category has no legal card, another category fills the slot.
- A card is only offered if it has a legal recipient:
  - New skill: at least one living ally does not already own that skill (or its upgraded form).
  - Skill upgrade: at least one living ally owns the skill and it is not already at its top upgrade.
  - Stat upgrade: any living ally.
- No duplicates within one offer.
- No rarity tiers for now: uniform draw from each category's pool.
- Upgrades apply to the run's copy of the character only — never to the `CharacterSO` / `Action` assets.
- Card pools live in data (ScriptableObjects), so adding cards is authoring only.

### Card targeting

Card shows the effect (and, for skill upgrades, the skill). After picking a card the player chooses which legal ally receives it. If the card has exactly one legal recipient, that choice is skipped.

### Card anatomy

- name and icon
- category
- skill / stat affected
- description with current → new values (e.g. "Column Attack: 5 → 6 damage")

---

## 6. Enemies, boss, and difficulty

- Regular battles draw from the depth pools in [§2.4](#24-enemy-pool-by-depth).
- **Boss**: the last node uses a dedicated boss battalion that is not part of the regular pool. No boss exists today; it needs to be authored as a new enemy `BatallionSO` (its own unit or a small entourage on the 3x3 enemy grid) with a recognizably dangerous kit — e.g. high life, a `TelegraphedAttack` or `ColumnAttack` that punishes bad formation, maybe `BurnAttack`.
- If pools feel too small, add per-layer enemy stat scaling (life/damage) as a later tuning step.

---

## 7. Victory, defeat, and run reset

- **Run complete**: boss defeated → summary screen (fights won, levels, cards taken) → New run.
- **Defeat**: every ally dead → defeat screen → New run.
- **Both sides wiped in the same resolution**: counts as defeat (proposed; see open questions).
- **New run** resets everything: starter party, level, HP, upgrades, map, seed.
- No meta-progression in the first version.

---

## 8. Out of scope for the first version

- events, shops, camp/rest, elite nodes, treasure
- recruiting new party members
- rearranging formation / grid positions
- relics, consumables, meta-progression
- saving and resuming a run mid-way

---

## 9. Open questions

1. **EXP per kill**: flat 1 per enemy to every living ally (proposal), enemy-specific EXP values, or only the character that lands the killing blow?
2. **Level thresholds**: level `N → N+1` needs `N` kills (cumulative 1, 3, 6, 10, …) — ok?
3. **Level gains**: +1 max life per level (with +1 current life) — ok, or should levels also raise damage/speed?
4. **EXP for the dead**: confirm dead allies gain nothing.
5. **"Upgrade specs"**: does it mean stat upgrades (life, speed, damage), or class specializations?
6. **Death**: are dead allies gone for the rest of the run (permadeath), or do they come back after the battle (e.g. at partial life / sitting out one battle)?
7. **Card recipient**: card names the ally, or the player picks the ally after picking the card? (Proposal: pick after.)
8. **Skip**: can the player skip a card?
9. **Card cap**: is there a limit to how many actions one character can hold (HUD button space)?
10. **Starter party**: `AllyBatallion` (4 units), `MixedVanguard` (3), or a dedicated starter?
11. **Run length**: 8 battles + boss?
12. **Heal rounding**: 20% rounded up (14 max → 3) or down (14 max → 2)?
13. **Speed cards**: allowed, or is speed too strong to hand out because it reorders the timeline?
14. **Draws**: both sides wiped in the same tick — defeat or draw?

---

## 10. Technical integration notes

These are notes for later, not part of this document's task. They follow `Assets/Scripts/README.md`.

- **Run domain**: new domain (e.g. `Run/`) with Core (`RunState`, `PartyMember`, `MapNode`, `MapGenerator`, `CardOffer`, card/upgrade data), SO (card pools / upgrade assets), Presentation (map view, node view, reward screen, run controller), Events (node click, card pick). Update the README when it lands.
- **Scene flow**: the run starts on a map screen (new `Map` scene, or the existing `Overworld` repurposed). Selecting a node loads `Battle`. Battle, timeline, and HUD stay as they are.
- **Battle setup**: `BattleSession.Set(BatallionSO allies, BatallionSO enemies)` currently builds both sides through `BatallionSO.ToBatallion()`. The run needs a way to set the battle from the run party's runtime characters (with their positions) against the node's enemy `BatallionSO`. `BattleStarter` (Overworld) currently hardcodes a serialized pair and becomes run-driven.
- **Battle end**: `PostBattleController.Enter` already branches when a side is wiped. That is the seam to report the outcome (victory / defeat) back to the run layer.
- **Kill → EXP**: enemy deaths become known through `BattleSession.RegisterDeathsFromOccupancy` (`BattleSession.RegisterDeath`), called after each intent resolves and in `PreBattleController` for Burn ticks. That is the seam to count a kill, award EXP to every living ally, and apply a mid-battle level up to both the runtime battle `Character` and the run-side party member. Death registration can be called repeatedly for the same corpse, so kill counting must ignore enemies already counted (e.g. count growth of the battalion's `Dead` list, which is idempotent).
- **Party state vs assets**: `CharacterFactory.Create` reads `CharacterSO` and shares `source.Actions`; `Life`/`Speed` are copied onto the runtime `Character`. Level, EXP, current HP, learned skills, and upgraded skills must live on the run-side party member and be applied when battle characters are created — never by mutating `CharacterSO` or `Action` assets.
- **Action numbers in UI**: `ActionLocale` / `ActionDetailsPanel` read numbers (damage, heal amount, etc.) from the action instance, so upgraded actions need those values reflected automatically. Mid-battle level ups change `Life.MaxValue` while `LifeBarController` is presenting the unit, so the life bar must refresh on the change.
- **HP carry-over**: copy each living ally's `Life.Current` back to the run party when a battle ends, then apply the 20% heal on the run-side data (level ups already happened during the battle).
