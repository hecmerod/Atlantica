using System;
using System.Collections.Generic;

[Serializable]
public class Vertical3Attack : Attack {
    public override AttackRange Range => AttackRange.Vertical3;

    public override void Execute(Character target, Character[,] occupants) {
        List<CollateralTarget> collateral = AttackResolver.CollateralDamage(this, target, occupants);

        target.ReceiveDamage(Damage);

        foreach (CollateralTarget collateralTarget in collateral)
            collateralTarget.Character.ReceiveDamage(Damage / collateralTarget.Distance);
    }
}
