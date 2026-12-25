using System.Collections.Generic;

public class Intent {
    readonly GridCell cell;
    readonly Character target;

    public Intent(Character actor, Action action = null, GridCell cell = null) {
        Actor = actor;
        Action = action;
        this.cell = cell;
    }

    public Intent(Character actor, Action action, Character target) {
        Actor = actor;
        Action = action;
        this.target = target;
    }

    public Character Actor { get; }
    public Action Action { get; }
    public Character Target {
        get {
            if (target != null) {
                return target.IsAlive ? target : null;
            }

            if (cell == null || Action == null) {
                return null;
            }

            Character main = OccupiedByHelper.Get(
                BattleSession.Occupants(TargetsEnemyGrid),
                cell.Row,
                cell.Column
            );
            return main != null && main.IsAlive ? main : null;
        }
    }
    public bool IsEnemy => Actor is Enemy;
    public bool IsPending => Action == null && !IsEnemy;
    public bool TargetsEnemyGrid => Action != null && Action.TargetsEnemyGrid(Actor);
    public GridCell Cell => target == null
        ? cell
        : target.IsAlive
            ? OccupiedByHelper.FindCell(BattleSession.Occupants(target is Enemy), target)
            : null;
    public List<Character> Affected => Action?.Affected(this) ?? new List<Character>();
}
