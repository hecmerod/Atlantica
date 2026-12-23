using System;
using UnityEngine;

[Serializable]
public class CharacterPrefab {
    [SerializeField]
    CharacterSO character;

    [SerializeField]
    CharacterController prefab;

    public CharacterSO Character => character;
    public CharacterController Prefab => prefab;
}
