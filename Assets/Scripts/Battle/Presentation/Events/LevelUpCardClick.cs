using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class LevelUpCardClick {
    public static int Current { get; private set; }
    public static event Action<int> Raised;

    public static void Raise(int index) {
        Current = index;
        Raised?.Invoke(Current);
    }
}
