using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ShowcaseBatallionSlotController : MonoBehaviour, IPointerClickHandler {
    static readonly Color AllyColor = new Color(0.18f, 0.42f, 0.72f, 0.95f);
    static readonly Color EnemyColor = new Color(0.72f, 0.22f, 0.22f, 0.95f);
    static readonly Color PendingColor = new Color(0.45f, 0.45f, 0.45f, 0.95f);

    [SerializeField]
    Image background;

    [SerializeField]
    Text slotName;

    [SerializeField]
    BattleSide side;

    BatallionSO batallion;

    void Awake() {
        Bind();
    }

    void OnEnable() {
        if (side == BattleSide.Enemy) {
            EnemyBatallionSelection.Changed += OnSelectionChanged;
        } else {
            AllyBatallionSelection.Changed += OnSelectionChanged;
        }

        RefreshColor();
    }

    public void Show(BatallionSO batallion, BattleSide side) {
        Bind();
        this.side = side;
        this.batallion = batallion;
        gameObject.SetActive(true);
        if (slotName != null) {
            slotName.text = batallion != null ? batallion.name : "";
        }

        RefreshColor();
    }

    public void Hide() {
        batallion = null;
        gameObject.SetActive(false);
    }

    public void OnPointerClick(PointerEventData eventData) {
        if (batallion == null) {
            return;
        }

        if (side == BattleSide.Enemy) {
            EnemyBatallionClick.Raise(batallion);
        } else {
            AllyBatallionClick.Raise(batallion);
        }
    }

    void OnDisable() {
        if (side == BattleSide.Enemy) {
            EnemyBatallionSelection.Changed -= OnSelectionChanged;
        } else {
            AllyBatallionSelection.Changed -= OnSelectionChanged;
        }
    }

    void OnSelectionChanged(BatallionSO _) {
        RefreshColor();
    }

    void RefreshColor() {
        if (background == null) {
            return;
        }

        background.color = SlotColor();
    }

    Color SlotColor() {
        BatallionSO selected = side == BattleSide.Enemy
            ? EnemyBatallionSelection.Current
            : AllyBatallionSelection.Current;
        if (batallion != null && batallion == selected) {
            return side == BattleSide.Enemy ? EnemyColor : AllyColor;
        }

        return PendingColor;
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
    }
}