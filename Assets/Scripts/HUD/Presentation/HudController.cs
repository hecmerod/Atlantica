using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HudController : MonoBehaviour {
    [SerializeField]
    Text life;

    [SerializeField]
    Button attackButton;

    [SerializeField]
    Button skillButton;

    [SerializeField]
    Button moveButton;

    Character selected;

    void Awake() {
        if (attackButton != null) {
            attackButton.onClick.AddListener(AttackClick.Raise);
        }

        if (skillButton != null) {
            skillButton.onClick.AddListener(SkillClick.Raise);
        }

        if (moveButton != null) {
            moveButton.onClick.AddListener(MoveClick.Raise);
        }

        Hide();
    }

    void OnEnable() {
        CellClick.Raised += OnCellClick;
        CharacterClick.Raised += OnCharacterClick;
        WorldClick.Raised += OnWorldClick;
        AttackClick.Raised += OnAttack;
        MoveClick.Raised += OnMove;
        FightBegin.Raised += OnFightBegin;
        IntentResolve.Raised += OnIntentResolve;
        TimelineClick.Raised += OnTimelineClick;
    }

    void OnDisable() {
        CellClick.Raised -= OnCellClick;
        CharacterClick.Raised -= OnCharacterClick;
        WorldClick.Raised -= OnWorldClick;
        AttackClick.Raised -= OnAttack;
        MoveClick.Raised -= OnMove;
        FightBegin.Raised -= OnFightBegin;
        IntentResolve.Raised -= OnIntentResolve;
        TimelineClick.Raised -= OnTimelineClick;
    }

    public void RefreshLife() {
        if (selected == null || life == null) {
            return;
        }

        life.text = selected.Life.Current.ToString();
    }

    public void Show(Character character) {
        if (FightController.IsFighting) {
            return;
        }

        if (character == null || !character.IsAlive) {
            return;
        }

        selected = character;
        CharacterSelection.Set(character);
        SetCellSelection(character);
        life.gameObject.SetActive(true);
        life.text = character.Life.Current.ToString();
        SetButtonsVisible(character is Ally);
        AttackTargets.Clear();
        MoveTargets.Clear();
    }

    public void Hide() {
        selected = null;
        CharacterSelection.Clear();
        life.gameObject.SetActive(false);
        SetButtonsVisible(false);
        AttackTargets.Clear();
        MoveTargets.Clear();
    }

    void OnCellClick(GridCellController cell) {
        if (FightController.IsFighting || cell?.Cell == null) {
            return;
        }

        Character occupant = OccupiedByHelper.Get(
            BattleSession.Occupants(cell.IsEnemy),
            cell.Cell.Row,
            cell.Cell.Column
        );
        if (
            CellClick.Consumed
            || (
                AttackTargets.IsActive
                && cell.IsEnemy
                && occupant != null
                && AttackTargets.Contains(cell.Cell)
            )
            || (MoveTargets.IsActive && !cell.IsEnemy && MoveTargets.Contains(cell.Cell))
        ) {
            CellSelection.Clear();
            return;
        }

        CellSelection.Set(cell);

        if (occupant == null) {
            Hide();
            return;
        }

        Show(occupant);
    }

    void OnCharacterClick(CharacterController view) {
        if (FightController.IsFighting || view?.Character == null || !view.Character.IsAlive) {
            return;
        }

        GridCell targetCell = view.IsEnemy
            ? OccupiedByHelper.FindCell(BattleSession.EnemyOccupants, view.Character)
            : OccupiedByHelper.FindCell(BattleSession.AllyOccupants, view.Character);
        if (
            CharacterClick.Consumed
            || (
                AttackTargets.IsActive
                && view.IsEnemy
                && targetCell != null
                && AttackTargets.Contains(targetCell)
            )
            || (
                MoveTargets.IsActive
                && !view.IsEnemy
                && targetCell != null
                && MoveTargets.Contains(targetCell)
            )
        ) {
            CellSelection.Clear();
            return;
        }

        SetCellSelection(view.Character);
        Show(view.Character);
    }

    void OnWorldClick() {
        Hide();
        CellSelection.Clear();
    }

    void OnTimelineClick(Intent intent) {
        if (FightController.IsFighting || intent == null || intent.Actor == null || intent.IsEnemy) {
            return;
        }

        Show(intent.Actor);
    }

    void OnFightBegin() {
        Hide();
        CellSelection.Clear();
    }

    static void SetCellSelection(Character character) {
        bool isEnemy = character is Enemy;
        GridCell occupied = OccupiedByHelper.FindCell(BattleSession.Occupants(isEnemy), character);
        GridCellController view =
            occupied == null
                ? null
                : FindCellView.Find(
                    FindObjectsByType<GridCellController>(),
                    occupied.Row,
                    occupied.Column,
                    isEnemy
                );
        if (view == null)
            CellSelection.Clear();
        else
            CellSelection.Set(view);
    }

    void OnAttack() {
        if (FightController.IsFighting || selected?.Attack == null) {
            return;
        }

        List<GridCell> cells = AttackResolver.CellsToAttack(
            selected.Attack,
            BattleSession.EnemyOccupants
        );
        MoveTargets.Clear();
        AttackTargets.Show(selected, cells);
    }

    void OnMove() {
        if (FightController.IsFighting || selected is not Ally || selected.Move == null) {
            return;
        }

        List<GridCell> cells = MoveResolver.CellsToMove(selected, BattleSession.AllyOccupants);
        AttackTargets.Clear();
        MoveTargets.Show(selected, cells);
    }

    void OnIntentResolve(Intent _) {
        RefreshLife();
    }

    void SetButtonsVisible(bool visible) {
        SetActive(attackButton, visible);
        SetActive(skillButton, visible);
        SetActive(moveButton, visible);
    }

    static void SetActive(Button button, bool visible) {
        if (button != null) {
            button.gameObject.SetActive(visible);
        }
    }
}
