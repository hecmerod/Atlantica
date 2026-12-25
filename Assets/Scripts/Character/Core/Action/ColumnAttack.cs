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

    public override List<Character> Affected(Intent intent) {
        Character main = MainTarget(intent);
        if (main == null) {
            return new List<Character>();
        }

        return new List<Character> { main };
    }

    public override bool Execute(Intent intent) {
        Character main = MainTarget(intent);
        if (main == null) {
            return false;
        }

        main.ReceiveDamage(Damage);
        return true;
    }

    Character MainTarget(Intent intent) {
        if (intent.Cell == null) return null;

        return AttackResolver.FirstLivingInColumn(
            TargetOccupants(intent.Actor),
            intent.Cell.Column
        );
    }
}