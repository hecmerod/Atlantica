using System.Collections.Generic;
using System.Linq;

public static class AttackResolver {
    public static List<GridCell> CellsToAttack(Attack attack, Character[,] characters) {
        switch (attack.Mode) {
            case AttackMode.Ranged:
                return CellsToRangedAttack(attack, characters);
            case AttackMode.Melee:
                return CellsToMeleeAttack(attack, characters);
            default:
                return new List<GridCell>();
        }
    }

    static List<GridCell> CellsToRangedAttack(Attack attack, Character[,] characters) {
        List<GridCell> cells = new List<GridCell>();

        for (int row = 0; row < characters.GetLength(0); row++) {
            for (int column = 0; column < characters.GetLength(1); column++) {
                Character occupant = characters[row, column];

                if (occupant == null || !occupant.IsAlive)
                    continue;

                cells.Add(new GridCell(row, column));
            }
        }

        return cells;
    }

    static List<GridCell> CellsToMeleeAttack(Attack attack, Character[,] characters) {
        List<GridCell> cells = new List<GridCell>();

        for (int row = 0; row < characters.GetLength(0); row++) {
            for (int column = 0; column < characters.GetLength(1); column++) {
                Character occupant = characters[row, column];

                if (occupant == null || !occupant.IsAlive)
                    continue;
                if (HasCharacterInFront(characters, row, column))
                    continue;

                cells.Add(new GridCell(row, column));
            }
        }

        return cells;
    }

    static bool HasCharacterInFront(Character[,] characters, int row, int column) {
        for (int frontRow = 0; frontRow < row; frontRow++) {
            Character occupant = characters[frontRow, column];
            if (occupant != null && occupant.IsAlive)
                return true;
        }

        return false;
    }
}
