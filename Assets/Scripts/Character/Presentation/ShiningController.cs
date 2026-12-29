using System.Collections.Generic;
using UnityEngine;

public class ShiningController : MonoBehaviour {
    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    const float FadeSpeed = 6f;
    const float PulseSpeed = 4f;
    const float PulseMin = 0.1f;
    const float PulseMax = 0.7f;
    const float FlashDuration = 1.5f;

    CharacterController characterView;
    MaterialPropertyBlock shineBlock;
    bool shineWanted;
    Color highlightRgb;
    Color appliedEmission;
    float envelope;
    float flashUntil;
    float flashStart;
    float pulseElapsed;

    void Awake() {
        characterView = GetComponentInParent<CharacterController>();
        shineBlock = new MaterialPropertyBlock();
    }

    void OnEnable() {
        IntentPreview.Changed += OnIntentPreviewChanged;
        CellHover.Changed += OnCellHoverChanged;
        CellSelection.Changed += OnCellSelectionChanged;
        ActionTargets.Changed += OnActionTargetsChanged;
        BattleStart.Raised += OnBattleStart;
        IntentResolve.Raised += OnIntentResolve;
        PlanificationBegin.Raised += OnPlanificationBegin;
        RefreshWanted();
    }

    void OnDisable() {
        IntentPreview.Changed -= OnIntentPreviewChanged;
        CellHover.Changed -= OnCellHoverChanged;
        CellSelection.Changed -= OnCellSelectionChanged;
        ActionTargets.Changed -= OnActionTargetsChanged;
        BattleStart.Raised -= OnBattleStart;
        IntentResolve.Raised -= OnIntentResolve;
        PlanificationBegin.Raised -= OnPlanificationBegin;
        StopImmediate();
    }

    void Update() {
        if (characterView == null) {
            return;
        }

        if (flashUntil > 0f && Time.time >= flashUntil) {
            flashUntil = 0f;
            envelope = 0f;
            RefreshWanted();
        }

        Color peak = new(highlightRgb.r, highlightRgb.g, highlightRgb.b, 1f);
        if (flashUntil > 0f) {
            float t = Mathf.Clamp01((Time.time - flashStart) / FlashDuration);
            envelope = t < 0.5f
                ? Mathf.SmoothStep(0f, 1f, t * 2f)
                : Mathf.SmoothStep(1f, 0f, (t - 0.5f) * 2f);
            appliedEmission = peak * envelope;
            ApplyEmission(appliedEmission);
            return;
        }

        float targetEnvelope = shineWanted ? 1f : 0f;
        if (!Mathf.Approximately(envelope, targetEnvelope)) {
            envelope = Mathf.MoveTowards(envelope, targetEnvelope, FadeSpeed * Time.deltaTime);
        }

        if (envelope <= 0.001f) {
            pulseElapsed = 0f;
            if (appliedEmission.maxColorComponent > 0.001f) {
                appliedEmission = Color.black;
                ApplyEmission(Color.black);
            }

            return;
        }

        pulseElapsed += Time.deltaTime;
        float pulse = 0.5f + 0.5f * -Mathf.Cos(pulseElapsed * PulseSpeed);
        float scale = Mathf.Lerp(PulseMin, PulseMax, pulse);
        Color targetEmission = peak * (envelope * scale);
        appliedEmission = Vector4.MoveTowards(
            appliedEmission,
            targetEmission,
            FadeSpeed * Time.deltaTime
        );
        ApplyEmission(appliedEmission);
    }

    public void StopImmediate() {
        flashUntil = 0f;
        flashStart = 0f;
        pulseElapsed = 0f;
        shineWanted = false;
        envelope = 0f;
        highlightRgb = Color.black;
        appliedEmission = Color.black;
        ApplyEmission(Color.black);
    }

    void OnIntentPreviewChanged(Intent _) {
        RefreshWanted();
    }

    void OnCellHoverChanged(GridCellController _) {
        RefreshWanted();
    }

