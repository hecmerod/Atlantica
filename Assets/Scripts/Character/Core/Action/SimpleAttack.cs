using System;

[Serializable]
public class SimpleAttack : Attack {
    public override AttackRange Range => AttackRange.Single;

    protected override string DefaultNameKey => "SimpleAttack";

    public override bool Execute(Intent intent)
        => base.Execute(intent);
}
