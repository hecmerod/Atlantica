using System;

[Serializable]
public class SimpleAttack : Attack {
    public override AttackRange Range => AttackRange.Single;

    public override void Execute(Character target, Character[,] occupants) {
        target.ReceiveDamage(Damage);
    }
}
