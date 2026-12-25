using Unity.Localization;

public static class ActionLocale {
    public static string Text(Action action) {
        if (action == null) {
            return "";
        }

        if (action is Attack attack) {
            string title = Lookup(action.NameKey);
            string modeLine = Lookup($"Attack.Mode.{attack.Mode}");
            string rangeLabel = Lookup($"Attack.Range.{attack.Range}");
            string rangeLine = Lookup("Attack.Range", rangeLabel);
            string damageLine = Lookup("Attack.Damage", attack.Damage);
            string details = $"{title}\n{damageLine}\n{modeLine}\n{rangeLine}";

            return details;
        }

        return Lookup(action.NameKey);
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
