using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class TimelineClick
{
    public static Intent Current { get; private set; }
    public static event Action<Intent> Raised;

    public static void Raise(Intent intent)
    {
        Current = intent;
        Raised?.Invoke(Current);
    }
}
