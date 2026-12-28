using System;
using System.Collections.Generic;

[Serializable]
public class ColumnAttack : Attack {
    public override AttackRange Range => AttackRange.Single;

    protected override string DefaultNameKey => "ColumnAttack";

    public override List<GridCell> LegalCells(Character actor) {
        Character[,] occupants = TargetOccupants(actor);
        List<GridCell> cells = new List<GridCell>();
        if (occupants == null) {
            return cells;
        }

        int rows = occupants.GetLength(0);
        int columns = occupants.GetLength(1);
        for (int column = 0; column < columns; column++) {
            if (AttackResolver.FirstLivingInColumn(occupants, column) == null) {
                continue;
            }

            for (int row = 0; row < rows; row++) {
                cells.Add(new GridCell(row, column));
            }
        }

        return cells;
    }

    public override Intent Plan(Character actor, GridCell cell) => new ColumnAttackIntent(actor, this, cell);

    public override bool CanExecute(Intent intent) => MainTarget(intent) != null;

    public override bool Execute(Intent intent) {
        if (!CanExecute(intent)) {
            return false;
        }

        Character main = MainTarget(intent);
        main.ReceiveDamage(Damage);
        return true;
    }

    Character MainTarget(Intent intent) {
        if (intent?.Cell == null) return null;

        Occupancy occupancy = BattleSession.Occupants(intent.Actor.Side().Opposite());
        Character front = AttackResolver.FirstLivingInColumn(occupancy.Living, intent.Cell.Column);
        return GuardHelper.Redirect(front, occupancy, BattleSession.Intents);
    }
}