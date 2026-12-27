using System.Collections.Generic;

public abstract class Intent {
    protected Intent(Character actor, Action action) {
        Actor = actor;
        Action = action;
    }

    public Character Actor { get; }
    public virtual Action Action { get; }
    public abstract Character Target { get; }
    public BattleSide Side => Actor.Side();
    public bool IsPending => Action == null && Side == BattleSide.Ally;
    public bool TargetsEnemyGrid => Action != null && Action.TargetsEnemyGrid(Actor);
    public virtual BattleSide TargetGrid =>
        TargetsEnemyGrid ? BattleSide.Enemy : BattleSide.Ally;
    public abstract GridCell Cell { get; }
    public abstract List<Character> Affected { get; }
}
