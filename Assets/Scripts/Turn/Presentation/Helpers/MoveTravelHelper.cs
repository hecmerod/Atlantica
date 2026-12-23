using UnityEngine;

public static class MoveTravelHelper {
    public static bool TryGetTravel(
        Intent intent,
        Character[,] occupants,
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
            || intent.Destination == null
            || grid == null
            || occupants == null
            || !intent.Actor.IsAlive
        ) {
            return false;
        }

        GridCell origin = OccupiedByHelper.FindCell(occupants, intent.Actor);
        if (origin == null) {
            return false;
        }

        from = GridHelper.GetStandPosition(grid, origin.Row, origin.Column, intent.IsEnemy);
        to = GridHelper.GetStandPosition(
            grid,
            intent.Destination.Row,
            intent.Destination.Column,
            intent.IsEnemy
        );

        Character occupant = OccupiedByHelper.Get(
            occupants,
            intent.Destination.Row,
            intent.Destination.Column
        );
        if (occupant != null && occupant.IsAlive && occupant != intent.Actor) {
            partner = occupant;
        }

        return true;
    }
}
