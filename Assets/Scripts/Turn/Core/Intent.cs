public class Intent {
    public IntentAction Action { get; }
    public Character Actor { get; }
    public Character Target { get; }
    public GridCell Destination { get; }
    public int Order { get; }
    public bool IsEnemy { get; }

    public Intent(
        Character actor,
        IntentAction action,
        bool isEnemy,
        int order,
        Character target = null,
        GridCell destination = null
    ) {
        Actor = actor;
        IsEnemy = isEnemy;
        Order = order;
        Action = action;
        Target = target;
        Destination = destination;
    }
}
