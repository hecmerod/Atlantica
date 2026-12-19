using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class BattleSession
{
    public static Batallion Allies { get; private set; }
    public static Batallion Enemies { get; private set; }

    public static Grid AllyGrid { get; private set; }
    public static Grid EnemyGrid { get; private set; }

    public static Character[,] AllyOccupants { get; set; }
    public static Character[,] EnemyOccupants { get; set; }

    public static void Set(BatallionSO allies, BatallionSO enemies, int enemyGridRows = 3, int enemyGridColumns = 3)
    {
        AllyGrid = new Grid(3, 3);
        EnemyGrid = new Grid(enemyGridRows, enemyGridColumns);

        Allies = allies.ToBatallion();
        Enemies = enemies.ToBatallion();

        AllyOccupants = new Character[AllyGrid.rows, AllyGrid.columns];
        EnemyOccupants = new Character[EnemyGrid.rows, EnemyGrid.columns];

        FillOccupiedBy(allies, false);
        FillOccupiedBy(enemies, true);
    }

    public static Character[,] Occupants(bool isEnemy)
        => isEnemy ? EnemyOccupants : AllyOccupants;

    static void FillOccupiedBy(BatallionSO batallion, bool isEnemy)
    {
        Batallion runtime = isEnemy ? Enemies : Allies;
        Character[,] occupants = Occupants(isEnemy);

        int count = batallion.Members.Count;

        for (int i = 0; i < count; i++)
        {
            BatallionMemberSO member = batallion.Members[i];
            Character character = runtime.Characters[i];

            occupants[member.Row, member.Column] = character;
        }
    }
}
