using System;
using UnityEngine;

[Serializable]
public class BatallionMemberSO {
    [SerializeField]
    CharacterSO character;

    [SerializeField]
    int row;

    [SerializeField]
    int column;

    public CharacterSO Character => character;
    public int Row => row;
    public int Column => column;

    public void Assign(CharacterSO character) {
        this.character = character;
    }
}
