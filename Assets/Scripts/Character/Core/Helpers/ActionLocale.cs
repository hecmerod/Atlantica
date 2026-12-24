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
