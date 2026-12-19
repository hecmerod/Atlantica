using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class CharacterSelection
{
    public static Character Current { get; private set; }
    public static event Action<Character> Changed;

    public static void Set(Character character)
    {
        Current = character;
        Changed?.Invoke(Current);
    }

    public static void Clear()
    {
        Set(null);
    }
}
