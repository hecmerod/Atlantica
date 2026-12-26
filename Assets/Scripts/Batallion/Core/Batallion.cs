using System.Collections.Generic;

public class Batallion {
    readonly List<Character> dead = new List<Character>();

    public List<Character> Characters { get; private set; }

    public IReadOnlyList<Character> Dead => dead;

    public bool HasLiving => Characters != null && Characters.Count > 0;

    public Batallion(List<Character> characters) => Characters = characters;

    public void RegisterDeath(Character character) {
        if (character == null || character.IsAlive) {
            return;
        }

        Characters.Remove(character);

        if (!dead.Contains(character)) {
            dead.Add(character);
        }
    }
}