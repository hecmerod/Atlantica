using System.Collections.Generic;

public class IdleIntent : Intent {
    public IdleIntent(Character actor) : base(actor, null) {
    }

    public override Character Target => null;

    public override GridCell Cell => null;

    public override List<Character> Affected => new List<Character>();
}
