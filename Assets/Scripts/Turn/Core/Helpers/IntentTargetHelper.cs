using System.Collections.Generic;
using System.Linq;

public static class IntentTargetHelper {
    public static bool Targets(
        Intent intent,
        Character actor,
        Character[,] allyOccupants,
        Character[,] enemyOccupants
    ) {
        if (
            intent == null
            || actor == null
            || intent.Actor == null
            || !actor.IsAlive
            || intent.Actor == actor
        ) {
            return false;
        }

        if (intent.Action == IntentAction.Attack) {
            if (intent.Target == actor)
                return true;
            if (intent.Destination == null)
                return false;

            Character[,] opposing = intent.IsEnemy ? allyOccupants : enemyOccupants;
            return OccupiedByHelper.Get(opposing, intent.Destination.Row, intent.Destination.Column)
                == actor;
        }

        if (intent.Action == IntentAction.Move) {
            if (intent.Destination == null)
                return false;

            Character[,] own = intent.IsEnemy ? enemyOccupants : allyOccupants;
            return OccupiedByHelper.Get(own, intent.Destination.Row, intent.Destination.Column)
                == actor;
        }

        return false;
    }

    public static bool IsBlocked(
        Intent candidate,
        IReadOnlyList<Intent> executing,
        Character[,] allyOccupants,
        Character[,] enemyOccupants
    ) =>
        executing.Any(executingIntent =>
            Targets(executingIntent, candidate.Actor, allyOccupants, enemyOccupants)
        );
}
