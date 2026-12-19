using UnityEngine;
using UnityEngine.InputSystem;

public class HoverController : MonoBehaviour
{
    Camera view;
    GridCellController current;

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
        GridCellController next = FindHovered();
        if (next == current)
        {
            return;
        }

        current = next;
        if (current != null)
        {
            CellHover.Set(current);
            return;
        }

        CellHover.Clear();
    }

    void OnDisable()
    {
        current = null;
        CellHover.Clear();
    }

    GridCellController FindHovered()
    {
        if (view == null || Pointer.current == null)
        {
            return null;
        }

        Ray ray = view.ScreenPointToRay(Pointer.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit))
        {
            return null;
        }

        CharacterController character = PointerHitHelper.Character(hit);
        if (character != null)
        {
            return FindCellView.Find(FindObjectsByType<GridCellController>(), character.Row, character.Column, character.IsEnemy);
        }

        return PointerHitHelper.Cell(hit);
    }
}
