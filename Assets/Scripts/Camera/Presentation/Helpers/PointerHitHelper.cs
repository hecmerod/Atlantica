using UnityEngine;

public static class PointerHitHelper
{
    public static CharacterController Character(RaycastHit hit) 
        => hit.collider == null ? null : hit.collider.GetComponentInParent<CharacterController>();
    public static GridCellController Cell(RaycastHit hit) 
        => hit.collider == null ? null : hit.collider.GetComponentInParent<GridCellController>();
}
