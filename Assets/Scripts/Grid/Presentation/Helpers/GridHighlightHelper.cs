using System.Collections.Generic;
using UnityEngine;

public static class GridHighlightHelper {
    public static readonly Color HoverColor = Color.white;
    public static readonly Color AttackColor = Color.red;
    public static readonly Color TelegraphedColor = new(0.60f, 0.25f, 0.85f, 1f);
    public static readonly Color ColumnColor = new(0.72f, 0.28f, 0.28f, 0.7f);
    public static readonly Color CollateralColor = new(1f, 0.50f, 0.12f, 1f);
    public static readonly Color ActorColor = Color.yellow;
    public static readonly Color ActorPreviewColor = new(1f, 0.94f, 0.62f, 0.32f);
    public static readonly Color SelectionColor = new(0.18f, 0.42f, 0.72f, 1f);
    public static readonly Color MoveColor = new Color(0.30f, 0.50f, 0.30f, 1f);

    public static bool TryGetColor(
        GridCell cell,
        BattleSide side,
        Occupancy occupancy,
        Intent preview,
        GridCell hoveredCell,
        BattleSide hoveredSide,
        bool hovered,
        bool selected,
        bool targetable,
        bool hoveredTargetable,
        Character actionActor,
        Action action,
        out Color color
    ) {
        color = default;
        if (cell == null) {
            return false;
        }

        Intent columnHover = ColumnHoverPlan(
            cell,
            actionActor,
            action,
            hoveredCell,
            hoveredTargetable
        );

        if (IsGuardBehindCell(cell, side, preview)) {
            color = MoveColor;
            return true;
        }

        if (IsActorPreviewCell(preview, cell, side, occupancy)) {
            color = ActorPreviewColor;
            return true;
        }

        if (hovered && targetable) {
            color = ActorColor;
            return true;
        }

        if (
            IsColumnFrontCell(cell, side, occupancy, preview)
            || IsColumnFrontCell(cell, side, occupancy, columnHover)
        ) {
            color = AttackColor;
            return true;
        }

        if (
            IsColumnStripeCell(cell, side, occupancy, preview)
            || IsColumnStripeCell(cell, side, occupancy, columnHover)
        ) {
            color = ColumnColor;
            return true;
        }

        if (
            IsAffectedCell(cell, side, occupancy, preview, preview?.Cell)
            || IsHoverAffectedCell(
                cell,
                side,
                occupancy,
                hoveredCell,
                hoveredSide,
                hoveredTargetable,
                actionActor,
                action
            )
        ) {
            color = CollateralColor;
            return true;
        }

        if (IsTargetCell(cell, side, occupancy, preview) || targetable) {
            color = TargetColor(targetable, action, preview);
            return true;
        }

        if (selected) {
            color = SelectionColor;
            return true;
        }

        if (hovered) {
            color = HoverColor;
            return true;
        }

        return false;
    }

    public static bool TryGetThreatColor(
        Character ally,
        IReadOnlyList<Intent> intents,
        out Color color
    ) {
        color = default;
        if (ally == null || !ally.IsAlive || intents == null) {
            return false;
        }

        bool purple = false;
        bool red = false;
        bool orange = false;
        for (int i = 0; i < intents.Count; i++) {
            Intent intent = intents[i];
            if (intent == null || intent.Actor == ally || intent.Action is not Attack) {
                continue;
            }

            if (intent is TelegraphedAttackIntent tele
                && (ally == tele.Target || ally == tele.Tracked)) {
                purple = true;
            }

            Character main = ThreatMainHit(intent);
            if (ally == main) {
                red = true;
            } else if (intent.Affected != null && intent.Affected.Contains(ally)) {
                orange = true;
            }
        }

        if (purple) {
            color = TelegraphedColor;
            return true;
        }

        if (red) {
            color = AttackColor;
            return true;
        }

        if (orange) {
            color = CollateralColor;
            return true;
        }

        return false;
    }

    static Character ThreatMainHit(Intent intent) {
        if (intent is ColumnAttackIntent) {
            if (intent.Affected != null && intent.Affected.Count > 0) {
                return intent.Affected[0];
            }

            return null;
        }

        return intent.Target;
    }

