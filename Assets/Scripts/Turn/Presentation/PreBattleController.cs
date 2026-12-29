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
        TickRoster(BattleSession.Allies?.Characters, AfflictionTick.PreBattle);
        TickRoster(BattleSession.Enemies?.Characters, AfflictionTick.PreBattle);
        BattleSession.RegisterDeathsFromOccupancy();
        fight.StartBattle();
    }

    public static void TickRoster(List<Character> characters, AfflictionTick when) {
        if (characters == null) {
            return;
        }

        for (int i = 0; i < characters.Count; i++) {
            characters[i]?.TickAfflictions(when);
        }
    }
}
