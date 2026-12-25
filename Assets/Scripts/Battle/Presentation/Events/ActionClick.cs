using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class ActionClick {
    public static event System.Action<Action> Raised;

    public static void Raise(Action action) {
        Raised?.Invoke(action);
    }
}
