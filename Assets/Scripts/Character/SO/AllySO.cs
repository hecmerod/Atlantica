using UnityEngine;

[CreateAssetMenu(fileName = "Ally", menuName = "Atlantica/Ally")]
public class AllySO : CharacterSO {
    [SerializeField]
    int level = 1;

    [SerializeField]
    int experience;

    public int Level => level;
    public int Experience => experience;
}
