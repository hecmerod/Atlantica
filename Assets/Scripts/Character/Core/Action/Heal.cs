using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Heal : Action {
    [SerializeField]
    int amount;

    public int Amount => amount;

    protected override string DefaultNameKey => "Heal";

    public override List<GridCell> LegalCells(Character actor) {
        List<GridCell> cells = new List<GridCell>();
        AddLiving(cells, BattleSession.AllyOccupants);
        AddLiving(cells, BattleSession.EnemyOccupants);
        return cells;
    }

    public override Intent Plan(Character actor, GridCell cell) =>
        Plan(actor, cell, actor.Side());

    public override Intent Plan(Character actor, GridCell cell, BattleSide side) {
        Occupancy occupancy = BattleSession.Occupants(side);
        Character target = cell == null || occupancy == null
            ? null
            : OccupiedByHelper.Get(occupancy.Living, cell.Row, cell.Column);
        return new HealIntent(actor, this, target);
    }

    public override bool CanExecute(Intent intent) => intent?.Target != null;

    public override bool Execute(Intent intent) {
        if (!CanExecute(intent)) {
            return false;
        }

        intent.Target.ReceiveHeal(Amount);
        return true;
    }

    static void AddLiving(List<GridCell> cells, Occupancy occupancy) {
        if (occupancy == null) {
            return;
        }

        Character[,] living = occupancy.Living;
        for (int row = 0; row < living.GetLength(0); row++) {
            for (int column = 0; column < living.GetLength(1); column++) {
                if (living[row, column] != null) {
                    cells.Add(new GridCell(row, column));
                }
            }
        }
    }
}
