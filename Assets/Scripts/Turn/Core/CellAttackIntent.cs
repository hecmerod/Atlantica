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

            Character main = OccupiedByHelper.Get(
                BattleSession.Occupants(TargetsEnemyGrid),
                Cell.Row,
                Cell.Column
            );
            return main != null && main.IsAlive ? main : null;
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
            List<Character> affected = new List<Character> { main };
            foreach ((Character character, int _) in AttackResolver.CollateralHits(
                attack.Range, Cell, BattleSession.Occupants(TargetsEnemyGrid)))
                affected.Add(character);
            return affected;
        }
    }
}
