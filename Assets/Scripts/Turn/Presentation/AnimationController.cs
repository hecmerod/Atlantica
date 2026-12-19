using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimationController : MonoBehaviour
{
    const float PlayInterval = 0.4f;

    Coroutine presenting;

    void OnEnable()
    {
        FightPresent.Raised += OnFightPresent;
    }

    void OnDisable()
    {
        FightPresent.Raised -= OnFightPresent;
        if (presenting != null)
        {
            StopCoroutine(presenting);
            presenting = null;
        }
    }

    void OnFightPresent()
    {
        if (presenting != null)
        {
            return;
        }

        presenting = StartCoroutine(Present());
    }

    IEnumerator Present()
    {
        List<Intent> order = new List<Intent>(FightController.Intents);
        List<IntentPlayback> playbacks = new List<IntentPlayback>(order.Count);
        for (int i = 0; i < order.Count; i++)
        {
            playbacks.Add(new IntentPlayback { Intent = order[i] });
        }

        int nextIndex = 0;
        int resolveIndex = 0;
        bool hasLastStartTime = false;
        float lastStartTime = 0f;
        List<Intent> executing = new List<Intent>();

        while (resolveIndex < playbacks.Count)
        {
            float now = Time.time;
            for (int i = 0; i < playbacks.Count; i++)
            {
                IntentPlayback playback = playbacks[i];
                if (!playback.Started || playback.PresentationFinished || now < playback.EndTime)
                {
                    continue;
                }

                if (playback.ClipPlayed && playback.View != null)
                {
                    playback.View.ResetBodyPose();
                }

                if (playback.MoveTraveled)
                {
                    if (playback.View != null)
                    {
                        playback.View.FinishMoveTravel();
                    }

                    if (playback.PartnerView != null)
                    {
                        playback.PartnerView.FinishMoveTravel();
                    }
                }

                playback.PresentationFinished = true;
            }

            while (resolveIndex < playbacks.Count)
            {
                IntentPlayback playback = playbacks[resolveIndex];
                if (playback.Skipped)
                {
                    resolveIndex++;
                    continue;
                }

                if (!playback.Started || !playback.PresentationFinished)
                {
                    break;
                }

                IntentResolve.Raise(playback.Intent);
                playback.Resolved = true;
                executing.Remove(playback.Intent);
                resolveIndex++;
            }

            if (resolveIndex >= playbacks.Count)
            {
                break;
            }

            while (nextIndex < playbacks.Count)
            {
                IntentPlayback playback = playbacks[nextIndex];
                Intent intent = playback.Intent;
                if (intent?.Actor == null || !intent.Actor.IsAlive)
                {
                    playback.Skipped = true;
                    nextIndex++;
                    continue;
                }

                break;
            }

            if (nextIndex < playbacks.Count)
            {
                IntentPlayback playback = playbacks[nextIndex];
                Intent intent = playback.Intent;
                bool blocked = IntentTargetHelper.IsBlocked(
                    intent,
                    executing,
                    BattleSession.AllyOccupants,
                    BattleSession.EnemyOccupants);
                bool waitingInterval = hasLastStartTime && Time.time < lastStartTime + PlayInterval;
                if (!blocked && !waitingInterval)
                {
                    CharacterController view = FindActorView(intent);
                    IntentPreview.Show(intent);
                    IntentPlay.Raise(intent);

                    float duration = PlayInterval;
                    bool clipPlayed = false;
                    bool moveTraveled = false;
                    CharacterController partnerView = null;
                    if (intent.Action == IntentAction.Attack && view != null && view.HasAttackAnimation)
                    {
                        duration = view.PlayAttack();
                        clipPlayed = true;
                    }
                    else if (intent.Action == IntentAction.Move)
                    {
                        Character[,] occupants = BattleSession.Occupants(intent.IsEnemy);
                        Grid grid = intent.IsEnemy ? BattleSession.EnemyGrid : BattleSession.AllyGrid;
                        if (MoveTravelHelper.TryGetTravel(intent, occupants, grid, out Vector3 from, out Vector3 to, out Character partner)
                            && view != null)
                        {
                            view.BeginMoveTravel(from, to, PlayInterval);
                            if (partner != null)
                            {
                                partnerView = FindCharacterView.Find(
                                    FindObjectsByType<CharacterController>(),
                                    partner,
                                    intent.IsEnemy);
                                if (partnerView != null)
                                {
                                    partnerView.BeginMoveTravel(to, from, PlayInterval);
                                }
                            }

                            duration = PlayInterval;
                            moveTraveled = true;
                        }
                    }

                    playback.View = view;
                    playback.PartnerView = partnerView;
                    playback.EndTime = Time.time + duration;
                    playback.ClipPlayed = clipPlayed;
                    playback.MoveTraveled = moveTraveled;
                    playback.Started = true;
                    executing.Add(intent);
                    lastStartTime = Time.time;
                    hasLastStartTime = true;
                    nextIndex++;
                }
            }

            yield return null;
        }

        presenting = null;
        PresentationEnd.Raise();
    }

    static CharacterController FindActorView(Intent intent)
    {
        if (intent == null)
        {
            return null;
        }

        CharacterController[] views = FindObjectsByType<CharacterController>();
        return FindCharacterView.Find(views, intent.Actor, intent.IsEnemy);
    }

    class IntentPlayback
    {
        public Intent Intent;
        public CharacterController View;
        public CharacterController PartnerView;
        public float EndTime;
        public bool ClipPlayed;
        public bool MoveTraveled;
        public bool PresentationFinished;
        public bool Resolved;
        public bool Started;
        public bool Skipped;
    }
}
