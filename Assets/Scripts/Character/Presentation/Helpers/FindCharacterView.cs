using System.Collections.Generic;

public static class FindCharacterView {
    public static CharacterController Find(
        CharacterController[] views,
        Character character,
        BattleSide side
    ) {
        if (views == null || character == null) {
            return null;
        }

        foreach (CharacterController view in views) {
            if (view != null && view.Character == character && view.Side == side) {
                return view;
            }
        }

        return null;
    }

    public static CharacterController[] FindAllDeadAtCell(
        CharacterController[] views,
        int row,
        int column,
        BattleSide side
    ) {
        if (views == null) {
            return System.Array.Empty<CharacterController>();
        }

        List<CharacterController> matches = new List<CharacterController>();
        foreach (CharacterController view in views) {
            if (
                view != null
                && view.Side == side
                && view.Character != null
                && !view.Character.IsAlive
                && view.DeathPresented
                && view.Row == row
                && view.Column == column
            ) {
                matches.Add(view);
            }
        }

        return matches.ToArray();
    }
}