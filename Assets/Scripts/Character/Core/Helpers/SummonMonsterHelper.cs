using UnityEngine;

public static class SummonMonsterHelper {
    public static string Id(SummonMonster monster) => monster switch {
        SummonMonster.SkeletonSoldier => "skeleton_soldier",
        SummonMonster.SkeletonSoldierBow => "skeleton_soldier_bow",
        SummonMonster.SkeletonSoldierSpear => "skeleton_soldier_spear",
        SummonMonster.SkeletonSoldierScythe => "skeleton_soldier_scythe",
        _ => "",
    };

    public static CharacterSO Character(SummonMonster monster) {
        string id = Id(monster);
        if (id == "") {
            return null;
        }

        CharacterSO[] loaded = Resources.FindObjectsOfTypeAll<CharacterSO>();
        for (int i = 0; i < loaded.Length; i++) {
            CharacterSO so = loaded[i];
            if (so != null && so.Id == id) {
                return so;
            }
        }

        return null;
    }
}
