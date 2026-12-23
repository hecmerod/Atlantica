# Stamina / Action Power — Locked Design

> **Decision locked (from `brainstorming/mechanichs.md` §3.6):** a per-character **Action Power (AP)** pool that persists across turns as a power budget, combined with a **random turn 1–2 opening hand drawn from a seeded bag and previewed before planning**, switching to **AP-ranked player choice from turn 3 onward**, with **Guard / Call-up** and **Overcharged guarantee** as safety valves.
>
> **Explicitly excluded:** no vacancy bonus, no chained/multi-action turns (strictly 1 intent per selected ally), no per-battle activation ramp. Full spec, pros/cons (including the tradeoffs of these three exclusions), and tuning dials below.

---

## 1. What "stamina" means here

Atlantica Online has two unrelated resources called Stamina (a meta EXP/loot currency) and **Action Power (AP)** (combat). In our game **stamina = combat AP**, a per-character bank you decide when to spend.

One resource answers three design questions at once:
1. **Who acts?** Only allies who can afford an action are selectable, and a per-turn **actor cap** limits how many you can order.
2. **How hard do they push?** Action costs set the price of Move, Attack, Guard, Skills, and modifiers; you choose cheap or expensive intents.
3. **Why is waiting good?** Unspent AP carries forward — skipping a turn is literally a stat increase for next turn.

---

## 2. Core rules (proposed starting values — tune in playtest)

### 2.1 The AP pool
| Rule | Value |
| --- | --- |
| `StartAP` (each battle) | 100 (upgrades/relics can raise to 120–160) |
| `MaxAP` | 299 |
| `MinAP` | 0 — **no debt, no negative AP** |
| Eligibility | `AP >= chosen action's total cost` (no separate flat threshold) |
| Base `APGain` at `TurnBegin` | 60–75, class-dependent, **flat — no vacancy bonus** |
| Between battles | AP resets to `StartAP` |

**Action costs (AO-style scale):**
| Action | AP cost |
| --- | --- |
| Wait / Charge | 0 |
| Guard / Call-up | 50 |
| Move (incl. Swap) | 50 |
| Attack | 100 |
| Skill | 100–200 |
| Overdrive / Ultimate | 200–300 |
| Modifiers | +50 each (Push, Pierce, +Armor, etc.) |

- **Strictly 1 intent per selected ally per turn.** AP can never go negative because you can only order an action whose total cost (base + modifiers) is ≤ current AP. This also means **no softlock**: Wait is 0 AP and `APGain > 0`, so any ally can always recover.
- **Banking still works:** an ally at 100 AP can Wait (0) instead of attacking, reaching 175 → 250, then unleash a 200–300 AP Overdrive in a single intent.
- **Hybrid verb escape hatch:** combine Move + Attack into *one* intent (e.g. *Charge*: Move 1 + Attack, 150 AP) so reposition-then-strike plays still exist without chaining two intents.
- **AP is a tactical target:** enemy *Lightning Spear* / *Blood Curse* drain AP; ally *Quickening* / *Meditation* grant AP. Both are telegraphed on the intent timeline.

### 2.2 Actor cap — run-long, not per-battle
There is **no per-battle activation ramp**. Every battle turn uses the full cap for the current roster stage:

| Stage | Roster | Actors/turn |
| --- | --- | --- |
| Start | 3 | 3 (all) |
| Early | 4–5 | 4 |
| Mid | 6–7 | 4–5 |
| Late | 8–9 | 5 |

The cap is symmetric for enemies. The opening turn is already a real decision (3–5 intents); onboarding comes from the roster growing and enemy intents getting more complex across the run, not from withholding actors in turn 1.

### 2.3 Seeded bag draw (turns 1–2)
- At battle start, shuffle all living allies into `openingBag` using `seed = hash(runSeed, battleIndex)`. Reproducible for replays, varied between runs.
- Draw from the front **without replacement** for the turn's `ActorCap` slots, skipping allies who cannot afford any action (at `StartAP = 100`, all 9 can afford Move/Guard/Attack).
- With 9 allies and cap 5, **turns 1–2 cover the entire roster** (5 on turn 1, 4 remaining + 1 repeat on turn 2).
- **Preview before planning:** the drawn actors are displayed alongside enemy intents, *before* any ally intent is committed. The draw is a known constraint, not a mid-plan surprise.
- **Dial:** show the next 1–2 names as "Next draw" if you want more transparency.

