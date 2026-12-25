using System.Collections.Generic;

public static class MoveResolver {
    public static List<GridCell> CellsToMove(Character actor, Character[,] occupants) {
        List<GridCell> cells = new List<GridCell>();
        if (actor == null || occupants == null) {
            return cells;
        }

        GridCell origin = OccupiedByHelper.FindCell(occupants, actor);
        for (int row = 0; row < occupants.GetLength(0); row++) {
            for (int column = 0; column < occupants.GetLength(1); column++) {
                if (origin != null && origin.Equals(new GridCell(row, column))) {
                    continue;
                }

                Character occupant = occupants[row, column];
                if (occupant != null && !occupant.IsAlive) {
                    continue;
                }

                cells.Add(new GridCell(row, column));
            }
        }

        return cells;
    }
}
