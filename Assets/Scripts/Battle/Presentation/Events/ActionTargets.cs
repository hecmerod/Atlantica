using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class ActionTargets {
    public static Character Actor { get; private set; }
    public static Action Action { get; private set; }
    public static IReadOnlyList<GridCell> Cells { get; private set; } = Array.Empty<GridCell>();
    public static event System.Action<IReadOnlyList<GridCell>> Changed;

    public static bool IsActive => Actor != null && Action != null && Cells != null && Cells.Count > 0;

    public static void Show(Character actor, Action action, IReadOnlyList<GridCell> cells) {
        Actor = actor;
        Action = action;
        Cells = cells ?? Array.Empty<GridCell>();
        Changed?.Invoke(Cells);
    }

    public static void Clear() {
        Actor = null;
        Action = null;
        Cells = Array.Empty<GridCell>();
        Changed?.Invoke(Cells);
    }

    public static bool Contains(GridCell cell, BattleSide side) {
        if (!IsActive || cell == null) {
            return false;
        }

        bool listed = false;
        foreach (GridCell candidate in Cells) {
            if (candidate != null && candidate.Equals(cell)) {
                listed = true;
                break;
            }
        }

        if (!listed) {
            return false;
        }

        if (Action is Heal) {
            Occupancy occupancy = BattleSession.Occupants(side);
            return occupancy != null
                && OccupiedByHelper.Get(occupancy.Living, cell.Row, cell.Column) != null;
        }

        BattleSide targetGrid = Action.TargetsEnemyGrid(Actor)
            ? BattleSide.Enemy
            : BattleSide.Ally;
        return targetGrid == side;
    }
}
