using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class IntentPreview
{
    public static event Action<Intent> Changed;

    public static void Show(Intent intent)
    {
        Changed?.Invoke(intent);
    }

    public static void Clear()
    {
        Changed?.Invoke(null);
    }
}
