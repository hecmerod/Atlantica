using UnityEngine;
using UnityEngine.Rendering;

public class CharacterController : MonoBehaviour {
    public const string IdleState = "Idle";
    public const string AttackState = "Attack";
    public const string MoveState = "Move";
    public const string DeathState = "Death";
    public const float StateFade = 0.1f;

    public Character Character { get; private set; }
    public int Row { get; private set; }
    public int Column { get; private set; }
    public BattleSide Side { get; private set; }

    [SerializeField]
    Transform body;

    [SerializeField]
    AnimationClip attackClip;

    [SerializeField]
    AnimationClip moveClip;

    [SerializeField]
    AnimationClip deathClip;

    Vector3 restLocalPosition;
    Quaternion restLocalRotation;
    Vector3 restLocalScale;
    bool restPoseCaptured;

    Vector3 travelFrom;
    Vector3 travelTo;
    float travelDuration;
    float travelStartTime;
    bool traveling;
    bool hasTravel;

    Animator animator;
    Animation legacyAnimation;

    public bool HasAttackAnimation => HasClipForState(attackClip, AttackState);
    public bool HasMoveAnimation => HasClipForState(moveClip, MoveState);
    public bool HasDeathAnimation => HasClipForState(deathClip, DeathState);
    public bool DeathPresented { get; private set; }

    void Awake() {
        animator = GetComponentInChildren<Animator>();
        legacyAnimation = GetComponent<Animation>();
        CaptureRestPose();
    }

    public void Setup(Character character, int row, int column, BattleSide side) {
        Character = character;
        Row = row;
        Column = column;
        Side = side;
    }

    public void Place(int row, int column, Vector3 position) {
        StopMoveTravel();
        Setup(Character, row, column, Side);
        transform.position = position;
        name = $"{Character.Id}_{row}_{column}";
    }

    public void BeginMoveTravel(Vector3 from, Vector3 to, float duration) {
        travelFrom = from;
        travelTo = to;
        travelDuration = duration;
        hasTravel = true;
        transform.position = from;

        if (duration <= 0f) {
            transform.position = to;
            traveling = false;
            return;
        }

        travelStartTime = Time.time;
        traveling = true;
    }

    public void FinishMoveTravel() {
        if (!hasTravel)
            return;

        transform.position = travelTo;
        traveling = false;
    }

    void Update() {
        if (!traveling)
            return;

        float t = Mathf.Clamp01((Time.time - travelStartTime) / travelDuration);
        float eased = t * t * (3f - 2f * t);
        transform.position = Vector3.Lerp(travelFrom, travelTo, eased);
        if (t >= 1f) {
            transform.position = travelTo;
            traveling = false;
        }
    }

    void OnDisable() {
        FinishMoveTravel();
    }

    void StopMoveTravel() {
        traveling = false;
        hasTravel = false;
    }

    public float PlayAttack() {
        return PlayPresentationClip(attackClip, AttackState);
    }

    public float PlayMove() {
        return PlayPresentationClip(moveClip, MoveState);
    }

    public float PlayDeath() {
        if (DeathPresented) {
            return 0f;
        }

        CaptureRestPose();
        float duration = PlayPresentationClip(deathClip, DeathState, hold: true);
        ApplyDeadAppearance();
        DisableCollider();
        DeathPresented = true;
        return duration;
    }

    public void ResetBodyPose() {
        if (DeathPresented) {
            return;
        }

        if (CharacterAnimationHelper.UsesAnimator(animator)) {
            if (CharacterAnimationHelper.HasState(animator, IdleState)) {
                animator.CrossFadeInFixedTime(IdleState, StateFade, 0, 0f);
            }

            return;
        }

        if (legacyAnimation != null) {
            legacyAnimation.Stop();
        }

        Transform target = ResolveBody();
        if (target == null) {
            return;
        }

        CaptureRestPose();
        target.localPosition = restLocalPosition;
        target.localRotation = restLocalRotation;
        target.localScale = restLocalScale;
    }

    bool HasClipForState(AnimationClip clip, string state) {
        if (clip == null) {
            return false;
        }

        if (CharacterAnimationHelper.UsesAnimator(animator)) {
            return CharacterAnimationHelper.HasState(animator, state);
        }

        return legacyAnimation != null;
    }

    float PlayPresentationClip(AnimationClip clip, string state, bool hold = false) {
        if (clip == null) {
            return 0f;
        }

        CaptureRestPose();

        if (CharacterAnimationHelper.UsesAnimator(animator)) {
            return CharacterAnimationHelper.PlayState(animator, state, clip, StateFade);
        }

        return CharacterAnimationHelper.PlayLegacy(legacyAnimation, clip, hold);
    }

    void ApplyDeadAppearance() {
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>()) {
            if (renderer is SpriteRenderer) {
                continue;
            }

            Material[] materials = renderer.materials;
            for (int i = 0; i < materials.Length; i++) {
                FadeMaterial(materials[i]);
            }
        }
    }

    static void FadeMaterial(Material material) {
        if (material == null) {
            return;
        }

        if (material.HasProperty("_Surface")) {
            material.SetFloat("_Surface", 1f);
        }

        material.SetOverrideTag("RenderType", "Transparent");
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;

        if (material.HasProperty("_BaseColor")) {
            Color color = material.GetColor("_BaseColor");
            color.a = 0.45f;
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color")) {
            Color color = material.GetColor("_Color");
            color.a = 0.45f;
            material.SetColor("_Color", color);
        }
    }

    void DisableCollider() {
        Collider collider = GetComponent<Collider>();
        if (collider != null) {
            collider.enabled = false;
        }
    }

    Transform ResolveBody() => body == null ? transform.Find("Body") : body;

    void CaptureRestPose() {
        if (restPoseCaptured)
            return;

        Transform target = ResolveBody();
        if (target == null)
            return;

        restLocalPosition = target.localPosition;
        restLocalRotation = target.localRotation;
        restLocalScale = target.localScale;
        restPoseCaptured = true;
    }
}