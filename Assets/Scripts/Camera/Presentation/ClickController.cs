using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ClickController : MonoBehaviour
{
    Camera view;

    void Awake()
    {
        view = GetComponent<Camera>();
        if (view == null)
        {
            view = Camera.main;
        }
    }

    void Update()
    {
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame)
        {
            return;
        }

        if (IsPointerOverUi())
        {
            return;
        }

        Ray ray = view.ScreenPointToRay(Pointer.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit))
        {
            WorldClick.Raise();
            return;
        }

        CharacterController character = PointerHitHelper.Character(hit);
        if (character != null)
        {
            if (character.Character == null || !character.Character.IsAlive)
            {
                GridCellController deadCell = FindCellView.Find(
                    FindObjectsByType<GridCellController>(),
                    character.Row,
                    character.Column,
                    character.IsEnemy);
                if (deadCell != null)
                {
                    CellClick.Raise(deadCell);
                    return;
                }

                WorldClick.Raise();
                return;
            }

            CharacterClick.Raise(character);
            return;
        }

        GridCellController cell = PointerHitHelper.Cell(hit);
        if (cell != null)
        {
            CellClick.Raise(cell);
            return;
        }

        WorldClick.Raise();
    }

    static bool IsPointerOverUi()
    {
        if (EventSystem.current == null || Pointer.current == null)
        {
            return false;
        }

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = Pointer.current.position.ReadValue()
        };
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }
}
