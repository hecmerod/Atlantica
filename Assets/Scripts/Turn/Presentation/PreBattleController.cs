using System.Collections.Generic;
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
        TickRoster(BattleSession.Allies?.Characters);
        TickRoster(BattleSession.Enemies?.Characters);
        BattleSession.RegisterDeathsFromOccupancy();
        fight.StartBattle();
    }

    static void TickRoster(List<Character> characters) {
        if (characters == null) {
            return;
        }

        for (int i = 0; i < characters.Count; i++) {
            characters[i]?.TickAfflictions();
        }
    }
}
