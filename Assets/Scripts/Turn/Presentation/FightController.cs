using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[NoAutoStaticsCleanup]
public partial class FightController : MonoBehaviour {
    [SerializeField]
    Button fightButton;

    [SerializeField]
    PreBattleController preBattle;

    [SerializeField]
    PostBattleController postBattle;

    bool resolving;

    public static bool IsFighting { get; private set; }
    public static event Action<IReadOnlyList<Intent>> Changed;

    public static bool IsReady {
        get {
            if (
                IsFighting
                || BattleSession.Phase != BattlePhase.Planification
                || BattleSession.Intents.Count == 0
            ) {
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
        if (preBattle == null) {
            preBattle = GetComponent<PreBattleController>();
        }

        if (postBattle == null) {
            postBattle = GetComponent<PostBattleController>();
        }

        if (fightButton != null) {
            fightButton.onClick.AddListener(FightClick.Raise);
            fightButton.gameObject.SetActive(false);
        }
    }

    void OnEnable() {
        Changed += OnTurnChanged;
        Phase.Changed += OnPhaseChanged;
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
        Phase.Changed -= OnPhaseChanged;
        BattleStart.Raised -= Begin;
        TurnBegin.Raised -= Begin;
        CellClick.Raised -= OnCellClick;
        CharacterClick.Raised -= OnCharacterClick;
        FightClick.Raised -= OnFight;
        IntentResolve.Raised -= OnIntentResolve;
        PresentationEnd.Raised -= OnPresentationEnd;
    }

    public static void Begin() {
        IsFighting = false;
        ClearGuarding(BattleSession.Allies);
        ClearGuarding(BattleSession.Enemies);
        BattleSession.ClearIntents();
        SetPhase(BattlePhase.Planification);

        if (BattleSession.Allies?.Characters == null || BattleSession.Enemies?.Characters == null) {
            Changed?.Invoke(BattleSession.Intents);
            PlanificationBegin.Raise();
            return;
        }

        List<Intent> next = new List<Intent>();
        foreach (Character character in BattleSession.Allies.Characters) {
            if (character == null) {
                continue;
            }

            next.Add(new IdleIntent(character));
        }

        next.AddRange(Brain.Decide());
        BattleSession.SetIntents(next);
        Changed?.Invoke(BattleSession.Intents);
        PlanificationBegin.Raise();
    }

    static void ClearGuarding(Batallion battalion) {
        if (battalion == null) {
            return;
        }

        ClearGuarding(battalion.Characters);
        ClearGuarding(battalion.Dead);
    }

    static void ClearGuarding(IReadOnlyList<Character> characters) {
        if (characters == null) {
            return;
        }

        for (int i = 0; i < characters.Count; i++) {
            if (characters[i] == null) {
                continue;
            }

            characters[i].Guarding = false;
        }
    }

    static void SetIntent(Intent intent) {
        if (
            IsFighting
            || BattleSession.Phase != BattlePhase.Planification
            || intent?.Actor == null
            || !intent.Actor.IsAlive
        ) {
            return;
        }

        if (BattleSession.ReplaceIntent(intent)) {
            Changed?.Invoke(BattleSession.Intents);
        }
    }

    public static bool PlanAction(Character actor, Action action) {
        if (actor == null || action == null) {
            return false;
        }

        if (action is Guard) {
            List<GridCell> legal = action.LegalCells(actor);
            if (legal.Count == 1) {
                SetIntent(action.Plan(actor, legal[0]));
                ActionTargets.Clear();
                return true;
            }
        }

        ActionTargets.Show(actor, action, action.LegalCells(actor));
        return false;
    }

    static void TryAssign(GridCell cell, BattleSide side) {
        if (
            IsFighting
            || BattleSession.Phase != BattlePhase.Planification
            || !ActionTargets.IsActive
            || cell == null
            || ActionTargets.Actor == null
            || ActionTargets.Action == null
        ) {
            return;
        }

        if (!ActionTargets.Contains(cell, side)) {
            return;
        }

        if (!ActionTargets.Action.LegalCells(ActionTargets.Actor).Contains(cell)) {
            return;
        }

        SetIntent(ActionTargets.Action.Plan(ActionTargets.Actor, cell, side));
        ActionTargets.Clear();
    }

    void OnCellClick(GridCellController cell) {
        if (cell?.Cell == null) {
            return;
        }

        if (!ActionTargets.IsActive || !ActionTargets.Contains(cell.Cell, cell.Side)) {
            return;
        }

        TryAssign(cell.Cell, cell.Side);
        CellClick.Consume();
    }

    void OnCharacterClick(CharacterController view) {
        if (view != null && (view.Character == null || !view.Character.IsAlive)) {
            return;
        }

        if (view?.Character == null || !ActionTargets.IsActive) {
            return;
        }

        GridCell targetCell = BattleSession.Occupants(view.Side).FindCell(
            view.Character,
            livingOnly: false
        );
        if (targetCell == null || !ActionTargets.Contains(targetCell, view.Side)) {
            return;
        }

        TryAssign(targetCell, view.Side);
        CharacterClick.Consume();
    }

    void OnTurnChanged(IReadOnlyList<Intent> _) {
        Refresh();
    }

    void OnPhaseChanged(BattlePhase _) {
        Refresh();
    }

    void OnFight() {
        if (BattleSession.Phase == BattlePhase.Review) {
            Continue();
            return;
        }

        if (
            BattleSession.Phase != BattlePhase.Planification
            || resolving
            || !IsReady
        ) {
            return;
        }

        preBattle.Enter();
    }

    public void StartBattle() {
        resolving = true;
        IsFighting = true;
        SetPhase(BattlePhase.Battle);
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
        Changed?.Invoke(BattleSession.Intents);
        postBattle.Enter();
    }

    void Continue() {
        if (BattleSession.Phase != BattlePhase.Review) {
            return;
        }

        TurnBegin.Raise();
    }

    public static void SetPhase(BattlePhase phase) {
        BattleSession.SetPhase(phase);
        Phase.Set(phase);
    }

    public static void NotifyChanged() {
        Changed?.Invoke(BattleSession.Intents);
    }

    void OnIntentResolve(Intent intent) {
        Execute(intent);
        BattleSession.RegisterDeathsFromOccupancy();
    }

    static void Execute(Intent intent) {
        if (intent?.Actor == null || !intent.Actor.IsAlive) {
            return;
        }

        if (intent.Action == null) {
            return;
        }

        Occupancy occupancy = BattleSession.Occupants(intent.Side);
        Character[,] own = occupancy.All;
        GridCell origin = null;
        GridCell destination = intent.Cell;
        if (intent.Action is Move) {
            origin = occupancy.FindCell(intent.Actor, livingOnly: false);
        }

        bool applied = intent.Action.Execute(intent);
        if (intent.Action is Move && applied) {
            Grid grid = BattleSession.Grid(intent.Side);
            RefreshViews(intent.Side, grid, own, origin, destination);
        }

        if (intent.Action is Summon && applied) {
            SpawnSummonView(intent);
        }
    }

    static void SpawnSummonView(Intent intent) {
        if (intent?.Cell == null) {
            return;
        }

        BattleInstantiator[] instantiators = FindObjectsByType<BattleInstantiator>();
        if (instantiators == null || instantiators.Length == 0) {
            return;
        }

        BattleInstantiator instantiator = instantiators[0];
        CharacterController[] views = FindObjectsByType<CharacterController>();
        CharacterController actorView = FindCharacterView.Find(views, intent.Actor, intent.Side);
        Transform root = actorView != null ? actorView.transform.parent : null;
        Occupancy occupancy = BattleSession.Occupants(intent.Side);
        Character summoned = occupancy == null
            ? null
            : OccupiedByHelper.Get(occupancy.All, intent.Cell.Row, intent.Cell.Column);
        InstantiateBatallion.SpawnOne(
            instantiator.CharacterPrefabs,
            BattleSession.Grid(intent.Side),
            root,
            summoned,
            intent.Cell.Row,
            intent.Cell.Column,
            intent.Side,
            instantiator.CharacterShared
        );
    }

    static void RefreshViews(
        BattleSide side,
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
                if (character == null) {
                    continue;
                }

                foreach (CharacterController view in views) {
                    if (view.Character != character || view.Side != side) {
                        continue;
                    }

                    Vector3 position = GridHelper.GetStandPosition(grid, row, column, side);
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
            side
        );
        Vector3 originPosition = GridHelper.GetStandPosition(
            grid,
            origin.Row,
            origin.Column,
            side
        );
        foreach (CharacterController corpse in corpses) {
            if (corpse != null) {
                corpse.Place(origin.Row, origin.Column, originPosition);
            }
        }
    }

    public void Refresh() {
        if (fightButton == null) {
            return;
        }

        bool bothLiving =
            BattleSession.Allies != null
            && BattleSession.Enemies != null
            && BattleSession.Allies.HasLiving
            && BattleSession.Enemies.HasLiving;

        bool show = false;
        if (bothLiving && BattleSession.Phase == BattlePhase.Planification) {
            show = IsReady;
        } else if (bothLiving && BattleSession.Phase == BattlePhase.Review) {
            show = true;
        }

        fightButton.gameObject.SetActive(show);
    }

}