### 2.4 Player choice (turn 3+)
- All allies who can afford their chosen action are visible with their exact AP and a compact tier bar (`0–49 Low` / `50–99 Charging` / `100–199 Ready` / `200+ Overcharged`).
- The player orders up to `ActorCap` of them. We **do not auto-select the top 5** as AO did: AO auto-selected to fit a 30-second real-time timer; we are fully turn-based with telegraphed intents, so the agency is free to keep.
- **Dial:** if playtesting shows 9 candidates is too much, restrict the candidate pool to the top 6–7 by AP (the "Ready queue" variant in `mechanichs.md` §3.1).

### 2.5 Safety valves

**Guard / Call-up (1 per turn)**
- An active actor spends 50 AP on **Guard** to enter a defensive stance (damage reduction / +Armor) and **end their turn**, passing their remaining action slot to **any eligible ally** chosen by the player.
- The called-up ally acts normally this turn but **cannot Call-up again** (no chains), and an ally who already Guarded cannot be called up back.
- Purpose: the random opening hand sets the *starting* hand, but a once-per-turn Call-up guarantees an answer to any telegraphed lethal, Swap rescue, or cleanse. It costs 50 AP and the Guarding actor's turn, so it is never a free reroll.

**Overcharged guarantee (≥200 AP)**
- An ally at ≥200 AP is **always included** in the candidate pool and is never displaced by randomness or the Ready-queue dial. They show an "Overcharged" badge on the HUD.
- Purpose: protects **AP banking**. If you spend two turns charging a mage to fire a 300-AP Overdrive, the game guarantees they are available when they reach threshold. With default `StartAP = 100`, this valve activates from turn 2–3 onward (or on turn 1 if a "Start battle with +50/+100 AP" upgrade is owned).

---

## 3. Worked example — final boss, 9 allies, cap 5

**Turn 1.** All 9 start at 100 AP; cap = 5 (no ramp). Enemy intents are shown up front: *Crush row 0 for 6*, *Snipe lowest HP for 5*, *Sweep column 2 for 3*, *Drain 50 AP from column 1*.
- Seeded bag draws 5 actors, e.g. **Skirmisher, Tank, Archer, Monk, Bombardier** (previewed alongside the intents).
- **Call-up (1/turn):** Skirmisher Guards (50 AP, +Armor) and calls up **Mage** (100 AP), who isn't in the drawn hand, so Mage can spend 100 AP on a column-2 blast to kill the Sweeper before it resolves. Skirmisher's slot is spent on Guard; the 4 undrawn allies bank AP.
- The player still has 4 drawn slots to answer Crush (Tank), Snipe (Swap/Guard), and column-1 drain.

**Turn 2.** Bag continues without replacement, drawing the 4 undrawn allies (**Mage, Healer, Spearman, Guard**) + 1 repeat, so every one of the 9 has been available by the end of turn 2. Everyone gains +60–75 AP; banked units are now at ~175 AP, and Mage (who spent 100) is at ~75 AP.

**Turn 3+.** Player choice from all eligible allies, up to 5 orders/turn. A banked unit passes 200 AP → **Overcharged** and is guaranteed a candidate slot for their 200–300 AP Overdrive. Across a 5-turn fight every one of the 9 acts multiple times, with exactly 5 plans per turn.

---

## 4. Pros and cons — stamina / AP as a power budget

**Pros**
- **One resource does all the work:** no separate Orders or Charge abstraction; who acts, how hard they push, and why waiting pays off all come from AP.
- **No debt, no softlock:** strict 1 intent + `AP >= cost` removes negative AP entirely; no lockout death spiral, no Desperation rule needed.
- **All 9 matter:** banking makes skipped allies stronger next turn; AP-drain/AP-boost skills make AP itself a battleground.
- **Clean upgrade currency:** "+15 AP gain", "Attack costs 20 less AP", "start battle with +50 AP".
- **Character identity:** cheap skirmishers act every turn; expensive mages bank for burst turns.
- **Readable enemy states:** enemy AP shows as Ready / Exhausted / Overcharged on the intent timeline.
- **Implementation fit:** one `Pending` intent per selected ally matches `FightController.Begin` directly.

