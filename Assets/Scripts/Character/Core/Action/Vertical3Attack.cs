using System;
using System.Collections.Generic;

[Serializable]
public class Vertical3Attack : Attack {
    public override AttackRange Range => AttackRange.Vertical3;

    protected override string DefaultNameKey => "Vertical3Attack";

    public override bool Execute(Intent intent) {
        if (!base.Execute(intent)) return false;

        Occupancy occupancy = BattleSession.Occupants(intent.Actor.Side().Opposite());
        Character[,] occupants = occupancy.Living;

        List<(Character Character, int Distance)> collateral = AttackResolver.CollateralHits(
            Range, intent.Cell, occupants);

        List<Character> damaged = new List<Character>();
        if (intent.Target != null) {
            damaged.Add(intent.Target);
        }

        foreach ((Character character, int distance) in collateral) {
            Character hit = GuardHelper.Redirect(character, occupancy, BattleSession.Intents);
            if (hit == null || damaged.Contains(hit)) {
                continue;
            }

            hit.ReceiveDamage(Damage / Math.Max(1, distance));
            damaged.Add(hit);
        }

        return true;
    }
}
