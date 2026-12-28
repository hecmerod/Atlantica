using UnityEngine;

public static class MoveTravelHelper {
    public static bool TryGetTravel(
        Intent intent,
        Occupancy occupancy,
        Grid grid,
        out Vector3 from,
        out Vector3 to,
        out Character partner
    ) {
        from = default;
        to = default;
        partner = null;

        if (
            intent == null
            || intent.Actor == null
            || intent.Cell == null
            || grid == null
            || occupancy == null
            || !intent.Actor.IsAlive
        ) {
            return false;
        }

        GridCell origin = occupancy.FindCell(intent.Actor, livingOnly: false);
        if (origin == null) {
            return false;
        }

        from = GridHelper.GetStandPosition(grid, origin.Row, origin.Column, intent.Side);
        to = GridHelper.GetStandPosition(
            grid,
            intent.Cell.Row,
            intent.Cell.Column,
            intent.Side
        );

        Character occupant = OccupiedByHelper.Get(
            occupancy.All,
            intent.Cell.Row,
            intent.Cell.Column
        );
        if (occupant != null && occupant.IsAlive && occupant != intent.Actor) {
            partner = occupant;
        }

        return true;
    }
}
