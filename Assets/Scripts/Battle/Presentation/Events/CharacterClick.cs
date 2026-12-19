using System;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static partial class CharacterClick
{
    public static CharacterController Current { get; private set; }
    public static bool Consumed { get; private set; }
    public static event Action<CharacterController> Raised;

    public static void Raise(CharacterController character)
    {
        Current = character;
        Consumed = false;
        Raised?.Invoke(Current);
    }

    public static void Consume()
    {
        Consumed = true;
    }
}
