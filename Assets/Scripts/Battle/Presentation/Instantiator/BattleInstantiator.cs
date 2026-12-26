using System.Collections.Generic;
using UnityEngine;

public class BattleInstantiator : MonoBehaviour {
    [SerializeField]
    GridCellController gridCellPrefab;

    [SerializeField]
    List<CharacterPrefab> characterPrefabs;

    void Awake() {
        if (GetComponent<IntentPreviewArrowController>() == null) {
            gameObject.AddComponent<IntentPreviewArrowController>();
        }
    }

    void Start() {
        Grid allyGrid = BattleSession.AllyGrid;
        Grid enemyGrid = BattleSession.EnemyGrid;

        InstantiateGrid.Instantiate(gridCellPrefab, allyGrid, "AlliesGrid", BattleSide.Ally);
        InstantiateGrid.Instantiate(gridCellPrefab, enemyGrid, "EnemiesGrid", BattleSide.Enemy);
        InstantiateBatallion.Instantiate(characterPrefabs, allyGrid, "Allies", BattleSide.Ally);
        InstantiateBatallion.Instantiate(characterPrefabs, enemyGrid, "Enemies", BattleSide.Enemy);
        BattleStart.Raise();
    }
}
