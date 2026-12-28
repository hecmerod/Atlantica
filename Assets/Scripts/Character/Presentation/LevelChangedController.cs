using System.Collections.Generic;
using UnityEngine;

public class LevelChangedController : MonoBehaviour {
    const string LevelUpState = "LevelUp";
    const string ColorProperty = "_Color";
    const float FallbackDuration = 2.12f;
    const float Speed = 2f;
    const float EaseIn = 0.4f;
    const float EaseOut = 1f;

    [SerializeField]
    GameObject levelUpPrefab;

    [SerializeField]
    AnimationClip levelUpClip;

    [SerializeField]
    RuntimeAnimatorController levelUpController;

    [SerializeField]
    Material levelUpDiffuse;

    [SerializeField]
    Material levelUpGlow;

    CharacterController characterView;
    readonly List<Playback> playbacks = new();

    void Awake() {
        characterView = GetComponentInParent<CharacterController>();
    }

    void OnEnable() {
        LevelUpPresent.Raised += OnLevelUpPresent;
    }

    void OnDisable() {
        LevelUpPresent.Raised -= OnLevelUpPresent;
        DestroyPlaybacks();
    }

    void LateUpdate() {
        for (int i = playbacks.Count - 1; i >= 0; i--) {
            Playback playback = playbacks[i];
            playback.Elapsed += Time.deltaTime;
            if (playback.Root == null || playback.Elapsed >= playback.Duration) {
                if (playback.Root != null) {
                    Destroy(playback.Root);
                }

                playbacks.RemoveAt(i);
                continue;
            }

            ApplyEnvelope(playback, Envelope(playback.Elapsed, playback.Duration));
        }
    }

    void OnLevelUpPresent(LevelUpPresent.Change change) {
        if (characterView == null || change.Character != characterView.Character) {
            return;
        }

        if (levelUpPrefab == null) {
            return;
        }

        GameObject instance = Instantiate(
            levelUpPrefab,
            characterView.transform.position,
            Quaternion.identity
        );
        instance.transform.SetParent(null, true);
        List<Material> materials = ApplyMaterials(instance);
        Animator animator = instance.GetComponentInChildren<Animator>();
        if (animator == null) {
            animator = instance.AddComponent<Animator>();
        }

        if (levelUpController != null) {
            animator.runtimeAnimatorController = levelUpController;
        }

        float duration = CharacterAnimationHelper.PlayState(
            animator,
            LevelUpState,
            levelUpClip,
            0f
        );
        if (duration <= 0f) {
            duration = levelUpClip != null ? levelUpClip.length : 0f;
        }

        if (duration <= 0f) {
            duration = FallbackDuration;
        }

        animator.speed = Speed;
        duration /= Speed;

        Playback playback = new Playback {
            Root = instance,
            Materials = materials,
            Duration = duration,
        };
        ApplyEnvelope(playback, 0f);
        playbacks.Add(playback);
    }

    List<Material> ApplyMaterials(GameObject instance) {
        List<Material> materials = new();
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++) {
            Renderer renderer = renderers[i];
            bool glow = renderer.name.IndexOf("Cylinder", System.StringComparison.OrdinalIgnoreCase) >= 0;
            Material source = glow ? levelUpGlow : levelUpDiffuse;
            if (source == null) {
                continue;
            }

            renderer.material = source;
            materials.Add(renderer.material);
        }

        return materials;
    }

    static void ApplyEnvelope(Playback playback, float envelope) {
        Color color = new Color(envelope, envelope, envelope, envelope);
        for (int i = 0; i < playback.Materials.Count; i++) {
            Material material = playback.Materials[i];
            if (material != null && material.HasProperty(ColorProperty)) {
                material.SetColor(ColorProperty, color);
            }
        }
    }

    static float Envelope(float elapsed, float duration) {
        if (duration <= 0f) {
            return 0f;
        }

        float easeIn = Mathf.Min(EaseIn, duration * 0.5f);
        float easeOut = Mathf.Min(EaseOut, duration * 0.5f);
        if (elapsed < easeIn) {
            return Mathf.SmoothStep(0f, 1f, elapsed / easeIn);
        }

        float fadeOutAt = duration - easeOut;
        if (elapsed > fadeOutAt) {
            return Mathf.SmoothStep(1f, 0f, (elapsed - fadeOutAt) / easeOut);
        }

        return 1f;
    }

    void DestroyPlaybacks() {
        for (int i = 0; i < playbacks.Count; i++) {
            if (playbacks[i].Root != null) {
                Destroy(playbacks[i].Root);
            }
        }

        playbacks.Clear();
    }

    class Playback {
        public GameObject Root;
        public List<Material> Materials;
        public float Duration;
        public float Elapsed;
    }
}