    void OnCellSelectionChanged(GridCellController _) {
        RefreshWanted();
    }

    void OnActionTargetsChanged(IReadOnlyList<GridCell> _) {
        RefreshWanted();
    }

    void OnBattleStart() {
        RefreshWanted();
    }

    void OnIntentResolve(Intent _) {
        RefreshWanted();
    }

    void OnPlanificationBegin() {
        if (
            characterView == null
            || characterView.DeathPresented
            || characterView.Character == null
            || !characterView.Character.IsAlive
            || characterView.Side != BattleSide.Ally
        ) {
            flashUntil = 0f;
            RefreshWanted();
            return;
        }

        if (GridHighlightHelper.TryGetThreatColor(
            characterView.Character,
            BattleSession.Intents,
            out _
        )) {
            flashStart = Time.time;
            flashUntil = flashStart + FlashDuration;
        } else {
            flashUntil = 0f;
        }

        RefreshWanted();
    }

    void RefreshWanted() {
        shineWanted = false;
        if (characterView == null || characterView.DeathPresented || characterView.Character == null) {
            return;
        }

        Occupancy occupancy = BattleSession.Occupants(characterView.Side);
        GridCell cell = occupancy?.FindCell(characterView.Character, livingOnly: false);
        if (cell == null) {
            return;
        }

        if (
            Time.time < flashUntil
            && GridHighlightHelper.TryGetThreatColor(
                characterView.Character,
                BattleSession.Intents,
                out Color threatColor
            )
        ) {
            shineWanted = true;
            highlightRgb = new Color(threatColor.r, threatColor.g, threatColor.b, 1f);
            return;
        }

        GridCellController hoverView = CellHover.Current;
        GridCell hoveredCell = hoverView != null ? hoverView.Cell : null;
        BattleSide hoveredSide = hoverView != null ? hoverView.Side : default;
        bool hovered = hoverView != null
            && hoverView.Side == characterView.Side
            && hoverView.Cell != null
            && hoverView.Cell.Equals(cell);
        GridCellController selectedView = CellSelection.Current;
        bool selected = selectedView != null
            && selectedView.Side == characterView.Side
            && selectedView.Cell != null
            && selectedView.Cell.Equals(cell);
        bool targetable = ActionTargets.Contains(cell, characterView.Side);
        bool hoveredTargetable = hoveredCell != null
            && ActionTargets.Contains(hoveredCell, hoveredSide);

        if (
            !GridHighlightHelper.TryGetColor(
                cell,
                characterView.Side,
                occupancy,
                IntentPreview.Current,
                hoveredCell,
                hoveredSide,
                hovered,
                selected,
                targetable,
                hoveredTargetable,
                ActionTargets.Actor,
                ActionTargets.Action,
                out Color color
            )
        ) {
            return;
        }

        shineWanted = true;
        highlightRgb = new Color(color.r, color.g, color.b, 1f);
    }

    void ApplyEmission(Color emission) {
        if (characterView == null) {
            return;
        }

        bool on = emission.maxColorComponent > 0.001f;
        foreach (Renderer renderer in characterView.GetComponentsInChildren<Renderer>()) {
            if (renderer is SpriteRenderer || renderer.transform.IsChildOf(transform)) {
                continue;
            }

            Material[] materials = renderer.materials;
            for (int i = 0; i < materials.Length; i++) {
                Material material = materials[i];
                if (material == null || !material.HasProperty("_EmissionColor")) {
                    continue;
                }

                if (!on) {
                    renderer.SetPropertyBlock(null, i);
                    material.SetColor(EmissionColorId, Color.black);
                    material.DisableKeyword("_EMISSION");
                    continue;
                }

                material.EnableKeyword("_EMISSION");
                shineBlock.Clear();
                shineBlock.SetColor(EmissionColorId, emission);
                renderer.SetPropertyBlock(shineBlock, i);
            }
        }
    }
}
