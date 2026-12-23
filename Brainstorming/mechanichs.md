# Atlantica — Mechanics Brainstorm

> Design draft. The **principal decision** is §3 (how to divide the 9 characters per turn) together with §4 (stamina / Action Power as power budget), now grounded in how **Atlantica Online** actually worked (§1). **Locked:** AP power budget + random turn 1–2 seeded-bag opening hand (previewed) → AP-ranked player choice from turn 3, with Guard/Call-up and Overcharged guarantee; **no vacancy bonus, no chained actions (1 intent/actor), no per-battle activation ramp** — full spec, pros/cons (including these exclusions), and tuning dials in [`stamina.md`](stamina.md). Remaining open decisions are collected in §13.

## 0. Where the project is today

From `Assets/Scripts/README.md` and the current scripts:

- Ally board is 3×3; enemy grid size comes from `BattleSession.Set`.
- Each turn, `FightController.Begin` creates **one `Pending` intent per living ally**, and `Brain.Decide` creates one intent per living enemy.
- Intents are sorted by `Speed` (`IntentComparison`), then resolved against the *planned* target cell on the opposing occupancy array.
- `AttackResolver`: Melee can only hit a living occupant with no living unit in front in the same column; Ranged can hit any living occupant.
- `MoveResolver`: any in-bounds cell except the actor's own; `Move.Execute` can **swap** with a living occupant.
- `Skill` / `SkillClick` / `IntentAction.Skill` exist as stubs; no skills execute yet.
- No Armor/Block, no Action Power/stamina, no status effects, no between-battle/roguelike layer.

**Design constraint:** the player grows to **9 characters and fields all 9 on the final boss**, stamina/AP should make every character worth using, and the player should **not have to plan 9 intents every turn**.

---

## 1. Reference — How Atlantica Online actually worked

Atlantica Online (Nexon / NDOORS, 2008) is the direct inspiration for this project's 3×3 board. Its **Normal Combat** system is almost exactly the skeleton already in `Assets/Scripts/`, plus the missing activation/resource rule.

