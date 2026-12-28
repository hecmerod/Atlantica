using System.Collections.Generic;

public static class AttackResolver {
    public static Character FirstLivingInColumn(Character[,] occupants, int column) {
        if (occupants == null || column < 0 || column >= occupants.GetLength(1)) {
            return null;
        }

        for (int row = 0; row < occupants.GetLength(0); row++) {
            Character occupant = occupants[row, column];
            if (occupant != null) {
                return occupant;
            }
        }

        return null;
    }

    public static bool IsLegalTargetCell(AttackMode mode, GridCell cell, Character[,] occupants) {
        if (cell == null || occupants == null) {
            return false;
        }

        int row = cell.Row;
        int column = cell.Column;
        foreach (GridCell legal in CellsToAttack(mode, occupants)) {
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
        if (main == null) {
            return hits;
        }

        switch (range) {
            case AttackRange.Vertical2:
                AddVerticalCollateral(hits, characters, cell, 1);
                break;
            case AttackRange.Vertical3:
                AddVerticalCollateral(hits, characters, cell, 2);
                break;
            case AttackRange.Sides:
                AddSideCollateral(hits, characters, cell);
                break;
        }

        return hits;
    }

    static void AddVerticalCollateral(
        List<(Character Character, int Distance)> hits,
        Character[,] characters,
        GridCell cell,
        int depth
    ) {
        for (int distance = 1; distance <= depth; distance++) {
            Character occupant = OccupiedByHelper.Get(characters, cell.Row + distance, cell.Column);
            if (occupant != null) {
                hits.Add((occupant, distance));
            }
        }
    }

    static void AddSideCollateral(
        List<(Character Character, int Distance)> hits,
        Character[,] characters,
        GridCell cell
    ) {
        Character left = OccupiedByHelper.Get(characters, cell.Row, cell.Column - 1);
        if (left != null) {
            hits.Add((left, 1));
        }

        Character right = OccupiedByHelper.Get(characters, cell.Row, cell.Column + 1);
        if (right != null) {
            hits.Add((right, 1));
        }
    }

    public static List<GridCell> CellsToAttack(AttackMode mode, Character[,] characters) {
        switch (mode) {
            case AttackMode.Ranged:
                return CellsToRangedAttack(characters);
            case AttackMode.Melee:
                return CellsToMeleeAttack(characters);
            default:
                return new List<GridCell>();
        }
    }

    static List<GridCell> CellsToRangedAttack(Character[,] characters) {
        List<GridCell> cells = new List<GridCell>();

        for (int row = 0; row < characters.GetLength(0); row++) {
            for (int column = 0; column < characters.GetLength(1); column++) {
                Character occupant = characters[row, column];

                if (occupant == null)
                    continue;

                cells.Add(new GridCell(row, column));
            }
        }

        return cells;
    }

    static List<GridCell> CellsToMeleeAttack(Character[,] characters) {
        List<GridCell> cells = new List<GridCell>();

        for (int row = 0; row < characters.GetLength(0); row++) {
            for (int column = 0; column < characters.GetLength(1); column++) {
                Character occupant = characters[row, column];

                if (occupant == null)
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
            if (occupant != null)
                return true;
        }

        return false;
    }
}
