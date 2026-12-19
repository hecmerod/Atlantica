using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "Batallion", menuName = "Atlantica/Batallion")]
public class BatallionSO : ScriptableObject
{
    [SerializeField] List<BatallionMemberSO> members;

    public IReadOnlyList<BatallionMemberSO> Members => members;

    public Batallion ToBatallion()
        => new Batallion(members.Select(m => CharacterFactory.Create(m.Character)).ToList());
}


[Serializable]
public class BatallionMemberSO
{
    [SerializeField] CharacterSO character;
    [SerializeField] int row;
    [SerializeField] int column;

    public CharacterSO Character => character;
    public int Row => row;
    public int Column => column;

    public void Assign(CharacterSO character)
    {
        this.character = character;
    }
}
