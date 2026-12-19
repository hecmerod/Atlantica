using System.Collections.Generic;

public static class IntentTargetHelper
{
    public static bool Targets(
        Intent intent,
        Character actor,
        Character[,] allyOccupants,
        Character[,] enemyOccupants)
    {
        if (intent == null || actor == null || intent.Actor == null || !actor.IsAlive || intent.Actor == actor)
        {
            return false;
        }

        if (intent.Action == IntentAction.Attack)
        {
            if (intent.Target == actor)
            {
                return true;
            }

            if (intent.Destination == null)
            {
                return false;
            }

            Character[,] opposing = intent.IsEnemy ? allyOccupants : enemyOccupants;
            return OccupiedByHelper.Get(opposing, intent.Destination.Row, intent.Destination.Column) == actor;
        }

        if (intent.Action == IntentAction.Move)
        {
            if (intent.Destination == null)
            {
                return false;
            }

            Character[,] own = intent.IsEnemy ? enemyOccupants : allyOccupants;
            return OccupiedByHelper.Get(own, intent.Destination.Row, intent.Destination.Column) == actor;
        }

        return false;
    }

    public static bool IsBlocked(
        Intent candidate,
        IReadOnlyList<Intent> executing,
        Character[,] allyOccupants,
        Character[,] enemyOccupants)
    {
        if (candidate == null || candidate.Actor == null || executing == null)
        {
            return false;
        }

        foreach (Intent executingIntent in executing)
        {
            if (Targets(executingIntent, candidate.Actor, allyOccupants, enemyOccupants))
            {
                return true;
            }
        }

        return false;
    }
}
