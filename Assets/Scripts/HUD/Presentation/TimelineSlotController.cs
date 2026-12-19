using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TimelineSlotController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    static readonly Color AllyColor = new Color(0.18f, 0.42f, 0.72f, 0.95f);
    static readonly Color EnemyColor = new Color(0.72f, 0.22f, 0.22f, 0.95f);
    static readonly Color CreatedColor = new Color(0.22f, 0.62f, 0.32f, 0.95f);
    static readonly Color PendingColor = new Color(0.45f, 0.45f, 0.45f, 0.95f);

    [SerializeField] Image background;
    [SerializeField] Text slotName;
    [SerializeField] Text action;

    Intent intent;
    bool hovered;
    bool createdClicked;

    void Awake()
    {
        Bind();
    }

    void OnEnable()
    {
        CharacterSelection.Changed += OnSelectionChanged;
        RefreshColor();
    }

    public void Show(Intent intent)
    {
        Bind();
        bool createdNow = intent != null && intent.Action != IntentAction.Pending;
        bool wasCreated = this.intent != null && this.intent.Action != IntentAction.Pending;
        if (!createdNow || !wasCreated)
        {
            createdClicked = false;
        }

        this.intent = intent;
        gameObject.SetActive(true);
        RefreshColor();

        if (slotName != null)
        {
            slotName.text = SlotName(intent);
        }

        if (action != null)
        {
            action.text = intent.Action.ToString();
        }
    }

    public void Hide()
    {
        intent = null;
        createdClicked = false;
        if (hovered)
        {
            hovered = false;
            TimelineHover.Clear();
        }

        gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (intent == null)
        {
            return;
        }

        hovered = true;
        TimelineHover.Set(intent);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!hovered)
        {
            return;
        }

        hovered = false;
        TimelineHover.Clear();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (intent == null)
        {
            return;
        }

        if (!intent.IsEnemy && intent.Action != IntentAction.Pending)
        {
            createdClicked = true;
        }

        TimelineClick.Raise(intent);
        RefreshColor();
    }

    void OnDisable()
    {
        CharacterSelection.Changed -= OnSelectionChanged;

        if (!hovered)
        {
            return;
        }

        hovered = false;
        TimelineHover.Clear();
    }

    void OnSelectionChanged(Character character)
    {
        RefreshColor();
    }

    void RefreshColor()
    {
        if (background == null || intent == null)
        {
            return;
        }

        background.color = SlotColor();
    }

    Color SlotColor()
    {
        if (intent.IsEnemy)
        {
            return EnemyColor;
        }

        if (intent.Action != IntentAction.Pending)
        {
            if (createdClicked && CharacterSelection.Current == intent.Actor)
            {
                return AllyColor;
            }

            return CreatedColor;
        }

        if (CharacterSelection.Current == intent.Actor)
        {
            return AllyColor;
        }

        return PendingColor;
    }

    void Bind()
    {
        if (background == null)
        {
            background = GetComponent<Image>();
        }

        if (background != null)
        {
            background.raycastTarget = true;
        }

        if (slotName == null)
        {
            Transform child = transform.Find("Name");
            slotName = child != null ? child.GetComponent<Text>() : null;
        }

        if (action == null)
        {
            Transform child = transform.Find("Action");
            action = child != null ? child.GetComponent<Text>() : null;
        }
    }

    static string SlotName(Intent intent)
    {
        string name = intent.Actor.Id;
        GridCell cell = OccupiedByHelper.FindCell(BattleSession.Occupants(intent.IsEnemy), intent.Actor);
        if (cell == null)
        {
            return name;
        }

        return $"{name} ({cell.Row},{cell.Column})";
    }
}
