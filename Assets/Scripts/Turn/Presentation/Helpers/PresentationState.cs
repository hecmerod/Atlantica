using System.Collections.Generic;

public sealed class PresentationState {
    public readonly List<IntentPlayback> Playbacks;
    public readonly List<Intent> Executing = new List<Intent>();
    public int NextIndex;
    public int ResolveIndex;
    public bool HasLastStartTime;
    public float LastStartTime;
    public float DeathWaitUntil;

    public PresentationState(IReadOnlyList<Intent> order) {
        Playbacks = new List<IntentPlayback>(order.Count);
        for (int i = 0; i < order.Count; i++) {
            Playbacks.Add(new IntentPlayback { Intent = order[i] });
        }
    }

    public bool HasPendingResolves => ResolveIndex < Playbacks.Count;
    public bool HasPendingStarts => NextIndex < Playbacks.Count;

    public void SkipDeadActors() {
        while (NextIndex < Playbacks.Count) {
            IntentPlayback playback = Playbacks[NextIndex];
            Intent intent = playback.Intent;
            if (intent?.Actor == null || !intent.Actor.IsAlive) {
                playback.Skipped = true;
                NextIndex++;
                continue;
            }

            break;
        }
    }
}
