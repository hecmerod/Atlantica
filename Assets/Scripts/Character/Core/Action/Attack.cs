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

    public abstract void Execute(Character target, Character[,] occupants);
}
