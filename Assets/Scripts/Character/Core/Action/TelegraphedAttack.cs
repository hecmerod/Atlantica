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

        return new TelegraphedAttackIntent(actor, this, tracked, cell);
    }

    public override bool CanExecute(Intent intent) {
        if (intent?.Target == null) {
            return false;
        }

        if (TargetStillLegal(intent)) {
            return true;
        }

        return intent is TelegraphedAttackIntent telegraphed
            && intent.Target != telegraphed.Tracked;
    }

    public override bool Execute(Intent intent) {
        if (!CanExecute(intent)) return false;

        ApplyHit(intent.Target, Damage);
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