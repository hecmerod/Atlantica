using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public abstract class Action {
    [SerializeField]
    string nameKey;

    public string NameKey => string.IsNullOrEmpty(nameKey) ? DefaultNameKey : nameKey;
    protected abstract string DefaultNameKey { get; }

    public abstract List<GridCell> LegalCells(Character actor);
    public virtual Intent Plan(Character actor, GridCell cell, BattleSide side) =>
        Plan(actor, cell);
    public abstract Intent Plan(Character actor, GridCell cell);
    public abstract bool CanExecute(Intent intent);
    public abstract bool Execute(Intent intent);

    public bool TargetsEnemyGrid(Character actor) => (this is Attack) != (actor is Enemy);
}
