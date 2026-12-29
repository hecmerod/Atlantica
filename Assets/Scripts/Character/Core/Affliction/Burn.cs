public class Burn : Affliction {
    public int Value { get; set; }

    public override AfflictionTick TicksOn => AfflictionTick.PreBattle;

    public override void Tick(Character character) {
        if (character.IsAlive) {
            character.ReceiveDamage(Value);
        }

        Turns--;
    }
}
