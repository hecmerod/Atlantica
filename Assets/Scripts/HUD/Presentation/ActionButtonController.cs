using UnityEngine;
using UnityEngine.EventSystems;

public class ActionButtonController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
    [SerializeField]
    ActionType actionType;

    bool hovered;

    public void Bind(ActionType type) {
        actionType = type;
    }

    public void OnPointerEnter(PointerEventData eventData) {
        hovered = true;
        ActionHover.Set(actionType);
    }

    public void OnPointerExit(PointerEventData eventData) {
        if (!hovered) {
            return;
        }

        hovered = false;
        ActionHover.Clear();
    }

    void OnDisable() {
        if (!hovered) {
            return;
        }

        hovered = false;
        ActionHover.Clear();
    }
}
