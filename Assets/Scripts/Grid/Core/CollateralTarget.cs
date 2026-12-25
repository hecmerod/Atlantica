public class CollateralTarget {
    public Character Character { get; set; }
    public int Distance { get; set; }

    public CollateralTarget(Character character, int distance) {
        Character = character;
        Distance = distance;
    }
}
