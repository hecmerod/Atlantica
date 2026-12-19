using System;

[Serializable]
public class Move : Action
{
    public virtual bool Execute(Character actor, GridCell destination, Character[,] occupants)
    {
        if (actor == null || destination == null || occupants == null || !actor.IsAlive)
        {
            return false;
        }

        if (!MoveResolver.IsLegalDestination(actor, destination, occupants))
        {
            return false;
        }

        GridCell origin = OccupiedByHelper.FindCell(occupants, actor);
        if (origin == null)
        {
            return false;
        }

        Character other = OccupiedByHelper.Get(occupants, destination.Row, destination.Column);
        if (other == null || !other.IsAlive)
        {
            occupants[destination.Row, destination.Column] = actor;
            occupants[origin.Row, origin.Column] = null;
        }
        else
        {
            occupants[destination.Row, destination.Column] = actor;
            occupants[origin.Row, origin.Column] = other;
        }

        return true;
    }
}