**Cons → fixes**
| Con | Fix |
| --- | --- |
| Flat `APGain` (60–75) with 100-AP Attack means an acting unit skips roughly every other turn | Tune gain to 75–100 so most units act every turn, or make cheap 50-AP utility actions (Move, Guard, chips) worthwhile; class-specific `APGain` differentiates cadence |
| No multi-action turn means no "Move + Attack" burst combo | Single-intent hybrid verbs (*Charge*: Move 1 + Attack, 150 AP), Push/Pierce as Attack modifiers (+50), and Swap as another ally's action |
| 299-point pool is harder to read at a glance | Compact tier bar (Low / Charging / Ready / Overcharged) mapped from the exact number |
| Banking encourages turtling | Escalating telegraphed enemy damage + boss pressure intents on high-AP units |
| Static cost table feels shallow | Modifier spending (+50 Push / Pierce / Armor) + AP-drain/AP-boost ability family |
| Upgrades on rarely-acted characters feel wasted | Call-up brings any eligible specialist in once per turn; Overcharged guarantee protects banked units; team-wide relics; camp respec/refund |

---

## 5. Pros and cons — random opening hand (turns 1–2)

**Pros**
- **No solved opener / replayability:** same encounter, different opening each run; forces adaptation from turn 1 because the cap is already full.
- **Full roster coverage in 2 turns:** with 9 allies and cap 5, the no-replacement bag guarantees every ally appears by the end of turn 2 — stronger than a ramp for "make all 9 matter".
- **Spreads the spotlight:** bench characters get turns automatically, so upgrades on niche characters pay off.
- **Softens AP snowballing:** strict highest-AP selection feeds early leads into more actions.
- **Constraint-solving puzzle:** with enemy intents visible at the same moment, "given *this* hand, how do I answer the board?" is a fresh tactical problem.
- **Frees mental budget for the 3×3 board:** 5 decisions instead of 9, leaving attention for positioning.
- **Seeded and reproducible:** deterministic given `(runSeed, battleIndex)`, so losses can be reviewed and shared.

**Cons → fixes**
| Con | Fix |
| --- | --- |
| Required responder not drawn → loss feels unearned | **Guard / Call-up** (1/turn, 50 AP) passes a slot to any eligible ally; hand and intents are previewed together before committing |
| Big turn-1 decision load (5 intents + enemy telegraphs + random hand), with no ramp to ease in | Run-long cap starts at 3 for the first battles; author simple turn-1 enemy intents; hand + intents shown together; Call-up safety valve; shrink random window to turn 1 only if needed |
| Bad draw + escalation timer = de facto lost turn | Seeded **bag without replacement** covers all 9 within 2 turns, preview before planning, 1 Call-up/turn |
| Undermines AP banking if randomness extended too far | **Random only on turns 1–2**; turn 3+ is player choice, and **Overcharged guarantee (≥200 AP)** protects charged units |
| Fights the "read the board, solve the turn" pillar | Preview at the same moment as enemy intents: random *constraint*, not a surprise; full agency from turn 3 |
| Breaks multi-turn setups ("Guard now, nuke next turn") | Setups start on turn 3+ where selection is chosen; **Reserve / Order-in-advance** (polish) locks 1 future slot for a named ally |
| Uniform random dilutes build identity | **Role-bucket draw** (polish): 1 frontliner + 1 striker + 1 flex, random within each role |
| Synergy combos whiff when pieces aren't drawn together | **Linked / Tag-along upgrades** (polish): "when X is active, Y is also activated" or adjacency-triggered effects |
| Harder to learn from losses ("misplay or bad draw?") | Limit randomness to 2 turns, log the drawn hand in the battle recap, seeded shuffle for replay |

---

## 6. Pros and cons — the three exclusions

### 6.1 No vacancy bonus
| Pros | Cons | Fix for the con |
| --- | --- | --- |
| Simpler rules and UI; no "empty slots = more AP" incentive to leave roster slots empty | Early 3-character roster earns less total AP; with flat 60–75 gain and 100-AP attacks, units act every ~1.5 turns | Author lower-pressure early enemy intents; give starter characters a higher **class** `APGain` (e.g. 85–100) as a per-character stat, or tune Act 1 gain up to 75–100 |
| Flat, predictable class identity; no hidden formation math | The 9th recruit loses an AP-based power spike | Replace with a **Full Formation trait** unlocked by filling all 9 cells (§8 of `mechanichs.md`) |

### 6.2 No chained actions (strictly 1 intent per ally)
| Pros | Cons | Fix for the con |
| --- | --- | --- |
| Matches existing `FightController.Begin` (one `Pending` intent per ally) | Lose "Move + Attack" and multi-action burst turns | Single-intent **hybrid verbs** (*Charge*: Move 1 + Attack, 150 AP); Push/Pierce as Attack modifiers (+50) |
| No debt, no negative AP, no lockout death spiral | Fewer ways to spend a large banked AP pool in one turn | High-cost 200–300 AP single Overdrives scale with banked AP |
| Cleaner AP math and timeline UI (one cost per slot) | Cheap actions can feel like wasted turns if Attack costs 100 and gain is 50 | Tune gain to 75–100, or make 50-AP utility actions (Guard/Call-up, Move/Swap, chip) tactically strong |

