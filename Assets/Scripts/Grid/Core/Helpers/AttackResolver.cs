using System.Collections.Generic;

public static class AttackResolver {
    public static List<GridCell> CellsToAttack(Attack attack, Character[,] characters) {
        switch (attack.Mode) {
            case AttackMode.Ranged:
                return CellsToRangedAttack(attack, characters);
            case AttackMode.Melee:
                return CellsToMeleeAttack(attack, characters);
            default:
                return new List<GridCell>();
        }
    }

    public static List<CollateralTarget> CollateralDamage(
        Attack attack,
        Character target,
        Character[,] characters
    ) {
        switch (attack != null ? attack.Range : AttackRange.Single) {
            case AttackRange.Vertical2:
                return CollateralDamage(target, characters, 1);
            case AttackRange.Vertical3:
                return CollateralDamage(target, characters, 2);
            default:
                return CollateralDamage(target, characters, 0);
        }
    }

    public static List<CollateralTarget> CollateralDamage(
        Character target,
        Character[,] characters,
        int maxDistance
    ) {
        List<CollateralTarget> collateral = new List<CollateralTarget>();
        if (target == null || !target.IsAlive || maxDistance <= 0 || characters == null) {
            return collateral;
        }

        GridCell origin = OccupiedByHelper.FindCell(characters, target);
        if (origin == null) {
            return collateral;
        }

        int lastRow = origin.Row + maxDistance + 1;
        if (lastRow > characters.GetLength(0)) {
            lastRow = characters.GetLength(0);
        }

        for (int row = origin.Row + 1; row < lastRow; row++) {
            Character occupant = characters[row, origin.Column];
            if (occupant != null && occupant.IsAlive) {
                collateral.Add(new CollateralTarget(occupant, row - origin.Row));
            }
        }

        return collateral;
    }

    static List<GridCell> CellsToRangedAttack(Attack attack, Character[,] characters) {
        List<GridCell> cells = new List<GridCell>();

        for (int row = 0; row < characters.GetLength(0); row++) {
            for (int column = 0; column < characters.GetLength(1); column++) {
                Character occupant = characters[row, column];

                if (occupant == null || !occupant.IsAlive)
                    continue;

                cells.Add(new GridCell(row, column));
            }
        }

        return cells;
    }

    static List<GridCell> CellsToMeleeAttack(Attack attack, Character[,] characters) {
        List<GridCell> cells = new List<GridCell>();

        for (int row = 0; row < characters.GetLength(0); row++) {
            for (int column = 0; column < characters.GetLength(1); column++) {
                Character occupant = characters[row, column];

                if (occupant == null || !occupant.IsAlive)
                    continue;
                if (HasCharacterInFront(characters, row, column))
                    continue;

                cells.Add(new GridCell(row, column));
            }
        }

        return cells;
    }

    static bool HasCharacterInFront(Character[,] characters, int row, int column) {
        for (int frontRow = 0; frontRow < row; frontRow++) {
            Character occupant = characters[frontRow, column];
            if (occupant != null && occupant.IsAlive)
                return true;
        }

        return false;
    }
}
