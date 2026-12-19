public static class OccupiedByHelper
{
    public static Character Get(Character[,] occupants, int row, int column)
    {
        if (!InBounds(occupants, row, column))
        {
            return null;
        }

        return occupants[row, column];
    }

    public static bool IsOccupied(Character[,] occupants, int row, int column)
        => Get(occupants, row, column) != null;

    public static GridCell FindCell(Character[,] occupants, Character character)
    {
        if (character == null || occupants == null)
        {
            return null;
        }

        for (int row = 0; row < occupants.GetLength(0); row++)
        {
            for (int column = 0; column < occupants.GetLength(1); column++)
            {
                if (occupants[row, column] == character)
                {
                    return new GridCell(row, column);
                }
            }
        }

        return null;
    }

    static bool InBounds(Character[,] occupants, int row, int column)
        => occupants != null
            && row >= 0
            && column >= 0
            && row < occupants.GetLength(0)
            && column < occupants.GetLength(1);
}
