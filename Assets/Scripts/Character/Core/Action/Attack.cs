using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public abstract class Attack : Action {
    [SerializeField]
    AttackMode mode;

    [SerializeField]
    int damage;

    public AttackMode Mode => mode;
    public int Damage => damage;
    public abstract AttackRange Range { get; }

    protected override string DefaultNameKey => "Attack";

    public override List<GridCell> LegalCells(Character actor) =>
        AttackResolver.CellsToAttack(this, TargetOccupants(actor));

    public override List<Character> Affected(Intent intent) {
        Character main = intent.Target;

        if (main == null) return new List<Character>();

        List<Character> affected = new List<Character> { main };
        foreach ((Character character, int _) in AttackResolver.CollateralHits(
            Range, intent.Cell, TargetOccupants(intent.Actor)))
            affected.Add(character);
        return affected;
    }

    public override bool Execute(Intent intent) {
        Character main = intent.Target;

        if (main == null) return false;

        main.ReceiveDamage(Damage);

        return true;
    }

    protected Character[,] TargetOccupants(Character actor) =>
        BattleSession.Occupants(actor is not Enemy);
}
