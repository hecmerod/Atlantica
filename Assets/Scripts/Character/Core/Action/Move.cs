using System;
using UnityEngine;

[Serializable]
public class Move : Action
{
    public virtual void Execute(GridCell target)
    {
        Debug.Log("Move executed");
    }
}
