using System.Collections.Generic;
using UnityEngine;

public static class Brain {
    public static List<Intent> Decide() {
        List<Intent> intents = new List<Intent>();
        foreach (Character enemy in BattleSession.Enemies.Characters) {
            if (enemy == null) continue;

            intents.Add(DecideEnemy(enemy));
        }

        return intents;
    }

    static Intent DecideEnemy(Character enemy) {
        if (enemy.Actions != null) {
            foreach (Action action in enemy.Actions) {
                if (action is not Attack attack) {
                    continue;
                }

                List<GridCell> cells = attack.LegalCells(enemy);
                if (cells == null || cells.Count == 0) {
                    continue;
                }

                GridCell cell = cells[Random.Range(0, cells.Count)];
                return attack.Plan(enemy, cell);
            }
        }

        return new IdleIntent(enemy);
    }
}
