using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class FightPresent
{
    public static event System.Action Raised;

    public static void Raise()
    {
        Raised?.Invoke();
    }
}
