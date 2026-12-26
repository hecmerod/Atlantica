using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class ActionDetailsPanel {
    public static void Show(
        Text details,
        Action action,
        List<ActionIcon> icons,
        Transform host = null,
        bool below = false
    ) {
        if (details == null) {
            return;
        }

        details.text = ActionLocale.Body(action);
        Transform panel = details.transform.parent;
        if (panel == null) {
            return;
        }

        Transform titleTransform = panel.Find("Title");
        Text title = titleTransform != null ? titleTransform.GetComponent<Text>() : null;
        if (title != null) {
            title.text = ActionLocale.Title(action);
        }

        Transform iconTransform = panel.Find("Icon");
        Image icon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
        if (icon != null) {
            Sprite sprite = FindActionIcon.Find(action, icons);
            icon.sprite = sprite;
            iconTransform.gameObject.SetActive(sprite != null);
        }

        if (host != null && below) {
            panel.SetParent(host, false);
            RectTransform rect = panel as RectTransform;
            if (rect != null) {
                rect.anchorMin = new Vector2(0.5f, 0f);
                rect.anchorMax = new Vector2(0.5f, 0f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -4f);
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
