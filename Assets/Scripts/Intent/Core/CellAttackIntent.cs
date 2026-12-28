using System.Collections.Generic;

public class CellAttackIntent : Intent {
    readonly GridCell cell;

    public CellAttackIntent(Character actor, Action action, GridCell cell) : base(actor, action) {
        this.cell = cell;
    }

    public override Character Target {
        get {
            if (Cell == null) {
                return null;
            }

            Character[,] living = BattleSession.Occupants(TargetGrid).Living;
            Character intended = OccupiedByHelper.Get(living, Cell.Row, Cell.Column);
            return GuardHelper.Redirect(intended, living, BattleSession.Intents);
        }
    }

    public override GridCell Cell => cell;

    public override List<Character> Affected {
        get {
            Character main = Target;
            if (main == null) {
                return new List<Character>();
            }

            Attack attack = (Attack)Action;
            Character[,] living = BattleSession.Occupants(TargetGrid).Living;
            List<Character> affected = new List<Character> { main };
            foreach ((Character character, int _) in AttackResolver.CollateralHits(
                attack.Range, Cell, living))
            {
                Character hit = GuardHelper.Redirect(character, living, BattleSession.Intents);
                if (hit == null || affected.Contains(hit)) {
                    continue;
                }

                affected.Add(hit);
            }

            return affected;
        }
    }
}
