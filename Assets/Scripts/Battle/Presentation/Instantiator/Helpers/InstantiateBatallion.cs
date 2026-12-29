using System.Collections.Generic;
using UnityEngine;

public static class InstantiateBatallion {
    public static void Instantiate(
        List<CharacterPrefab> characterPrefabs,
        Grid grid,
        string rootName,
        BattleSide side,
        AfflictionController characterShared
    ) {
        Occupancy occupancy = BattleSession.Occupants(side);
        if (grid == null || occupancy == null) {
            return;
        }

        Spawn(characterPrefabs, grid, occupancy.All, rootName, side, characterShared);
    }

    public static void Instantiate(
        List<CharacterPrefab> characterPrefabs,
        Grid grid,
        BatallionSO batallion,
        string rootName,
        BattleSide side,
        AfflictionController characterShared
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

        Spawn(characterPrefabs, grid, occupants, rootName, side, characterShared);
    }

    static void Spawn(
        List<CharacterPrefab> characterPrefabs,
        Grid grid,
        Character[,] occupants,
        string rootName,
        BattleSide side,
        AfflictionController characterShared
    ) {
        Transform root = new GameObject(rootName).transform;
        for (int row = 0; row < occupants.GetLength(0); row++) {
            for (int column = 0; column < occupants.GetLength(1); column++) {
                SpawnOne(
                    characterPrefabs,
                    grid,
                    root,
                    occupants[row, column],
                    row,
                    column,
                    side,
                    characterShared
                );
            }
        }
    }

    public static void SpawnOne(
        List<CharacterPrefab> characterPrefabs,
        Grid grid,
        Transform root,
        Character character,
        int row,
        int column,
        BattleSide side,
        AfflictionController characterShared
    ) {
        if (character == null) {
            return;
        }

        CharacterController prefab = FindPrefab.Find(character, characterPrefabs);
        if (prefab == null) {
            Debug.LogError($"No prefab assigned for {character.Id}.");
            return;
        }

        Vector3 position = GridHelper.GetStandPosition(grid, row, column, side);
        Quaternion rotation = Quaternion.Euler(0f, side == BattleSide.Enemy ? 180f : 0f, 0f);
        CharacterController instance = Object.Instantiate(prefab, position, rotation, root);
        AttachCharacterShared(instance, characterShared);
        instance.Setup(character, row, column, side);
        instance.name = $"{character.Id}_{row}_{column}";
    }

    static void AttachCharacterShared(CharacterController instance, AfflictionController characterShared) {
        if (instance == null) {
            return;
        }

        if (instance.GetComponentInChildren<AfflictionController>() != null) {
            return;
        }

        if (characterShared == null) {
            Debug.LogError("No CharacterShared prefab assigned.");
            return;
        }

        Object.Instantiate(characterShared, instance.transform, false);
    }
}
