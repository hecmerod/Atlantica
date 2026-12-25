using Unity.Localization;

public static class HudLocale {
    public static string Text(string key) {
        return Lookup(key);
    }

    public static string Text(ActionType type) {
        return Lookup(type.ToString());
    }

    public static string Text(IntentAction action) {
        return Lookup(action.ToString());
    }

    static string Lookup(string key) {
        try {
            LocalizedString s = new LocalizedString();
            s.SetReference("HUD", key);
            return s.GetLocalizedString();
        }
        catch {
            return "";
        }
    }
}
