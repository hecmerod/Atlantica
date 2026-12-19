using System.Collections.Generic;
using UnityEngine;

public static class InstantiateBatallion
{
    public static void Instantiate(List<CharacterPrefab> characterPrefabs, Grid grid, string rootName, bool isEnemy)
    {
        Character[,] occupants = isEnemy ? BattleSession.EnemyOccupants : BattleSession.AllyOccupants;
        if (grid == null || occupants == null)
        {
            return;
        }

        Transform root = new GameObject(rootName).transform;
        for (int row = 0; row < occupants.GetLength(0); row++)
        {
            for (int column = 0; column < occupants.GetLength(1); column++)
            {
                Character character = occupants[row, column];
                if (character == null)
                {
                    continue;
                }

                CharacterController prefab = FindPrefab.Find(character, characterPrefabs);
                if (prefab == null)
                {
                    Debug.LogError($"No prefab assigned for {character.Id}.");
                    continue;
                }

                Vector3 position = GridHelper.GetCellPosition(grid, row, column, isEnemy);
                position.y += 0.04f;
                Quaternion rotation = Quaternion.Euler(0f, isEnemy ? 180f : 0f, 0f);
                CharacterController instance = Object.Instantiate(prefab, position, rotation, root);
                instance.Setup(character, row, column, isEnemy);
                instance.name = $"{character.Id}_{row}_{column}";
            }
        }
    }
}
