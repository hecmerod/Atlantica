using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class ActionHover {
    public static ActionType? Current { get; private set; }
    public static event Action<ActionType?> Changed;

    public static void Set(ActionType? type) {
        Current = type;
        Changed?.Invoke(Current);
    }

    public static void Clear() {
        Set(null);
    }
}
