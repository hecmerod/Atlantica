using System.Collections.Generic;

public class Occupancy {
    readonly Character[,] all;
    readonly GridCell[,] cells;
    readonly Dictionary<Character, GridCell> cellByCharacter = new Dictionary<Character, GridCell>();

    public Occupancy(int rows, int columns) {
        all = new Character[rows, columns];
        cells = new GridCell[rows, columns];
        for (int row = 0; row < rows; row++) {
            for (int column = 0; column < columns; column++) {
                cells[row, column] = new GridCell(row, column);
            }
        }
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

    public void Place(int row, int column, Character character) {
        Character current = all[row, column];
        if (character == null) {
            all[row, column] = null;
            if (current != null) {
                cellByCharacter.Remove(current);
            }

            return;
        }

        if (current == character) {
            cellByCharacter[character] = cells[row, column];
            return;
        }

        if (cellByCharacter.TryGetValue(character, out GridCell previous)) {
            all[previous.Row, previous.Column] = null;
            cellByCharacter.Remove(character);
        }

        if (current != null) {
            cellByCharacter.Remove(current);
        }

        all[row, column] = character;
        cellByCharacter[character] = cells[row, column];
    }

    public GridCell FindCell(Character character, bool livingOnly) {
        if (character == null) {
            return null;
        }

        if (!cellByCharacter.TryGetValue(character, out GridCell cell)) {
            return null;
        }

        if (livingOnly && !character.IsAlive) {
            return null;
        }

        return cell;
    }
}
