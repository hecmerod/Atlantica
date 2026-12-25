using System;

[Serializable]
public class Move : Action {
    public override bool Execute(
        Character actor,
        GridCell destination,
        Character[,] ownOccupants,
        Character[,] opposingOccupants
    ) {
        if (actor == null || destination == null || ownOccupants == null || !actor.IsAlive) {
            return false;
        }

        if (!MoveResolver.IsLegalDestination(actor, destination, ownOccupants)) {
            return false;
        }

        GridCell origin = OccupiedByHelper.FindCell(ownOccupants, actor);
        if (origin == null) {
            return false;
        }

        Character other = OccupiedByHelper.Get(ownOccupants, destination.Row, destination.Column);
        if (other == null || !other.IsAlive) {
            ownOccupants[destination.Row, destination.Column] = actor;
            ownOccupants[origin.Row, origin.Column] = null;
        } else {
            ownOccupants[destination.Row, destination.Column] = actor;
            ownOccupants[origin.Row, origin.Column] = other;
        }

        return true;
    }
}
