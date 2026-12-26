public enum BattleSide {
    Ally,
    Enemy,
}

public static class BattleSideExtensions {
    public static BattleSide Opposite(this BattleSide side) =>
        side == BattleSide.Enemy ? BattleSide.Ally : BattleSide.Enemy;

    public static BattleSide Side(this Character character) =>
        character is Enemy ? BattleSide.Enemy : BattleSide.Ally;
}