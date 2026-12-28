using System;
using System.Collections.Generic;

[Serializable]
public class Vertical2Attack : Attack {
    public override AttackRange Range => AttackRange.Vertical2;

    protected override string DefaultNameKey => "Vertical2Attack";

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

        if (collateral.Count > 0) {
            ApplyHit(collateral[0].Character, Damage / 2, damaged);
        }

        return true;
    }
}