    public static bool IsActorPreviewCell(
        Intent intent,
        GridCell cell,
        BattleSide side,
        Occupancy occupancy
    ) {
        if (intent == null || intent.Actor == null || cell == null) {
            return false;
        }

        if (intent.Side != side) {
            return false;
        }

        if (occupancy == null) {
            return false;
        }

        GridCell actorCell = occupancy.FindCell(intent.Actor, livingOnly: false);
        return actorCell != null && actorCell.Equals(cell);
    }

    static bool IsGuardBehindCell(GridCell cell, BattleSide side, Intent intent) {
        if (intent is not GuardIntent || cell == null || intent.Cell == null) {
            return false;
        }

        if (intent.Side != side || cell.Column != intent.Cell.Column) {
            return false;
        }

        return cell.Row > intent.Cell.Row;
    }

    static bool IsTargetCell(GridCell cell, BattleSide side, Occupancy occupancy, Intent intent) {
        if (intent is ColumnAttackIntent) {
            return IsColumnFrontCell(cell, side, occupancy, intent);
        }

        return intent != null
            && intent.Action != null
            && cell != null
            && intent.Cell != null
            && intent.TargetGrid == side
            && intent.Cell.Equals(cell);
    }

    static Intent ColumnHoverPlan(
        GridCell cell,
        Character actionActor,
        Action action,
        GridCell hoveredCell,
        bool hoveredTargetable
    ) {
        if (cell == null || action is not ColumnAttack) {
            return null;
        }

        if (hoveredCell == null || !hoveredTargetable) {
            return null;
        }

        Intent hover = action.Plan(actionActor, hoveredCell);
        return hover is ColumnAttackIntent ? hover : null;
    }

    static bool IsColumnStripeCell(
        GridCell cell,
        BattleSide side,
        Occupancy occupancy,
        Intent intent
    ) {
        return intent is ColumnAttackIntent
            && intent.Cell != null
            && cell != null
            && intent.TargetGrid == side
            && cell.Column == intent.Cell.Column
            && !IsColumnFrontCell(cell, side, occupancy, intent);
    }

    static bool IsColumnFrontCell(
        GridCell cell,
        BattleSide side,
        Occupancy occupancy,
        Intent intent
    ) {
        if (intent is not ColumnAttackIntent || cell == null || intent.TargetGrid != side) {
            return false;
        }

        if (intent.Affected.Count == 0 || occupancy == null) {
            return false;
        }

        GridCell frontCell = occupancy.FindCell(intent.Affected[0], livingOnly: true);
        return frontCell != null && frontCell.Equals(cell);
    }

    static bool IsHoverAffectedCell(
        GridCell cell,
        BattleSide side,
        Occupancy occupancy,
        GridCell hoveredCell,
        BattleSide hoveredSide,
        bool hoveredTargetable,
        Character actionActor,
        Action action
    ) {
        if (cell == null || action == null) {
            return false;
        }

        if (hoveredCell == null || !hoveredTargetable) {
            return false;
        }

        Intent hover = action.Plan(actionActor, hoveredCell, hoveredSide);
        return IsAffectedCell(cell, side, occupancy, hover, hoveredCell);
    }

    static bool IsAffectedCell(
        GridCell cell,
        BattleSide side,
        Occupancy occupancy,
        Intent intent,
        GridCell mainCell
    ) {
        if (intent?.Action == null || cell == null || intent.TargetGrid != side) {
            return false;
        }

        if (occupancy?.Living == null) {
            return false;
        }

        Character occupant = OccupiedByHelper.Get(occupancy.Living, cell.Row, cell.Column);
        if (occupant == null) {
            return false;
        }

        if (mainCell != null && mainCell.Equals(cell)) {
            return false;
        }

        return intent.Affected.Contains(occupant);
    }

    static Color TargetColor(bool targetable, Action action, Intent preview) {
        Action kind = targetable && action != null ? action : preview?.Action;
        if (kind is TelegraphedAttack) {
            return TelegraphedColor;
        }

        return kind is Attack ? AttackColor : MoveColor;
    }
}
