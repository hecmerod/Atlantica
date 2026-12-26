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
            if (Cell == null) {
                return new List<Character>();
            }

            Character front = AttackResolver.FirstLivingInColumn(
                BattleSession.Occupants(TargetsEnemyGrid),
                Cell.Column
            );
            if (front == null) {
                return new List<Character>();
            }

            return new List<Character> { front };
        }
    }
}
