using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ClickController : MonoBehaviour {
    Camera view;

    void Awake() {
        view = Camera.main;
    }

    void Update() {
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame)
            return;

        if (IsPointerOverUi())
            return;

        Ray ray = view.ScreenPointToRay(Pointer.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit)) {
            WorldClick.Raise();
            return;
        }

        if (HandleCharacter(hit))
            return;
        if (HandleCell(hit))
            return;

        WorldClick.Raise();
    }

    bool HandleCharacter(RaycastHit hit) {
        CharacterController character = PointerHitHelper.Character(hit);
        if (character == null)
            return false;

        if (!character.Character.IsAlive) {
            GridCellController cell = FindCellView.Find(
                FindObjectsByType<GridCellController>(),
                character.Row,
                character.Column,
                character.IsEnemy
            );
            if (cell != null) {
                CellClick.Raise(cell);
                return true;
            }

            WorldClick.Raise();
            return true;
        }

        CharacterClick.Raise(character);
        return true;
    }

    bool HandleCell(RaycastHit hit) {
        GridCellController cell = PointerHitHelper.Cell(hit);
        if (cell == null)
            return false;

        CellClick.Raise(cell);
        return true;
    }

    static bool IsPointerOverUi() {
        if (EventSystem.current == null || Pointer.current == null)
            return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current) {
            position = Pointer.current.position.ReadValue(),
        };
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }
}
