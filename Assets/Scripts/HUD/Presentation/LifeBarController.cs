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
        turnsRect.sizeDelta = new Vector2(18f, 16f);
        turnsRect.anchoredPosition = Vector2.zero;
        turns = turnsObject.GetComponent<Text>();
        turns.alignment = TextAnchor.LowerRight;
        turns.color = Color.white;
        turns.fontSize = 12;
        turns.horizontalOverflow = HorizontalWrapMode.Overflow;
        turns.verticalOverflow = VerticalWrapMode.Overflow;
        turns.raycastTarget = false;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (font != null) {
            turns.font = font;
        }

        iconObject.SetActive(false);
    }

    void RefreshBurn(Character character) {
        EnsureOverlay();
        Affliction burn = character == null || !character.IsAlive ? null : FindBurn(character);
        if (burn == null) {
            afflictionIcon.gameObject.SetActive(false);
            return;
        }

        afflictionIcon.sprite = burnSprite;
        afflictionIcon.gameObject.SetActive(true);
        turns.text = burn.Turns.ToString();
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
