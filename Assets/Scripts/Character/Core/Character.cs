using System.Collections.Generic;

public abstract class Character {
    public string Id { get; set; }
    public Life Life { get; set; }
    public int Speed { get; set; }
    public IReadOnlyList<Action> Actions { get; set; }
    public bool IsAlive => Life.IsAlive;

    public void ReceiveDamage(int damage) => Life.Current -= damage;
}
