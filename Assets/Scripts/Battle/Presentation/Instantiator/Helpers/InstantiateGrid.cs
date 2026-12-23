using UnityEngine;

public static class InstantiateGrid {
    public static void Instantiate(
        GridCellController gridCellPrefab,
        Grid grid,
        string gridName,
        bool isEnemy
    ) {
        Transform gridRoot = new GameObject(gridName).transform;

        for (int row = 0; row < grid.rows; row++) {
            for (int column = 0; column < grid.columns; column++) {
                GridCell cell = new GridCell(row, column);
                Vector3 position = GridHelper.GetCellPosition(grid, cell, isEnemy);
                GridCellController instance = Object.Instantiate(
                    gridCellPrefab,
                    position,
                    Quaternion.identity,
                    gridRoot
                );
                instance.Setup(cell, isEnemy);
            }
        }
    }
}
