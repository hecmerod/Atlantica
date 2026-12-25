using System;

[Serializable]
public class SimpleAttack : Attack {
    public override AttackRange Range => AttackRange.Single;

    public override bool Execute(Intent intent)
        => base.Execute(intent);
}
