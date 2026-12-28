using System;
using System.Collections.Generic;

[Serializable]
public class Move : Action {
    protected override string DefaultNameKey => "Move";

    public override List<GridCell> LegalCells(Character actor) =>
        MoveResolver.CellsToMove(actor, Occupancy(actor));

    public override Intent Plan(Character actor, GridCell cell) => new MoveIntent(actor, this, cell);

    public override bool CanExecute(Intent intent) {
        if (intent?.Actor == null || intent.Cell == null || !intent.Actor.IsAlive) {
            return false;
        }

        Character actor = intent.Actor;
        Occupancy occupancy = Occupancy(actor);
        if (occupancy == null || !LegalCells(actor).Contains(intent.Cell)) {
            return false;
        }

        GridCell origin = occupancy.FindCell(actor, livingOnly: false);
        return origin != null;
    }

    public override bool Execute(Intent intent) {
        if (!CanExecute(intent)) {
            return false;
        }

        Character actor = intent.Actor;
        Occupancy occupancy = Occupancy(actor);
        GridCell origin = occupancy.FindCell(actor, livingOnly: false);
        GridCell destination = intent.Cell;
        Character other = OccupiedByHelper.Get(occupancy.All, destination.Row, destination.Column);
        occupancy.Place(destination.Row, destination.Column, actor);
        occupancy.Place(origin.Row, origin.Column, other);

        return true;
    }

    static Occupancy Occupancy(Character actor) => BattleSession.Occupants(actor.Side());
}
