using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Summon : Action {
    [SerializeField]
    SummonMonster monster;

    [SerializeField]
    int turns = 2;

    public SummonMonster Monster => monster;
    public int Turns => turns;

    protected override string DefaultNameKey => "Summon";

    public override List<GridCell> LegalCells(Character actor) {
        Occupancy occupancy = actor == null ? null : BattleSession.Occupants(actor.Side());
        return GridHelper.NotOccupiedCells(occupancy?.All);
    }

    public override Intent Plan(Character actor, GridCell cell) =>
        new SummonIntent(actor, this, cell);

    public override bool CanExecute(Intent intent) {
        if (intent?.Actor == null || intent.Cell == null || !intent.Actor.IsAlive) {
            return false;
        }

        Occupancy occupancy = BattleSession.Occupants(intent.Actor.Side());
        if (occupancy == null || !LegalCells(intent.Actor).Contains(intent.Cell)) {
            return false;
        }

        return SummonMonsterHelper.Character(monster) != null;
    }

    public override bool Execute(Intent intent) {
        if (!CanExecute(intent)) {
            return false;
        }

        Character summoned = CharacterFactory.CreateSummoned(SummonMonsterHelper.Character(monster));
        BattleSession.Batallion(intent.Actor.Side()).Characters.Add(summoned);
        BattleSession.Occupants(intent.Actor.Side()).Place(
            intent.Cell.Row,
            intent.Cell.Column,
            summoned
        );
        summoned.ApplyAffliction(new Doom { Turns = turns, SkipNextTick = true });
        return true;
    }
}
