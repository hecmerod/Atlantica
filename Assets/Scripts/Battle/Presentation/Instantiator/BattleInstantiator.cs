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

        InstantiateGrid.Instantiate(gridCellPrefab, allyGrid, "AlliesGrid", false);
        InstantiateGrid.Instantiate(gridCellPrefab, enemyGrid, "EnemiesGrid", true);
        InstantiateBatallion.Instantiate(characterPrefabs, allyGrid, "Allies", false);
        InstantiateBatallion.Instantiate(characterPrefabs, enemyGrid, "Enemies", true);
        BattleStart.Raise();
    }
}
