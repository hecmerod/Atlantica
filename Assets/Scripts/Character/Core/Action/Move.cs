using System;
using System.Collections.Generic;

[Serializable]
public class Move : Action {
    protected override string DefaultNameKey => "Move";

    public override List<GridCell> LegalCells(Character actor) =>
        MoveResolver.CellsToMove(actor, TargetOccupants(actor));

    public override List<Character> Affected(Intent intent) {
        List<Character> affected = new List<Character>();
        if (intent?.Cell == null) {
            return affected;
        }

        Character occupant = OccupiedByHelper.Get(
            TargetOccupants(intent.Actor),
            intent.Cell.Row,
            intent.Cell.Column
        );
        if (occupant != null && occupant.IsAlive) {
            affected.Add(occupant);
        }

        return affected;
    }

    public override bool Execute(Intent intent) {
        if (intent?.Actor == null || intent.Cell == null || !intent.Actor.IsAlive) {
            return false;
        }

        Character actor = intent.Actor;
        Character[,] ownOccupants = TargetOccupants(actor);
        if (ownOccupants == null || !LegalCells(actor).Contains(intent.Cell)) {
            return false;
        }

        GridCell origin = OccupiedByHelper.FindCell(ownOccupants, actor);
        if (origin == null) {
            return false;
        }

        GridCell destination = intent.Cell;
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

    protected Character[,] TargetOccupants(Character actor) =>
        BattleSession.Occupants(actor is Enemy);
}
