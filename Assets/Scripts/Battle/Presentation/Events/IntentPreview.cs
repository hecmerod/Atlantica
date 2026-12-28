using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class IntentPreview {
    public static Intent Current { get; private set; }
    public static event Action<Intent> Changed;

    public static void Show(Intent intent) {
        Current = intent;
        Changed?.Invoke(intent);
    }

    public static void Clear() {
        Current = null;
        Changed?.Invoke(null);
    }
}