### Sources
- [Atlantica Wiki — Normal Combat](https://atlantica.fandom.com/wiki/Normal_Combat)
- [Atlantica Wiki — Action Power](https://atlantica.fandom.com/wiki/Action_Power)
- [Atlantica Wiki — Beginner Tips](https://atlantica.fandom.com/wiki/Beginner_Tips)
- [Developer Journal #1, producer Kim Tae Gon (Allakhazam, 2008)](https://everquest.allakhazam.com/story.html?story=15364)
- [Altered Gamer — Combat Basics](https://alteredgamer.com/atlantica-online/26814-guide-part-1) and [Experience/Combat](https://alteredgamer.com/atlantica-online/26815-beginners-guide-combat-loot-and-experience)

### Formation & phases
- Each side has a **3×3 formation**: 1 main character + up to 8 mercenaries = **9 characters**.
- **Player phase → enemy phase**, with a **30-second timer** on the player phase (20s in early versions). The initiator goes first.
- Front row blocks attacks: you cannot hit a unit standing behind another unit in the same column; **ranged/magic and flying units bypass the front line**. Melee can only hit the front row.
- Weapon archetypes define attack patterns: Whip = row, Spear/Gun = column, Cannon = cross, etc.
- Movement/repositioning inside the 3×3 formation is a core tactical action; positioning is described by the producer as "the central aspect of strategy".

### The key rule: Action Power (AP) + 5-character cap
- **At most 5 characters can act per turn** (even if more are ready). At the start of your turn, the 5 with the **highest Action Power** are auto-selected as active (green circle). You may act with fewer than 5 if not enough have ≥100 AP.
- **AP is per-character and persists across turns** — it is *not* refilled to full each turn. Each character **begins a battle with ~100 AP** ([Developer Journal #1](https://mmorpg.com/developer-journals/on-the-combat-system-2000115826)), so on turn 1 nearly everyone is eligible by AP; the *command* cap is what limits the opening.

### Turn 1 and the activation ramp (important nuance)
There is **no "first 5 actors" on turn 1** — the number of characters you may command ramps up over the opening turns:

| Source | Turn 1 | Turn 2 | Turn 3+ | Max |
| --- | --- | --- | --- | --- |
| [Atlantica Global feature list (Steam)](https://store.steampowered.com/news/app/1232420/view/2104811427655866317) & [Allakhazam Battle wiki](https://everquest.allakhazam.com/wiki/Battle_(Atlantica)) — explicitly **PvP** | 1 | 2 | 3, 4, … (+1/turn) | 5 |
| [Surviving Your First Boss Fight (mmorpg.com)](https://mmorpg.com/guides/surviving-your-first-boss-fight-2000116199) — PvE boss | 1 | up to 5 | 5 | 5 |
| [Guarding Guide (2008)](https://atlantica-online-guide.blogspot.com/2008/11/guarding-guide.html) — player guide | 1 | 3 | 5 | 5 |
| [Altered Gamer beginner guide](https://alteredgamer.com/atlantica-online/26815-beginners-guide-combat-loot-and-experience) — early 3-merc roster | 2–3 | — | — | 5 |

So the consistent core is: **turn 1 gives you only 1 actor (2–3 with a tiny early roster / later-era guide), ramping to the 5-actor cap by turn 3–5.** "Regardless of action point totals, you can only act with one character in the first round of combat."

**Which character is picked on turn 1:** the top-AP character(s), i.e. basically a tie at ~100 starting AP broken by class/level starting AP; from the capped turn onward the **highest 5 AP** are auto-selected ("green", ≥100 AP), and the rest are "greyed" but still bank AP. **Guard (50 AP)** hands your current turn down the AP ranking to the next greyed character with ≥100 AP — so you can swap in a specific 100+ AP ally, but only in descending-AP order (you cannot Guard back to a character you just Guarded, nor to a character boosted by *Brutal Will* / *Seth's Will* unless they were selected at turn start).
- Each character gains AP at the start of the player turn: **default 50**, varying by class. **Empty formation slots give a bonus** (+12–20% per vacancy, up to 3 vacancies), so a smaller early roster gains AP faster.
- **Need ≥100 AP to act.** Cap is **299**, floor **-50**. You can chain actions into negative AP during one turn (e.g., Move -50 then Flame Sword -150 → -100), after which that character is locked out until AP recovers to 100.
- Action costs: **Attack 100, Move 50, Guard 50, Search 50, Wait 0**, skills **100–1000**.
- **Guard (50 AP)** puts a character in a defensive stance and passes the turn to the next eligible character; once guarding, another character cannot give it back its turn. **Wait (0 AP)** skips without spending AP.
- **AP is a tactical target:** enemies drain AP (Spearman's *Lightning Spear* hits a column and drains AP; Dragoon's *Flame Spear*, Necromancer's *Blood Curse*), allies boost AP (Valkyrie's *Quickening*, Shaman's *Brutal Will*, Oracle's *Seth's Will*, Mage's *Meditation*).
- **Combo / Stun:** 3 consecutive physical hits on a character → stunned (no AP gain, cannot act). Combo-reducing and cleanse skills counter it.

### Progression (different from a roguelike)
- 4 stats (STR/DEX/VIT/INT), skill points + bonus points, skill books (~20 upgrade levels per skill), 5 ranks per mercenary (e.g. Swordsman → Sword Fighter → Sword Warrior → Gyebaek → Hero Gyebaek) requiring Ashen Crystals.
- Loot: corpses remain 2 turns; searching a corpse costs an action. Death costs 10% gold and some EXP.
- **"Stamina" in Atlantica Online is a separate meta resource** (1 point per battle, controls EXP/loot, daily reset; later removed) — **not** combat AP. In our brainstorm "stamina" means the combat resource, which in AO is called **Action Power**.

### Producer's stated intent for the 5-character cap
> "In addition, each player (and monster) can only move five of his characters in one turn. Different characters have different amounts of 'Action Power,' which controls how frequently they can act. Even if all of your mercenaries are ready in one turn, you have to pick the five you want to perform an attack. … This also forces players to prioritize their strategies." — Kim Tae Gon

**Important difference:** Atlantica Online does **not** telegraph enemy intents in Normal Combat — you defend by reading the formation and guessing. Our project already shows enemy intents on a timeline, which is the main tactical addition on top of the AO skeleton.

### Why this matters for our design
Our invented "Orders + Charge" (§3.1) was reinventing AO's AP system. **AP alone already solves both problems at once:** only 3–5 units need planning per turn, and the units you skip are *accumulating AP* so they become the strong actors next turn — nobody is dead weight.

**Deliberate divergences from AO (locked):** we drop AO's **vacancy AP bonus** (flat class-based gain, Full Formation trait rewards reaching 9 instead), **negative-AP action chaining** (strictly 1 intent per selected ally, `AP >= cost`, no debt), and **per-battle turn-1 activation ramp** (full run-scaled actor cap from turn 1). Rationale and tradeoffs in [`stamina.md`](stamina.md) §6.

---

## 2. Design pillars

1. **Read the board, solve the turn.** Enemy intents are visible before you commit; positioning and AP are the two levers.
2. **Bounded planning, full army.** Nine characters on the final board, ~4–5 decisions per turn.
3. **Upgrades change verbs, not just numbers.** A reward should change what a character *can do*.
4. **Waiting is an investment.** Unspent AP carries forward; skipping a turn is a deliberate charge-up, not a penalty.
5. **Small board, high stakes.** One swap or push can rewrite the whole turn.

---

## 3. PRINCIPAL DECISION — Dividing the 9 characters per turn

### 3.1 Recommended: Atlantica Online's AP-driven activation (adapted to a roguelike)

Core rule: **a per-character Action Power pool that persists across turns, plus a cap on how many allies can act each turn.**

- Each ally has `AP` (starts at ~100, max 299, floor 0 — **no debt**).
- At `TurnBegin`, each living ally gains a **flat `APGain`** (base 60–75, class-dependent; **no vacancy bonus**).
- **Actor cap scales across the run, not within a battle** (3 → 4 → 5 as the roster grows; **no per-battle activation ramp**). Turn 1 already uses the full cap.
- **Up to `ActorCap` allies who can afford their chosen action can be ordered this turn.** From turn 3 onward the player chooses which eligible allies act — not auto-selected; turns 1–2 use the seeded-bag random hand (§3.6).
- Action costs (scaled down from AO's 100-point units to a cleaner 3-point budget, or kept as 50/100/150 AP):

| Action | Cost (3-point version) | Cost (AO-style AP) |
| --- | --- | --- |
| Wait / Charge | 0 | 0 |
| Guard / Brace | 0–1 | 50 |
| Move (incl. Swap) | 1 | 50 |
| Attack | 2 | 100 |
| Skill / Overdrive | 3 | 150+ |

- **Strictly 1 intent per selected ally per turn**; an action (base + modifiers) is only orderable if `AP >= totalCost`. No chained actions, no negative AP, no softlock (Wait is 0 AP and gain is always positive). Single-intent **hybrid verbs** (e.g. *Charge* = Move 1 + Attack, 150 AP) preserve reposition-then-strike plays.
- **Banking AP** is the core power-budget decision: save 3 turns of AP on a mage to unleash a 300-AP single Overdrive, or spend every turn on cheap attacks.
- **Small-roster scaling without a vacancy bonus:** early enemies are simpler and lower-pressure; starter characters can have higher *class* `APGain`, and filling all 9 cells unlocks a **Full Formation trait** instead of an AP bonus.

**Pros**
- Solves both constraints with **one resource**, no invented "Orders" or "Charge" abstractions.
- Unordered allies are literally charging their AP → rotating is optimal, all 9 get used across a fight.
- Planning is capped at 4–5 allies per turn regardless of roster size.
- Bank/n/burst cadence creates dramatic payoff turns and meaningful upgrade design (cost reductions, AP gain, AP drain).
- Direct lineage to the original game — it will *feel* like Atlantica Online.

**Cons → fixes**
| Con | Fix |
| --- | --- |
| "Auto-select 5 highest AP" removes player agency and creates a fixed rotation | Let the **player choose** among eligible allies (turn 3+); AO auto-selected for 30s real-time speed, we are turn-based with no timer |
| 60–75 gain / 100 Attack = acting roughly every other turn | Tune gain to 75–100, make 50-AP utility actions tactically strong, or use class-specific `APGain` (replaces the removed vacancy bonus) |
| Banking AP encourages turtling ("wait until I have 300") | Telegraphed **escalating enemy intents** (our addition over AO) punish stalling; boss pressure attacks on low-AP/high-AP units |
| No chained actions means no "Move + Attack" burst turn | Single-intent **hybrid verbs** (*Charge*: Move 1 + Attack, 150 AP) and Attack modifiers (Push/Pierce +50) |
| Early small roster has no vacancy bonus | Simpler/lower-pressure early enemy intents, higher starter class `APGain`, and a Full Formation trait at 9 allies |

**Ready-pool variant (anti-paralysis dial):** instead of choosing freely among all eligible allies, only the top 6–7 by AP are eligible for the 4–5 action slots; the rest show "Charging (N turns)". Ties directly into `Speed`/AP and keeps the candidate pool small.

### 3.2 Alternatives considered (if we want to diverge from AO)

| Candidate | How it works | Pros | Cons | Fix for the con |
| --- | --- | --- | --- | --- |
| **Orders + Charge** (our earlier invention) | Separate "who acts" budget (Orders) + per-turn stamina tier (0 Brace / 1 Move / 2 Attack / 3 Skill); unordered allies gain Charge | Two clean questions, bounded planning | Duplicate resource on top of AP; AO's AP does the same job more elegantly | Use §3.1 instead; keep "Charge" only as a *flavour* name for AP accumulation |
| **Alpha / Bravo waves** | Fixed alternating halves of the squad act on odd/even turns | Almost zero choice overhead, uses whole roster | Rigid; cannot answer a specific telegraph on the off-turn | Once-per-turn "Call-up" from the resting half, free reactive Guard |
| **Cooldown / Readiness** | After acting, unit is on cooldown 1–2 turns; only Ready units get intents | Automatic rotation, strong character identity | Less control; fixed rotation loops | Haste / Refresh skills, Overdrive to act early |
| **Speed-driven Ready Queue** | Next 3–4 units by Speed get `Pending` intents each turn | Closest to current `IntentComparison` code; minimal UI | Speed alone decides who is available | Spend AP/Order to pull a queued ally forward |

**Recommendation:** §3.1, with the ready-pool variant only if playtesting shows choosing among 9 eligible allies is still too much.

### 3.3 Worked example — final boss (9 allies, max 5 actors/turn)

Allies start the turn with varied AP from the previous round: Tank 200, Mage 260, Healer 150, Skirmisher 100, Spearman 210, Archer 80, Guard 60, Monk 140, Bombardier 40. Gain +60–75 AP each (flat, no vacancy bonus).

Eligible for their chosen action: Tank, Mage, Healer, Skirmisher, Spearman, Monk (6 candidates, cap 5 orders; 1 intent each).

Enemy intents: *Crush row 0 for 6*, *Snipe lowest HP for 5*, *Sweep column 2 for 3*, *Drain 50 AP from column 1*.

- **Tank (~270 AP):** Taunt/Guard (50) → absorbs Crush for the front line.
- **Mage (~330 AP):** Overdrive blast into column 2 (200) → kills the Sweeper before it resolves.
- **Spearman (~280 AP):** Lightning Spear down column 1 (100) → drains enemy AP / breaks their next turn.
- **Skirmisher (~170 AP):** Swap with the low-HP backliner (50) → pulls them out of the Snipe line.
- **Healer (~220 AP):** Attack the Empowerer (100) or Save for a big heal next turn.
- **Archer, Guard, Monk, Bombardier:** Wait (0 AP); they bank AP for next turn and still block lanes, grant adjacency, and act as Swap targets.

Next turn, those 4 banked characters are the high-AP responders. Across a 4–6 turn boss fight every one of the 9 acts multiple times, with only 5 plans per turn.

### 3.4 Scaling across the run

| Stage | Roster | Actors/turn (every turn) | What the player learns |
| --- | --- | --- | --- |
| Start | 3 | 3 (all) | Formation, front-row blocking, AP banking |
| Early | 4–5 | 4 | First "who acts this turn?" choices |
| Mid | 6–7 | 4–5 | AP-drain/boost combos, Charge turns |
| Late | 8 | 5 | Full squad synergy |
| Final boss | 9 | 5 | Full formation, curated activation |

There is **no per-battle activation ramp**: the cap above applies from turn 1 of every fight. Turns 1–2 of each battle use the seeded-bag random hand (§3.6), then AP-ranked player choice from turn 3.

### 3.5 Making all 9 matter (specific mechanics)
- **AP banking:** skipping a turn is a literal stat increase for next turn.
- **Full Formation trait:** filling all 9 cells is the milestone that replaces AO's vacancy bonus.
- **AP-drain / AP-boost abilities** (direct from AO): a whole upgrade family — *Lightning Spear*, *Quickening*, *Meditation*.
- **Boss targeting rules:** "hit the 3 allies with lowest AP", "drain all high-AP units", "attack the least-defended column" → punishes ignoring part of the roster.
- **Full Formation bonus:** if all 9 act at least once during the boss fight, break a boss armor phase.
- **Passive presence:** all 9 hold cells (front-row melee blocking), grant adjacency bonuses, are Swap targets, and can Guard (50 AP).

### 3.6 Randomly choosing the first actors — pros, cons, and fixes (**LOCKED**)

Interpretation: instead of "highest AP" or player choice, the opening turns' `ActorCap` (3–5) actors are drawn at random from eligible allies. The tradeoffs below also apply if randomness is used *every* turn; where the two differ is noted.

**Pros**
- **No solved opener:** the draw gives you 3–5 ready-made decisions immediately (no per-battle ramp), so the opening is a constraint puzzle rather than a fixed rotation.
- **Forces adaptation instead of a solved opener:** the same encounter plays differently each run, which fits the roguelike replay loop.
- **Spreads the spotlight across all 9:** no fixed "always open with the carry" rotation; bench characters get chances to shine, and upgrades on niche characters pay off.
- **Softens AP snowballing:** pure highest-AP selection feeds early leads back into more actions; a random draw redistributes turns.
- **Turns the hand into a constraint puzzle:** with enemy intents already telegraphed, "given these actors, how do I answer the board?" is a fresh tactical problem each turn (like a card draw).
- **Frees mental budget for positioning:** the 3×3 board stays the star; less time spent optimizing activation order.
- **Matches how AO often felt:** the 2008 Guarding Guide's original (later corrected) description was "a random 5 people", so it isn't alien to the reference.
- **Cheap and deterministic-friendly:** a seeded draw needs no ordering/tie-break logic and is reproducible for replays.

**Cons → fixes**
| Con | Fix |
| --- | --- |
| **Can make the correct answer unavailable:** enemy telegraphs a lethal hit and the only unit who can Swap/Guard/heal isn't drawn → feels cheap, not earned | **Guard / Call-up** (AO-style): spend a cheap active slot to hand the turn to any eligible ally; or one **Requisition** per turn to name a specific responder. Randomness sets the *starting* hand, not a hard lock |
| **Undermines AP banking:** you can't deliberately charge a mage for a 300-AP nuke if they might not be drawn when it's ready | **Random only on turns 1–2**, then AP-ranked player choice; **Overcharged guarantee** (≥200 AP) keeps banked units available |
| **A bad draw against an escalation timer is a de facto lost turn** with no player fault | **Bag draw with pity (no repeats until all 9 appear)** and a **public draw preview** shown alongside enemy intents, so you plan around a known hand |
| **Fights the "read the board, solve the turn" pillar** and lowers the skill ceiling | **Random only on turn 1–2, AP-ranked player choice from turn 3 onward** — variety at the opening, full agency once the fight develops |
| **Breaks multi-turn setups** ("Guard now, nuke next turn") | **Reserve / Order-in-advance:** lock 1 future slot for a named ally (AP cost or once-per-battle token) |
| **Uniform random treats a burst carry and a utility unit as equal**, diluting build identity | **Role-bucket draw:** draw 1 frontliner + 1 striker + 1 flex at random; random *within* roles, not across the whole roster |
| **Harder to learn from losses** ("did I misplay or draw badly?"), hurting "every loss feels earned" | **Limit randomness to the opening**, show a "hand drawn" recap in the battle log, and use a **seeded shuffle** |
| **Synergy combos (Push + hazard, AP-drain chains) whiff** when their pieces aren't drawn together | **Linked / Tag-along upgrades:** "when X is active, Y is also activated" or adjacency-triggered effects so combos don't depend on the draw |

**Locked decision:** **random turn 1–2 opening hand, drawn from a seeded bag and previewed before planning**, then **AP-ranked player choice from turn 3 onward**, with **Guard/Call-up** and **Overcharged guarantee** as safety valves, and **no vacancy bonus / no chained actions / no per-battle ramp**. That keeps the variety and replayability pros while protecting the two pillars that make this game distinct from AO: telegraphed intents and AP banking. Full rules, worked example, and pros/cons of the mechanic, its safety valves, and the three exclusions are in [`stamina.md`](stamina.md).

---

## 4. Stamina / Action Power as power budget — deep dive

The user's instinct ("stamina as power budget so the game makes you use all the characters") maps directly onto AO's AP, with one refinement: **AP persists across turns**, so the "power budget" isn't just a per-turn slider — it's a *bank account* you choose when to spend.

**Pros**
- One resource answers *who acts*, *how hard they push*, and *why waiting is good*.
- Cost is the cleanest upgrade currency in roguelikes: "Attack costs 20 less AP", "+15 AP gained each turn", "first skill each battle is free".
- Differentiates characters: cheap skirmishers act every turn, expensive mages bank for nukes.
- AP-drain and AP-boost abilities create an entire tactical sub-game (AO had a dozen of them).
- Enemies with AP pools make their "Exhausted / Ready" state readable on the intent timeline.

**Cons → fixes**
| Con | Fix |
| --- | --- |
| Feels like a static action menu if every action has one fixed cost | Allow **modifier spending**: base Attack (100) + 50 for Push, +50 for Pierce, +50 for +Armor — build-your-own action |
| Slow cadence when AP gain is low relative to costs | Tune gain to 75–100, make 50-AP utility actions strong, or differentiate via class `APGain` |
| No chained actions limits multi-action burst turns | Single-intent **hybrid verbs** (*Charge* = Move 1 + Attack, 150 AP); Attack modifiers (+50) |
| Banking AP encourages stalling | Escalating telegraphed enemy damage + boss timers/objectives (our addition over AO) |
| Upgrades on characters who rarely act feel wasted | Call-up, Overcharged guarantee, AP-boost supports, boss rotation incentives, camp respec/refund |
| "Power budget" clarity vs a 299-point pool | Show a compact **tier bar** on each character (Low / Charging / Ready / Overcharged) mapped from their exact AP number |

**Alternative stamina models (not recommended right now)**
- **Refill-every-turn power budget** (0 Brace / 1 Move / 2 Attack / 3 Skill): simpler, but waiting has no built-in payoff — you'd have to invent Charge.
- **Shared squad pool ("Command")**: strong focus-fire decisions, but funnels into one carry and makes other allies feel pointless.
- **Separate Orders budget** (§3.2): redundant once AP exists.

---

## 5. Positional mechanics (the 3×3 board is the star)

| Mechanic | Borrowed from | Pros | Cons | Fix / companion mechanic |
| --- | --- | --- | --- | --- |
| **Front row blocks melee** (already implemented; also AO's core rule) | Atlantica Online, Fire Emblem | Front-line role is automatically meaningful | Turtling stalemate: melee can't reach backliners | **Push/Pull** (Into the Breach): displace 1 cell, collision = bonus damage; **Pierce/Cleave** skills; telegraphed **hazard tiles** |
| **Swap** (already in `Move.Execute`; AO movement) | Atlantica Online, Into the Breach | Instant rescue of a low-HP backliner | If free and unlimited, position doesn't matter | AP cost on Move/Swap; once-per-turn Tag limit |
| **Guard / Intercept** | Atlantica Online, Darkest Dungeon | Protecting allies is an active choice | Stacking Guards = invincibility | 1-turn duration, max 1 guard per ally, **Break Guard** intents |
| **Attack patterns (row / column / cross)** | Atlantica Online (Whip/Spear/Cannon) | Turns the 3×3 into distinct geometric puzzles | More targeting UI work | Show pattern as a preview overlay on the grid on hover (AO showed nothing; we can) |
| **Flying / bypass units** | Atlantica Online | Breaks the front-line stalemate naturally | Can feel like it ignores the core rule | Only elites/bosses get it, always telegraphed |
| **Adjacency / Formation** | Darkest Dungeon, XCOM | Rewards coherent squads and keeps all 9 relevant | Punishes solo builds | Multiple triggers: Phalanx (adjacent = +Armor), Relay (adjacent = +AP gain) |
| **Telegraphed tile hazards** | Into the Breach | Movement answers puzzles, not just damage math | Random hazards feel unfair | Announced one turn ahead on specific cells; never random on resolution |

---

## 6. Intent & telegraphing (our main addition over AO)

| Mechanic | Borrowed from | Pros | Cons | Fix |
| --- | --- | --- | --- | --- |
| **Exact numeric intent** ("Attack 6") | Slay the Spire | Player can plan precisely; feels fair | Pure damage-vs-Armor arithmetic gets repetitive | **Directional/conditional intents**: "frontmost in column 2", "sweeps row 0", "targets lowest HP", "hits all adjacent" → answer with positioning |
| **Damage escalation / threat timer** | Into the Breach, Monster Train | Prevents AP-banking turtling | Can feel like a rush | Show the escalation on the intent itself ("4 → 6 → 8") |
| **Enemy archetypes with explicit targeting rules** | Atlantica Online patterns + Slay the Spire | Deterministic AI becomes varied but readable | More authoring work | One-sentence rule per archetype in the intent tooltip |
| **Deterministic damage (no RNG)** | Into the Breach | Fairness; every loss feels earned | Less drama | **Earned conditional bonuses** instead of RNG: flank = guaranteed crit, combo = +3 damage |
| **Armor / Block stat** | Slay the Spire | Second defensive lever alongside HP and position | Full refresh each turn makes HP irrelevant | Armor decays at turn start; enemies include piercing intents |
| **Combo / Stun** (3 consecutive physical hits) | Atlantica Online | Gives a clear reason for cleansers and combo reducers | Stun-lock feels terrible | Cap at 3 hits, show combo counter, Monk-style "Awakening" resolves it; status cap 3–4 total |
| **AP-drain / AP-boost as telegraphed intents** | Atlantica Online | Turns the AP resource into the tactical centerpiece | Can lock out a character | Telegraph the exact AP amount; cap per-turn drain |

---

## 7. Roguelike upgrades & rewards

**Reward draft after each win — pick 1 of 3:**
1. **New character / mercenary** (up to 9 owned; all on the final board)
2. **Upgrade** an existing character (new skill, AP efficiency, or branching tier choice)
3. **Relic / formation trait** (team-wide rule)
4. **Heal / supply**, or **currency** for a shop node

**Upgrade design rules**
- **Verb-first:** "Attack pushes 1 cell", "Move leaves a Shield on your old cell", "On kill, refund 50 AP", "Guard also deals 2 damage to attackers", "Attack costs 20 less AP", "+15 AP at turn start", "column attacks also drain 30 AP".
- **Branching choices:** at tier 2, pick A or B — same character, different build identity.
- **Equip limits:** own 4 skills, equip 2 → collection without bloat.
- **Ranks:** AO's 5-tier mercenary ranks (e.g. Swordsman → Sword Fighter → Sword Warrior → Hero) inspire multi-step progression per character.
- **Risk upgrades (curses):** "+3 damage, -2 max life"; "+1 AP gain, take 2 damage at turn start".
- **Synergy families:** *Push*, *Guard*, *AP Drain*, *AP Boost*, *Burn*, *Combo*.

**Cons → fixes**
| Con | Fix |
| --- | --- |
| Flat "+1 damage" → power creep | Every upgrade modifies a verb, cost, AP gain, or trigger; pure stat boosts are common-tier filler |
| Broken relic combos / snowball | Rarity budget, no duplicate stacking, downside on strongest relics |
| Choice fatigue after every battle | 3 cards max, clear categories, "skip for +heal" option |
| Upgrades on low-AP characters feel wasted | AP-boost supports, boss rotation incentives, camp respec/refund, team-wide relics |

---

## 8. Roster, deployment & death

| Mechanic | Pros | Cons | Fix |
| --- | --- | --- | --- |
| **All 9 on the board, 4–5 act per turn via AP** (§3) | Full-army fantasy + bounded planning | Idle units must still matter | AP banking (next-turn payoff), lane blocking, adjacency, Swap targets, Guard |
| **Full Formation trait at 9 characters** | Filling the roster is a meaningful milestone without a vacancy AP bonus | Early 3-character roster has no AP compensation | Simpler enemy intents early, higher starter class `APGain`, and flat gain tuned to 75–100 |
| **Permadeath** | Makes Guard, AP banking, and healing meaningful | Losing an invested mercenary feels awful | **Wounded** (sit out 2 battles / revive item), or "Last Stand" once per run; optional hard mode for true permadeath (AO's death was gold/EXP loss, not removal) |
| **Between-battle recovery** | Enter fights at full strength | Free full heal makes HP a non-resource | **Camp choice:** heal *or* upgrade *or* push deeper for better rewards; AP resets to `StartAP` between battles |
| **Light meta-progression** | Failed runs feel productive | Too much unlock power trivializes runs | Unlock new *starting options* (characters/relics), not raw stats |

---

## 9. Run structure & escalation

- Simple branching node map (Slay the Spire style): normal / elite / shop / camp / boss.
- Enemy scaling per act so upgrades stay relevant; elites introduce new *intent types* and AP-drain pressure, not just more HP.
- Bosses with multi-phase telegraphed intent cycles (a 3-turn pattern you plan around), plus roster-wide pressure (§3.5).
- Optional secondary objectives ("all 9 act at least once", "win in 4 turns") for bonus rewards.

---

## 10. Consolidated con → fix matrix

| Mechanic | Main con | New mechanic that solves it |
| --- | --- | --- |
| 9-character roster | Planning 9 intents/turn is overwhelming | **AP threshold + 5-actor cap** (AO); unordered units bank AP for next turn |
| Random first actors (cap 3–5, no ramp) | Required responder not drawn → loss feels unearned | **Seeded bag + draw preview + Guard/Call-up + Overcharged guarantee**; random only on turn 1–2 |
| AP banking | Encourages stalling / turtle | **Escalating telegraphed intents** + boss pressure on low/high AP |
| No chained actions | Lose "Move + Attack" burst turns | **Single-intent hybrid verbs** (*Charge*: Move + Attack, 150 AP) + Attack modifiers |
| Stamina/power budget | Static cost table feels shallow | **Modifier spending + AP-drain/AP-boost abilities** |
| Front-row melee block | Turtling stalemate | **Push/Pull, Pierce, row/column/cross patterns, flying units, hazards** |
| Free full-grid Move/Swap | Position becomes trivial | **AP cost + once-per-turn Tag limit** |
| Exact numeric intents | Pure arithmetic puzzle | **Directional/conditional intents** (position is the answer) |
| Deterministic damage | Low drama | **Earned flank/combo crits** (still calculable) |
| 3-hit combo stun | Stun-lock | **Visible combo counter + cleanse skills** |
| Permadeath | Lost investment | **Wounded / Last Stand**, optional hard mode |
| Stat-only upgrades | Boring power creep | **Verb upgrades, AP-cost upgrades, equip limits, curses** |

---

## 11. Recommended MVP & phasing

1. **AP-driven activation (§3.1) + locked random turn 1–2 opening hand (§3.6, `stamina.md`)** + run-scaled 3 → 5 actor cap, flat `APGain`, 1 intent/actor, Guard/Call-up — the core identity, directly descended from Atlantica Online.
2. **Armor + exact numeric/directional intents** and 3–4 enemy archetypes with distinct patterns and targeting rules.
3. **Make `Skill` real** with 1–2 skills per character (including one AP-boost or AP-drain skill), plus a between-battle **reward draft** (new ally / verb upgrade / heal).
4. **Push/Pull + Guard + row/column/cross patterns** so the 3×3 board is a puzzle and turtling fails.
5. Then layer on **relics, telegraphed hazards, combo/stun + cleanses, Wounded, and the node map**.

---

## 12. Architecture impact (design-level, not yet implemented)

- `Character`: `ActionPower` / `MaxActionPower` / `APGain`, `Armor`, `ComboCount`.
- `Action` / `Skill`: AP cost (and modifier costs).
- `TurnBegin`: grant flat `APGain` (no vacancy bonus), compute eligible pool (`AP >= chosen action cost`, floor 0), cap selectable actors via `ActorCap(rosterSize)` (no per-battle ramp).
- `FightController.Begin`: create **exactly one `Pending` intent per chosen actor** (no chained intents, no debt); turns 1–2 drawn from seeded bag, turn 3+ player choice; Guard intent carries `CallUpTarget` (1/turn, no chains).
- `FightController.IsReady`: requires at least one intent and `AP >= totalCost` for each chosen actor.
- `Intent`: carries AP cost and modifier; `IntentComparison` keeps Speed order (or AP gain as initiative).
- `HudController` + timeline: show exact AP and tier (Low / Charging / Ready / Overcharged), orders counter (`selected/cap`), drawn opening hand + preview alongside enemy intents, Call-up availability, and AP drain/boost previews.
- `Brain.Decide`: enemies have AP too, respect the same costs/cap, and print targeting rules; new intent types for directional attacks, Guard breaks, and AP drain.
- New static event classes under `Battle/Presentation/Events/` for AP/actor-slot state, following `AGENTS.md` and `Assets/Scripts/README.md`.

---

## 13. Open decisions

1. ~~**Activation model:**~~ **LOCKED** — AO-style persistent AP + random seeded-bag turns 1–2 → AP-ranked player choice turn 3+ (§3.6, `stamina.md`). Tuning dials remain in `stamina.md` §7.
2. **AP numbers & cost scale:** AO-faithful (50 gain / 100 attack / 299 cap) or compressed 3-point tiers (2 gain / 2 attack / 3 skill)? (`stamina.md` proposes 60–75 gain / 100 attack, no debt, flat gain.)
3. **Eligibility (turn 3+):** player picks freely among all allies who can afford an action, or a top-6–7 AP Ready queue limits the candidate pool?
4. **Actors per turn:** run-long scaling 3 → 4 → 5 as the roster grows is proposed (no per-battle ramp; `stamina.md` §2.2).
5. **Hybrid verbs:** which single-intent Move+Attack / Move+Skill actions exist now that chained actions are excluded? (Tuning dials in `stamina.md` §8.)
6. **Damage:** strictly deterministic or earned conditional crits?
7. **Death:** permadeath, Wounded, or revive-at-a-cost?
8. **Scope of the roguelike layer:** reward drafts only, or full node map + relics + shop + meta-unlocks?
