using System.Collections.Generic;
using UnityEngine;

public static class FindActionIcon {
    public static Sprite Find(Action action, List<ActionIcon> icons) {
        if (action == null || icons == null) {
            return null;
        }

        foreach (ActionIcon entry in icons) {
            if (entry != null && entry.NameKey == action.NameKey) {
                return entry.Sprite;
            }
        }

        return null;
    }
}