### 6.3 No per-battle activation ramp
| Pros | Cons | Fix for the con |
| --- | --- | --- |
| Turn 1 is meaningful immediately (3–5 decisions instead of 1) | No gentle onboarding; turn 1 can be overwhelming at 9 characters with a random hand | Run-long cap starts at 3, simple turn-1 enemy intents, preview + Call-up; drop to turn-1-only randomness if needed |
| Consistent cadence every turn; no special-case turn-1/turn-2 logic | Symmetric enemy ramp is also gone, so early enemy pressure must be authored, not emergent | Author enemy intent complexity per act; same AP rules for both sides |

---

## 7. Pros and cons — the safety valves themselves

| Mechanic | Pros | Cons | Fix |
| --- | --- | --- | --- |
| **Guard / Call-up (1/turn, 50 AP)** | Guarantees an answer to any telegraph; makes Guard an active tactical verb instead of a passive skip; preserves the random-hand constraint | Can trivialize the draw if it feels like a free reroll; 1/turn cap can feel arbitrary | Call-up costs 50 AP + ends the Guarding actor's turn in a defensive stance; no Call-up chains; cannot recall a Guarded ally; tune to once per *battle* if turns 1–2 still feel too safe |
| **Overcharged guarantee (≥200 AP)** | Makes banking a promise; protects burst builds under the Ready-queue dial | Rich-get-richer feedback loop for high-gain characters | Cap AP at 299; enemies get **AP-drain intents targeting the highest-AP ally**; guarantee *availability*, not auto-selection |
| **Seeded bag** | Variety without true RNG frustration; every ally appears within 2 turns; replayable | If the bag order is fully visible, it can become a solved rotation | Show only the current hand (and optionally the immediate next draw); reshuffle with a new seed on bag exhaustion |

---

## 8. Open tuning dials (not decided yet)

1. **AP scale:** AO-faithful (50 gain / 100 Attack / 299 cap) vs compressed 3-point budget (+2/turn, 2 Attack, 3 Skill). (`stamina.md` proposes 60–75 gain / 100 Attack, no debt.)
2. **Base `APGain`:** 60, 75, or 100 — controls whether allies act every 1–2 turns or every turn; also the main lever replacing the removed vacancy bonus.
3. **Random window:** turns 1–2 (recommended) vs turn 1 only, if turn 2 randomness feels unfair.
4. **Call-up limit:** 1 per turn vs 1 per battle; any eligible ally (recommended) vs descending-AP order (AO-faithful).
5. **Candidate pool on turn 3+:** all eligible vs top 6–7 by AP (Ready-queue dial).
6. **Hybrid verbs:** which single-intent Move+Attack / Move+Skill actions exist to replace chained turns.
7. **Role-bucket draw and Linked upgrades:** polish ideas if uniform random dilutes build identity.

---

## 9. Code implications (design-level only — no implementation yet)

- `Character/Core/Character.cs`: add `ActionPower`, `MaxActionPower`, `StartAP`, `APGain`, `Armor`, `ComboCount`.
- `Action` / `Skill`: add `APCost` and modifier costs; eligibility check `AP >= totalCost` (no debt).
- `Turn/Core`/`Turn/Presentation/FightController.cs`:
  - `Begin`: grant flat `APGain` (no vacancy bonus), compute `cap = ActorCap(rosterSize)` (no per-battle ramp), select actors via seeded bag (turns 1–2) or player choice (turn 3+), create **exactly one `Pending` intent per selected actor**.
  - `IsReady`: require at least one intent and `AP >= totalCost` for each selected actor.
  - Call-up: Guard intent carries `CallUpTarget`; resolve slot transfer before intent execution, 1 per turn, no chains.
- `Intent` / `IntentComparison`: keep `Speed` ordering; carry AP cost and modifiers on the timeline slot.
- `HudController` + timeline: show exact AP and tier (Low / Charging / Ready / Overcharged), "orders" counter (`selected/cap`), drawn opening hand + preview alongside enemy intents, Call-up availability, and AP-drain/boost previews.
- `Brain.Decide`: enemies respect the same AP rules and intent complexity per act; add directional, Guard-break, and AP-drain intents.
- New static event classes under `Battle/Presentation/Events/` for AP and actor-slot state, per `AGENTS.md` and `Assets/Scripts/README.md` (update the README when this is actually implemented).
