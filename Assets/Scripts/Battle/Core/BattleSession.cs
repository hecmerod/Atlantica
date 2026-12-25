using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class BattleSession {
    static readonly List<Intent> intents = new List<Intent>();

    public static Batallion Allies { get; private set; }
    public static Batallion Enemies { get; private set; }

    public static Grid AllyGrid { get; private set; }
    public static Grid EnemyGrid { get; private set; }

    public static Character[,] AllyOccupants { get; set; }
    public static Character[,] EnemyOccupants { get; set; }

    public static IReadOnlyList<Intent> Intents => intents;

    public static void Set(
        BatallionSO allies,
        BatallionSO enemies,
        int enemyGridRows = 3,
        int enemyGridColumns = 3
    ) {
        AllyGrid = new Grid(3, 3);
        EnemyGrid = new Grid(enemyGridRows, enemyGridColumns);

        Allies = allies.ToBatallion();
        Enemies = enemies.ToBatallion();

        AllyOccupants = new Character[AllyGrid.rows, AllyGrid.columns];
        EnemyOccupants = new Character[EnemyGrid.rows, EnemyGrid.columns];

        FillOccupiedBy(allies, false);
        FillOccupiedBy(enemies, true);
        ClearIntents();
    }

    public static void ClearIntents() {
        intents.Clear();
    }

    public static void SetIntents(IEnumerable<Intent> next) {
        intents.Clear();
        if (next == null) {
            return;
        }

        intents.AddRange(
            next.Where(intent => intent != null)
                .OrderByDescending(intent => intent.Actor.Speed)
                .ThenBy(intent => intent.IsEnemy)
        );
    }

    public static bool ReplaceIntent(Intent intent) {
        if (intent?.Actor == null) {
            return false;
        }

        for (int i = 0; i < intents.Count; i++) {
            if (intents[i].Actor != intent.Actor) {
                continue;
            }

            intents[i] = intent;
            return true;
        }

        return false;
    }

    public static Character[,] Occupants(bool isEnemy) => isEnemy ? EnemyOccupants : AllyOccupants;

    static void FillOccupiedBy(BatallionSO batallion, bool isEnemy) {
        Batallion runtime = isEnemy ? Enemies : Allies;
        Character[,] occupants = Occupants(isEnemy);

        int count = batallion.Members.Count;

        for (int i = 0; i < count; i++) {
            BatallionMemberSO member = batallion.Members[i];
            Character character = runtime.Characters[i];

            occupants[member.Row, member.Column] = character;
        }
    }
}
