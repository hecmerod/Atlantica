using System.Collections.Generic;

public class GuardIntent : Intent {
    public bool Executed { get; set; }

    public GuardIntent(Character actor, Action action) : base(actor, action) {
    }

    public override Character Target => Actor != null && Actor.IsAlive ? Actor : null;

    public override GridCell Cell => Target == null
        ? null
        : OccupiedByHelper.FindCell(BattleSession.Occupants(Actor.Side()).All, Actor);

    public override List<Character> Affected =>
        Target == null ? new List<Character>() : new List<Character> { Target };

    public override BattleSide TargetGrid =>
        Actor != null ? Actor.Side() : base.TargetGrid;
}
