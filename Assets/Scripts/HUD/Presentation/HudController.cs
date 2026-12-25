using System.Collections.Generic;
using Unity.Localization;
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

    [SerializeField]
    Text attackLabel;

    [SerializeField]
    Text skillLabel;

    [SerializeField]
    Text moveLabel;

    [SerializeField]
    Text fightLabel;

    Character selected;
    Character presented;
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

        ApplyLabels();
        Hide();
    }

    void ApplyLabels() {
        SetLabel(attackLabel, HudLocale.Text(ActionType.Attack));
        SetLabel(skillLabel, HudLocale.Text(ActionType.Skill));
        SetLabel(moveLabel, HudLocale.Text(ActionType.Move));
        SetLabel(fightLabel, HudLocale.Text("Fight"));
    }

    static void SetLabel(Text label, string text) {
        if (label != null && !string.IsNullOrEmpty(text)) {
            label.text = text;
        }
    }

    void OnEnable() {
        CellClick.Raised += OnCellClick;
        CharacterClick.Raised += OnCharacterClick;
        WorldClick.Raised += OnWorldClick;
        CellHover.Changed += OnCellHover;
        AttackClick.Raised += OnAttack;
        MoveClick.Raised += OnMove;
        FightBegin.Raised += OnFightBegin;
        IntentResolve.Raised += OnIntentResolve;
        TimelineClick.Raised += OnTimelineClick;
        AttackTargets.Changed += OnTargetsChanged;
        MoveTargets.Changed += OnTargetsChanged;
        ActionHover.Changed += OnActionHover;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        RefreshActionButtons();
    }

    void OnDisable() {
        CellClick.Raised -= OnCellClick;
        CharacterClick.Raised -= OnCharacterClick;
        WorldClick.Raised -= OnWorldClick;
        CellHover.Changed -= OnCellHover;
        AttackClick.Raised -= OnAttack;
        MoveClick.Raised -= OnMove;
        FightBegin.Raised -= OnFightBegin;
        IntentResolve.Raised -= OnIntentResolve;
        TimelineClick.Raised -= OnTimelineClick;
        AttackTargets.Changed -= OnTargetsChanged;
        MoveTargets.Changed -= OnTargetsChanged;
        ActionHover.Changed -= OnActionHover;
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    void OnLocaleChanged(Locale _) {
        ApplyLabels();
        if (ActionHover.Current != null) {
            OnActionHover(ActionHover.Current);
        }
    }

    public void RefreshLife() {
        if (presented == null || lifeBar == null) {
            return;
        }

        lifeBar.Refresh(presented);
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
        AttackTargets.Clear();
        MoveTargets.Clear();
        RefreshActionButtons();
        RefreshPresented();
    }

    public void Hide() {
        selected = null;
        presented = null;
        CharacterSelection.Clear();
        lifeBar?.Hide();
        SetButtonsVisible(false);
        AttackTargets.Clear();
        MoveTargets.Clear();
        ActionHover.Clear();
        RefreshActionButtons();
    }

    void OnCellHover(GridCellController _) {
        RefreshPresented();
    }

    void RefreshPresented() {
        if (FightController.IsFighting) {
            return;
        }

        Character occupant = OccupantOf(CellHover.Current);
        if (occupant != null && occupant.IsAlive) {
            Present(occupant);
            return;
        }

        if (selected != null && selected.IsAlive) {
            Present(selected);
            return;
        }

        Present(null);
    }

    void Present(Character character) {
        presented = character;
        if (character == null) {
            lifeBar?.Hide();
            SetButtonsVisible(false);
            ActionHover.Clear();
            return;
        }

        lifeBar?.Show(character);
        bool buttons = character is Ally;
        SetButtonsVisible(buttons);
        if (!buttons) {
            ActionHover.Clear();
        }
    }

    static Character OccupantOf(GridCellController cell) {
        if (cell?.Cell == null) {
            return null;
        }

        return OccupiedByHelper.Get(
            BattleSession.Occupants(cell.IsEnemy),
            cell.Cell.Row,
            cell.Cell.Column
        );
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
            RefreshPresented();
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
        RefreshPresented();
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
        ActionDetailsPanel.Hide(attackDetails);
        ActionDetailsPanel.Hide(skillDetails);
        ActionDetailsPanel.Hide(moveDetails);
        if (type == null) {
            return;
        }

        Attack attack =
            type == ActionType.Attack ? (presented ?? CharacterSelection.Current)?.Attack : null;
        Text details = DetailsFor(type.Value);
        ActionDetailsPanel.Show(details, type.Value, attack);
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

}
