using Unity.Localization;

public static class ActionLocale {
    public static string Text(Action action) {
        if (action == null) {
            return "";
        }

        if (action is Attack attack) {
            string title = Lookup(action.NameKey);
            string damageLine = Lookup("Attack.Damage", attack.Damage);
            string modeLine = Lookup($"Attack.Mode.{attack.Mode}");
            string logicLine = LogicLine(attack);
            return JoinLines(title, damageLine, modeLine, logicLine);
        }

        return Lookup(action.NameKey);
    }

    public static string Title(Action action) {
        Split(Text(action), out string title, out _);
        return title;
    }

    public static string Body(Action action) {
        Split(Text(action), out _, out string body);
        return body;
    }

    static void Split(string text, out string title, out string body) {
        title = "";
        body = "";
        if (string.IsNullOrEmpty(text)) {
            return;
        }

        string[] lines = text.Split('\n');
        int i = 0;
        while (i < lines.Length && string.IsNullOrEmpty(lines[i])) {
            i++;
        }

        if (i >= lines.Length) {
            return;
        }

        title = lines[i];
        i++;
        if (i < lines.Length && string.IsNullOrEmpty(lines[i])) {
            i++;
        }

        if (i >= lines.Length) {
            return;
        }

        body = lines[i];
        i++;
        while (i < lines.Length) {
            body += "\n" + lines[i];
            i++;
        }
    }

    static string LogicLine(Attack attack) {
        int half = attack.Damage / 2;
        return attack switch {
            Vertical2Attack => Lookup("Attack.Logic.Vertical2", attack.Damage, half),
            Vertical3Attack => Lookup("Attack.Logic.Vertical3", attack.Damage, half),
            SidesAttack => Lookup("Attack.Logic.Side", attack.Damage),
            TelegraphedAttack => Lookup("Attack.Logic.Telegraphed"),
            ColumnAttack => Lookup("Attack.Logic.Column"),
            BurnAttack burn => Lookup("Attack.Logic.Burn", burn.Turns),
            _ => Lookup("Attack.Logic.Simple"),

        };
    }

    static string JoinLines(params string[] lines) {
        string text = "";
        foreach (string line in lines) {
            if (string.IsNullOrEmpty(line)) {
                continue;
            }

            if (text.Length > 0) {
                text += "\n";
            }

            text += line;
        }

        return text;
    }

    static string Lookup(string key, params object[] args) {
        try {
            LocalizedString s = new LocalizedString();
            s.SetReference("Actions", key);
            return s.GetLocalizedString(args);
        } catch {
            return "";
        }
    }
}
