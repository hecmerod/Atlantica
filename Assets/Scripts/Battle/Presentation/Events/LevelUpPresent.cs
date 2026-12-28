using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class LevelUpPresent {
    public struct Change {
        public Character Character;
        public int Level;
    }

    public static Change Current { get; private set; }
    public static event Action<Change> Raised;

    public static void Raise(Character character, int level) {
        Current = new Change { Character = character, Level = level };
        Raised?.Invoke(Current);
    }
}
