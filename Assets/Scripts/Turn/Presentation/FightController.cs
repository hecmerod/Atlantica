using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[NoAutoStaticsCleanup]
public partial class FightController : MonoBehaviour {
    [SerializeField]
    Button fightButton;

    bool resolving;

    public static bool IsFighting { get; private set; }
    public static event Action<IReadOnlyList<Intent>> Changed;

    public static bool IsReady {
        get {
            if (IsFighting || BattleSession.Intents.Count == 0) {
                return false;
            }

            foreach (Intent intent in BattleSession.Intents) {
                if (intent.IsPending) {
                    return false;
                }
            }

            return true;
        }
    }

    void Awake() {
        if (fightButton != null) {
            fightButton.onClick.AddListener(FightClick.Raise);
            fightButton.gameObject.SetActive(false);
        }
    }

    void OnEnable() {
        Changed += OnTurnChanged;
        BattleStart.Raised += Begin;
        TurnBegin.Raised += Begin;
        CellClick.Raised += OnCellClick;
        CharacterClick.Raised += OnCharacterClick;
        FightClick.Raised += OnFight;
        IntentResolve.Raised += OnIntentResolve;
        PresentationEnd.Raised += OnPresentationEnd;
        Refresh();
    }

    void OnDisable() {
        Changed -= OnTurnChanged;
        BattleStart.Raised -= Begin;
        TurnBegin.Raised -= Begin;
        CellClick.Raised -= OnCellClick;
        CharacterClick.Raised -= OnCharacterClick;
        FightClick.Raised -= OnFight;
        IntentResolve.Raised -= OnIntentResolve;
        PresentationEnd.Raised -= OnPresentationEnd;
    }

    public static void Begin() {
        BattleSession.ClearIntents();
        IsFighting = false;

        if (BattleSession.Allies?.Characters == null || BattleSession.Enemies?.Characters == null) {
            Changed?.Invoke(BattleSession.Intents);
            return;
        }

        List<Intent> next = new List<Intent>();
        foreach (Character character in BattleSession.Allies.Characters) {
            if (character == null || !character.IsAlive) {
                continue;
            }

            next.Add(new IdleIntent(character));
        }

        next.AddRange(Brain.Decide());
        BattleSession.SetIntents(next);
        Changed?.Invoke(BattleSession.Intents);
    }

    static void SetIntent(Intent intent) {
        if (IsFighting || intent?.Actor == null || !intent.Actor.IsAlive) {
            return;
        }

        if (BattleSession.ReplaceIntent(intent)) {
            Changed?.Invoke(BattleSession.Intents);
        }
    }

    static void TryAssign(GridCell cell, bool isEnemy) {
        if (
            IsFighting
            || !ActionTargets.IsActive
            || cell == null
            || ActionTargets.Actor == null
            || ActionTargets.Action == null
        ) {
            return;
        }

        if (!ActionTargets.Contains(cell, isEnemy)) {
            return;
        }

        if (!ActionTargets.Action.LegalCells(ActionTargets.Actor).Contains(cell)) {
            return;
        }

        SetIntent(ActionTargets.Action.Plan(ActionTargets.Actor, cell));
        ActionTargets.Clear();
    }

    void OnCellClick(GridCellController cell) {
        if (cell?.Cell == null) {
            return;
        }

        if (!ActionTargets.IsActive || !ActionTargets.Contains(cell.Cell, cell.IsEnemy)) {
            return;
        }

        TryAssign(cell.Cell, cell.IsEnemy);
        CellClick.Consume();
    }

    void OnCharacterClick(CharacterController view) {
        if (view != null && (view.Character == null || !view.Character.IsAlive)) {
            return;
        }

        if (view?.Character == null || !ActionTargets.IsActive) {
            return;
        }

        GridCell targetCell = OccupiedByHelper.FindCell(
            BattleSession.Occupants(view.IsEnemy),
            view.Character
        );
        if (targetCell == null || !ActionTargets.Contains(targetCell, view.IsEnemy)) {
            return;
        }

        TryAssign(targetCell, view.IsEnemy);
        CharacterClick.Consume();
    }

