using UnityEngine;

public class PreBattleController : MonoBehaviour {
    [SerializeField]
    FightController fight;

    void Awake() {
        if (fight == null) {
            fight = GetComponent<FightController>();
        }
    }

    public void Enter() {
        FightController.SetPhase(BattlePhase.PreBattle);
        fight.StartBattle();
    }
}