using System;
using UnityEngine;

[Serializable]
public class BurnAttack : Attack {
    [SerializeField]
    int turns;

    public override AttackRange Range => AttackRange.Single;

    protected override string DefaultNameKey => "BurnAttack";

    public int Turns => turns;

    public override bool Execute(Intent intent) {
        if (!CanExecute(intent)) return false;

        Character target = intent.Target;

        target.ReceiveDamage(Damage);
        target.ApplyAffliction(AfflictionType.Burn, Turns, Damage);
        return true;
    }
}
