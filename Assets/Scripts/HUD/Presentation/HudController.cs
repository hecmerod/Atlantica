using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HudController : MonoBehaviour {
    static readonly Color AttackColor = Color.red;
    static readonly Color MoveColor = new Color(0.61f, 0.80f, 0.61f, 1f);

    [SerializeField]
    LifeBarController lifeBar;

    [SerializeField]
    Button attackButton;

    [SerializeField]
    Button skillButton;

    [SerializeField]
    Button moveButton;

    [SerializeField]
    Text attackDetails;

    [SerializeField]
    Text skillDetails;

    [SerializeField]
    Text moveDetails;

    Character selected;
    Color attackIdleColor;
    Color moveIdleColor;

    void Awake() {
        if (attackButton != null) {
            attackButton.onClick.AddListener(AttackClick.Raise);
            if (attackButton.image != null) {
                attackIdleColor = attackButton.image.color;
            }
        }

        if (skillButton != null) {
            skillButton.onClick.AddListener(SkillClick.Raise);
        }

        if (moveButton != null) {
            moveButton.onClick.AddListener(MoveClick.Raise);
            if (moveButton.image != null) {
                moveIdleColor = moveButton.image.color;
            }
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
        AttackTargets.Changed += OnTargetsChanged;
        MoveTargets.Changed += OnTargetsChanged;
        ActionHover.Changed += OnActionHover;
        RefreshActionButtons();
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
        AttackTargets.Changed -= OnTargetsChanged;
        MoveTargets.Changed -= OnTargetsChanged;
        ActionHover.Changed -= OnActionHover;
    }

    public void RefreshLife() {
        if (selected == null || lifeBar == null) {
            return;
        }

        lifeBar.Refresh(selected);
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
        lifeBar?.Show(character);
        SetButtonsVisible(character is Ally);
        AttackTargets.Clear();
        MoveTargets.Clear();
        RefreshActionButtons();
    }

    public void Hide() {
        selected = null;
        CharacterSelection.Clear();
        lifeBar?.Hide();
        SetButtonsVisible(false);
        AttackTargets.Clear();
        MoveTargets.Clear();
        ActionHover.Clear();
        RefreshActionButtons();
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

    void OnTargetsChanged(IReadOnlyList<GridCell> _) {
        RefreshActionButtons();
    }

    void OnActionHover(ActionType? type) {
        SetDetailsVisible(attackDetails, false);
        SetDetailsVisible(skillDetails, false);
        SetDetailsVisible(moveDetails, false);
        if (type == null) {
            return;
        }

        Attack attack = type == ActionType.Attack ? CharacterSelection.Current?.Attack : null;
        Text details = DetailsFor(type.Value);
        if (details == null) {
            return;
        }

        details.text = ActionLocale.Text(type.Value, attack);
        SetDetailsVisible(details, true);
    }

    void RefreshActionButtons() {
        SetButtonColor(attackButton, AttackTargets.IsActive ? AttackColor : attackIdleColor);
        SetButtonColor(moveButton, MoveTargets.IsActive ? MoveColor : moveIdleColor);
    }

    void SetButtonsVisible(bool visible) {
        SetActive(attackButton, visible);
        SetActive(skillButton, visible);
        SetActive(moveButton, visible);
        RefreshActionButtons();
    }

    static void SetButtonColor(Button button, Color color) {
        if (button != null && button.image != null) {
            button.image.color = color;
        }
    }

    static void SetActive(Button button, bool visible) {
        if (button != null) {
            button.gameObject.SetActive(visible);
        }
    }

    Text DetailsFor(ActionType type) {
        switch (type) {
            case ActionType.Attack:
                return attackDetails;
            case ActionType.Move:
                return moveDetails;
            default:
                return skillDetails;
        }
    }

    static void SetDetailsVisible(Text details, bool visible) {
        if (details != null) {
            details.transform.parent.gameObject.SetActive(visible);
        }
    }
}
