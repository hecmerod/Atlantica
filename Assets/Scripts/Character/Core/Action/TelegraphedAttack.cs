using System;
using System.Collections.Generic;

[Serializable]
public class TelegraphedAttack : Attack {
    public override AttackRange Range => AttackRange.Single;

    public override Intent Plan(Character actor, GridCell cell) {
        Character tracked = OccupiedByHelper.Get(
            TargetOccupants(actor),
            cell.Row,
            cell.Column
        );
        if (tracked == null) {
            return new Intent(actor, this, cell);
        }

        return new Intent(actor, this, tracked);
    }

    public override List<Character> Affected(Intent intent) {
        if (!TargetStillLegal(intent)) return new List<Character>();

        return base.Affected(intent);
    }

    public override bool Execute(Intent intent) {
        if (!TargetStillLegal(intent)) return false;

        Character main = intent.Target;
        if (main == null) return false;

        main.ReceiveDamage(Damage);
        return true;
    }

    bool TargetStillLegal(Intent intent) {
        if (intent?.Actor == null) return false;

        return AttackResolver.IsLegalTargetCell(
            this,
            intent.Cell,
            TargetOccupants(intent.Actor)
        );
    }
}