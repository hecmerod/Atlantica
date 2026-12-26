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
        AttackResolver.CellsToAttack(Mode, TargetOccupants(actor));

    public override Intent Plan(Character actor, GridCell cell) => new CellAttackIntent(actor, this, cell);

    public override bool Execute(Intent intent) {
        Character main = intent.Target;

        if (main == null) return false;

        main.ReceiveDamage(Damage);

        return true;
    }

    protected Character[,] TargetOccupants(Character actor) =>
        BattleSession.Occupants(actor.Side().Opposite()).Living;
}
