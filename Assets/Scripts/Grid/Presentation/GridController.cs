using System.Collections.Generic;
using UnityEngine;

public class GridCellController : MonoBehaviour {
    static readonly Color HoverColor = Color.white;
    static readonly Color AttackColor = Color.red;
    static readonly Color ColumnColor = new(0.72f, 0.28f, 0.28f, 0.7f);
    static readonly Color CollateralColor = new(0.60f, 0.25f, 0.85f, 1f);
    static readonly Color ActorColor = Color.yellow;
    static readonly Color SelectionColor = new(0.18f, 0.42f, 0.72f, 1f);
    static readonly Color MoveColor = new Color(0.61f, 0.80f, 0.61f, 1f);
    static readonly Color IdleColor = new(1f, 1f, 1f, 0.5f);
    static readonly int ColorId = Shader.PropertyToID("_Color");

    const float FadeSpeed = 6f;

    [SerializeField]
    ParticleSystem aura;

    Renderer circle;
    Renderer[] auraRenderers;
    MaterialPropertyBlock properties;
    Color color;
    Color targetColor;
    bool hovered = false;
    bool selected = false;
    bool targetable = false;
    bool previewActor = false;
    bool previewTarget = false;
    bool previewCollateral = false;
    bool previewColumn = false;
    bool previewColumnFront = false;
    bool previewOpponents = false;

    public GridCell Cell { get; private set; }
    public BattleSide Side { get; private set; }

    void Awake() {
        circle = GetComponent<Renderer>();
        auraRenderers = aura.GetComponentsInChildren<Renderer>();
        properties = new MaterialPropertyBlock();
        color = IdleColor;
        targetColor = IdleColor;
        ApplyColor();
    }

    void OnEnable() {
        CellHover.Changed += OnCellHoverChanged;
        CellSelection.Changed += OnCellSelectionChanged;
        ActionTargets.Changed += OnActionTargetsChanged;
        IntentPreview.Changed += OnIntentPreviewChanged;
    }

    void OnDisable() {
        CellHover.Changed -= OnCellHoverChanged;
        CellSelection.Changed -= OnCellSelectionChanged;
        ActionTargets.Changed -= OnActionTargetsChanged;
        IntentPreview.Changed -= OnIntentPreviewChanged;
    }

    void Update() {
        if (color == targetColor) {
            return;
        }

        color = Vector4.MoveTowards(color, targetColor, FadeSpeed * Time.deltaTime);
        ApplyColor();
    }

    public void Setup(GridCell cell, BattleSide side) {
        Cell = cell;
        Side = side;
        name = $"{(side == BattleSide.Enemy ? "Enemy" : "Ally")}Cell_{cell.Row}_{cell.Column}";
        RefreshColor();
    }

    void OnCellHoverChanged(GridCellController cell) {
        hovered = cell == this;
        if (hovered) {
            aura.Play();
        } else {
            aura.Stop();
        }

        RefreshColor();
    }

    void OnCellSelectionChanged(GridCellController cell) {
        selected = cell == this;
        RefreshColor();
    }

    void OnActionTargetsChanged(IReadOnlyList<GridCell> _) {
        targetable = ActionTargets.Contains(Cell, Side);
        RefreshColor();
    }

    void OnIntentPreviewChanged(Intent intent) {
        previewActor = IsActorCell(intent);
        previewTarget = IsTargetCell(intent);
        previewColumn = IsColumnStripeCell(intent);
        previewColumnFront = IsColumnFrontCell(intent);
        previewCollateral = IsAffectedCell(intent, intent?.Cell);
        previewOpponents = intent?.Action is Attack;
        RefreshColor();
    }

    bool IsActorCell(Intent intent) {
        GridCell actorCell =
            intent == null
                ? null
                : OccupiedByHelper.FindCell(
                    BattleSession.Occupants(intent.Side).All,
                    intent.Actor
                );
        return intent != null
            && Cell != null
            && intent.Side == Side
            && actorCell != null
            && actorCell.Equals(Cell);
    }

