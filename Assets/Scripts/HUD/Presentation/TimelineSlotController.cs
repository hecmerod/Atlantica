using Unity.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TimelineSlotController
    : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerClickHandler {
    static readonly Color AllyColor = new Color(0.18f, 0.42f, 0.72f, 0.95f);
    static readonly Color EnemyColor = new Color(0.72f, 0.22f, 0.22f, 0.95f);
    static readonly Color CreatedColor = new Color(0.22f, 0.62f, 0.32f, 0.95f);
    static readonly Color PendingColor = new Color(0.45f, 0.45f, 0.45f, 0.95f);
    const float PlayedAlpha = 0.45f;

    [SerializeField]
    Image background;

    [SerializeField]
    Text slotName;

    [SerializeField]
    Text action;

    Intent intent;
    bool hovered;
    bool createdClicked;
    bool played;

    void Awake() {
        Bind();
    }

    void OnEnable() {
        CharacterSelection.Changed += OnSelectionChanged;
        IntentPlay.Raised += OnIntentPlay;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        RefreshColor();
    }

    public void Show(Intent intent) {
        Bind();
        bool createdNow = intent != null && intent.IntentAction != IntentAction.Pending;
        bool wasCreated = this.intent != null && this.intent.IntentAction != IntentAction.Pending;
        if (!createdNow || !wasCreated) {
            createdClicked = false;
        }

        this.intent = intent;
        played = false;
        gameObject.SetActive(true);
        RefreshColor();

        if (slotName != null) {
            slotName.text = SlotName(intent);
        }

        RefreshActionLabel();
    }

    public void Hide() {
        intent = null;
        played = false;
        createdClicked = false;
        HideDetails();
        if (hovered) {
            hovered = false;
            TimelineHover.Clear();
        }

        gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData) {
        if (intent == null) {
            return;
        }

        hovered = true;
        TimelineHover.Set(intent);
        RefreshDetails();
    }

    public void OnPointerExit(PointerEventData eventData) {
        if (!hovered) {
            return;
        }

        hovered = false;
        HideDetails();
        TimelineHover.Clear();
    }

    public void OnPointerClick(PointerEventData eventData) {
        if (intent == null) {
            return;
        }

        if (!intent.IsEnemy && intent.IntentAction != IntentAction.Pending) {
            createdClicked = true;
        }

        TimelineClick.Raise(intent);
        RefreshColor();
    }

    void OnDisable() {
        CharacterSelection.Changed -= OnSelectionChanged;
        IntentPlay.Raised -= OnIntentPlay;
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        if (!hovered) {
            return;
        }

        hovered = false;
        HideDetails();
        TimelineHover.Clear();
    }

    void OnLocaleChanged(Locale _) {
        RefreshActionLabel();
        if (hovered) {
            RefreshDetails();
        }
    }

    void RefreshActionLabel() {
        if (action != null && intent != null) {
            action.text = HudLocale.Text(intent.IntentAction);
        }
    }

    void RefreshDetails() {
        TimelineController timeline = GetComponentInParent<TimelineController>();
        Text details = timeline != null ? timeline.Details : null;
        if (intent == null || details == null) {
            HideDetails();
            return;
        }

        if (!ActionLocale.TryType(intent.IntentAction, out ActionType type)) {
            HideDetails();
            return;
        }

        Attack attack = type == ActionType.Attack ? intent.Actor?.Attack : null;
        ActionDetailsPanel.Show(details, type, attack, transform, true);
    }

    void HideDetails() {
        TimelineController timeline = GetComponentInParent<TimelineController>();
        if (timeline == null) {
            return;
        }

        ActionDetailsPanel.Hide(timeline.Details, timeline.DetailsHome);
    }

    void OnSelectionChanged(Character character) {
        RefreshColor();
    }

    void OnIntentPlay(Intent playedIntent) {
        if (intent != null && playedIntent == intent) {
            played = true;
            RefreshColor();
        }
    }

    void RefreshColor() {
        if (background == null || intent == null) {
            return;
        }

        background.color = SlotColor();

        float textAlpha = played ? PlayedAlpha : 1f;
        if (slotName != null) {
            Color nameColor = slotName.color;
            nameColor.a = textAlpha;
            slotName.color = nameColor;
        }

        if (action != null) {
            Color actionColor = action.color;
            actionColor.a = textAlpha;
            action.color = actionColor;
        }
    }

    Color SlotColor() {
        Color color;
        if (intent.IsEnemy) {
            color = EnemyColor;
        } else if (intent.IntentAction != IntentAction.Pending) {
            if (createdClicked && CharacterSelection.Current == intent.Actor) {
                color = AllyColor;
            } else {
                color = CreatedColor;
            }
        } else if (CharacterSelection.Current == intent.Actor) {
            color = AllyColor;
        } else {
            color = PendingColor;
        }

        if (played) {
            color.a = PlayedAlpha;
        }

        return color;
    }

    void Bind() {
        if (background == null) {
            background = GetComponent<Image>();
        }

        if (background != null) {
            background.raycastTarget = true;
        }

        if (slotName == null) {
            Transform child = transform.Find("Name");
            slotName = child != null ? child.GetComponent<Text>() : null;
        }

        if (action == null) {
            Transform child = transform.Find("Action");
            action = child != null ? child.GetComponent<Text>() : null;
        }
    }

    static string SlotName(Intent intent) {
        string name = intent.Actor.Id;
        GridCell cell = OccupiedByHelper.FindCell(
            BattleSession.Occupants(intent.IsEnemy),
            intent.Actor
        );
        if (cell == null) {
            return name;
        }

        return $"{name} ({cell.Row},{cell.Column})";
    }
}
