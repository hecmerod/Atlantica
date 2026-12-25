using System.Collections.Generic;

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

    public static Character FirstLivingInColumn(Character[,] occupants, int column) {
        if (occupants == null || column < 0 || column >= occupants.GetLength(1)) {
            return null;
        }

        for (int row = 0; row < occupants.GetLength(0); row++) {
            Character occupant = occupants[row, column];
            if (occupant != null && occupant.IsAlive) {
                return occupant;
            }
        }

        return null;
    }

    public static GridCell FirstLivingCellInColumn(Character[,] occupants, int column) {
        if (occupants == null || column < 0 || column >= occupants.GetLength(1)) {
            return null;
        }

        for (int row = 0; row < occupants.GetLength(0); row++) {
            if (occupants[row, column] is { IsAlive: true }) {
                return new GridCell(row, column);
            }
        }

        return null;
    }

    public static bool IsLegalTargetCell(Attack attack, GridCell cell, Character[,] occupants) {
        if (attack == null || cell == null || occupants == null) {
            return false;
        }

        int row = cell.Row;
        int column = cell.Column;
        foreach (GridCell legal in CellsToAttack(attack, occupants)) {
            if (legal.Row == row && legal.Column == column) {
                return true;
            }
        }

        return false;
    }

    public static List<(Character Character, int Distance)> CollateralHits(
        AttackRange range,
        GridCell cell,
        Character[,] characters
    ) {
        List<(Character Character, int Distance)> hits = new List<(Character, int)>();
        if (cell == null || characters == null) {
            return hits;
        }

        Character main = OccupiedByHelper.Get(characters, cell.Row, cell.Column);
        if (main == null || !main.IsAlive) {
            return hits;
        }

        int depth = (int)range;
        for (int distance = 1; distance <= depth; distance++) {
            Character occupant = OccupiedByHelper.Get(characters, cell.Row + distance, cell.Column);
            if (occupant != null && occupant.IsAlive) {
                hits.Add((occupant, distance));
            }
        }

        return hits;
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
