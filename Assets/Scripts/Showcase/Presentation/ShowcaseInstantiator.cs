using System.Collections.Generic;
using UnityEngine;

public class ShowcaseInstantiator : MonoBehaviour {
    [SerializeField]
    GridCellController gridCellPrefab;

    [SerializeField]
    List<CharacterPrefab> characterPrefabs;

    [SerializeField]
    AfflictionController characterShared;

    Grid allyGrid;
    Grid enemyGrid;

    void Awake() {
        allyGrid = new Grid(3, 3);
        enemyGrid = new Grid(3, 3);
    }

    void OnEnable() {
        AllyBatallionSelection.Changed += OnAllyChanged;
        EnemyBatallionSelection.Changed += OnEnemyChanged;
        if (AllyBatallionSelection.Current != null) {
            OnAllyChanged(AllyBatallionSelection.Current);
        }

        if (EnemyBatallionSelection.Current != null) {
            OnEnemyChanged(EnemyBatallionSelection.Current);
        }
    }

    void OnDisable() {
        AllyBatallionSelection.Changed -= OnAllyChanged;
        EnemyBatallionSelection.Changed -= OnEnemyChanged;
    }

    void OnAllyChanged(BatallionSO batallion) {
        DestroyNamed("Allies");
        DestroyNamed("AlliesGrid");
        if (batallion == null) {
            return;
        }

        InstantiateGrid.Instantiate(gridCellPrefab, allyGrid, "AlliesGrid", BattleSide.Ally);
        InstantiateBatallion.Instantiate(characterPrefabs, allyGrid, batallion, "Allies", BattleSide.Ally, characterShared);
    }

    void OnEnemyChanged(BatallionSO batallion) {
        DestroyNamed("Enemies");
        DestroyNamed("EnemiesGrid");
        if (batallion == null) {
            return;
        }

        InstantiateGrid.Instantiate(gridCellPrefab, enemyGrid, "EnemiesGrid", BattleSide.Enemy);
        InstantiateBatallion.Instantiate(characterPrefabs, enemyGrid, batallion, "Enemies", BattleSide.Enemy, characterShared);
    }

    static void DestroyNamed(string objectName) {
        GameObject existing = GameObject.Find(objectName);
        if (existing == null) {
            return;
        }

        existing.name = objectName + "Destroyed";
        Object.Destroy(existing);
    }
}
