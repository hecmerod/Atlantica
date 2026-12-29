using UnityEngine;
using UnityEngine.UI;

public class LifeBarController : MonoBehaviour {
    const float Inset = 2f;
    const string IconName = "AfflictionIcon";
    const string TurnsName = "Turns";

    [SerializeField]
    Image fill;

    [SerializeField]
    Text label;

    [SerializeField]
    Sprite burnSprite;

    [SerializeField]
    Sprite doomSprite;

    Image afflictionIcon;
    Text turns;

    void Awake() {
        EnsureOverlay();
    }

    public void Show(Character character) {
        if (character == null) {
            Hide();
            return;
        }

        gameObject.SetActive(true);
        Refresh(character);
    }

    public void Hide() {
        gameObject.SetActive(false);
    }

    public void Refresh(Character character) {
        if (character?.Life != null && fill != null) {
            int max = Mathf.Max(1, character.Life.MaxValue);
            float amount = Mathf.Clamp01((float)character.Life.Current / max);
            RectTransform bar = fill.rectTransform;
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(amount, 1f);
            bar.offsetMin = new Vector2(Inset, Inset);
            bar.offsetMax = new Vector2(-Inset, -Inset);
            if (label != null) {
                label.text = $"{character.Life.Current} / {character.Life.MaxValue}";
            }
        }

        RefreshBurn(character);
    }

    void EnsureOverlay() {
        if (afflictionIcon != null) {
            return;
        }

        GameObject iconObject = new GameObject(IconName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.SetParent(transform, false);
        iconRect.anchorMin = new Vector2(0f, 1f);
        iconRect.anchorMax = new Vector2(0f, 1f);
        iconRect.pivot = new Vector2(0f, 0f);
        iconRect.sizeDelta = new Vector2(32f, 32f);
        iconRect.anchoredPosition = Vector2.zero;
        afflictionIcon = iconObject.GetComponent<Image>();
        afflictionIcon.raycastTarget = false;
        afflictionIcon.preserveAspect = true;

        GameObject turnsObject = new GameObject(TurnsName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        RectTransform turnsRect = turnsObject.GetComponent<RectTransform>();
        turnsRect.SetParent(iconRect, false);
        turnsRect.anchorMin = new Vector2(1f, 0f);
        turnsRect.anchorMax = new Vector2(1f, 0f);
        turnsRect.pivot = new Vector2(1f, 0f);
        turnsRect.sizeDelta = new Vector2(22f, 18f);
        turnsRect.anchoredPosition = Vector2.zero;
        turns = turnsObject.GetComponent<Text>();
        turns.alignment = TextAnchor.LowerRight;
        turns.color = Color.white;
        turns.fontSize = 14;
        turns.fontStyle = FontStyle.Bold;
        turns.horizontalOverflow = HorizontalWrapMode.Overflow;
        turns.verticalOverflow = VerticalWrapMode.Overflow;
        turns.raycastTarget = false;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null) {
            turns.font = font;
        }

        Outline outline = turnsObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        iconObject.SetActive(false);
    }

    void RefreshBurn(Character character) {
        EnsureOverlay();
        Affliction remaining = character == null || !character.IsAlive ? null : FindRemaining(character);
        if (remaining == null) {
            afflictionIcon.gameObject.SetActive(false);
            return;
        }

        Sprite sprite = remaining is Doom ? doomSprite : burnSprite;
        if (sprite == null) {
            afflictionIcon.gameObject.SetActive(false);
            return;
        }

        afflictionIcon.sprite = sprite;
        afflictionIcon.gameObject.SetActive(true);
        turns.text = remaining.Turns.ToString();
    }

    static Affliction FindRemaining(Character character) =>
        character.Afflictions.Count > 0 ? character.Afflictions[0] : null;
}
