public class Occupancy {
    readonly Character[,] all;

    public Occupancy(int rows, int columns) {
        all = new Character[rows, columns];
    }

    public Character[,] All => all;

    public Character[,] Living {
        get {
            int rows = all.GetLength(0);
            int columns = all.GetLength(1);
            Character[,] living = new Character[rows, columns];
            for (int row = 0; row < rows; row++) {
                for (int column = 0; column < columns; column++) {
                    Character character = all[row, column];
                    if (character != null && character.IsAlive) {
                        living[row, column] = character;
                    }
                }
            }

            return living;
        }
    }
}