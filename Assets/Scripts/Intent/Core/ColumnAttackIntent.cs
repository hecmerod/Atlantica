using System.Collections.Generic;

public class ColumnAttackIntent : Intent {
    readonly GridCell cell;

    public ColumnAttackIntent(Character actor, Action action, GridCell cell) : base(actor, action) {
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
            if (Cell == null) {
                return new List<Character>();
            }

            Character front = AttackResolver.FirstLivingInColumn(
                BattleSession.Occupants(TargetGrid).Living,
                Cell.Column
            );
            if (front == null) {
                return new List<Character>();
            }

            return new List<Character> { front };
        }
    }
}
