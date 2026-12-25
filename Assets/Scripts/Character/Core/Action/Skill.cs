using System;

[Serializable]
public abstract class Skill : Action {
    public override bool Execute(
        Character actor,
        GridCell destination,
        Character[,] ownOccupants,
        Character[,] opposingOccupants
    ) => false;
}
