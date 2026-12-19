public class Intent
{
    public IntentAction Action { get; }
    public Character Actor { get; }
    public Character Target { get; }
    public int Order { get; }
    public bool IsEnemy { get; }

    public Intent(
        Character actor,
        IntentAction action,
        bool isEnemy,
        int order,
        Character target = null)
    {
        Actor = actor;
        IsEnemy = isEnemy;
        Order = order;
        Action = action;
        Target = target;
    }
}
