using System.Collections.Generic;
using UnityEngine;

public static class InstantiateBatallion {
    public static void Instantiate(
        List<CharacterPrefab> characterPrefabs,
        Grid grid,
        string rootName,
        bool isEnemy
    ) {
        Character[,] occupants = isEnemy
            ? BattleSession.EnemyOccupants
            : BattleSession.AllyOccupants;
        if (grid == null || occupants == null) {
            return;
        }

        Spawn(characterPrefabs, grid, occupants, rootName, isEnemy);
    }

    public static void Instantiate(
        List<CharacterPrefab> characterPrefabs,
        Grid grid,
        BatallionSO batallion,
        string rootName,
        bool isEnemy
    ) {
        if (batallion == null || grid == null) {
            return;
        }

        Character[,] occupants = new Character[grid.rows, grid.columns];
        IReadOnlyList<BatallionMemberSO> members = batallion.Members;
        if (members != null) {
            for (int i = 0; i < members.Count; i++) {
                BatallionMemberSO member = members[i];
                occupants[member.Row, member.Column] = CharacterFactory.Create(member.Character);
            }
        }

        Spawn(characterPrefabs, grid, occupants, rootName, isEnemy);
    }

    static void Spawn(
        List<CharacterPrefab> characterPrefabs,
        Grid grid,
        Character[,] occupants,
        string rootName,
        bool isEnemy
    ) {
        Transform root = new GameObject(rootName).transform;
        for (int row = 0; row < occupants.GetLength(0); row++) {
            for (int column = 0; column < occupants.GetLength(1); column++) {
                Character character = occupants[row, column];
                if (character == null) {
                    continue;
                }

                CharacterController prefab = FindPrefab.Find(character, characterPrefabs);
                if (prefab == null) {
                    Debug.LogError($"No prefab assigned for {character.Id}.");
                    continue;
                }

                Vector3 position = GridHelper.GetStandPosition(grid, row, column, isEnemy);
                Quaternion rotation = Quaternion.Euler(0f, isEnemy ? 180f : 0f, 0f);
                CharacterController instance = Object.Instantiate(prefab, position, rotation, root);
                instance.Setup(character, row, column, isEnemy);
                instance.name = $"{character.Id}_{row}_{column}";
            }
        }
    }
}
