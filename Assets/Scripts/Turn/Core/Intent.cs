using System.Collections.Generic;

public abstract class Intent {
    protected Intent(Character actor, Action action) {
        Actor = actor;
        Action = action;
    }

    public Character Actor { get; }
    public virtual Action Action { get; }
    public abstract Character Target { get; }
    public bool IsEnemy => Actor is Enemy;
    public bool IsPending => Action == null && !IsEnemy;
    public bool TargetsEnemyGrid => Action != null && Action.TargetsEnemyGrid(Actor);
    public abstract GridCell Cell { get; }
    public abstract List<Character> Affected { get; }
}
