using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class EnemyBatallionClick {
    public static BatallionSO Current { get; private set; }
    public static event Action<BatallionSO> Raised;

    public static void Raise(BatallionSO batallion) {
        Current = batallion;
        Raised?.Invoke(Current);
    }
}
