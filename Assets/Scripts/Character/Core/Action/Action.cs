using System;

[Serializable]
public abstract class Action {
    public abstract bool Execute(
        Character actor,
        GridCell destination,
        Character[,] ownOccupants,
        Character[,] opposingOccupants
    );
}