    void OnTurnChanged(IReadOnlyList<Intent> _) {
        Refresh();
    }

    void OnFight() {
        if (resolving || !IsReady) {
            return;
        }

        resolving = true;
        IsFighting = true;
        Changed?.Invoke(BattleSession.Intents);
        Refresh();
        FightBegin.Raise();
        IntentPreview.Clear();
        FightPresent.Raise();
    }

    void OnPresentationEnd() {
        if (!resolving) {
            return;
        }

        IntentPreview.Clear();
        IsFighting = false;
        resolving = false;
        FightEnd.Raise();

        if (HasLiving(BattleSession.Allies) && HasLiving(BattleSession.Enemies)) {
            TurnBegin.Raise();
        } else {
            Refresh();
        }
    }

    void OnIntentResolve(Intent intent) {
        Execute(intent);
        ClearDead();
    }

    static void Execute(Intent intent) {
        if (intent?.Actor == null || !intent.Actor.IsAlive) {
            return;
        }

        if (intent.Action == null) {
            return;
        }

        Character[,] own = BattleSession.Occupants(intent.IsEnemy);
        GridCell origin = null;
        GridCell destination = intent.Cell;
        if (intent.Action is Move) {
            origin = OccupiedByHelper.FindCell(own, intent.Actor);
        }

        bool applied = intent.Action.Execute(intent);
        if (intent.Action is Move && applied) {
            Grid grid = intent.IsEnemy ? BattleSession.EnemyGrid : BattleSession.AllyGrid;
            RefreshViews(intent.IsEnemy, grid, own, origin, destination);
        }
    }

    static void RefreshViews(
        bool isEnemy,
        Grid grid,
        Character[,] occupants,
        GridCell origin,
        GridCell destination
    ) {
        if (grid == null || occupants == null) {
            return;
        }

        CharacterController[] views = FindObjectsByType<CharacterController>();
        for (int row = 0; row < occupants.GetLength(0); row++) {
            for (int column = 0; column < occupants.GetLength(1); column++) {
                Character character = occupants[row, column];
                if (character == null || !character.IsAlive) {
                    continue;
                }

                foreach (CharacterController view in views) {
                    if (view.Character != character || view.IsEnemy != isEnemy) {
                        continue;
                    }

                    Vector3 position = GridHelper.GetStandPosition(grid, row, column, isEnemy);
                    view.Place(row, column, position);
                    break;
                }
            }
        }

        if (
            origin == null
            || destination == null
            || OccupiedByHelper.Get(occupants, origin.Row, origin.Column) != null
        ) {
            return;
        }

        CharacterController[] corpses = FindCharacterView.FindAllDeadAtCell(
            views,
            destination.Row,
            destination.Column,
            isEnemy
        );
        Vector3 originPosition = GridHelper.GetStandPosition(
            grid,
            origin.Row,
            origin.Column,
            isEnemy
        );
        foreach (CharacterController corpse in corpses) {
            if (corpse != null) {
                corpse.Place(origin.Row, origin.Column, originPosition);
            }
        }
    }

    void Refresh() {
        if (fightButton != null) {
            fightButton.gameObject.SetActive(
                IsReady && HasLiving(BattleSession.Allies) && HasLiving(BattleSession.Enemies)
            );
        }
    }

    static void ClearDead() {
        ClearDead(false);
        ClearDead(true);
    }

    static void ClearDead(bool isEnemy) {
        Grid grid = isEnemy ? BattleSession.EnemyGrid : BattleSession.AllyGrid;
        Character[,] occupants = BattleSession.Occupants(isEnemy);
        if (grid == null) {
            return;
        }

        for (int row = 0; row < grid.rows; row++) {
            for (int column = 0; column < grid.columns; column++) {
                Character character = OccupiedByHelper.Get(occupants, row, column);
                if (character != null && !character.IsAlive) {
                    occupants[row, column] = null;
                }
            }
        }
    }

    static bool HasLiving(Batallion batallion) {
        if (batallion?.Characters == null) {
            return false;
        }

        foreach (Character character in batallion.Characters) {
            if (character != null && character.IsAlive) {
                return true;
            }
        }

        return false;
    }
}
