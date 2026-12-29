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

    public override bool CanExecute(Intent intent) => intent?.Target != null;

    public override bool Execute(Intent intent) {
        if (!CanExecute(intent)) return false;

        ApplyHit(intent.Target, Damage);
        return true;
    }

    protected Character ApplyHit(Character intended, int damage, List<Character> alreadyDamaged = null) {
        if (intended == null) {
            return null;
        }

        Occupancy occupancy = BattleSession.Occupants(intended.Side());
        Character hit = GuardHelper.Intercept(intended, occupancy);
        if (hit == null) {
            return null;
        }

        if (alreadyDamaged != null && alreadyDamaged.Contains(hit)) {
            return hit;
        }

        hit.ReceiveDamage(damage);
        return hit;
    }

    protected Character ApplyAffliction(Character intended, Affliction affliction) {
        if (intended == null) {
            return null;
        }

        Character hit = GuardHelper.Intercept(intended, BattleSession.Occupants(intended.Side()));
        if (hit == null) {
            return null;
        }

        hit.ApplyAffliction(affliction);
        return hit;
    }

    protected Character[,] TargetOccupants(Character actor) =>
        BattleSession.Occupants(actor.Side().Opposite()).Living;
}
