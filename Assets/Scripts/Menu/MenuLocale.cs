using Unity.Localization;

public static class MenuLocale {
    public static string Text(string key) {
        try {
            LocalizedString s = new LocalizedString();
            s.SetReference("Menu", key);
            return s.GetLocalizedString();
        }
        catch {
            return "";
        }
    }
}
