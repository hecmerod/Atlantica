using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class CellSelection
{
    public static GridCellController Current { get; private set; }
    public static event Action<GridCellController> Changed;

    public static void Set(GridCellController cell)
    {
        Current = cell;
        Changed?.Invoke(Current);
    }

    public static void Clear()
    {
        Set(null);
    }
}
