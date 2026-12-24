using System.Collections.Generic;
using UnityEngine;

public class GridCellController : MonoBehaviour {
    static readonly Color HoverColor = Color.white;
    static readonly Color AttackColor = Color.red;
    static readonly Color ActorColor = Color.yellow;
    static readonly Color SelectionColor = new(0.18f, 0.42f, 0.72f, 0.95f);
    static readonly Color MoveColor = new Color(0.61f, 0.80f, 0.61f, 1f);

    [SerializeField]
    GameObject border;

    LineRenderer line;
    bool hovered = false;
    bool selected = false;
    bool attackable = false;
    bool movable = false;
    bool previewActor = false;
    bool previewTarget = false;

    public GridCell Cell { get; private set; }
    public bool IsEnemy { get; private set; }

    void Awake() {
        if (border != null) {
            line = border.GetComponent<LineRenderer>();
        }
    }

    void OnEnable() {
        CellHover.Changed += OnCellHoverChanged;
        CellSelection.Changed += OnCellSelectionChanged;
        AttackTargets.Changed += OnAttackTargetsChanged;
        MoveTargets.Changed += OnMoveTargetsChanged;
        IntentPreview.Changed += OnIntentPreviewChanged;
    }

    void OnDisable() {
        CellHover.Changed -= OnCellHoverChanged;
        CellSelection.Changed -= OnCellSelectionChanged;
        AttackTargets.Changed -= OnAttackTargetsChanged;
        MoveTargets.Changed -= OnMoveTargetsChanged;
        IntentPreview.Changed -= OnIntentPreviewChanged;
    }

    public void Setup(GridCell cell, bool isEnemy) {
        Cell = cell;
        IsEnemy = isEnemy;
        name = $"{(isEnemy ? "Enemy" : "Ally")}Cell_{cell.Row}_{cell.Column}";
        RefreshBorder();
    }

    void OnCellHoverChanged(GridCellController cell) {
        hovered = cell == this;
        RefreshBorder();
    }

    void OnCellSelectionChanged(GridCellController cell) {
        selected = cell == this;
        RefreshBorder();
    }

    void OnAttackTargetsChanged(IReadOnlyList<GridCell> cells) {
        attackable = IsEnemy && GridHelper.ContainsCell(cells, Cell);
        RefreshBorder();
    }

    void OnMoveTargetsChanged(IReadOnlyList<GridCell> cells) {
        movable = !IsEnemy && GridHelper.ContainsCell(cells, Cell);
        RefreshBorder();
    }

    void OnIntentPreviewChanged(Intent intent) {
        previewActor = IsActorCell(intent);
        previewTarget = IsTargetCell(intent);
        RefreshBorder();
    }

    bool IsActorCell(Intent intent) {
        GridCell actorCell =
            intent == null
                ? null
                : OccupiedByHelper.FindCell(BattleSession.Occupants(intent.IsEnemy), intent.Actor);
        return intent != null
            && Cell != null
            && intent.IsEnemy == IsEnemy
            && actorCell != null
            && actorCell.Row == Cell.Row
            && actorCell.Column == Cell.Column;
    }

    bool IsTargetCell(Intent intent) {
        if (intent != null && intent.Action == IntentAction.Move) {
            return Cell != null
                && intent.Destination != null
                && intent.IsEnemy == IsEnemy
                && intent.Destination.Row == Cell.Row
                && intent.Destination.Column == Cell.Column;
        }

        return intent != null
            && Cell != null
            && intent.Action == IntentAction.Attack
            && intent.Destination != null
            && intent.IsEnemy != IsEnemy
            && intent.Destination.Row == Cell.Row
            && intent.Destination.Column == Cell.Column;
    }

    void RefreshBorder() {
        if (previewActor) {
            SetBorderColor(ActorColor);
            SetBorderVisible(true);
            return;
        }

        if (hovered && (attackable || movable)) {
            SetBorderColor(ActorColor);
            SetBorderVisible(true);
            return;
        }

        if (previewTarget || attackable) {
            SetBorderColor(AttackColor);
            SetBorderVisible(true);
            return;
        }

        if (movable) {
            SetBorderColor(MoveColor);
            SetBorderVisible(true);
            return;
        }

        if (selected) {
            SetBorderColor(SelectionColor);
            SetBorderVisible(true);
            return;
        }

        SetBorderColor(HoverColor);
        SetBorderVisible(hovered);
    }

    void SetBorderVisible(bool visible) {
        if (border != null) {
            border.SetActive(visible);
        }
    }

    void SetBorderColor(Color color) {
        if (line == null) {
            return;
        }

        line.startColor = color;
        line.endColor = color;
    }
}
