public class Doom : Affliction {
    public override AfflictionTick TicksOn => AfflictionTick.PostBattle;

    public override void Tick(Character character) {
        Turns--;
        if (Turns <= 0 && character.Life.Current > 0) {
            character.ReceiveDamage(character.Life.Current);
        }
    }
}
