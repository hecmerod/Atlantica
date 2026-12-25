public abstract class Character {
    public string Id { get; set; }
    public Life Life { get; set; }
    public int Speed { get; set; }
    public Attack Attack { get; set; }
    public Move Move { get; set; }
    public Skill Skill { get; set; }
    public bool IsAlive => Life.IsAlive;

    public void ReceiveDamage(int damage) => Life.Current -= damage;
}
