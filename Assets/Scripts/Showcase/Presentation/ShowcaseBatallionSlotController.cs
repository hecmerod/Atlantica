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
    bool isEnemy;

    BatallionSO batallion;

    void Awake() {
        Bind();
    }

    void OnEnable() {
        if (isEnemy) {
            EnemyBatallionSelection.Changed += OnSelectionChanged;
        } else {
            AllyBatallionSelection.Changed += OnSelectionChanged;
        }

        RefreshColor();
    }

    public void Show(BatallionSO batallion, bool isEnemy) {
        Bind();
        this.isEnemy = isEnemy;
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

        if (isEnemy) {
            EnemyBatallionClick.Raise(batallion);
        } else {
            AllyBatallionClick.Raise(batallion);
        }
    }

    void OnDisable() {
        if (isEnemy) {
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
        BatallionSO selected = isEnemy
            ? EnemyBatallionSelection.Current
            : AllyBatallionSelection.Current;
        if (batallion != null && batallion == selected) {
            return isEnemy ? EnemyColor : AllyColor;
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
