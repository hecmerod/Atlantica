using System;
using System.Collections.Generic;

[Serializable]
public class Guard : Action {
    protected override string DefaultNameKey => "Guard";

    public override List<GridCell> LegalCells(Character actor) {
        List<GridCell> cells = new List<GridCell>();
        Occupancy occupancy = BattleSession.Occupants(actor.Side());
        if (occupancy == null) {
            return cells;
        }

        GridCell cell = OccupiedByHelper.FindCell(occupancy.Living, actor);
        if (cell != null) {
            cells.Add(cell);
        }

        return cells;
    }

    public override Intent Plan(Character actor, GridCell cell) => new GuardIntent(actor, this);

    public override bool CanExecute(Intent intent) =>
        intent?.Actor != null && intent.Actor.IsAlive;

    public override bool Execute(Intent intent) {
        if (!CanExecute(intent)) {
            return false;
        }

        if (intent is GuardIntent guardIntent) {
            guardIntent.Executed = true;
        }

        return true;
    }
}
