using System.Collections.Generic;
using Unity.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ActionButtonController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
    static readonly Color IdleColor = new Color(0.12f, 0.12f, 0.14f, 0.92f);
    static readonly Color OpponentColor = Color.red;
    static readonly Color OwnColor = new Color(0.30f, 0.50f, 0.30f, 1f);

    [SerializeField]
    Text label;

    [SerializeField]
    Text details;

    [SerializeField]
    List<ActionIcon> icons;

    Action action;
    Character actor;
    Button button;
    bool hovered;

    public Action Action => action;

    void Awake() {
        button = GetComponent<Button>();
        if (button != null) {
            button.onClick.AddListener(OnClick);
        }
    }

    void OnEnable() {
        ActionTargets.Changed += OnTargetsChanged;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        RefreshLabel();
        RefreshHighlight();
    }

    void OnDisable() {
        ActionTargets.Changed -= OnTargetsChanged;
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        EndGuardButtonPreviewIfNeeded();
        HideDetails();
        hovered = false;
    }

    public void Show(Action next, Character owner) {
        action = next;
        actor = owner;
        gameObject.SetActive(true);
        RefreshLabel();
        RefreshHighlight();
    }

    public void Hide() {
        EndGuardButtonPreviewIfNeeded();
        action = null;
        actor = null;
        HideDetails();
        hovered = false;
        gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData) {
        hovered = true;
        if (action != null) {
            ActionDetailsPanel.Show(details, action, icons);
            ShowGuardPreviewIfNeeded();
        }
    }

    public void OnPointerExit(PointerEventData eventData) {
        if (!hovered) {
            return;
        }

        bool guardPreview = action is Guard;
        hovered = false;
        HideDetails();
        if (guardPreview) {
            EndGuardButtonPreview();
        }
    }

    void OnClick() {
        if (action != null) {
            ActionClick.Raise(action);
        }
    }

    void OnTargetsChanged(System.Collections.Generic.IReadOnlyList<GridCell> _) {
        RefreshHighlight();
    }

    void OnLocaleChanged(Locale _) {
        RefreshLabel();
        if (hovered && action != null) {
            ActionDetailsPanel.Show(details, action, icons);
        }
    }

    void RefreshLabel() {
        if (label != null && action != null) {
            string text = HudLocale.Text(action.NameKey);
            if (!string.IsNullOrEmpty(text)) {
                label.text = text;
            }
        }
    }

    void RefreshHighlight() {
        if (button == null || button.image == null) {
            return;
        }

        if (action != null && ActionTargets.Action == action) {
            button.image.color = action is Attack ? OpponentColor : OwnColor;
            return;
        }

        button.image.color = IdleColor;
    }

    void HideDetails() {
        ActionDetailsPanel.Hide(details);
    }

    void ShowGuardPreviewIfNeeded() {
        if (action is not Guard guard || actor == null || !actor.IsAlive) {
            return;
        }

        List<GridCell> legal = guard.LegalCells(actor);
        if (legal.Count != 1) {
            return;
        }

        IntentPreview.Show(guard.Plan(actor, legal[0]));
    }

    void EndGuardButtonPreviewIfNeeded() {
        if (!hovered || action is not Guard) {
            return;
        }

        EndGuardButtonPreview();
    }

    static void EndGuardButtonPreview() {
        if (TimelineHover.Current != null) {
            IntentPreview.Show(TimelineHover.Current);
            return;
        }

        IntentPreview.Clear();
    }
}