    bool IsTargetCell(Intent intent) {
        if (intent is ColumnAttackIntent) {
            return IsColumnFrontCell(intent);
        }

        return intent != null
            && intent.Action != null
            && Cell != null
            && intent.Cell != null
            && intent.TargetGrid == Side
            && intent.Cell.Equals(Cell);
    }

    void RefreshColor() {
        Intent columnHover = ColumnHoverPlan();

        if (previewActor) {
            targetColor = ActorColor;
            return;
        }

        if (hovered && targetable) {
            targetColor = ActorColor;
            return;
        }

        if (previewColumnFront || IsColumnFrontCell(columnHover)) {
            targetColor = AttackColor;
            return;
        }

        if (previewColumn || IsColumnStripeCell(columnHover)) {
            targetColor = ColumnColor;
            return;
        }

        if (previewCollateral || IsHoverAffectedCell()) {
            targetColor = CollateralColor;
            return;
        }

        if (previewTarget || targetable) {
            targetColor = TargetColor();
            return;
        }

        if (selected) {
            targetColor = SelectionColor;
            return;
        }

        targetColor = hovered ? HoverColor : IdleColor;
    }

    Color TargetColor() {
        bool opponents = targetable && ActionTargets.Action != null
            ? ActionTargets.Action is Attack
            : previewOpponents;
        return opponents ? AttackColor : MoveColor;
    }

    Intent ColumnHoverPlan() {
        if (Cell == null || !ActionTargets.IsActive || ActionTargets.Action is not ColumnAttack) {
            return null;
        }

        GridCellController hoveredCell = CellHover.Current;
        if (
            hoveredCell == null
            || hoveredCell.Cell == null
            || !ActionTargets.Contains(hoveredCell.Cell, hoveredCell.Side)
        ) {
            return null;
        }

        Intent hover = ActionTargets.Action.Plan(ActionTargets.Actor, hoveredCell.Cell);
        return hover is ColumnAttackIntent ? hover : null;
    }

    bool IsColumnStripeCell(Intent intent) {
        return intent is ColumnAttackIntent
            && intent.Cell != null
            && Cell != null
            && intent.TargetGrid == Side
            && Cell.Column == intent.Cell.Column
            && !IsColumnFrontCell(intent);
    }

    bool IsColumnFrontCell(Intent intent) {
        if (intent is not ColumnAttackIntent || Cell == null || intent.TargetGrid != Side) {
            return false;
        }

        if (intent.Affected.Count == 0) {
            return false;
        }

        GridCell frontCell = OccupiedByHelper.FindCell(
            BattleSession.Occupants(Side).Living,
            intent.Affected[0]
        );
        return frontCell != null && frontCell.Equals(Cell);
    }

    bool IsHoverAffectedCell() {
        if (Cell == null || !ActionTargets.IsActive || ActionTargets.Action == null) {
            return false;
        }

        GridCellController hoveredCell = CellHover.Current;
        if (
            hoveredCell == null
            || hoveredCell.Cell == null
            || !ActionTargets.Contains(hoveredCell.Cell, hoveredCell.Side)
        ) {
            return false;
        }

        Intent hover = ActionTargets.Action.Plan(
            ActionTargets.Actor,
            hoveredCell.Cell,
            hoveredCell.Side
        );
        return IsAffectedCell(hover, hoveredCell.Cell);
    }

    bool IsAffectedCell(Intent intent, GridCell mainCell) {
        if (intent?.Action == null || Cell == null || intent.TargetGrid != Side) {
            return false;
        }

        Character occupant = OccupiedByHelper.Get(
            BattleSession.Occupants(Side).Living,
            Cell.Row,
            Cell.Column
        );
        if (occupant == null) {
            return false;
        }

        if (mainCell != null && mainCell.Equals(Cell)) {
            return false;
        }

        return intent.Affected.Contains(occupant);
    }

    void ApplyColor() {
        properties.SetColor(ColorId, color);
        circle.SetPropertyBlock(properties);
        foreach (Renderer auraRenderer in auraRenderers) {
            auraRenderer.SetPropertyBlock(properties);
        }
    }
}
