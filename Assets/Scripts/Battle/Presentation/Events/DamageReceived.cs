using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class DamageReceived {
    public struct Hit {
        public Character Character;
        public int Amount;
    }

    public static Hit Current { get; private set; }
    public static event Action<Hit> Raised;

    public static void Raise(Character character, int amount) {
        Current = new Hit { Character = character, Amount = amount };
        Raised?.Invoke(Current);
    }
}
