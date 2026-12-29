using System.Collections.Generic;

public class SummonIntent : Intent {
    readonly GridCell cell;

    public SummonIntent(Character actor, Action action, GridCell cell) : base(actor, action) {
        this.cell = cell;
    }

    public override Character Target {
        get {
            if (Cell == null) {
                return null;
            }

            return OccupiedByHelper.Get(
                BattleSession.Occupants(Actor.Side()).Living,
                Cell.Row,
                Cell.Column
            );
        }
    }

    public override GridCell Cell => cell;

    public override List<Character> Affected =>
        Target == null ? new List<Character>() : new List<Character> { Target };

    public override BattleSide TargetGrid => Actor.Side();
}
