using System.Collections.Generic;

public class TelegraphedAttackIntent : Intent {
    readonly GridCell cell;
    readonly Character target;
    public TelegraphedAttackIntent(Character actor, Action action, Character target) : base(actor, action) {
        this.target = target;
    }

    public override Character Target {
        get {
            Character intended;
            if (target != null) {
                intended = target.IsAlive ? target : null;
            } else if (cell == null || Action == null) {
                intended = null;
            } else {
                intended = OccupiedByHelper.Get(
                    BattleSession.Occupants(TargetGrid).Living,
                    cell.Row,
                    cell.Column
                );
            }

            if (intended == null) {
                return null;
            }

            Character[,] living = BattleSession.Occupants(intended.Side()).Living;
            return GuardHelper.Redirect(intended, living, BattleSession.Intents);
        }
    }

    public override GridCell Cell => target == null
        ? cell
        : target.IsAlive
            ? OccupiedByHelper.FindCell(BattleSession.Occupants(target.Side()).All, target)
            : null;

    public override List<Character> Affected {
        get {
            Attack attack = Action as Attack;

            Character[,] occupants = BattleSession.Occupants(TargetGrid).Living;
            if (!AttackResolver.IsLegalTargetCell(attack.Mode, Cell, occupants))
                return new List<Character>();


            Character main = Target;
            if (main == null) return new List<Character>();

            List<Character> affected = new() { main };
            foreach ((Character character, int _) in AttackResolver.CollateralHits(
                attack.Range, Cell, occupants))
            {
                Character hit = GuardHelper.Redirect(character, occupants, BattleSession.Intents);
                if (hit == null || affected.Contains(hit)) {
                    continue;
                }

                affected.Add(hit);
            }

            return affected;
        }
    }
}
