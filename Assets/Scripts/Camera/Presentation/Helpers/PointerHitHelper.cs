using UnityEngine;

public static class PointerHitHelper
{
    public static CharacterController Character(RaycastHit hit)
    {
        if (hit.collider == null)
        {
            return null;
        }

        return hit.collider.GetComponentInParent<CharacterController>();
    }

    public static GridCellController Cell(RaycastHit hit)
    {
        if (hit.collider == null)
        {
            return null;
        }

        return hit.collider.GetComponentInParent<GridCellController>();
    }
}
