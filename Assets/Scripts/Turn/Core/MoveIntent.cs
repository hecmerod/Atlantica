using System.Collections.Generic;

public class MoveIntent : Intent {
    readonly GridCell cell;

    public MoveIntent(Character actor, Action action, GridCell cell) : base(actor, action) {
        this.cell = cell;
    }

    public override Character Target {
        get {
            if (Cell == null) {
                return null;
            }

            Character main = OccupiedByHelper.Get(
                BattleSession.Occupants(TargetsEnemyGrid),
                Cell.Row,
                Cell.Column
            );
            return main != null && main.IsAlive ? main : null;
        }
    }

    public override GridCell Cell => cell;

    public override List<Character> Affected {
        get {
            List<Character> affected = new List<Character>();
            if (Cell == null) {
                return affected;
            }

            Character occupant = OccupiedByHelper.Get(
                BattleSession.Occupants(Actor is Enemy),
                Cell.Row,
                Cell.Column
            );
            if (occupant != null && occupant.IsAlive) {
                affected.Add(occupant);
            }

            return affected;
        }
    }
}
