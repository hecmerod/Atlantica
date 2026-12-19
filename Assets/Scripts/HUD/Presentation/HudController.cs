using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HudController : MonoBehaviour
{
    [SerializeField] Text life;
    [SerializeField] Button attackButton;
    [SerializeField] Button skillButton;
    [SerializeField] Button moveButton;

    Character selected;

    void Awake()
    {
        if (attackButton != null)
        {
            attackButton.onClick.AddListener(AttackClick.Raise);
        }

        if (skillButton != null)
        {
            skillButton.onClick.AddListener(SkillClick.Raise);
        }

        if (moveButton != null)
        {
            moveButton.onClick.AddListener(MoveClick.Raise);
        }

        Hide();
    }

    void OnEnable()
    {
        CellClick.Raised += OnCellClick;
        WorldClick.Raised += Hide;
        AttackClick.Raised += OnAttack;
        FightBegin.Raised += Hide;
        IntentResolve.Raised += OnIntentResolve;
    }

    void OnDisable()
    {
        CellClick.Raised -= OnCellClick;
        WorldClick.Raised -= Hide;
        AttackClick.Raised -= OnAttack;
        FightBegin.Raised -= Hide;
        IntentResolve.Raised -= OnIntentResolve;
    }

    public void RefreshLife()
    {
        if (selected == null || life == null)
        {
            return;
        }

        life.text = selected.Life.Current.ToString();
    }

    public void Show(Character character)
    {
        if (FightController.IsFighting)
        {
            return;
        }

        selected = character;
        CharacterSelection.Set(character);
        life.gameObject.SetActive(true);
        life.text = character.Life.Current.ToString();
        SetButtonsVisible(character is Ally);
        AttackTargets.Clear();
    }

    public void Hide()
    {
        selected = null;
        CharacterSelection.Clear();
        life.gameObject.SetActive(false);
        SetButtonsVisible(false);
        AttackTargets.Clear();
    }

    void OnCellClick(GridCellController cell)
    {
        if (FightController.IsFighting || cell?.Cell == null || CellClick.Consumed)
        {
            return;
        }

        Character occupant = OccupiedByHelper.Get(BattleSession.Occupants(cell.IsEnemy), cell.Cell.Row, cell.Cell.Column);
        if (AttackTargets.IsActive && cell.IsEnemy && occupant != null && AttackTargets.Contains(cell.Cell))
        {
            return;
        }

        if (occupant == null)
        {
            Hide();
            return;
        }

        Show(occupant);
    }

    void OnAttack()
    {
        if (FightController.IsFighting || selected?.Attack == null)
        {
            return;
        }

        List<GridCell> cells = AttackResolver.CellsToAttack(selected.Attack, BattleSession.EnemyOccupants);
        AttackTargets.Show(selected, cells);
    }

    void OnIntentResolve(Intent _)
    {
        RefreshLife();
    }

    void SetButtonsVisible(bool visible)
    {
        SetActive(attackButton, visible);
        SetActive(skillButton, visible);
        SetActive(moveButton, visible);
    }

    static void SetActive(Button button, bool visible)
    {
        if (button != null)
        {
            button.gameObject.SetActive(visible);
        }
    }
}
