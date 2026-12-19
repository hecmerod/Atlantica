using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class AttackTargets
{
    public static Character Actor { get; private set; }
    public static IReadOnlyList<GridCell> Cells { get; private set; } = Array.Empty<GridCell>();
    public static event Action<IReadOnlyList<GridCell>> Changed;

    public static bool IsActive => Actor != null && Cells != null && Cells.Count > 0;

    public static void Show(Character actor, IReadOnlyList<GridCell> cells)
    {
        Actor = actor;
        Cells = cells ?? Array.Empty<GridCell>();
        Changed?.Invoke(Cells);
    }

    public static void Clear()
    {
        Actor = null;
        Cells = Array.Empty<GridCell>();
        Changed?.Invoke(Cells);
    }

    public static bool Contains(GridCell cell)
    {
        if (!IsActive || cell == null)
        {
            return false;
        }

        foreach (GridCell candidate in Cells)
        {
            if (candidate.Row == cell.Row && candidate.Column == cell.Column)
            {
                return true;
            }
        }

        return false;
    }
}
