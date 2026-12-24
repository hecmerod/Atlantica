using UnityEngine;
using UnityEngine.UI;

public static class ActionDetailsPanel {
    public static void Show(
        Text details,
        ActionType type,
        Attack attack,
        Transform host = null,
        bool below = false
    ) {
        if (details == null) {
            return;
        }

        details.text = ActionLocale.Text(type, attack);
        Transform panel = details.transform.parent;
        if (panel == null) {
            return;
        }

        if (host != null) {
            panel.SetParent(host, false);
            RectTransform rect = panel as RectTransform;
            if (rect != null) {
                if (below) {
                    rect.anchorMin = new Vector2(0.5f, 0f);
                    rect.anchorMax = new Vector2(0.5f, 0f);
                    rect.pivot = new Vector2(0.5f, 1f);
                    rect.anchoredPosition = new Vector2(0f, -4f);
                } else {
                    rect.anchorMin = new Vector2(0.5f, 1f);
                    rect.anchorMax = new Vector2(0.5f, 1f);
                    rect.pivot = new Vector2(0.5f, 0f);
                    rect.anchoredPosition = new Vector2(0f, 4f);
                }
            }
        }

        panel.gameObject.SetActive(true);
    }

    public static void Hide(Text details, Transform home = null) {
        if (details == null || details.transform.parent == null) {
            return;
        }

        Transform panel = details.transform.parent;
        if (home != null) {
            panel.SetParent(home, false);
        }

        panel.gameObject.SetActive(false);
    }
}