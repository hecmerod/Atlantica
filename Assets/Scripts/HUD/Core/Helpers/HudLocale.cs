using Unity.Localization;

public static class HudLocale {
    public static string Text(string key) {
        return Lookup(key);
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
