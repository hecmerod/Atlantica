using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class AttackClick
{
    public static event System.Action Raised;

    public static void Raise()
    {
        Raised?.Invoke();
    }
}
