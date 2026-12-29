using System.Collections.Generic;
using UnityEngine;

public class BattleInstantiator : MonoBehaviour {
    [SerializeField]
    GridCellController gridCellPrefab;

    [SerializeField]
    List<CharacterPrefab> characterPrefabs;

    [SerializeField]
    AfflictionController characterShared;

    public List<CharacterPrefab> CharacterPrefabs => characterPrefabs;
    public AfflictionController CharacterShared => characterShared;

    void Start() {
        Grid allyGrid = BattleSession.AllyGrid;
        Grid enemyGrid = BattleSession.EnemyGrid;

        InstantiateGrid.Instantiate(gridCellPrefab, allyGrid, "AlliesGrid", BattleSide.Ally);
        InstantiateGrid.Instantiate(gridCellPrefab, enemyGrid, "EnemiesGrid", BattleSide.Enemy);
        InstantiateBatallion.Instantiate(characterPrefabs, allyGrid, "Allies", BattleSide.Ally, characterShared);
        InstantiateBatallion.Instantiate(characterPrefabs, enemyGrid, "Enemies", BattleSide.Enemy, characterShared);
        BattleStart.Raise();
    }
}
