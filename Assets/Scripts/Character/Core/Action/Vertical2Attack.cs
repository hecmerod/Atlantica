using System;
using System.Collections.Generic;

[Serializable]
public class Vertical2Attack : Attack {
    public override AttackRange Range => AttackRange.Vertical2;

    public override void Execute(Character target, Character[,] occupants) {
        List<CollateralTarget> collateral = AttackResolver.CollateralDamage(this, target, occupants);

        target.ReceiveDamage(Damage);

        if (collateral.Count > 0) collateral[0].Character.ReceiveDamage(Damage / 2);
    }
}
