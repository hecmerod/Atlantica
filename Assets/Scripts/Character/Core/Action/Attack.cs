using System;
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

    public override bool Execute(
        Character actor,
        GridCell destination,
        Character[,] ownOccupants,
        Character[,] opposingOccupants
    ) {
        if (actor == null || !actor.IsAlive || destination == null || opposingOccupants == null) {
            return false;
        }

        Character target = OccupiedByHelper.Get(
            opposingOccupants,
            destination.Row,
            destination.Column
        );
        if (target == null || !target.IsAlive) {
            return false;
        }

        Execute(target, opposingOccupants);
        return true;
    }

    public abstract void Execute(Character target, Character[,] occupants);
}
