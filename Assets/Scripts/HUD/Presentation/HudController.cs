using System.Collections.Generic;
using Unity.Localization;
using UnityEngine;
using UnityEngine.UI;

public class HudController : MonoBehaviour {
    [SerializeField]
    LifeBarController lifeBar;

    [SerializeField]
    ActionButtonController actionButton;

    [SerializeField]
    Text fightLabel;

    readonly List<ActionButtonController> buttons = new List<ActionButtonController>();
    Character selected;
    Character presented;

    void Awake() {
        if (actionButton != null) {
            buttons.Add(actionButton);
        }

        ApplyFightLabel();
        Hide();
    }

    void ApplyFightLabel() {
        if (fightLabel != null) {
            string key = BattleSession.Phase == BattlePhase.Review ? "Continue" : "Fight";
            string text = HudLocale.Text(key);
            if (!string.IsNullOrEmpty(text)) {
                fightLabel.text = text;
            }
        }
    }

    void OnEnable() {
        CellClick.Raised += OnCellClick;
        CharacterClick.Raised += OnCharacterClick;
        WorldClick.Raised += OnWorldClick;
        CellHover.Changed += OnCellHover;
        ActionClick.Raised += OnActionClick;
        FightBegin.Raised += OnFightBegin;
        IntentResolve.Raised += OnIntentResolve;
        TimelineClick.Raised += OnTimelineClick;
        Phase.Changed += OnPhaseChanged;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        ApplyFightLabel();
    }

    void OnDisable() {
        CellClick.Raised -= OnCellClick;
        CharacterClick.Raised -= OnCharacterClick;
        WorldClick.Raised -= OnWorldClick;
        CellHover.Changed -= OnCellHover;
        ActionClick.Raised -= OnActionClick;
        FightBegin.Raised -= OnFightBegin;
        IntentResolve.Raised -= OnIntentResolve;
        TimelineClick.Raised -= OnTimelineClick;
        Phase.Changed -= OnPhaseChanged;
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    void OnLocaleChanged(Locale _) {
        ApplyFightLabel();
    }

    void OnPhaseChanged(BattlePhase _) {
        ApplyFightLabel();
        RefreshPresented();
    }

    public void RefreshLife() {
        if (presented == null || lifeBar == null) {
            return;
        }

        lifeBar.Refresh(presented);
    }

    public void Show(Character character) {
        if (BattleSession.Phase != BattlePhase.Planification) {
            return;
        }

        if (character == null || !character.IsAlive) {
            return;
        }

        selected = character;
        CharacterSelection.Set(character);
        SetCellSelection(character);
        ActionTargets.Clear();
        RefreshPresented();
    }

    public void Hide() {
        selected = null;
        presented = null;
        CharacterSelection.Clear();
        lifeBar?.Hide();
        HideActions();
        ActionTargets.Clear();
    }

    void OnCellHover(GridCellController _) {
        RefreshPresented();
    }

    void RefreshPresented() {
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
            HideActions();
            return;
        }

        lifeBar?.Show(character);
        if (BattleSession.Phase != BattlePhase.Planification) {
            HideActions();
            return;
        }

        Character source = CanPlan(selected) ? selected : character;
        if (CanPlan(source)) {
            ShowActions(source.Actions, source);
        } else {
            HideActions();
        }
    }

    static Character OccupantOf(GridCellController cell) {
        if (cell?.Cell == null) {
            return null;
        }

        return OccupiedByHelper.Get(
            BattleSession.Occupants(cell.Side).Living,
            cell.Cell.Row,
            cell.Cell.Column
        );
    }

    void OnCellClick(GridCellController cell) {
        if (BattleSession.Phase != BattlePhase.Planification || cell?.Cell == null) {
            return;
        }

        Character occupant = OccupiedByHelper.Get(
            BattleSession.Occupants(cell.Side).Living,
            cell.Cell.Row,
            cell.Cell.Column
        );
        if (CellClick.Consumed || ActionTargets.Contains(cell.Cell, cell.Side)) {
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
        if (
            BattleSession.Phase != BattlePhase.Planification
            || view?.Character == null
            || !view.Character.IsAlive
        ) {
            return;
        }

        GridCell targetCell = BattleSession.Occupants(view.Side).FindCell(
            view.Character,
            livingOnly: false
        );
        if (
            CharacterClick.Consumed
            || (targetCell != null && ActionTargets.Contains(targetCell, view.Side))
        ) {
            CellSelection.Clear();
            return;
        }

        SetCellSelection(view.Character);
        Show(view.Character);
    }

    void OnWorldClick() {
        if (BattleSession.Phase != BattlePhase.Planification) {
            return;
        }

        Hide();
        CellSelection.Clear();
        RefreshPresented();
    }

    void OnTimelineClick(Intent intent) {
        if (
            BattleSession.Phase != BattlePhase.Planification
            || intent == null
            || intent.Actor == null
            || intent.Side == BattleSide.Enemy
        ) {
            return;
        }

        Show(intent.Actor);
    }

    void OnFightBegin() {
        Hide();
        CellSelection.Clear();
    }

    static void SetCellSelection(Character character) {
        BattleSide side = character.Side();
        GridCell occupied = BattleSession.Occupants(side).FindCell(character, livingOnly: false);
        GridCellController view =
            occupied == null
                ? null
                : FindCellView.Find(
                    FindObjectsByType<GridCellController>(),
                    occupied.Row,
                    occupied.Column,
                    side
                );
        if (view == null)
            CellSelection.Clear();
        else
            CellSelection.Set(view);
    }

    void OnActionClick(Action action) {
        if (
            BattleSession.Phase != BattlePhase.Planification
            || !CanPlan(selected)
            || action == null
            || selected.Actions == null
        ) {
            return;
        }

        bool owns = false;
        foreach (Action owned in selected.Actions) {
            if (owned == action) {
                owns = true;
                break;
            }
        }

        if (!owns) {
            return;
        }

        if (FightController.PlanAction(selected, action)) {
            Hide();
            CellSelection.Clear();
            RefreshPresented();
        }
    }

    void OnIntentResolve(Intent _) {
        RefreshLife();
    }

    void ShowActions(IReadOnlyList<Action> actions, Character owner) {
        if (actions == null) {
            HideActions();
            return;
        }

        while (buttons.Count < actions.Count)
            buttons.Add(Instantiate(actionButton, actionButton.transform.parent));
        for (int i = 0; i < buttons.Count; i++) {
            if (i < actions.Count) {
                buttons[i].Show(actions[i], owner);
            } else {
                buttons[i].Hide();
            }
        }
    }

    static bool CanPlan(Character character) =>
        character != null && character.IsAlive && character.Side() == BattleSide.Ally;

    void HideActions() {
        for (int i = 0; i < buttons.Count; i++) {
            if (buttons[i] != null) {
                buttons[i].Hide();
            }
        }
    }
}
