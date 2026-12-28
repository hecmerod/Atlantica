using System.Collections.Generic;
using UnityEngine;

public class GridCellController : MonoBehaviour {
    static readonly Color HoverColor = Color.white;
    static readonly Color AttackColor = Color.red;
    static readonly Color ColumnColor = new(0.72f, 0.28f, 0.28f, 0.7f);
    static readonly Color CollateralColor = new(0.60f, 0.25f, 0.85f, 1f);
    static readonly Color ActorColor = Color.yellow;
    static readonly Color ActorPreviewColor = new(1f, 0.94f, 0.62f, 0.32f);
    static readonly Color SelectionColor = new(0.18f, 0.42f, 0.72f, 1f);
    static readonly Color MoveColor = new Color(0.30f, 0.50f, 0.30f, 1f);
    static readonly Color IdleColor = new(1f, 1f, 1f, 0.5f);
    static readonly int ColorId = Shader.PropertyToID("_Color");

    const float EmptyAlpha = 0.18f;
    const float FadeSpeed = 6f;
    const float SpinSpeed = 24f;
    const float SpinEaseInDuration = 0.55f;
    const float ReturnDuration = 0.28f;

    [SerializeField]
    ParticleSystem aura;

    Renderer circle;
    Renderer[] auraRenderers;
    MaterialPropertyBlock properties;
    Color color;
    Color targetColor;
    Quaternion restRotation;
    float yaw;
    float spinTime;
    float returnElapsed;
    float returnFrom;
    bool spinning;
    bool returning;
    bool hovered = false;
    bool selected = false;
    bool targetable = false;
    bool previewTarget = false;
    bool previewCollateral = false;
    bool previewColumn = false;
    bool previewColumnFront = false;
    bool previewGuardBehind = false;
    bool previewActor = false;
    bool previewOpponents = false;

    public GridCell Cell { get; private set; }
    public BattleSide Side { get; private set; }

    void Awake() {
        circle = GetComponent<Renderer>();
        auraRenderers = aura.GetComponentsInChildren<Renderer>();
        properties = new MaterialPropertyBlock();
        color = IdleColor;
        targetColor = IdleColor;
        restRotation = transform.localRotation;
        ApplyColor();
    }

    void OnEnable() {
        CellHover.Changed += OnCellHoverChanged;
        CellSelection.Changed += OnCellSelectionChanged;
        CharacterSelection.Changed += OnCharacterSelectionChanged;
        ActionTargets.Changed += OnActionTargetsChanged;
        IntentPreview.Changed += OnIntentPreviewChanged;
        BattleStart.Raised += OnBattleStart;
        IntentResolve.Raised += OnIntentResolve;
        RefreshSpin();
        RefreshColor();
    }

    void OnDisable() {
        CellHover.Changed -= OnCellHoverChanged;
        CellSelection.Changed -= OnCellSelectionChanged;
        CharacterSelection.Changed -= OnCharacterSelectionChanged;
        ActionTargets.Changed -= OnActionTargetsChanged;
        IntentPreview.Changed -= OnIntentPreviewChanged;
        BattleStart.Raised -= OnBattleStart;
        IntentResolve.Raised -= OnIntentResolve;
    }

    void Update() {
        if (color != targetColor) {
            color = Vector4.MoveTowards(color, targetColor, FadeSpeed * Time.deltaTime);
            ApplyColor();
        }

        UpdateSpin();
    }

    public void Setup(GridCell cell, BattleSide side) {
        Cell = cell;
        Side = side;
        name = $"{(side == BattleSide.Enemy ? "Enemy" : "Ally")}Cell_{cell.Row}_{cell.Column}";
        RefreshColor();
    }

    void OnCellHoverChanged(GridCellController cell) {
        hovered = cell == this;
        RefreshAura();
        RefreshColor();
    }

    void OnCellSelectionChanged(GridCellController cell) {
        selected = cell == this;
        RefreshColor();
        RefreshSpin();
    }

    void OnCharacterSelectionChanged(Character _) {
        RefreshSpin();
    }

    void OnActionTargetsChanged(IReadOnlyList<GridCell> _) {
        targetable = ActionTargets.Contains(Cell, Side);
        RefreshColor();
    }

