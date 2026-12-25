using System.Collections.Generic;
using UnityEngine;

public abstract class CharacterSO : ScriptableObject {
    [SerializeField]
    string id;

    [SerializeField]
    int life;

    [SerializeField]
    int speed;

    [SerializeReference]
    List<Action> actions = new();

    public string Id => id;
    public int Life {
        get => life;
        set => life = value;
    }
    public int Speed => speed;
    public IReadOnlyList<Action> Actions => actions;
    public bool IsAlive => life > 0;
}
