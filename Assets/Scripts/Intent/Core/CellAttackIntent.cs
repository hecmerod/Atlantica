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

            Occupancy occupancy = BattleSession.Occupants(TargetGrid);
            Character intended = OccupiedByHelper.Get(occupancy.Living, Cell.Row, Cell.Column);
            if (intended != null) {
                return GuardHelper.Intercept(intended, occupancy);
            }

            return GuardHelper.Intercept(Cell, occupancy);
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
            Occupancy occupancy = BattleSession.Occupants(TargetGrid);
            Character[,] living = occupancy.Living;
            List<Character> affected = new List<Character> { main };
            foreach ((Character character, int _) in AttackResolver.CollateralHits(
                attack.Range, Cell, living))
            {
                Character hit = GuardHelper.Intercept(character, occupancy);
                if (hit == null || affected.Contains(hit)) {
                    continue;
                }

                affected.Add(hit);
            }

            return affected;
        }
    }
}
