using System;
using UnityEngine;

[Serializable]
public class Attack : Action {
    [SerializeField]
    AttackMode mode;

    [SerializeField]
    AttackRange range;

    [SerializeField]
    int damage;

    public AttackMode Mode => mode;
    public AttackRange Range => range;
    public int Damage => damage;

    public virtual void Execute(Character target) => target.ReceiveDamage(this);
}
