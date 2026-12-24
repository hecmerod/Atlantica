using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ActionDetailsPanelSetup {
    const string BattleScenePath = "Assets/Scenes/Battle.unity";

    [MenuItem("Atlantica/Setup Action Details Panels")]
    public static void Ensure() {
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(BattleScenePath)) {
            Debug.LogError($"Scene not found: {BattleScenePath}");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single);
        HudController hud = Object.FindFirstObjectByType<HudController>();
        if (hud == null) {
            Debug.LogError("HudController not found in Battle scene.");
            return;
        }

        SerializedObject serializedHud = new SerializedObject(hud);
        Button attackButton = serializedHud.FindProperty("attackButton").objectReferenceValue as Button;
        Button skillButton = serializedHud.FindProperty("skillButton").objectReferenceValue as Button;
        Button moveButton = serializedHud.FindProperty("moveButton").objectReferenceValue as Button;

        Text attackDetails = EnsureButtonPanel(attackButton, ActionType.Attack);
        Text skillDetails = EnsureButtonPanel(skillButton, ActionType.Skill);
        Text moveDetails = EnsureButtonPanel(moveButton, ActionType.Move);

        serializedHud.FindProperty("attackDetails").objectReferenceValue = attackDetails;
        serializedHud.FindProperty("skillDetails").objectReferenceValue = skillDetails;
        serializedHud.FindProperty("moveDetails").objectReferenceValue = moveDetails;
        serializedHud.ApplyModifiedPropertiesWithoutUndo();

        TimelineController timeline = Object.FindFirstObjectByType<TimelineController>();
        if (timeline != null) {
            Transform home = timeline.transform.Find("Timeline");
            if (home == null) {
                home = timeline.transform;
            }

            Text timelineDetails = EnsurePanel(
                home,
                timeline.GetComponentInChildren<Text>(true),
                true
            );
            SerializedObject serializedTimeline = new SerializedObject(timeline);
            serializedTimeline.FindProperty("details").objectReferenceValue = timelineDetails;
            serializedTimeline.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Action details panels set up on Battle scene buttons and timeline.");
    }

    static Text EnsureButtonPanel(Button button, ActionType type) {
        if (button == null) {
            return null;
        }

        ActionButtonController hover = button.GetComponent<ActionButtonController>();
        if (hover == null) {
            hover = button.gameObject.AddComponent<ActionButtonController>();
        }

        hover.Bind(type);
        EditorUtility.SetDirty(hover);
        return EnsurePanel(button.transform, button.GetComponentInChildren<Text>(true), false);
    }

    static Text EnsurePanel(Transform parent, Text fontSource, bool ignoreLayout) {
        Transform existing = parent.Find("Details");
        if (existing != null) {
            Transform label = existing.Find("Text");
            if (label != null) {
                Text text = label.GetComponent<Text>();
                existing.gameObject.SetActive(false);
                return text;
            }
        }

        GameObject panel = new GameObject(
            "Details",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        panel.transform.SetParent(parent, false);
        panel.layer = parent.gameObject.layer;

        if (ignoreLayout) {
            LayoutElement layout = panel.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
        }

        Image image = panel.GetComponent<Image>();
        image.color = new Color(0.12f, 0.12f, 0.14f, 0.92f);
        image.raycastTarget = false;

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 4f);
        rect.sizeDelta = new Vector2(260f, 160f);

        GameObject labelObject = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        labelObject.transform.SetParent(panel.transform, false);
        labelObject.layer = parent.gameObject.layer;

        Text details = labelObject.GetComponent<Text>();
        if (fontSource != null) {
            details.font = fontSource.font;
        }

        details.fontSize = 14;
        details.color = Color.white;
        details.alignment = TextAnchor.UpperLeft;
        details.horizontalOverflow = HorizontalWrapMode.Wrap;
        details.verticalOverflow = VerticalWrapMode.Overflow;
        details.raycastTarget = false;

        RectTransform textRect = details.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(8f, 8f);
        textRect.offsetMax = new Vector2(-8f, -8f);

        panel.SetActive(false);
        Undo.RegisterCreatedObjectUndo(panel, "Create action details panel");
        return details;
    }
}