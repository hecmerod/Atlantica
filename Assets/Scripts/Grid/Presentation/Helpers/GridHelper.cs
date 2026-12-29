using System.Collections.Generic;
using UnityEngine;

public static class GridHelper {
    public const float CellSize = 2.2f;
    public const float GridGap = 5f;
    public const float CellHeightOffset = 0.05f;

    public static Vector3 GetCellPosition(Grid grid, GridCell cell, BattleSide side) =>
        GetCellPosition(grid, cell.Row, cell.Column, side);

    public static Vector3 GetCellPosition(Grid grid, int row, int column, BattleSide side) {
        float x = (column - (grid.columns - 1) * 0.5f) * CellSize;
        float facing = side == BattleSide.Enemy ? 1f : -1f;
        float z = facing * (GridGap * 0.5f + row * CellSize);

        float y = GetTerrainHeight(x, z) + CellHeightOffset;
        return new Vector3(x, y, z);
    }

    public static Vector3 GetStandPosition(Grid grid, int row, int column, BattleSide side) {
        Vector3 position = GetCellPosition(grid, row, column, side);
        position.y += 0.04f;
        return position;
    }

    public static float GetTerrainHeight(float x, float z) {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null) {
            return 0f;
        }

        return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
    }

    public static List<GridCell> NotOccupiedCells(Character[,] occupants) {
        List<GridCell> cells = new List<GridCell>();
        if (occupants == null) {
            return cells;
        }

        for (int row = 0; row < occupants.GetLength(0); row++) {
            for (int column = 0; column < occupants.GetLength(1); column++) {
                if (!OccupiedByHelper.IsOccupied(occupants, row, column)) {
                    cells.Add(new GridCell(row, column));
                }
            }
        }

        return cells;
    }
}