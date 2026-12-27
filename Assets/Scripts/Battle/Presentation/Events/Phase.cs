using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class Phase {
    public static BattlePhase Current { get; private set; }
    public static event Action<BattlePhase> Changed;

    public static void Set(BattlePhase phase) {
        Current = phase;
        Changed?.Invoke(Current);
    }

    public static void Clear() {
        Set(BattlePhase.Planification);
    }
}
