public static class GuardHelper {
    public static Character Intercept(Character character, Occupancy occupancy) {
        if (character == null) {
            return null;
        }

        if (occupancy == null) {
            return character;
        }

        GridCell intendedCell = occupancy.FindCell(character, livingOnly: true);
        if (intendedCell == null) {
            return character;
        }

        return ClosestGuardian(intendedCell, occupancy) ?? character;
    }

    public static Character Intercept(GridCell cell, Occupancy occupancy) {
        if (cell == null || occupancy == null) {
            return null;
        }

        return ClosestGuardian(cell, occupancy);
    }

    static Character ClosestGuardian(GridCell intendedCell, Occupancy occupancy) {
        Character[,] all = occupancy.All;
        Character chosen = null;
        int chosenRow = int.MinValue;
        int rows = all.GetLength(0);
        int columns = all.GetLength(1);
        for (int row = 0; row < rows; row++) {
            for (int column = 0; column < columns; column++) {
                Character guardian = OccupiedByHelper.Get(all, row, column);
                if (guardian == null || !guardian.IsAlive || !guardian.Guarding) {
                    continue;
                }

                GridCell guardianCell = occupancy.FindCell(guardian, livingOnly: true);
                if (guardianCell == null) {
                    continue;
                }

                if (guardianCell.Column != intendedCell.Column || guardianCell.Row >= intendedCell.Row) {
                    continue;
                }

                if (OccupiedByHelper.Get(all, guardianCell.Row, guardianCell.Column) != guardian) {
                    continue;
                }

                if (chosen == null || guardianCell.Row > chosenRow) {
                    chosen = guardian;
                    chosenRow = guardianCell.Row;
                }
            }
        }

        return chosen;
    }
}
