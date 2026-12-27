using System;
using System.Collections.Generic;

[Serializable]
public class Move : Action {
    protected override string DefaultNameKey => "Move";

    public override List<GridCell> LegalCells(Character actor) =>
        MoveResolver.CellsToMove(actor, Occupancy(actor).All);

    public override Intent Plan(Character actor, GridCell cell) => new MoveIntent(actor, this, cell);

    public override bool CanExecute(Intent intent) {
        if (intent?.Actor == null || intent.Cell == null || !intent.Actor.IsAlive) {
            return false;
        }

        Character actor = intent.Actor;
        Character[,] ownOccupants = Occupancy(actor).All;
        if (ownOccupants == null || !LegalCells(actor).Contains(intent.Cell)) {
            return false;
        }

        GridCell origin = OccupiedByHelper.FindCell(ownOccupants, actor);
        return origin != null;
    }

    public override bool Execute(Intent intent) {
        if (!CanExecute(intent)) {
            return false;
        }

        Character actor = intent.Actor;
        Character[,] ownOccupants = Occupancy(actor).All;
        GridCell origin = OccupiedByHelper.FindCell(ownOccupants, actor);
        GridCell destination = intent.Cell;
        Character other = OccupiedByHelper.Get(ownOccupants, destination.Row, destination.Column);
        ownOccupants[destination.Row, destination.Column] = actor;
        ownOccupants[origin.Row, origin.Column] = other;

        return true;
    }

    static Occupancy Occupancy(Character actor) => BattleSession.Occupants(actor.Side());
}
