using System.Collections.Generic;

public class TelegraphedAttackIntent : Intent {
    readonly GridCell cell;
    readonly Character target;
    public TelegraphedAttackIntent(Character actor, Action action, Character target, GridCell cell) : base(actor, action) {
        this.target = target;
        this.cell = cell;
    }

    public Character Tracked => target;

    public override Character Target {
        get {
            Occupancy occupancy = BattleSession.Occupants(TargetGrid);
            if (target != null
                && target.IsAlive
                && occupancy != null
                && occupancy.FindCell(target, livingOnly: true) != null) {
                return GuardHelper.Intercept(target, occupancy);
            }

            return GuardHelper.Intercept(MissCell(occupancy), occupancy);
        }
    }

    public override GridCell Cell => target == null
        ? cell
        : target.IsAlive
            ? BattleSession.Occupants(target.Side()).FindCell(target, livingOnly: false)
            : null;

    public override List<Character> Affected {
        get {
            Character main = Target;
            if (main == null) {
                return new List<Character>();
            }

            Attack attack = Action as Attack;
            Occupancy occupancy = BattleSession.Occupants(TargetGrid);
            Character[,] occupants = occupancy.Living;
            if (AttackResolver.IsLegalTargetCell(attack.Mode, Cell, occupants)) {
                List<Character> affected = new() { main };
                foreach ((Character character, int _) in AttackResolver.CollateralHits(
                    attack.Range, Cell, occupants))
                {
                    Character hit = GuardHelper.Intercept(character, occupancy);
                    if (hit == null || affected.Contains(hit)) {
                        continue;
                    }

                    affected.Add(hit);
                }

                return affected;
            }

            if (main != target) {
                return new List<Character> { main };
            }

            return new List<Character>();
        }
    }

    GridCell MissCell(Occupancy occupancy) {
        if (occupancy != null && target != null) {
            GridCell found = occupancy.FindCell(target, livingOnly: false);
            if (found != null) {
                return found;
            }
        }

        return cell;
    }
}
