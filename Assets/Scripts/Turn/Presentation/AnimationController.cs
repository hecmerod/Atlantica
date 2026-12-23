using System.Collections;
using UnityEngine;

public class AnimationController : MonoBehaviour {
    const float PlayInterval = 0.4f;

    Coroutine presenting;

    void OnEnable() {
        FightPresent.Raised += OnFightPresent;
    }

    void OnDisable() {
        FightPresent.Raised -= OnFightPresent;
        if (presenting != null) {
            StopCoroutine(presenting);
            presenting = null;
        }
    }

    void OnFightPresent() {
        if (presenting != null)
            return;

        presenting = StartCoroutine(Present());
    }

    IEnumerator Present() {
        PresentationState state = new PresentationState(BattleSession.Intents);

        while (state.HasPendingResolves || Time.time < state.DeathWaitUntil) {
            CharacterController[] views = FindObjectsByType<CharacterController>();

            FinishCompletedPresentations(state);
            ResolveReadyIntents(state, views);

            if (!state.HasPendingResolves) {
                if (Time.time < state.DeathWaitUntil) {
                    yield return null;
                    continue;
                }

                break;
            }

            StartNextPresentation(state, views);
            yield return null;
        }

        presenting = null;
        PresentationEnd.Raise();
    }

    static void FinishCompletedPresentations(PresentationState state) {
        float now = Time.time;
        foreach (IntentPlayback playback in state.Playbacks) {
            if (!playback.Started || playback.PresentationFinished || now < playback.EndTime)
                continue;

            FinishIntentPresentation.Finish(playback);
        }
    }

    static void ResolveReadyIntents(PresentationState state, CharacterController[] views) {
        while (state.HasPendingResolves) {
            IntentPlayback playback = state.Playbacks[state.ResolveIndex];
            if (playback.Skipped) {
                state.ResolveIndex++;
                continue;
            }

            if (!playback.Started || !playback.PresentationFinished) {
                break;
            }

            IntentResolve.Raise(playback.Intent);
            playback.Resolved = true;
            state.Executing.Remove(playback.Intent);
            state.ResolveIndex++;

            float deathDuration = PresentDeaths.PlayPending(views, PlayInterval);
            if (deathDuration > 0f) {
                state.DeathWaitUntil = Time.time + deathDuration;
            }
        }
    }

    static void StartNextPresentation(PresentationState state, CharacterController[] views) {
        state.SkipDeadActors();
        if (!state.HasPendingStarts)
            return;

        IntentPlayback playback = state.Playbacks[state.NextIndex];
        Intent intent = playback.Intent;

        bool blocked = IntentTargetHelper.IsBlocked(
            intent,
            state.Executing,
            BattleSession.AllyOccupants,
            BattleSession.EnemyOccupants
        );
        bool waitingInterval =
            state.HasLastStartTime && Time.time < state.LastStartTime + PlayInterval;
        bool waitingDeath = Time.time < state.DeathWaitUntil;

        if (blocked || waitingInterval || waitingDeath)
            return;

        CharacterController view = FindCharacterView.Find(views, intent.Actor, intent.IsEnemy);
        IntentPreview.Show(intent);
        IntentPlay.Raise(intent);

        IntentPresentation presentation = StartIntentPresentation.Start(
            intent,
            view,
            BattleSession.Occupants(intent.IsEnemy),
            intent.IsEnemy ? BattleSession.EnemyGrid : BattleSession.AllyGrid,
            views,
            PlayInterval
        );

        playback.View = view;
        playback.PartnerView = presentation.PartnerView;
        playback.CorpseViews = presentation.CorpseViews;
        playback.EndTime = Time.time + presentation.Duration;
        playback.ClipPlayed = presentation.ClipPlayed;
        playback.MoveTraveled = presentation.MoveTraveled;
        playback.Started = true;
        state.Executing.Add(intent);
        state.LastStartTime = Time.time;
        state.HasLastStartTime = true;
        state.NextIndex++;
    }
}
