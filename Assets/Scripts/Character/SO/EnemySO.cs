using UnityEngine;

[CreateAssetMenu(fileName = "Enemy", menuName = "Atlantica/Enemy")]
public class EnemySO : CharacterSO {
    [SerializeField]
    int experienceDropped;

    public int ExperienceDropped => experienceDropped;
}
