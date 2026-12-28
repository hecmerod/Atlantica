public class Ally : Character {
    public int Level { get; set; }
    public int Experience { get; set; }

    public void GainExperience(int amount) {
        if (amount <= 0) {
            return;
        }

        Experience += amount;
        int cost = ExperienceHelper.ToNextLevel(Level);
        while (Experience >= cost) {
            Experience -= cost;
            Level++;
            LevelChanged.Raise(this, Level);
            cost = ExperienceHelper.ToNextLevel(Level);
        }
    }
}
