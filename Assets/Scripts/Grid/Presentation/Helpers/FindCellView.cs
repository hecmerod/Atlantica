public static class FindCellView {
    public static GridCellController Find(
        GridCellController[] cells,
        int row,
        int column,
        BattleSide side
    ) {
        if (cells == null) {
            return null;
        }

        foreach (GridCellController cell in cells) {
            if (
                cell?.Cell != null
                && cell.Cell.Row == row
                && cell.Cell.Column == column
                && cell.Side == side
            ) {
                return cell;
            }
        }

        return null;
    }
}
