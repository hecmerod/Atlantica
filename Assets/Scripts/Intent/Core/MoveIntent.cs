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

            return OccupiedByHelper.Get(
                BattleSession.Occupants(TargetGrid).Living,
                Cell.Row,
                Cell.Column
            );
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
                BattleSession.Occupants(Side).All,
                Cell.Row,
                Cell.Column
            );
            if (occupant != null) {
                affected.Add(occupant);
            }

            return affected;
        }
    }
}
