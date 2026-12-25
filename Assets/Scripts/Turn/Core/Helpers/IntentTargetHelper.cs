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
            Character[,] opposing = intent.IsEnemy ? allyOccupants : enemyOccupants;
            Character target = intent.Target;
            if (target == null && intent.Destination != null && opposing != null) {
                target = OccupiedByHelper.Get(
                    opposing,
                    intent.Destination.Row,
                    intent.Destination.Column
                );
            }

            if (target == null) {
                return false;
            }

            if (intent.Actor.Attack == null) {
                return target == actor;
            }

            if (target == actor) {
                return true;
            }

            return AttackResolver
                .CollateralDamage(intent.Actor.Attack, target, opposing)
                .Any(collateral => collateral.Character == actor);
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
