public abstract class Affliction {
    public int Turns { get; set; }

    public bool SkipNextTick { get; set; }

    public abstract AfflictionTick TicksOn { get; }

    public abstract void Tick(Character character);
}
