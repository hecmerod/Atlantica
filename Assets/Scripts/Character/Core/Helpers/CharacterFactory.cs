public static class CharacterFactory
{
    public static Character Create(CharacterSO source)
    {
        if (source == null)
        {
            return null;
        }

        Character character = source is EnemySO ? new Enemy() : new Ally();
        character.Id = source.Id;
        character.Life = new Life
        {
            Current = source.Life,
            MaxValue = source.Life,
        };
        character.Speed = source.Speed;
        character.Attack = source.Attack;
        character.Move = source.Move;
        character.Skill = source.Skill;
        return character;
    }
}
