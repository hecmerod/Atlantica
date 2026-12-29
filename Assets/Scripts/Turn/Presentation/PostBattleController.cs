using UnityEngine;

public class PostBattleController : MonoBehaviour {
    [SerializeField]
    FightController fight;

    void Awake() {
        if (fight == null) {
            fight = GetComponent<FightController>();
        }
    }

    public void Enter() {
        FightController.SetPhase(BattlePhase.PostBattle);
        PreBattleController.TickRoster(BattleSession.Allies?.Characters, AfflictionTick.PostBattle);
        PreBattleController.TickRoster(BattleSession.Enemies?.Characters, AfflictionTick.PostBattle);
        BattleSession.RegisterDeathsFromOccupancy();
        if (
            BattleSession.Allies != null
            && BattleSession.Enemies != null
            && BattleSession.Allies.HasLiving
            && BattleSession.Enemies.HasLiving
        ) {
            FightController.SetPhase(BattlePhase.Review);
            FightController.NotifyChanged();
            fight.Refresh();
            return;
        }

        fight.Refresh();
    }
}