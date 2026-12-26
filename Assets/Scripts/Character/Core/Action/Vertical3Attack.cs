using System;
using System.Collections.Generic;

[Serializable]
public class Vertical3Attack : Attack {
    public override AttackRange Range => AttackRange.Vertical3;

    protected override string DefaultNameKey => "Vertical3Attack";

    public override bool Execute(Intent intent) {
        if (!base.Execute(intent)) return false;

        Character[,] occupants = TargetOccupants(intent.Actor);

        List<(Character Character, int Distance)> collateral = AttackResolver.CollateralHits(
            Range, intent.Cell, occupants);

        foreach ((Character character, int distance) in collateral)
            character.ReceiveDamage(Damage / Math.Max(1, distance));

        return true;
    }
}
