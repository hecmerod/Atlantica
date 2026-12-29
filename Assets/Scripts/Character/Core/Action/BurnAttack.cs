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

        ApplyAffliction(intent.Target, new Burn { Turns = Turns, Value = Damage });
        return true;
    }
}
