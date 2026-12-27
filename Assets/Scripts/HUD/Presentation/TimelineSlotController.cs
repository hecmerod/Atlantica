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

    [SerializeField]
    Text miss;

    Intent intent;
    bool hovered;
    bool createdClicked;
    bool played;
    bool missed;

    void Awake() {
        Bind();
    }

    void OnEnable() {
        CharacterSelection.Changed += OnSelectionChanged;
        IntentResolve.Raised += OnIntentResolve;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        RefreshColor();
    }

    public void Show(Intent intent) {
        Bind();
        bool createdNow = intent != null && !intent.IsPending;
        bool wasCreated = this.intent != null && !this.intent.IsPending;
        if (!createdNow || !wasCreated) {
            createdClicked = false;
        }

        bool sameIntent = this.intent == intent;
        this.intent = intent;
        if (!sameIntent) {
            played = false;
            missed = false;
        }

        gameObject.SetActive(true);
        RefreshColor();
        RefreshMiss();

        if (slotName != null) {
            slotName.text = SlotName(intent);
        }

        RefreshActionLabel();
    }

    public void Hide() {
        intent = null;
        played = false;
        missed = false;
        createdClicked = false;
        RefreshMiss();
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

        if (intent.Side == BattleSide.Ally && !intent.IsPending) {
            createdClicked = true;
        }

        TimelineClick.Raise(intent);
        RefreshColor();
    }

    void OnDisable() {
        CharacterSelection.Changed -= OnSelectionChanged;
        IntentResolve.Raised -= OnIntentResolve;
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
            action.text = HudLocale.Text(ActionKey(intent));
        }
    }

    static string ActionKey(Intent intent) {
        if (intent.IsPending) {
            return "Pending";
        }

        if (intent.Action != null) {
            return intent.Action.NameKey;
        }

        return "Wait";
    }

    void RefreshDetails() {
        TimelineController timeline = GetComponentInParent<TimelineController>();
        Text details = timeline != null ? timeline.Details : null;
        if (intent == null || details == null || intent.Action == null) {
            HideDetails();
            return;
        }

        ActionDetailsPanel.Show(details, intent.Action, timeline.Icons, transform, true);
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

    void OnIntentResolve(Intent resolvedIntent) {
        if (intent != null && resolvedIntent == intent) {
            played = true;
            RefreshColor();
            missed = intent.Action != null && !intent.Action.CanExecute(intent);
            RefreshMiss();
        }
    }

    void RefreshMiss() {
        if (miss == null) {
            return;
        }

        if (missed) {
            Color color = miss.color;
            color.a = 1f;
            miss.color = color;
        }

        miss.gameObject.SetActive(missed);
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
        if (intent.Side == BattleSide.Enemy) {
            color = EnemyColor;
        } else if (!intent.IsPending) {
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

        if (miss == null) {
            Transform child = transform.Find("Miss");
            miss = child != null ? child.GetComponent<Text>() : null;
        }
    }

    static string SlotName(Intent intent) {
        string name = intent.Actor.Id;
        GridCell cell = OccupiedByHelper.FindCell(
            BattleSession.Occupants(intent.Side).All,
            intent.Actor
        );
        if (cell == null) {
            return name;
        }

        return $"{name} ({cell.Row},{cell.Column})";
    }
}
