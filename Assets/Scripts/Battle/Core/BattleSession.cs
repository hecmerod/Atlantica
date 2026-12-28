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

    public static Occupancy AllyOccupants { get; set; }
    public static Occupancy EnemyOccupants { get; set; }

    public static IReadOnlyList<Intent> Intents => intents;

    public static BattlePhase Phase { get; private set; }

    public static void SetPhase(BattlePhase phase) {
        Phase = phase;
    }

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

        AllyOccupants = new Occupancy(AllyGrid.rows, AllyGrid.columns);
        EnemyOccupants = new Occupancy(EnemyGrid.rows, EnemyGrid.columns);

        FillOccupiedBy(allies, BattleSide.Ally);
        FillOccupiedBy(enemies, BattleSide.Enemy);
        ClearIntents();
        Phase = BattlePhase.Planification;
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
                .ThenBy(intent => intent.Side)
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

    public static Grid Grid(BattleSide side) =>
        side == BattleSide.Enemy ? EnemyGrid : AllyGrid;

    public static Batallion Batallion(BattleSide side) =>
        side == BattleSide.Enemy ? Enemies : Allies;

    public static Occupancy Occupants(BattleSide side) =>
        side == BattleSide.Enemy ? EnemyOccupants : AllyOccupants;

    public static void RegisterDeath(Character character, BattleSide side) {
        if (character == null || character.IsAlive) {
            return;
        }

        Batallion battalion = Batallion(side);
        if (battalion == null) {
            return;
        }

        bool newlyDead = !battalion.Dead.Contains(character);
        battalion.RegisterDeath(character);

        if (!newlyDead || side != BattleSide.Enemy) {
            return;
        }

        Enemy enemy = character as Enemy;
        if (enemy == null || enemy.ExperienceDropped <= 0) {
            return;
        }

        List<Character> allies = Allies?.Characters;
        if (allies == null) {
            return;
        }

        int amount = enemy.ExperienceDropped;
        for (int i = 0; i < allies.Count; i++) {
            Ally ally = allies[i] as Ally;
            if (ally == null) {
                continue;
            }
            ally.GainExperience(amount);
        }
    }

    public static void RegisterDeathsFromOccupancy() {
        RegisterDeathsFromOccupancy(BattleSide.Ally);
        RegisterDeathsFromOccupancy(BattleSide.Enemy);
    }

    public static void RegisterDeathsFromOccupancy(BattleSide side) {
        Grid grid = Grid(side);
        Occupancy occupancy = Occupants(side);
        if (grid == null || occupancy == null) {
            return;
        }

        Character[,] all = occupancy.All;
        for (int row = 0; row < grid.rows; row++) {
            for (int column = 0; column < grid.columns; column++) {
                Character character = OccupiedByHelper.Get(all, row, column);
                if (character != null && !character.IsAlive) {
                    RegisterDeath(character, side);
                }
            }
        }
    }

    static void FillOccupiedBy(BatallionSO batallion, BattleSide side) {
        Batallion runtime = Batallion(side);
        Character[,] occupants = Occupants(side).All;

        int count = batallion.Members.Count;

        for (int i = 0; i < count; i++) {
            BatallionMemberSO member = batallion.Members[i];
            Character character = runtime.Characters[i];

            occupants[member.Row, member.Column] = character;
        }
    }
}