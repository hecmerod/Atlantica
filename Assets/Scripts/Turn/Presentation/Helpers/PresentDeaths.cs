using UnityEngine;

public static class PresentDeaths {
    public static float PlayPending(CharacterController[] views, float fallbackDuration) {
        if (views == null) {
            return 0f;
        }

        float duration = 0f;
        bool anyDeath = false;
        foreach (CharacterController view in views) {
            if (
                view != null
                && view.Character != null
                && !view.Character.IsAlive
                && !view.DeathPresented
            ) {
                anyDeath = true;
                duration = Mathf.Max(duration, view.PlayDeath());
            }
        }

        if (anyDeath && duration <= 0f) {
            return fallbackDuration;
        }

        return duration;
    }
}
