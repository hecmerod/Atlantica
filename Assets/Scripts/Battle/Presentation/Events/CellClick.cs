using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class CellClick
{
    public static GridCellController Current { get; private set; }
    public static bool Consumed { get; private set; }
    public static event Action<GridCellController> Raised;

    public static void Raise(GridCellController cell)
    {
        Current = cell;
        Consumed = false;
        Raised?.Invoke(Current);
    }

    public static void Consume()
    {
        Consumed = true;
    }
}
