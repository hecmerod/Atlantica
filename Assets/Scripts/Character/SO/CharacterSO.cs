using UnityEngine;

public abstract class CharacterSO : ScriptableObject {
    [SerializeField]
    string id;

    [SerializeField]
    int life;

    [SerializeField]
    int speed;

    [SerializeReference]
    Attack attack;

    [SerializeReference]
    Move move;

    [SerializeReference]
    Skill skill;

    public string Id => id;
    public int Life {
        get => life;
        set => life = value;
    }
    public int Speed => speed;
    public Attack Attack => attack;
    public Move Move => move;
    public Skill Skill => skill;
    public bool IsAlive => life > 0;
}
