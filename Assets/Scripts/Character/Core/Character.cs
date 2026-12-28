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

    public void ApplyAffliction(AfflictionType type, int turns, int value) {
        for (int i = 0; i < afflictions.Count; i++) {
            if (afflictions[i].Type != type) {
                continue;
            }

            afflictions[i].Turns = turns;
            afflictions[i].Value = value;
            return;
        }

        afflictions.Add(new Affliction { Type = type, Turns = turns, Value = value });
    }

    public void TickAfflictions() {
        for (int i = afflictions.Count - 1; i >= 0; i--) {
            Affliction affliction = afflictions[i];
            if (affliction.Type == AfflictionType.Burn && IsAlive) {
                ReceiveDamage(affliction.Value);
            }

            affliction.Turns--;
            if (affliction.Turns <= 0) {
                afflictions.RemoveAt(i);
            }
        }
    }
}

