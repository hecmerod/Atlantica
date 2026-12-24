using System.Collections.Generic;

public static class LoadBatallions {
    public const string AlliesFolder = "Assets/Assets/Batallions/Allies";
    public const string EnemiesFolder = "Assets/Assets/Batallions/Enemies";

    public static List<BatallionSO> FromFolder(string folder) {
        List<BatallionSO> batallions = new List<BatallionSO>();
        if (string.IsNullOrEmpty(folder)) {
            return batallions;
        }

#if UNITY_EDITOR
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:BatallionSO", new[] { folder });
        for (int i = 0; i < guids.Length; i++) {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
            BatallionSO batallion = UnityEditor.AssetDatabase.LoadAssetAtPath<BatallionSO>(path);
            if (batallion != null) {
                batallions.Add(batallion);
            }
        }

        batallions.Sort(CompareName);
#endif
        return batallions;
    }

    static int CompareName(BatallionSO a, BatallionSO b) {
        string left = a != null ? a.name : "";
        string right = b != null ? b.name : "";
        return string.CompareOrdinal(left, right);
    }
}
