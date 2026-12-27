using System;

[Serializable]
public class TelegraphedAttack : Attack {
    public override AttackRange Range => AttackRange.Single;

    protected override string DefaultNameKey => "TelegraphedAttack";

    public override Intent Plan(Character actor, GridCell cell) {
        Character tracked = OccupiedByHelper.Get(
            TargetOccupants(actor),
            cell.Row,
            cell.Column
        );

        return new TelegraphedAttackIntent(actor, this, tracked);
    }

    public override bool CanExecute(Intent intent) =>
        TargetStillLegal(intent) && intent.Target != null;

    public override bool Execute(Intent intent) {
        if (!CanExecute(intent)) return false;

        Character main = intent.Target;
        main.ReceiveDamage(Damage);
        return true;
    }

    bool TargetStillLegal(Intent intent) {
        if (intent?.Actor == null) return false;

        return AttackResolver.IsLegalTargetCell(
            Mode,
            intent.Cell,
            TargetOccupants(intent.Actor)
        );
    }
}