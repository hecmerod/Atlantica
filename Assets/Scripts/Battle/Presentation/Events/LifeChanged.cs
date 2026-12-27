using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class LifeChanged {
    public struct Change {
        public Character Character;
        public int Amount;
        public bool IsHeal;
    }

    public static Change Current { get; private set; }
    public static event Action<Change> Raised;

    public static void Raise(Character character, int amount, bool isHeal) {
        Current = new Change { Character = character, Amount = amount, IsHeal = isHeal };
        Raised?.Invoke(Current);
    }
}
