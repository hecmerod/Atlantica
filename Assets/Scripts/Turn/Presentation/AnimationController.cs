using System.Collections;
using UnityEngine;

public class AnimationController : MonoBehaviour {
    const float PlayInterval = 0.6f;

    Coroutine presenting;
    LevelUpController levelUps;

    void Awake() {
        levelUps = GetComponent<LevelUpController>();
    }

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

        yield return DrainLevelUps();

        while (
            state.HasPendingResolves
            || Time.time < state.DeathWaitUntil
            || state.HasUnfinishedPresentations
        ) {
            CharacterController[] views = FindObjectsByType<CharacterController>();

            FinishCompletedPresentations(state);
            ResolveReadyIntents(state, views);

            if (!state.HasPendingResolves) {
                if (Time.time < state.DeathWaitUntil || state.HasUnfinishedPresentations) {
                    yield return null;
                    continue;
                }

                break;
            }

            if (Time.time < state.DeathWaitUntil || state.HasUnfinishedPresentations) {
                yield return null;
                continue;
            }

            if (levelUps != null && levelUps.HasQueued) {
                yield return DrainLevelUps();
                continue;
            }

            StartNextPresentation(state, views);
            yield return null;
        }

        yield return DrainLevelUps();

        presenting = null;
        PresentationEnd.Raise();
    }

    IEnumerator DrainLevelUps() {
        if (levelUps == null) {
            levelUps = GetComponent<LevelUpController>();
        }

        if (levelUps == null) {
            yield break;
        }

        while (levelUps.HasQueued) {
            levelUps.TryShowNext();
            if (!LevelUpController.IsPresenting && Time.time < levelUps.VfxReadyTime) {
                yield return null;
                continue;
            }

            yield return null;
        }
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

            if (!playback.Started || Time.time < playback.ResolveTime) {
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

        bool blocked = state.Executing.Exists(executing => executing.Affected.Contains(intent.Actor));
        bool waitingInterval =
            state.HasLastStartTime && Time.time < state.LastStartTime + PlayInterval;
        bool waitingDeath = Time.time < state.DeathWaitUntil;
        bool waitingPrevious = false;
        for (int i = 0; i < state.NextIndex; i++) {
            IntentPlayback previous = state.Playbacks[i];
            if (previous.Started && !previous.Skipped && !previous.PresentationFinished) {
                waitingPrevious = true;
                break;
            }
        }

        if (blocked || waitingInterval || waitingDeath || waitingPrevious)
            return;

        CharacterController view = FindCharacterView.Find(views, intent.Actor, intent.Side);
        IntentPreview.Show(intent);
        IntentPlay.Raise(intent);

        if (intent.Action != null && !intent.Action.CanExecute(intent)) {
            playback.View = view;
            playback.EndTime = Time.time + PlayInterval;
            playback.ResolveTime = Time.time + PlayInterval;
            playback.ClipPlayed = false;
            playback.MoveTraveled = false;
            playback.Started = true;
            state.Executing.Add(intent);
            state.LastStartTime = Time.time;
            state.HasLastStartTime = true;
            state.NextIndex++;
            return;
        }

        IntentPresentation presentation = StartIntentPresentation.Start(
            intent,
            view,
            BattleSession.Occupants(intent.Side).All,
            BattleSession.Grid(intent.Side),
            views,
            PlayInterval
        );

        playback.View = view;
        playback.PartnerView = presentation.PartnerView;
        playback.CorpseViews = presentation.CorpseViews;
        playback.EndTime = Time.time + presentation.Duration;
        playback.ResolveTime = Time.time + presentation.ResolveDelay;
        playback.ClipPlayed = presentation.ClipPlayed;
        playback.MoveTraveled = presentation.MoveTraveled;
        playback.Started = true;
        state.Executing.Add(intent);
        state.LastStartTime = Time.time;
        state.HasLastStartTime = true;
        state.NextIndex++;
    }
}
