using UnityEngine;
using UnityEngine.Rendering;

public class CharacterController : MonoBehaviour
{
    public Character Character { get; private set; }
    public int Row { get; private set; }
    public int Column { get; private set; }
    public bool IsEnemy { get; private set; }

    [SerializeField] Transform body;
    [SerializeField] AnimationClip attackClip;
    [SerializeField] AnimationClip moveClip;
    [SerializeField] AnimationClip deathClip;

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

    public bool HasAttackAnimation => attackClip != null;
    public bool HasMoveAnimation => moveClip != null;
    public bool HasDeathAnimation => deathClip != null;
    public bool DeathPresented { get; private set; }

    void Awake()
    {
        CaptureRestPose();
    }

    public void Setup(Character character, int row, int column, bool isEnemy)
    {
        Character = character;
        Row = row;
        Column = column;
        IsEnemy = isEnemy;
    }

    public void Place(int row, int column, Vector3 position)
    {
        StopMoveTravel();
        Setup(Character, row, column, IsEnemy);
        transform.position = position;
        name = $"{Character.Id}_{row}_{column}";
    }

    public void BeginMoveTravel(Vector3 from, Vector3 to, float duration)
    {
        travelFrom = from;
        travelTo = to;
        travelDuration = duration;
        hasTravel = true;
        transform.position = from;

        if (duration <= 0f)
        {
            transform.position = to;
            traveling = false;
            return;
        }

        travelStartTime = Time.time;
        traveling = true;
    }

    public void FinishMoveTravel()
    {
        if (!hasTravel)
        {
            return;
        }

        transform.position = travelTo;
        traveling = false;
    }

    void Update()
    {
        if (!traveling)
        {
            return;
        }

        float t = Mathf.Clamp01((Time.time - travelStartTime) / travelDuration);
        float eased = t * t * (3f - 2f * t);
        transform.position = Vector3.Lerp(travelFrom, travelTo, eased);
        if (t >= 1f)
        {
            transform.position = travelTo;
            traveling = false;
        }
    }

    void OnDisable()
    {
        FinishMoveTravel();
    }

    void StopMoveTravel()
    {
        traveling = false;
        hasTravel = false;
    }

    public float PlayAttack()
    {
        return PlayClip(attackClip);
    }

    public float PlayMove()
    {
        return PlayClip(moveClip);
    }

    public float PlayDeath()
    {
        if (DeathPresented)
        {
            return 0f;
        }

        float duration = PlayDeathClip();
        ApplyDeadAppearance();
        DisableCollider();
        DeathPresented = true;
        return duration;
    }

    public void ResetBodyPose()
    {
        if (DeathPresented)
        {
            return;
        }

        Animation animation = GetComponent<Animation>();
        if (animation != null)
        {
            animation.Stop();
        }

        Transform target = ResolveBody();
        if (target == null)
        {
            return;
        }

        CaptureRestPose();
        target.localPosition = restLocalPosition;
        target.localRotation = restLocalRotation;
        target.localScale = restLocalScale;
    }

    float PlayClip(AnimationClip clip)
    {
        if (clip == null)
        {
            return 0f;
        }

        Animation animation = GetComponent<Animation>();
        if (animation == null)
        {
            return 0f;
        }

        CaptureRestPose();
        animation.Stop();
        if (animation.GetClip(clip.name) == null)
        {
            animation.AddClip(clip, clip.name);
        }

        animation.Play(clip.name);
        return clip.length;
    }

    float PlayDeathClip()
    {
        if (deathClip == null)
        {
            return 0f;
        }

        Animation animation = GetComponent<Animation>();
        if (animation == null)
        {
            return 0f;
        }

        CaptureRestPose();
        animation.Stop();
        deathClip.wrapMode = WrapMode.ClampForever;
        if (animation.GetClip(deathClip.name) == null)
        {
            animation.AddClip(deathClip, deathClip.name);
        }

        animation.Play(deathClip.name);
        AnimationState state = animation[deathClip.name];
        if (state != null)
        {
            state.wrapMode = WrapMode.ClampForever;
        }

        return deathClip.length;
    }

    void ApplyDeadAppearance()
    {
        Transform target = ResolveBody();
        if (target == null)
        {
            return;
        }

        MeshRenderer renderer = target.GetComponent<MeshRenderer>();
        if (renderer == null)
        {
            return;
        }

        Material material = renderer.material;
        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
        }

        material.SetOverrideTag("RenderType", "Transparent");
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;

        if (material.HasProperty("_BaseColor"))
        {
            Color color = material.GetColor("_BaseColor");
            color.a = 0.45f;
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
            Color color = material.GetColor("_Color");
            color.a = 0.45f;
            material.SetColor("_Color", color);
        }
    }

    void DisableCollider()
    {
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule != null)
        {
            capsule.enabled = false;
        }
    }

    Transform ResolveBody()
    {
        if (body == null)
        {
            body = transform.Find("Body");
        }

        return body;
    }

    void CaptureRestPose()
    {
        if (restPoseCaptured)
        {
            return;
        }

        Transform target = ResolveBody();
        if (target == null)
        {
            return;
        }

        restLocalPosition = target.localPosition;
        restLocalRotation = target.localRotation;
        restLocalScale = target.localScale;
        restPoseCaptured = true;
    }
}
