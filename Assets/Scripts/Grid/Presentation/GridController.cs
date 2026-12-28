using System.Collections.Generic;
using UnityEngine;

public class GridCellController : MonoBehaviour {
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
    bool previewActor = false;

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

    void OnCellSelectionChanged(GridCellController _) {
        RefreshColor();
        RefreshSpin();
    }

    void OnCharacterSelectionChanged(Character _) {
        RefreshSpin();
    }

    void OnActionTargetsChanged(IReadOnlyList<GridCell> _) {
        RefreshColor();
    }

    void OnBattleStart() {
        RefreshColor();
    }

    void OnIntentResolve(Intent _) {
        RefreshColor();
    }

    void OnIntentPreviewChanged(Intent intent) {
        Occupancy occupancy = BattleSession.Occupants(Side);
        previewActor = GridHighlightHelper.IsActorPreviewCell(intent, Cell, Side, occupancy);
        RefreshAura();
        RefreshColor();
    }

    void RefreshAura() {
        if (previewActor || hovered) {
            aura.Play();
        } else {
            aura.Stop();
        }
    }

    void RefreshColor() {
        Occupancy occupancy = BattleSession.Occupants(Side);
        GridCellController hoverView = CellHover.Current;
        GridCell hoveredCell = hoverView != null ? hoverView.Cell : null;
        BattleSide hoveredSide = hoverView != null ? hoverView.Side : default;
        bool hoveredNow = hoverView == this;
        bool selected = CellSelection.Current == this;
        bool targetable = ActionTargets.Contains(Cell, Side);
        bool hoveredTargetable = hoveredCell != null
            && ActionTargets.Contains(hoveredCell, hoveredSide);
        Character actionActor = ActionTargets.Actor;
        Action action = ActionTargets.Action;

        if (
            GridHighlightHelper.TryGetColor(
                Cell,
                Side,
                occupancy,
                IntentPreview.Current,
                hoveredCell,
                hoveredSide,
                hoveredNow,
                selected,
                targetable,
                hoveredTargetable,
                actionActor,
                action,
                out Color highlight
            )
        ) {
            targetColor = highlight;
            return;
        }

        targetColor = IdleColor;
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
