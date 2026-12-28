using System.Collections.Generic;

public static class MoveResolver {
    public static List<GridCell> CellsToMove(Character actor, Occupancy occupancy) {
        List<GridCell> cells = new List<GridCell>();
        if (actor == null || occupancy == null) {
            return cells;
        }

        Character[,] occupants = occupancy.All;
        GridCell origin = occupancy.FindCell(actor, livingOnly: false);
        for (int row = 0; row < occupants.GetLength(0); row++) {
            for (int column = 0; column < occupants.GetLength(1); column++) {
                if (origin != null && origin.Equals(new GridCell(row, column))) {
                    continue;
                }

                cells.Add(new GridCell(row, column));
            }
        }

        return cells;
    }
}
