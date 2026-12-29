using UnityEngine;
using UnityEngine.Rendering;

public class AfflictionController : MonoBehaviour {
    const string IconName = "AfflictionIcon";
    const string TurnsName = "Turns";
    const float IconWorldHeight = 0.75f;
    const float HeightPadding = 0.15f;
    const float TurnsWorldHeight = 0.34f;
    const float ShadowWorldOffset = 0.03f;
    const int TurnsFontSize = 40;

    [SerializeField]
    Sprite burnSprite;

    [SerializeField]
    Sprite doomSprite;

    CharacterController characterView;
    Collider unitCollider;
    Transform icon;
    SpriteRenderer iconRenderer;
    TextMesh turnsMesh;
    TextMesh turnsShadowMesh;

    void Awake() {
        characterView = GetComponentInParent<CharacterController>();
        unitCollider = GetComponentInParent<Collider>();
        CreateIcon();
    }

    void LateUpdate() {
        Character character = characterView == null ? null : characterView.Character;
        Affliction remaining = character == null || !character.IsAlive ? null : FindRemaining(character);
        if (remaining == null) {
            SetIconActive(false);
            return;
        }

        if (unitCollider == null) {
            SetIconActive(false);
            return;
        }

        Sprite sprite = SpriteFor(remaining);
        if (sprite == null) {
            SetIconActive(false);
            return;
        }

        SetSprite(sprite);
        SetIconActive(true);
        string turns = remaining.Turns.ToString();
        turnsMesh.text = turns;
        if (turnsShadowMesh != null) {
            turnsShadowMesh.text = turns;
        }

        LayoutTurnsLabel();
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
        iconRenderer.shadowCastingMode = ShadowCastingMode.Off;
        iconRenderer.receiveShadows = false;
        iconRenderer.sortingOrder = 10;
        ScaleIcon();
        CreateTurnsLabel();
        child.SetActive(false);
    }

    void CreateTurnsLabel() {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        turnsShadowMesh = CreateTurnsText("TurnsShadow", font, new Color(0f, 0f, 0f, 0.9f), 9);
        turnsMesh = CreateTurnsText(TurnsName, font, Color.white, 10);
    }

    TextMesh CreateTurnsText(string objectName, Font font, Color color, int sortingOrder) {
        GameObject turnsObject = new GameObject(objectName);
        turnsObject.transform.SetParent(icon, false);
        TextMesh mesh = turnsObject.AddComponent<TextMesh>();
        mesh.anchor = TextAnchor.LowerRight;
        mesh.alignment = TextAlignment.Right;
        mesh.color = color;
        mesh.fontSize = TurnsFontSize;
        mesh.fontStyle = FontStyle.Bold;
        if (font != null) {
            mesh.font = font;
            MeshRenderer meshRenderer = turnsObject.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = font.material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.sortingOrder = sortingOrder;
        }

        return mesh;
    }

    void LayoutTurnsLabel() {
        if (turnsMesh == null || iconRenderer.sprite == null) {
            return;
        }

        float parentScale = icon.localScale.x;
        if (parentScale <= 0f) {
            return;
        }

        float characterSize = TurnsWorldHeight / (TurnsFontSize * 0.1f);
        Vector3 labelScale = Vector3.one / parentScale;
        Bounds spriteBounds = iconRenderer.sprite.bounds;
        Vector3 corner = new Vector3(spriteBounds.max.x, spriteBounds.min.y, -0.01f);
        Vector3 shadowOffset = new Vector3(
            -ShadowWorldOffset / parentScale,
            -ShadowWorldOffset / parentScale,
            0.002f
        );

        ApplyTurnsLayout(turnsMesh.transform, characterSize, labelScale, corner);
        if (turnsShadowMesh != null) {
            turnsShadowMesh.characterSize = characterSize;
            ApplyTurnsLayout(turnsShadowMesh.transform, characterSize, labelScale, corner + shadowOffset);
        }
    }

    static void ApplyTurnsLayout(Transform label, float characterSize, Vector3 labelScale, Vector3 localPosition) {
        label.localScale = labelScale;
        label.localPosition = localPosition;
        TextMesh mesh = label.GetComponent<TextMesh>();
        if (mesh != null) {
            mesh.characterSize = characterSize;
        }
    }

    void SetSprite(Sprite sprite) {
        if (iconRenderer.sprite == sprite) {
            return;
        }

        iconRenderer.sprite = sprite;
        ScaleIcon();
        LayoutTurnsLabel();
    }

    Sprite SpriteFor(Affliction affliction) =>
        affliction is Doom ? doomSprite : burnSprite;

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

    static Affliction FindRemaining(Character character) =>
        character.Afflictions.Count > 0 ? character.Afflictions[0] : null;
}
