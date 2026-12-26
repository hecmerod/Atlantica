using System.Collections.Generic;

public class TelegraphedAttackIntent : Intent {
    readonly GridCell cell;
    readonly Character target;
    public TelegraphedAttackIntent(Character actor, Action action, Character target) : base(actor, action) {
        this.target = target;
    }

    public override Character Target {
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

    public override GridCell Cell => target == null
        ? cell
        : target.IsAlive
            ? OccupiedByHelper.FindCell(BattleSession.Occupants(target is Enemy), target)
            : null;

    public override List<Character> Affected {
        get {
            Attack attack = Action as Attack;

            Character[,] occupants = BattleSession.Occupants(TargetsEnemyGrid);
            if (!AttackResolver.IsLegalTargetCell(attack.Mode, Cell, occupants))
                return new List<Character>();


            Character main = Target;
            if (main == null) return new List<Character>();

            List<Character> affected = new() { main };
            foreach ((Character character, int _) in AttackResolver.CollateralHits(
                attack.Range, Cell, occupants))
                affected.Add(character);
            return affected;
        }
    }
}
