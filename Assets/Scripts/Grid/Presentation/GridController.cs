using System.Collections.Generic;
using UnityEngine;

public class GridCellController : MonoBehaviour
{
    static readonly Color HoverColor = Color.white;
    static readonly Color AttackColor = Color.red;
    static readonly Color ActorColor = Color.yellow;
    static readonly Color SelectionColor = new Color(0.18f, 0.42f, 0.72f, 0.95f);
    static readonly Color MoveColor = new Color(0.22f, 0.62f, 0.32f, 0.95f);

    [SerializeField] GameObject border;

    LineRenderer line;
    bool hovered;
    bool selected;
    bool attackable;
    bool movable;
    bool previewActor;
    bool previewTarget;

    public GridCell Cell { get; private set; }
    public bool IsEnemy { get; private set; }

    void Awake()
    {
        if (border != null)
        {
            line = border.GetComponent<LineRenderer>();
        }
    }

    void OnEnable()
    {
        CellHover.Changed += OnCellHoverChanged;
        CellSelection.Changed += OnCellSelectionChanged;
        AttackTargets.Changed += OnAttackTargetsChanged;
        MoveTargets.Changed += OnMoveTargetsChanged;
        IntentPreview.Changed += OnIntentPreviewChanged;
    }

    void OnDisable()
    {
        CellHover.Changed -= OnCellHoverChanged;
        CellSelection.Changed -= OnCellSelectionChanged;
        AttackTargets.Changed -= OnAttackTargetsChanged;
        MoveTargets.Changed -= OnMoveTargetsChanged;
        IntentPreview.Changed -= OnIntentPreviewChanged;
    }

    public void Setup(GridCell cell, bool isEnemy)
    {
        Cell = cell;
        IsEnemy = isEnemy;
        hovered = false;
        selected = false;
        attackable = false;
        movable = false;
        previewActor = false;
        previewTarget = false;
        name = $"{(isEnemy ? "Enemy" : "Ally")}Cell_{cell.Row}_{cell.Column}";
        RefreshBorder();
    }

    void OnCellHoverChanged(GridCellController cell)
    {
        hovered = cell == this;
        RefreshBorder();
    }

    void OnCellSelectionChanged(GridCellController cell)
    {
        selected = cell == this;
        RefreshBorder();
    }

    void OnAttackTargetsChanged(IReadOnlyList<GridCell> cells)
    {
        attackable = CanBeAttacked(cells);
        RefreshBorder();
    }

    void OnMoveTargetsChanged(IReadOnlyList<GridCell> cells)
    {
        movable = CanBeMoved(cells);
        RefreshBorder();
    }

    void OnIntentPreviewChanged(Intent intent)
    {
        previewActor = IsActorCell(intent);
        previewTarget = IsTargetCell(intent);
        RefreshBorder();
    }

    bool IsActorCell(Intent intent)
    {
        GridCell actorCell = intent == null ? null : OccupiedByHelper.FindCell(BattleSession.Occupants(intent.IsEnemy), intent.Actor);
        return intent != null
            && Cell != null
            && intent.IsEnemy == IsEnemy
            && actorCell != null
            && actorCell.Row == Cell.Row
            && actorCell.Column == Cell.Column;
    }

    bool IsTargetCell(Intent intent)
    {
        if (intent != null && intent.Action == IntentAction.Move)
        {
            return Cell != null
                && intent.Destination != null
                && intent.IsEnemy == IsEnemy
                && intent.Destination.Row == Cell.Row
                && intent.Destination.Column == Cell.Column;
        }

        GridCell targetCell = intent?.Target == null
            ? null
            : OccupiedByHelper.FindCell(BattleSession.Occupants(!intent.IsEnemy), intent.Target);
        return intent != null
            && Cell != null
            && intent.Target != null
            && intent.IsEnemy != IsEnemy
            && targetCell != null
            && targetCell.Row == Cell.Row
            && targetCell.Column == Cell.Column;
    }

    bool CanBeAttacked(IReadOnlyList<GridCell> cells)
    {
        if (!IsEnemy || Cell == null || cells == null)
        {
            return false;
        }

        foreach (GridCell cell in cells)
        {
            if (cell.Row == Cell.Row && cell.Column == Cell.Column)
            {
                return true;
            }
        }

        return false;
    }

    bool CanBeMoved(IReadOnlyList<GridCell> cells)
    {
        if (IsEnemy || Cell == null || cells == null)
        {
            return false;
        }

        foreach (GridCell cell in cells)
        {
            if (cell.Row == Cell.Row && cell.Column == Cell.Column)
            {
                return true;
            }
        }

        return false;
    }

    void RefreshBorder()
    {
        if (previewActor)
        {
            SetBorderColor(ActorColor);
            SetBorderVisible(true);
            return;
        }

        if (previewTarget || attackable)
        {
            SetBorderColor(AttackColor);
            SetBorderVisible(true);
            return;
        }

        if (movable)
        {
            SetBorderColor(MoveColor);
            SetBorderVisible(true);
            return;
        }

        if (selected)
        {
            SetBorderColor(SelectionColor);
            SetBorderVisible(true);
            return;
        }

        SetBorderColor(HoverColor);
        SetBorderVisible(hovered);
    }

    void SetBorderVisible(bool visible)
    {
        if (border != null)
        {
            border.SetActive(visible);
        }
    }

    void SetBorderColor(Color color)
    {
        if (line == null)
        {
            return;
        }

        line.startColor = color;
        line.endColor = color;
    }
}
