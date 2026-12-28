using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class LevelUpController : MonoBehaviour {
    const float VfxDuration = 1.06f;
    static readonly Color BackgroundColor = new Color(0.02f, 0.02f, 0.03f, 0.72f);
    static readonly Color CardColor = new Color(0.16f, 0.16f, 0.2f, 1f);

    readonly Queue<LevelChanged.Change> queued = new Queue<LevelChanged.Change>();

    GameObject overlayRoot;
    EventSystem overlayEventSystem;
    Coroutine presentingRoutine;
    LevelChanged.Change current;
    bool presenting;
    bool holdsPause;

    public static bool IsPresenting { get; private set; }

    public bool HasQueued => queued.Count > 0 || presenting;

    public float VfxReadyTime { get; private set; }

    void Awake() {
        BuildUi();
        HideOverlay();
    }

    void OnEnable() {
        LevelChanged.Raised += OnLevelChanged;
        LevelUpCardClick.Raised += OnCardClick;
        BattleStart.Raised += OnBattleStart;
    }

    void OnDisable() {
        LevelChanged.Raised -= OnLevelChanged;
        LevelUpCardClick.Raised -= OnCardClick;
        BattleStart.Raised -= OnBattleStart;
        StopPresentation();
        queued.Clear();
    }

    void OnLevelChanged(LevelChanged.Change change) {
        queued.Enqueue(change);
    }

    void OnBattleStart() {
        queued.Clear();
        StopPresentation();
    }

    void OnCardClick(int _) {
        if (!IsPresenting) {
            return;
        }

        HideOverlay();
        IsPresenting = false;
        presenting = false;
        if (holdsPause) {
            holdsPause = false;
            ScenePause.Resume();
        }

        if (queued.Count > 0) {
            TryShowNext();
        }
    }

    public void TryShowNext() {
        if (presenting || queued.Count == 0) {
            return;
        }

        current = queued.Dequeue();
        presenting = true;
        presentingRoutine = StartCoroutine(PresentCurrent());
    }

    IEnumerator PresentCurrent() {
        LevelUpPresent.Raise(current.Character, current.Level);

        bool hasView = HasCharacterView(current.Character);
        VfxReadyTime = hasView ? Time.time + VfxDuration : Time.time;
        while (Time.time < VfxReadyTime) {
            yield return null;
        }

        if (!presenting) {
            presentingRoutine = null;
            yield break;
        }

        ScenePause.Pause();
        holdsPause = true;
        IsPresenting = true;
        ShowOverlay();
        presentingRoutine = null;
    }

    static bool HasCharacterView(Character character) {
        if (character == null) {
            return false;
        }

        CharacterController[] views = FindObjectsByType<CharacterController>();
        return FindCharacterView.Find(views, character, character.Side()) != null;
    }

    void StopPresentation() {
        if (presentingRoutine != null) {
            StopCoroutine(presentingRoutine);
            presentingRoutine = null;
        }

        HideOverlay();
        presenting = false;
        IsPresenting = false;
        if (holdsPause) {
            holdsPause = false;
            ScenePause.Resume();
        }
    }

    void ShowOverlay() {
        if (overlayRoot != null) {
            overlayRoot.SetActive(true);
        }

        if (overlayEventSystem != null) {
            overlayEventSystem.enabled = true;
        }
    }

    void HideOverlay() {
        if (overlayEventSystem != null) {
            overlayEventSystem.enabled = false;
        }

        if (overlayRoot != null) {
            overlayRoot.SetActive(false);
        }
    }

    void BuildUi() {
        overlayRoot = new GameObject("LevelUpRoot");
        overlayRoot.transform.SetParent(transform, false);

        GameObject eventSystemObject = new GameObject("LevelUpEventSystem");
        eventSystemObject.transform.SetParent(overlayRoot.transform, false);
        overlayEventSystem = eventSystemObject.AddComponent<EventSystem>();
        overlayEventSystem.enabled = false;
        eventSystemObject.AddComponent<InputSystemUIInputModule>();

        GameObject canvasObject = new GameObject(
            "LevelUpCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );
        canvasObject.transform.SetParent(overlayRoot.transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform background = CreateRect("Background", canvasObject.transform, typeof(Image));
        background.GetComponent<Image>().color = BackgroundColor;
        Stretch(background);

        RectTransform row = CreateRect(
            "Cards",
            canvasObject.transform,
            typeof(HorizontalLayoutGroup)
        );
        row.anchorMin = new Vector2(0.5f, 0.5f);
        row.anchorMax = new Vector2(0.5f, 0.5f);
        row.pivot = new Vector2(0.5f, 0.5f);
        row.sizeDelta = new Vector2(980f, 420f);
        row.anchoredPosition = Vector2.zero;

        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 28f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        for (int i = 0; i < 3; i++) {
            CreateCard(row, i);
        }
    }

    void CreateCard(Transform parent, int index) {
        RectTransform root = CreateRect($"Card_{index}", parent, typeof(Image), typeof(Button));
        Image image = root.GetComponent<Image>();
        image.color = CardColor;

        Button button = root.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => LevelUpCardClick.Raise(index));

        LayoutElement element = root.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = 280f;
        element.preferredHeight = 400f;
        element.minWidth = 220f;
        element.minHeight = 320f;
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
