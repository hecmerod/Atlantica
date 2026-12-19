public static class FindCharacterView
{
    public static CharacterController Find(CharacterController[] views, Character character, bool isEnemy)
    {
        if (views == null || character == null)
        {
            return null;
        }

        foreach (CharacterController view in views)
        {
            if (view != null && view.Character == character && view.IsEnemy == isEnemy)
            {
                return view;
            }
        }

        return null;
    }
}
