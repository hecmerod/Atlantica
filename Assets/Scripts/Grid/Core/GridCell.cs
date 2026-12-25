using System;

public class GridCell : IEquatable<GridCell> {
    public int Row { get; }
    public int Column { get; }

    public GridCell(int row, int column) {
        Row = row;
        Column = column;
    }

    public bool Equals(GridCell other) =>
        other != null && Row == other.Row && Column == other.Column;

    public override bool Equals(object obj) => Equals(obj as GridCell);

    public override int GetHashCode() => HashCode.Combine(Row, Column);
}
