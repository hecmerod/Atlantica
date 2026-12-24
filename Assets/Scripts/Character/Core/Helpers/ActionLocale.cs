using Unity.Localization;

public static class ActionLocale {
    public static ActionType TypeOf(Action action) {
        if (action is Attack) {
            return ActionType.Attack;
        }

        if (action is Move) {
            return ActionType.Move;
        }

        return ActionType.Skill;
    }

    public static bool TryType(IntentAction action, out ActionType type) {
        switch (action) {
            case IntentAction.Attack:
                type = ActionType.Attack;
                return true;
            case IntentAction.Move:
                type = ActionType.Move;
                return true;
            case IntentAction.Skill:
                type = ActionType.Skill;
                return true;
            default:
                type = ActionType.Skill;
                return false;
        }
    }

    public static string Text(ActionType type, Attack attack) {
        if (type != ActionType.Attack) {
            return Lookup(type.ToString());
        }

        string title = Lookup("Attack");
        AttackMode mode = attack != null ? attack.Mode : AttackMode.Melee;
        AttackRange range = attack != null ? attack.Range : AttackRange.Single;
        string modeLine = Lookup($"Attack.Mode.{mode}");
        string rangeLabel = Lookup($"Attack.Range.{range}");
        string rangeLine = Lookup("Attack.Range", rangeLabel);
        if (attack == null) {
            return $"{title}\n{modeLine}\n{rangeLine}";
        }

        string damageLine = Lookup("Attack.Damage", attack.Damage);
        return $"{title}\n{damageLine}\n{modeLine}\n{rangeLine}";
    }

    static string Lookup(string key, params object[] args) {
        try {
            LocalizedString s = new LocalizedString();
            s.SetReference("Actions", key);
            return s.GetLocalizedString(args);
        }
        catch {
            return "";
        }
    }
}
