public static class CharacterFactory {
    public static Character Create(CharacterSO source) {
        if (source == null) {
            return null;
        }

        Character character = source is EnemySO ? new Enemy() : new Ally();
        character.Id = source.Id;
        character.Life = new Life { Current = source.Life, MaxValue = source.Life };
        character.Speed = source.Speed;
        character.Actions = source.Actions;
        if (character is Ally ally && source is AllySO allySO) {
            ally.Level = allySO.Level;
            ally.Experience = allySO.Experience;
        }
        if (character is Enemy enemy && source is EnemySO enemySO) {
            enemy.ExperienceDropped = enemySO.ExperienceDropped;
        }
        return character;
    }
}
