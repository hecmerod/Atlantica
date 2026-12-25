public class Intent {
    public IntentAction IntentAction { get; }
    public Action Action { get; }
    public Character Actor { get; }
    public GridCell Destination { get; }
    public int Order { get; }
    public bool IsEnemy { get; }

    public Intent(
        Character actor,
        IntentAction intentAction,
        bool isEnemy,
        int order,
        Action action = null,
        GridCell destination = null
    ) {
        Actor = actor;
        IsEnemy = isEnemy;
        Order = order;
        IntentAction = intentAction;
        Action = action;
        Destination = destination;
    }
}
