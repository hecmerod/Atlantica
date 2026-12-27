using UnityEngine;
using UnityEngine.Rendering;

public class AfflictionController : MonoBehaviour {
    const string IconName = "AfflictionIcon";
    const string TurnsName = "Turns";
    const float IconWorldHeight = 0.75f;
    const float HeightPadding = 0.15f;
    const float TurnsWorldHeight = 0.28f;
    const int TurnsFontSize = 32;

    [SerializeField]
    Sprite burnSprite;

    CharacterController characterView;
    Collider unitCollider;
    Transform icon;
    SpriteRenderer iconRenderer;
    TextMesh turnsMesh;

    void Awake() {
        characterView = GetComponentInParent<CharacterController>();
        unitCollider = GetComponentInParent<Collider>();
        CreateIcon();
    }

    void LateUpdate() {
        Character character = characterView == null ? null : characterView.Character;
        Affliction burn = character == null || !character.IsAlive ? null : FindBurn(character);
        if (burn == null) {
            SetIconActive(false);
            return;
        }

        if (unitCollider == null) {
            SetIconActive(false);
            return;
        }

        SetIconActive(true);
        turnsMesh.text = burn.Turns.ToString();
        Bounds bounds = unitCollider.bounds;
        icon.position = new Vector3(bounds.center.x, bounds.max.y + HeightPadding, bounds.center.z);

        Camera cam = Camera.main;
        if (cam == null) {
            return;
        }

        icon.LookAt(
            icon.position + cam.transform.rotation * Vector3.forward,
            cam.transform.rotation * Vector3.up
        );
    }

    void CreateIcon() {
        GameObject child = new GameObject(IconName);
        icon = child.transform;
        icon.SetParent(transform, false);
        iconRenderer = child.AddComponent<SpriteRenderer>();
        iconRenderer.sprite = burnSprite;
        iconRenderer.shadowCastingMode = ShadowCastingMode.Off;
        iconRenderer.receiveShadows = false;
        ScaleIcon();
        CreateTurnsLabel();
        child.SetActive(false);
    }

    void CreateTurnsLabel() {
        GameObject turnsObject = new GameObject(TurnsName);
        Transform turnsTransform = turnsObject.transform;
        turnsTransform.SetParent(icon, false);
        turnsMesh = turnsObject.AddComponent<TextMesh>();
        turnsMesh.anchor = TextAnchor.LowerRight;
        turnsMesh.alignment = TextAlignment.Right;
        turnsMesh.color = Color.white;
        turnsMesh.fontSize = TurnsFontSize;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null) {
            turnsMesh.font = font;
            MeshRenderer meshRenderer = turnsObject.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = font.material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        float parentScale = icon.localScale.x;
        if (parentScale > 0f) {
            turnsTransform.localScale = Vector3.one / parentScale;
        }

        turnsMesh.characterSize = TurnsFontSize > 0
            ? TurnsWorldHeight / (TurnsFontSize * 0.1f)
            : TurnsWorldHeight;

        if (iconRenderer.sprite != null) {
            Bounds spriteBounds = iconRenderer.sprite.bounds;
            turnsTransform.localPosition = new Vector3(spriteBounds.max.x, spriteBounds.min.y, -0.01f);
        }
    }

    void ScaleIcon() {
        if (iconRenderer.sprite == null) {
            return;
        }

        float spriteHeight = iconRenderer.sprite.bounds.size.y;
        if (spriteHeight <= 0f) {
            return;
        }

        icon.localScale = Vector3.one * (IconWorldHeight / spriteHeight);
    }

    void SetIconActive(bool active) {
        if (icon.gameObject.activeSelf == active) {
            return;
        }

        icon.gameObject.SetActive(active);
    }

    static Affliction FindBurn(Character character) {
        for (int i = 0; i < character.Afflictions.Count; i++) {
            if (character.Afflictions[i].Type == AfflictionType.Burn) {
                return character.Afflictions[i];
            }
        }

        return null;
    }
}
