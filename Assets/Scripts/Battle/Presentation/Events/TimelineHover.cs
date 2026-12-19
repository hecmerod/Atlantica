using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class TimelineHover
{
    public static Intent Current { get; private set; }
    public static event Action<Intent> Changed;

    public static void Set(Intent intent)
    {
        Current = intent;
        Changed?.Invoke(Current);
    }

    public static void Clear()
    {
        Set(null);
    }
}
