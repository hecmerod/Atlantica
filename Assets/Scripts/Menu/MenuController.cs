using System.Collections.Generic;
using Unity.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class MenuController : MonoBehaviour {
    static readonly Color BackgroundColor = new Color(0.02f, 0.02f, 0.03f, 0.72f);
    static readonly Color PanelColor = new Color(0.08f, 0.08f, 0.1f, 0.96f);
    static readonly Color ButtonColor = new Color(0.16f, 0.16f, 0.2f, 1f);
    static readonly Color SelectedColor = new Color(0.18f, 0.42f, 0.72f, 0.95f);
    static readonly Color TextColor = Color.white;

    readonly List<LanguageOption> languageOptions = new List<LanguageOption>();

    Font font;
    GameObject menuRoot;
    Text title;
    Text languageLabel;
    Text closeLabel;

    void Awake() {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        BuildUi();
        Refresh();
        Hide();
    }

    void OnDestroy() {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    void OnLocaleChanged(Locale _) {
        Refresh();
    }

    sealed class LanguageOption {
        public Locale Locale;
        public Image Background;
        public Text Label;
    }

    public void Show() {
        if (menuRoot != null) {
            menuRoot.SetActive(true);
        }

        Refresh();
    }

    public void Hide() {
        if (menuRoot != null) {
            menuRoot.SetActive(false);
        }
    }

    void BuildUi() {
        menuRoot = new GameObject("MenuRoot");
        menuRoot.transform.SetParent(transform, false);

        GameObject eventSystemObject = new GameObject("MenuEventSystem");
        eventSystemObject.transform.SetParent(menuRoot.transform, false);
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();

        GameObject canvasObject = new GameObject(
            "MenuCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );
        canvasObject.transform.SetParent(menuRoot.transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform background = CreateRect("Background", canvasObject.transform, typeof(Image));
        background.GetComponent<Image>().color = BackgroundColor;
        Stretch(background);

        RectTransform panel = CreateRect(
            "Panel",
            canvasObject.transform,
            typeof(Image),
            typeof(VerticalLayoutGroup)
        );
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(560f, 540f);
        panel.anchoredPosition = Vector2.zero;
        panel.GetComponent<Image>().color = PanelColor;

        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(36, 36, 32, 32);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        title = CreateText(panel, "Title", 42, FontStyle.Bold, 64f);
        languageLabel = CreateText(panel, "LanguageLabel", 24, FontStyle.Normal, 36f);

        IReadOnlyList<Locale> locales =
            LocalizationSettings.Instance != null
                ? LocalizationSettings.Instance.AvailableLocales
                : null;
        if (locales != null) {
            for (int i = 0; i < locales.Count; i++) {
                AddLanguageButton(panel, locales[i]);
            }
        }

        Button closeButton = CreateButton(panel, "CloseButton", out closeLabel);
        closeButton.onClick.AddListener(MenuShortcut.CloseMenu);
    }

    void AddLanguageButton(Transform parent, Locale locale) {
        if (locale == null) {
            return;
        }

        Button button = CreateButton(parent, $"Language_{locale.Code}", out Text label);
        button.onClick.AddListener(() => SelectLanguage(locale));
        languageOptions.Add(
            new LanguageOption {
                Locale = locale,
                Background = button.image,
                Label = label,
            }
        );
    }

    void SelectLanguage(Locale locale) {
        LocalizationSettings.SelectedLocale = locale;
        Refresh();
    }

    void Refresh() {
        SetText(title, MenuLocale.Text("Title"));
        SetText(languageLabel, MenuLocale.Text("Language"));
        SetText(closeLabel, MenuLocale.Text("Close"));

        Locale selected = LocalizationSettings.SelectedLocale;
        string selectedCode = selected != null ? selected.Code : "";

        for (int i = 0; i < languageOptions.Count; i++) {
            LanguageOption option = languageOptions[i];
            string label = MenuLocale.Text($"Locale.{option.Locale.Code}");
            if (string.IsNullOrEmpty(label)) {
                label = option.Locale.LocaleName;
            }

            SetText(option.Label, label);
            option.Background.color =
                option.Locale.Code == selectedCode ? SelectedColor : ButtonColor;
        }
    }

    static void SetText(Text label, string text) {
        if (label != null && !string.IsNullOrEmpty(text)) {
            label.text = text;
        }
    }

    Button CreateButton(Transform parent, string name, out Text label) {
        RectTransform root = CreateRect(name, parent, typeof(Image), typeof(Button));
        Image image = root.GetComponent<Image>();
        image.color = ButtonColor;

        Button button = root.GetComponent<Button>();
        button.targetGraphic = image;

        LayoutElement element = root.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = 56f;
        element.minHeight = 56f;

        label = CreateLabel(root, "Text", 26, FontStyle.Normal);
        Stretch(label.rectTransform);
        return button;
    }

    Text CreateText(Transform parent, string name, int size, FontStyle style, float height) {
        Text text = CreateLabel(parent, name, size, style);
        LayoutElement element = text.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;
        return text;
    }

    Text CreateLabel(Transform parent, string name, int size, FontStyle style) {
        RectTransform rect = CreateRect(name, parent, typeof(Text));
        Text text = rect.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = TextColor;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    static RectTransform CreateRect(string name, Transform parent, params System.Type[] components) {
        GameObject host = new GameObject(name, typeof(RectTransform));
        host.transform.SetParent(parent, false);
        for (int i = 0; i < components.Length; i++) {
            host.AddComponent(components[i]);
        }

        return host.GetComponent<RectTransform>();
    }

    static void Stretch(RectTransform rect) {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
