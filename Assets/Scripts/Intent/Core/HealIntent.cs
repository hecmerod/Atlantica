using System.Collections.Generic;

public class HealIntent : Intent {
    readonly Character target;

    public HealIntent(Character actor, Action action, Character target) : base(actor, action) {
        this.target = target;
    }

    public override Character Target => target != null && target.IsAlive ? target : null;

    public override GridCell Cell => Target == null
        ? null
        : OccupiedByHelper.FindCell(BattleSession.Occupants(target.Side()).All, target);

    public override List<Character> Affected =>
        Target == null ? new List<Character>() : new List<Character> { Target };

    public override BattleSide TargetGrid =>
        target != null ? target.Side() : base.TargetGrid;
}