    void OnBattleStart() {
        RefreshColor();
    }

    void OnIntentResolve(Intent _) {
        RefreshColor();
    }

    void OnIntentPreviewChanged(Intent intent) {
        previewActor = IsActorPreviewCell(intent);
        previewTarget = IsTargetCell(intent);
        previewColumn = IsColumnStripeCell(intent);
        previewColumnFront = IsColumnFrontCell(intent);
        previewGuardBehind = IsGuardBehindCell(intent);
        previewCollateral = IsAffectedCell(intent, intent?.Cell);
        previewOpponents = intent?.Action is Attack;
        RefreshAura();
        RefreshColor();
    }

    bool IsActorPreviewCell(Intent intent) {
        if (intent == null || intent.Actor == null || Cell == null) {
            return false;
        }

        if (intent.Side != Side) {
            return false;
        }

        Occupancy occupancy = BattleSession.Occupants(Side);
        if (occupancy == null) {
            return false;
        }

        GridCell actorCell = occupancy.FindCell(intent.Actor, livingOnly: false);
        return actorCell != null && actorCell.Equals(Cell);
    }

    void RefreshAura() {
        if (previewActor || hovered) {
            aura.Play();
        } else {
            aura.Stop();
        }
    }

    bool IsGuardBehindCell(Intent intent) {
        if (intent is not GuardIntent || Cell == null || intent.Cell == null) {
            return false;
        }

        if (intent.Side != Side || Cell.Column != intent.Cell.Column) {
            return false;
        }

        return Cell.Row > intent.Cell.Row;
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

        if (previewGuardBehind) {
            targetColor = MoveColor;
            return;
        }

        if (previewActor) {
            targetColor = ActorPreviewColor;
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
        if (!IsOccupied()) {
            targetColor.a = EmptyAlpha;
        }
    }

    bool IsOccupied() {
        if (Cell == null) {
            return false;
        }

        Occupancy occupancy = BattleSession.Occupants(Side);
        if (occupancy?.All == null) {
            return false;
        }

        return OccupiedByHelper.IsOccupied(occupancy.All, Cell.Row, Cell.Column);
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

        GridCell frontCell = BattleSession.Occupants(Side).FindCell(
            intent.Affected[0],
            livingOnly: true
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

    void RefreshSpin() {
        bool shouldSpin = ShouldSpin();
        if (shouldSpin) {
            if (!spinning) {
                spinning = true;
                spinTime = 0f;
                returning = false;
            }

            return;
        }

        spinning = false;
    }

    bool ShouldSpin() {
        Character character = CharacterSelection.Current;
        if (character == null || !character.IsAlive || Cell == null) {
            return false;
        }

        BattleSide side = character.Side();
        if (side != Side) {
            return false;
        }

        GridCell occupied = BattleSession.Occupants(side).FindCell(character, livingOnly: false);
        return occupied != null && occupied.Equals(Cell);
    }

    void UpdateSpin() {
        float dt = Time.deltaTime;
        if (spinning) {
            returning = false;
            spinTime += dt;
            float t = SpinEaseInDuration <= 0f ? 1f : Mathf.Clamp01(spinTime / SpinEaseInDuration);
            float eased = t * t * (3f - 2f * t);
            yaw += SpinSpeed * eased * dt;
            ApplySpin();
            return;
        }

        float shortest = Mathf.DeltaAngle(0f, yaw);
        if (!returning && Mathf.Abs(shortest) <= 0.01f) {
            if (yaw != 0f) {
                yaw = 0f;
                ApplySpin();
            }

            return;
        }

        if (!returning) {
            returning = true;
            returnElapsed = 0f;
            returnFrom = shortest;
            yaw = returnFrom;
        }

        returnElapsed += dt;
        float returnT = ReturnDuration <= 0f ? 1f : Mathf.Clamp01(returnElapsed / ReturnDuration);
        float returnEased = returnT * returnT * (3f - 2f * returnT);
        yaw = Mathf.Lerp(returnFrom, 0f, returnEased);
        if (returnT >= 1f) {
            yaw = 0f;
            returning = false;
        }

        ApplySpin();
    }

    void ApplySpin() {
        transform.localRotation = restRotation * Quaternion.Euler(0f, yaw, 0f);
    }
}
