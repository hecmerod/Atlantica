using System;
using System.Collections.Generic;

public abstract class Character {
    readonly List<Affliction> afflictions = new();

    public string Id { get; set; }
    public Life Life { get; set; }
    public int Speed { get; set; }
    public IReadOnlyList<Action> Actions { get; set; }
    public IReadOnlyList<Affliction> Afflictions => afflictions;
    public bool IsAlive => Life.IsAlive;
    public bool Guarding { get; set; }

    public void ReceiveDamage(int damage) {
        Life.Current -= damage;
        if (damage > 0) {
            LifeChanged.Raise(this, damage, false);
        }
    }

    public void ReceiveHeal(int amount) {
        Life.Current = Math.Min(Life.MaxValue, Life.Current + amount);
        if (amount > 0) {
            LifeChanged.Raise(this, amount, true);
        }
    }

    public void ApplyAffliction(Affliction affliction) {
        if (affliction == null) {
            return;
        }

        for (int i = 0; i < afflictions.Count; i++) {
            if (afflictions[i].GetType() != affliction.GetType()) {
                continue;
            }

            afflictions[i].Turns = affliction.Turns;
            if (afflictions[i] is Burn existing && affliction is Burn incoming) {
                existing.Value = incoming.Value;
            }

            return;
        }

        afflictions.Add(affliction);
    }

    public void TickAfflictions(AfflictionTick when) {
        for (int i = afflictions.Count - 1; i >= 0; i--) {
            if (afflictions[i].TicksOn != when) {
                continue;
            }

            if (afflictions[i].SkipNextTick) {
                afflictions[i].SkipNextTick = false;
                continue;
            }

            afflictions[i].Tick(this);
            if (afflictions[i].Turns <= 0) {
                afflictions.RemoveAt(i);
            }
        }
    }
}

