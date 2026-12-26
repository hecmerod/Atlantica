using System.Collections.Generic;
using System.Linq;

public static class Brain {
    public static List<Intent> Decide() {
        List<Intent> intents = new List<Intent>();
        foreach (Character enemy in BattleSession.Enemies.Characters) {
            if (enemy == null || !enemy.IsAlive) continue;

            intents.Add(DecideEnemy(enemy));
        }

        return intents;
    }

    static Intent DecideEnemy(Character enemy) {
        if (enemy.Actions != null) {
            foreach (Attack attack in enemy.Actions.OfType<Attack>()) {
                GridCell cell = attack.LegalCells(enemy).FirstOrDefault();
                if (cell != null) return attack.Plan(enemy, cell);
            }
        }

        return new IdleIntent(enemy);
    }
}
