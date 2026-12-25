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
                if (intent.Action == IntentAction.Pending) {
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

        int order = 0;
        foreach (Character character in BattleSession.Allies.Characters) {
            if (character == null || !character.IsAlive) {
                continue;
            }

            BattleSession.AddIntent(new Intent(character, IntentAction.Pending, false, order));
            order++;
        }

        foreach (Character character in BattleSession.Enemies.Characters) {
            if (character == null || !character.IsAlive) {
                continue;
            }

            BattleSession.AddIntent(Brain.Decide(character, order));
            order++;
        }

        BattleSession.SortIntents();
        Changed?.Invoke(BattleSession.Intents);
    }

    static void SetAttack(Character actor, GridCell targetCell) {
        Character target =
            targetCell == null
                ? null
                : OccupiedByHelper.Get(
                    BattleSession.EnemyOccupants,
                    targetCell.Row,
                    targetCell.Column
                );

        if (IsFighting || actor == null || !actor.IsAlive || target == null || !target.IsAlive) {
            return;
        }

        for (int i = 0; i < BattleSession.Intents.Count; i++) {
            Intent current = BattleSession.Intents[i];
            if (current.IsEnemy || current.Actor != actor) {
                continue;
            }

            if (
                BattleSession.ReplaceAllyIntent(
                    actor,
                    new Intent(actor, IntentAction.Attack, false, current.Order, target, targetCell)
                )
            ) {
                Changed?.Invoke(BattleSession.Intents);
            }

            return;
        }
    }

    static void SetMove(Character actor, GridCell destination) {
        if (IsFighting || actor == null || !actor.IsAlive || destination == null) {
            return;
        }

        for (int i = 0; i < BattleSession.Intents.Count; i++) {
            Intent current = BattleSession.Intents[i];
            if (current.IsEnemy || current.Actor != actor) {
                continue;
            }

            if (
                BattleSession.ReplaceAllyIntent(
                    actor,
                    new Intent(actor, IntentAction.Move, false, current.Order, null, destination)
                )
            ) {
                Changed?.Invoke(BattleSession.Intents);
            }

            return;
        }
    }

    void OnCellClick(GridCellController cell) {
        if (
            !IsFighting
            && AttackTargets.IsActive
            && cell != null
            && cell.IsEnemy
            && cell.Cell != null
        ) {
            Character occupant = OccupiedByHelper.Get(
                BattleSession.EnemyOccupants,
                cell.Cell.Row,
                cell.Cell.Column
            );
            if (occupant == null || !AttackTargets.Contains(cell.Cell)) {
                return;
            }

            SetAttack(AttackTargets.Actor, cell.Cell);
            CellClick.Consume();
            AttackTargets.Clear();
            return;
        }

        if (
            IsFighting
            || !MoveTargets.IsActive
            || cell == null
            || cell.IsEnemy
            || cell.Cell == null
        ) {
            return;
        }

        if (!MoveTargets.Contains(cell.Cell)) {
            return;
        }

        SetMove(MoveTargets.Actor, cell.Cell);
        CellClick.Consume();
        MoveTargets.Clear();
    }

    void OnCharacterClick(CharacterController view) {
        if (view != null && (view.Character == null || !view.Character.IsAlive)) {
            return;
        }

        if (
            !IsFighting
            && AttackTargets.IsActive
            && view != null
            && view.IsEnemy
            && view.Character != null
        ) {
            GridCell attackCell = OccupiedByHelper.FindCell(
                BattleSession.EnemyOccupants,
                view.Character
            );
            if (attackCell == null || !AttackTargets.Contains(attackCell)) {
                return;
            }

            SetAttack(AttackTargets.Actor, attackCell);
            CharacterClick.Consume();
            AttackTargets.Clear();
            return;
        }

        if (
            IsFighting
            || !MoveTargets.IsActive
            || view == null
            || view.IsEnemy
            || view.Character == null
        ) {
            return;
        }

        GridCell targetCell = OccupiedByHelper.FindCell(
            BattleSession.AllyOccupants,
            view.Character
        );
        if (targetCell == null || !MoveTargets.Contains(targetCell)) {
            return;
        }

        SetMove(MoveTargets.Actor, targetCell);
        CharacterClick.Consume();
        MoveTargets.Clear();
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

        if (intent.Action == IntentAction.Attack) {
            ExecuteAttack(intent);
            return;
        }

        if (
            intent.Action == IntentAction.Move
            && intent.Actor.Move != null
            && intent.Destination != null
        ) {
            Character[,] occupants = BattleSession.Occupants(intent.IsEnemy);
            Grid grid = intent.IsEnemy ? BattleSession.EnemyGrid : BattleSession.AllyGrid;
            GridCell origin = OccupiedByHelper.FindCell(occupants, intent.Actor);
            if (intent.Actor.Move.Execute(intent.Actor, intent.Destination, occupants)) {
                RefreshViews(intent.IsEnemy, grid, occupants, origin, intent.Destination);
            }
        }
    }

    static void ExecuteAttack(Intent intent) {
        if (intent.Actor.Attack == null || intent.Destination == null) {
            return;
        }

        Character[,] occupants = BattleSession.Occupants(!intent.IsEnemy);
        Character occupant = OccupiedByHelper.Get(
            occupants,
            intent.Destination.Row,
            intent.Destination.Column
        );
        if (occupant == null || !occupant.IsAlive) {
            return;
        }

        intent.Actor.Attack.Execute(occupant, occupants);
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
