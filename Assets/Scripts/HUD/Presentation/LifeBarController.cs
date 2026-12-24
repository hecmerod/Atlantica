using UnityEngine;
using UnityEngine.UI;

public class LifeBarController : MonoBehaviour {
    const float Inset = 2f;

    [SerializeField]
    Image fill;

    [SerializeField]
    Text label;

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
        if (character?.Life == null || fill == null) {
            return;
        }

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
}