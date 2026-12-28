public static class OccupiedByHelper {
    public static Character Get(Character[,] occupants, int row, int column) {
        if (!InBounds(occupants, row, column)) return null;

        return occupants[row, column];
    }

    public static bool IsOccupied(Character[,] occupants, int row, int column) =>
        Get(occupants, row, column) != null;

    static bool InBounds(Character[,] occupants, int row, int column) =>
        occupants != null
        && row >= 0
        && column >= 0
        && row < occupants.GetLength(0)
        && column < occupants.GetLength(1);
}
