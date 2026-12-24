using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class EnemyBatallionSelection {
    public static BatallionSO Current { get; private set; }
    public static event Action<BatallionSO> Changed;

    public static void Set(BatallionSO batallion) {
        Current = batallion;
        Changed?.Invoke(Current);
    }

    public static void Clear() {
        Set(null);
    }
}
