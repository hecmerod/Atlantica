using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[NoAutoStaticsCleanup]
public partial class FightController : MonoBehaviour
{
    const float StepDelay = 0.55f;

    static readonly List<Intent> intents = new List<Intent>();

    [SerializeField] Button fightButton;

    bool resolving;

    public static IReadOnlyList<Intent> Intents => intents;
    public static bool IsFighting { get; private set; }
    public static event Action<IReadOnlyList<Intent>> Changed;

    public static bool IsReady
    {
        get
        {
            if (IsFighting || intents.Count == 0)
            {
                return false;
            }

            foreach (Intent intent in intents)
            {
                if (intent.Action == IntentAction.Pending)
                {
                    return false;
                }
            }

            return true;
        }
    }

    void Awake()
    {
        if (fightButton != null)
        {
            fightButton.onClick.AddListener(FightClick.Raise);
            fightButton.gameObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        Changed += OnTurnChanged;
        BattleStart.Raised += Begin;
        TurnBegin.Raised += Begin;
        CellClick.Raised += OnCellClick;
        CharacterClick.Raised += OnCharacterClick;
        FightClick.Raised += OnFight;
        IntentResolve.Raised += OnIntentResolve;
        Refresh();
    }

    void OnDisable()
    {
        Changed -= OnTurnChanged;
        BattleStart.Raised -= Begin;
        TurnBegin.Raised -= Begin;
        CellClick.Raised -= OnCellClick;
        CharacterClick.Raised -= OnCharacterClick;
        FightClick.Raised -= OnFight;
        IntentResolve.Raised -= OnIntentResolve;
    }

    public static void Begin()
    {
        intents.Clear();
        IsFighting = false;

        if (BattleSession.Allies?.Characters == null || BattleSession.Enemies?.Characters == null)
        {
            Changed?.Invoke(intents);
            return;
        }

        int order = 0;
        foreach (Character character in BattleSession.Allies.Characters)
        {
            if (character == null || !character.IsAlive)
            {
                continue;
            }

            intents.Add(new Intent(character, IntentAction.Pending, false, order));
            order++;
        }

        foreach (Character character in BattleSession.Enemies.Characters)
        {
            if (character == null || !character.IsAlive)
            {
                continue;
            }

            intents.Add(Brain.Decide(character, order));
            order++;
        }

        intents.Sort(IntentComparison.Compare);
        Changed?.Invoke(intents);
    }

    static void SetAttack(Character actor, GridCell targetCell)
    {
        Character target = targetCell == null
            ? null
            : OccupiedByHelper.Get(BattleSession.EnemyOccupants, targetCell.Row, targetCell.Column);

        if (IsFighting || actor == null || !actor.IsAlive || target == null || !target.IsAlive)
        {
            return;
        }

        for (int i = 0; i < intents.Count; i++)
        {
            Intent current = intents[i];
            if (current.IsEnemy || current.Actor != actor)
            {
                continue;
            }

            intents[i] = new Intent(actor, IntentAction.Attack, false, current.Order, target);
            Changed?.Invoke(intents);
            return;
        }
    }

    void OnCellClick(GridCellController cell)
    {
        if (IsFighting || !AttackTargets.IsActive || cell == null || !cell.IsEnemy || cell.Cell == null)
        {
            return;
        }

        Character occupant = OccupiedByHelper.Get(BattleSession.EnemyOccupants, cell.Cell.Row, cell.Cell.Column);
        if (occupant == null || !AttackTargets.Contains(cell.Cell))
        {
            return;
        }

        SetAttack(AttackTargets.Actor, cell.Cell);
        CellClick.Consume();
        AttackTargets.Clear();
    }

    void OnCharacterClick(CharacterController view)
    {
        if (IsFighting || !AttackTargets.IsActive || view == null || !view.IsEnemy || view.Character == null)
        {
            return;
        }

        GridCell targetCell = OccupiedByHelper.FindCell(BattleSession.EnemyOccupants, view.Character);
        if (targetCell == null || !AttackTargets.Contains(targetCell))
        {
            return;
        }

        SetAttack(AttackTargets.Actor, targetCell);
        CharacterClick.Consume();
        AttackTargets.Clear();
    }

    void OnTurnChanged(IReadOnlyList<Intent> _)
    {
        Refresh();
    }

    void OnFight()
    {
        if (resolving || !IsReady)
        {
            return;
        }

        StartCoroutine(Resolve());
    }

    IEnumerator Resolve()
    {
        resolving = true;
        IsFighting = true;
        Changed?.Invoke(intents);
        Refresh();
        FightBegin.Raise();
        IntentPreview.Clear();

        List<Intent> order = new List<Intent>(intents);
        foreach (Intent intent in order)
        {
            if (intent?.Actor == null || !intent.Actor.IsAlive)
            {
                continue;
            }

            IntentPreview.Show(intent);
            yield return new WaitForSeconds(StepDelay);

            IntentResolve.Raise(intent);
            yield return new WaitForSeconds(StepDelay);
        }

        IntentPreview.Clear();
        IsFighting = false;
        resolving = false;
        FightEnd.Raise();

        if (HasLiving(BattleSession.Allies) && HasLiving(BattleSession.Enemies))
        {
            TurnBegin.Raise();
        }
        else
        {
            Refresh();
        }
    }

    void OnIntentResolve(Intent intent)
    {
        Execute(intent);
        ClearDead();
    }

    static void Execute(Intent intent)
    {
        if (intent?.Actor == null || !intent.Actor.IsAlive)
        {
            return;
        }

        if (intent.Action == IntentAction.Attack)
        {
            ExecuteAttack(intent);
            return;
        }

        if (intent.Action == IntentAction.Move && intent.Actor.Move != null && intent.Target != null)
        {
            GridCell targetCell = OccupiedByHelper.FindCell(BattleSession.Occupants(!intent.IsEnemy), intent.Target)
                ?? OccupiedByHelper.FindCell(BattleSession.Occupants(intent.IsEnemy), intent.Target);
            if (targetCell != null)
            {
                intent.Actor.Move.Execute(targetCell);
            }
        }
    }

    static void ExecuteAttack(Intent intent)
    {
        if (intent.Actor.Attack == null || intent.Target == null || !intent.Target.IsAlive)
        {
            return;
        }

        intent.Actor.Attack.Execute(intent.Target);
        if (intent.Target.Life.Current < 0)
        {
            intent.Target.Life.Current = 0;
        }
    }

    void Refresh()
    {
        if (fightButton != null)
        {
            fightButton.gameObject.SetActive(IsReady && HasLiving(BattleSession.Allies) && HasLiving(BattleSession.Enemies));
        }
    }

    static void ClearDead()
    {
        ClearDead(false);
        ClearDead(true);

        CharacterController[] views = FindObjectsByType<CharacterController>();
        foreach (CharacterController view in views)
        {
            if (view.Character != null && !view.Character.IsAlive)
            {
                view.gameObject.SetActive(false);
            }
        }
    }

    static void ClearDead(bool isEnemy)
    {
        Grid grid = isEnemy ? BattleSession.EnemyGrid : BattleSession.AllyGrid;
        Character[,] occupants = BattleSession.Occupants(isEnemy);
        if (grid == null)
        {
            return;
        }

        for (int row = 0; row < grid.rows; row++)
        {
            for (int column = 0; column < grid.columns; column++)
            {
                Character character = OccupiedByHelper.Get(occupants, row, column);
                if (character != null && !character.IsAlive)
                {
                    occupants[row, column] = null;
                }
            }
        }
    }

    static bool HasLiving(Batallion batallion)
    {
        if (batallion?.Characters == null)
        {
            return false;
        }

        foreach (Character character in batallion.Characters)
        {
            if (character != null && character.IsAlive)
            {
                return true;
            }
        }

        return false;
    }
}
