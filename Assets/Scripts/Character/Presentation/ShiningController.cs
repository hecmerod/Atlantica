using UnityEngine;

public class ShiningController : MonoBehaviour {
    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    static readonly Color ShinePeak = new(0.42f, 0.36f, 0.11f, 1f);

    const float FadeSpeed = 6f; // matches GridCellController.FadeSpeed
    const float PulseSpeed = 2.2f;
    const float PulseMin = 0.9f;
    const float PulseMax = 2f;

    CharacterController characterView;
    MaterialPropertyBlock shineBlock;
    bool previewWanted;
    float envelope;
    float appliedEnvelope;

    void Awake() {
        characterView = GetComponentInParent<CharacterController>();
        shineBlock = new MaterialPropertyBlock();
    }

    void OnEnable() {
        IntentPreview.Changed += OnIntentPreviewChanged;
    }

    void OnDisable() {
        IntentPreview.Changed -= OnIntentPreviewChanged;
        StopImmediate();
    }

    void Update() {
        if (characterView == null) {
            return;
        }

        float target = PreviewActive() ? 1f : 0f;
        if (!Mathf.Approximately(envelope, target)) {
            envelope = Mathf.MoveTowards(envelope, target, FadeSpeed * Time.deltaTime);
        }

        if (envelope <= 0.001f) {
            if (appliedEnvelope > 0.001f) {
                ApplyEmission(Color.black);
                appliedEnvelope = 0f;
            }

            return;
        }

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * PulseSpeed);
        float scale = Mathf.Lerp(PulseMin, PulseMax, pulse);
        Color emission = ShinePeak * (envelope * scale);
        ApplyEmission(emission);
        appliedEnvelope = envelope;
    }

    public void StopImmediate() {
        previewWanted = false;
        envelope = 0f;
        appliedEnvelope = 0f;
        ApplyEmission(Color.black);
    }

    void OnIntentPreviewChanged(Intent intent) {
        if (characterView == null) {
            previewWanted = false;
            return;
        }

        previewWanted = intent != null
            && intent.Actor == characterView.Character
            && intent.Side == characterView.Side;
    }

    bool PreviewActive() {
        return previewWanted
            && characterView != null
            && !characterView.DeathPresented;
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