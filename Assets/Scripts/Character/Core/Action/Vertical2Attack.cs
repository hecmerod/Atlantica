using System;
using System.Collections.Generic;

[Serializable]
public class Vertical2Attack : Attack {
    public override AttackRange Range => AttackRange.Vertical2;

    protected override string DefaultNameKey => "Vertical2Attack";

    public override bool Execute(Intent intent) {
        if (!base.Execute(intent)) return false;

        Character[,] occupants = TargetOccupants(intent.Actor);

        List<(Character Character, int Distance)> collateral = AttackResolver.CollateralHits(
            Range, intent.Cell, occupants);

        if (collateral.Count > 0) collateral[0].Character.ReceiveDamage(Damage / 2);

        return true;
    }
}
