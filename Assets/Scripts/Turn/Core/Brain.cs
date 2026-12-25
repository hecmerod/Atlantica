using System.Collections.Generic;
using System.Linq;

public static class Brain {
    public static List<Intent> Decide(int startOrder) {
        List<Intent> intents = new List<Intent>();
        int order = startOrder;
        foreach (Character enemy in BattleSession.Enemies.Characters) {
            if (enemy == null || !enemy.IsAlive) continue;

            intents.Add(DecideEnemy(enemy, order));
            order++;
        }

        return intents;
    }

    static Intent DecideEnemy(Character enemy, int order) {
        if (enemy.Attack == null) {
            return new Intent(enemy, IntentAction.Wait, true, order);
        }

        List<GridCell> targets = AttackResolver.CellsToAttack(
            enemy.Attack,
            BattleSession.AllyOccupants
        );
        if (targets == null || targets.Count == 0) {
            return new Intent(enemy, IntentAction.Wait, true, order);
        }

        GridCell targetCell = targets.First();
        Character target = OccupiedByHelper.Get(
            BattleSession.AllyOccupants,
            targetCell.Row,
            targetCell.Column
        );
        if (target == null || !target.IsAlive) {
            return new Intent(enemy, IntentAction.Wait, true, order);
        }

        return new Intent(enemy, IntentAction.Attack, true, order, enemy.Attack, targetCell);
    }
}
