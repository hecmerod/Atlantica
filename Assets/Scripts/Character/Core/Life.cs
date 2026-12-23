public class Life {
    public int Current { get; set; }
    public int MaxValue { get; set; }
    public bool IsAlive => Current > 0;
}
