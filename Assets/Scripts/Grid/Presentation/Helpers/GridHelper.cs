using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class GridHelper
{
    public const float CellSize = 2f;
    public const float GridGap = 4f;
    public const float CellHeightOffset = 0.05f;

    public static Vector3 GetCellPosition(Grid grid, GridCell cell, bool isEnemy) 
        => GetCellPosition(grid, cell.Row, cell.Column, isEnemy);

    public static Vector3 GetCellPosition(Grid grid, int row, int column, bool isEnemy)
    {
        float x = (column - (grid.columns - 1) * 0.5f) * CellSize;
        float facing = isEnemy ? 1f : -1f;
        float z = facing * (GridGap * 0.5f + row * CellSize);

        float y = GetTerrainHeight(x, z) + CellHeightOffset;
        return new Vector3(x, y, z);
    }

    public static Vector3 GetStandPosition(Grid grid, int row, int column, bool isEnemy)
    {
        Vector3 position = GetCellPosition(grid, row, column, isEnemy);
        position.y += 0.04f;
        return position;
    }

    public static float GetTerrainHeight(float x, float z)
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            return 0f;
        }

        return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
    }

    public static bool ContainsCell(IReadOnlyList<GridCell> cells, GridCell cell)
        => cells.Any(c => c.Row == cell.Row && c.Column == cell.Column);
}
