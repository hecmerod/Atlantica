using System.Collections.Generic;

public static class FindPrefab {
    public static CharacterController Find(
        Character character,
        List<CharacterPrefab> characterPrefabs
    ) {
        if (character == null || characterPrefabs == null) {
            return null;
        }

        foreach (CharacterPrefab entry in characterPrefabs) {
            if (entry?.Character != null && entry.Character.Id == character.Id) {
                return entry.Prefab;
            }
        }

        return null;
    }
}
