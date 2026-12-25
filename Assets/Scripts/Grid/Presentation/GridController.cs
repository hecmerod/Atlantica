using System.Collections.Generic;
using UnityEngine;

public class GridCellController : MonoBehaviour {
    static readonly Color HoverColor = Color.white;
    static readonly Color AttackColor = Color.red;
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
    bool attackable = false;
    bool movable = false;
    bool previewActor = false;
    bool previewTarget = false;
    bool previewCollateral = false;

    public GridCell Cell { get; private set; }
    public bool IsEnemy { get; private set; }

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

    void Update() {
        if (color == targetColor) {
            return;
        }

        color = Vector4.MoveTowards(color, targetColor, FadeSpeed * Time.deltaTime);
        ApplyColor();
    }

    public void Setup(GridCell cell, bool isEnemy) {
        Cell = cell;
        IsEnemy = isEnemy;
        name = $"{(isEnemy ? "Enemy" : "Ally")}Cell_{cell.Row}_{cell.Column}";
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

    void OnAttackTargetsChanged(IReadOnlyList<GridCell> cells) {
        attackable = IsEnemy && GridHelper.ContainsCell(cells, Cell);
        RefreshColor();
    }

    void OnMoveTargetsChanged(IReadOnlyList<GridCell> cells) {
        movable = !IsEnemy && GridHelper.ContainsCell(cells, Cell);
        RefreshColor();
    }

    void OnIntentPreviewChanged(Intent intent) {
        previewActor = IsActorCell(intent);
        previewTarget = IsTargetCell(intent);
        previewCollateral = IsCollateralTargetCell(intent);
        RefreshColor();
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
        if (intent != null && intent.IntentAction == IntentAction.Move) {
            return Cell != null
                && intent.Destination != null
                && intent.IsEnemy == IsEnemy
                && intent.Destination.Row == Cell.Row
                && intent.Destination.Column == Cell.Column;
        }

        return intent != null
            && Cell != null
            && intent.IntentAction == IntentAction.Attack
            && intent.Destination != null
            && intent.IsEnemy != IsEnemy
            && intent.Destination.Row == Cell.Row
            && intent.Destination.Column == Cell.Column;
    }

    void RefreshColor() {
        if (previewActor) {
            targetColor = ActorColor;
            return;
        }

        if (hovered && (attackable || movable)) {
            targetColor = ActorColor;
            return;
        }

        if (previewCollateral || IsCollateralCell()) {
            targetColor = CollateralColor;
            return;
        }

        if (previewTarget || attackable) {
            targetColor = AttackColor;
            return;
        }

        if (movable) {
            targetColor = MoveColor;
            return;
        }

        if (selected) {
            targetColor = SelectionColor;
            return;
        }

        targetColor = hovered ? HoverColor : IdleColor;
    }

    bool IsCollateralCell() {
        if (Cell == null || !AttackTargets.IsActive || AttackTargets.Actor?.Attack == null) {
            return false;
        }

        GridCellController hoveredCell = CellHover.Current;
        if (
            hoveredCell == null
            || !hoveredCell.IsEnemy
            || hoveredCell.Cell == null
            || !AttackTargets.Contains(hoveredCell.Cell)
        ) {
            return false;
        }

        Character[,] occupants = BattleSession.EnemyOccupants;
        Character target = OccupiedByHelper.Get(
            occupants,
            hoveredCell.Cell.Row,
            hoveredCell.Cell.Column
        );
        return IsCollateralTarget(AttackTargets.Actor.Attack, target, occupants, true);
    }

    bool IsCollateralTargetCell(Intent intent) {
        if (
            intent == null
            || intent.IntentAction != IntentAction.Attack
            || intent.IsEnemy == IsEnemy
            || intent.Destination == null
        ) {
            return false;
        }

        Character[,] occupants = BattleSession.Occupants(!intent.IsEnemy);
        Character target = OccupiedByHelper.Get(
            occupants,
            intent.Destination.Row,
            intent.Destination.Column
        );
        return IsCollateralTarget(intent.Actor?.Attack, target, occupants, !intent.IsEnemy);
    }

    bool IsCollateralTarget(
        Attack attack,
        Character target,
        Character[,] occupants,
        bool isEnemy
    ) {
        if (
            attack == null
            || target == null
            || !target.IsAlive
            || occupants == null
            || Cell == null
            || IsEnemy != isEnemy
        ) {
            return false;
        }

        Character occupant = OccupiedByHelper.Get(occupants, Cell.Row, Cell.Column);
        if (occupant == null || !occupant.IsAlive || occupant == target) {
            return false;
        }

        List<CollateralTarget> collateral = AttackResolver.CollateralDamage(
            attack,
            target,
            occupants
        );
        foreach (CollateralTarget collateralTarget in collateral) {
            if (collateralTarget.Character == occupant) {
                return true;
            }
        }

        return false;
    }

    void ApplyColor() {
        properties.SetColor(ColorId, color);
        circle.SetPropertyBlock(properties);
        foreach (Renderer auraRenderer in auraRenderers) {
            auraRenderer.SetPropertyBlock(properties);
        }
    }
}
