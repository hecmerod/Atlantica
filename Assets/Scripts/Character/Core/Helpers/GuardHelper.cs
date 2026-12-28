using System.Collections.Generic;

public static class GuardHelper {
    public static Character Redirect(Character intended, Occupancy occupancy, IReadOnlyList<Intent> intents) {
        if (intended == null) {
            return null;
        }

        if (occupancy == null) {
            return intended;
        }

        GridCell intendedCell = occupancy.FindCell(intended, livingOnly: true);
        if (intendedCell == null) {
            return intended;
        }

        Character chosen = null;
        int chosenRow = int.MinValue;
        if (intents == null) {
            return intended;
        }

        foreach (Intent intent in intents) {
            if (intent is not GuardIntent guardIntent || !guardIntent.Executed) {
                continue;
            }

            Character guardian = intent.Actor;
            if (guardian == null || !guardian.IsAlive) {
                continue;
            }

            GridCell guardianCell = occupancy.FindCell(guardian, livingOnly: true);
            if (guardianCell == null) {
                continue;
            }

            if (guardianCell.Column != intendedCell.Column || guardianCell.Row >= intendedCell.Row) {
                continue;
            }

            Character occupant = OccupiedByHelper.Get(
                occupancy.All,
                guardianCell.Row,
                guardianCell.Column
            );
            if (occupant != guardian) {
                continue;
            }

            if (chosen == null || guardianCell.Row > chosenRow) {
                chosen = guardian;
                chosenRow = guardianCell.Row;
            }
        }

        return chosen ?? intended;
    }

    public static bool IsGuarding(Character character, IReadOnlyList<Intent> intents) {
        if (character == null || !character.IsAlive || intents == null) {
            return false;
        }

        foreach (Intent intent in intents) {
            if (intent is GuardIntent guardIntent
                && guardIntent.Executed
                && guardIntent.Actor == character) {
                return true;
            }
        }

        return false;
    }
}
