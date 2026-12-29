using UnityEngine;

public struct IntentPresentation {
    public float Duration;
    public float ResolveDelay;
    public bool ClipPlayed;
    public bool MoveTraveled;
    public CharacterController PartnerView;
    public CharacterController[] CorpseViews;
}

public static class StartIntentPresentation {
    public static IntentPresentation Start(
        Intent intent,
        CharacterController view,
        Occupancy occupancy,
        Grid grid,
        CharacterController[] views,
        float interval
    ) {
        IntentPresentation presentation = new IntentPresentation {
            Duration = interval,
            ResolveDelay = interval
        };

        if (
            intent.Action is Guard
            && view != null
            && view.HasGuardAnimation
        ) {
            float clipLength = view.PlayGuard();
            if (clipLength > 0f) {
                presentation.Duration = clipLength;
                presentation.ClipPlayed = true;
                presentation.ResolveDelay = Mathf.Min(
                    clipLength * CharacterController.AttackImpactNormalizedTime,
                    clipLength
                );
            } else {
                presentation.Duration = interval;
                presentation.ResolveDelay = interval;
                presentation.ClipPlayed = false;
            }

            return presentation;
        }

        if (
            intent.Action is Summon
            && view != null
            && view.HasSummonAnimation
        ) {
            float clipLength = view.PlaySummon();
            if (clipLength > 0f) {
                presentation.Duration = clipLength;
                presentation.ClipPlayed = true;
                presentation.ResolveDelay = Mathf.Min(
                    clipLength * CharacterController.AttackImpactNormalizedTime,
                    clipLength
                );
            } else {
                presentation.Duration = interval;
                presentation.ResolveDelay = interval;
                presentation.ClipPlayed = false;
            }

            return presentation;
        }

        if (
            intent.Action is Heal
            && view != null
            && view.HasHealAnimation
        ) {
            float clipLength = view.PlayHeal();
            if (clipLength > 0f) {
                presentation.Duration = clipLength;
                presentation.ClipPlayed = true;
                presentation.ResolveDelay = Mathf.Min(
                    clipLength * CharacterController.AttackImpactNormalizedTime,
                    clipLength
                );
            } else {
                presentation.Duration = interval;
                presentation.ResolveDelay = interval;
                presentation.ClipPlayed = false;
            }

            return presentation;
        }

        if (
            (intent.Action is Attack || intent.Action is Heal || intent.Action is Summon)
            && view != null
            && view.HasAttackAnimation
        ) {
            float clipLength = view.PlayAttack();
            if (clipLength > 0f) {
                presentation.Duration = clipLength;
                presentation.ClipPlayed = true;
                presentation.ResolveDelay = Mathf.Min(
                    clipLength * CharacterController.AttackImpactNormalizedTime,
                    clipLength
                );
            } else {
                presentation.Duration = interval;
                presentation.ResolveDelay = interval;
                presentation.ClipPlayed = false;
            }

            return presentation;
        }

        if (
            intent.Action is Move
            && intent.Cell != null
            && MoveTravelHelper.TryGetTravel(
                intent,
                occupancy,
                grid,
                out Vector3 from,
                out Vector3 to,
                out Character partner
            )
            && view != null
        ) {
            view.BeginMoveTravel(from, to, interval);

            if (partner != null) {
                CharacterController partnerView = FindCharacterView.Find(
                    views,
                    partner,
                    intent.Side
                );
                if (partnerView != null) {
                    partnerView.BeginMoveTravel(to, from, interval);
                    presentation.PartnerView = partnerView;
                }
            } else {
                CharacterController[] corpseViews = FindCharacterView.FindAllDeadAtCell(
                    views,
                    intent.Cell.Row,
                    intent.Cell.Column,
                    intent.Side
                );
                foreach (CharacterController corpseView in corpseViews) {
                    if (corpseView != null) {
                        corpseView.BeginMoveTravel(to, from, interval);
                    }
                }

                presentation.CorpseViews = corpseViews;
            }

            presentation.Duration = interval;
            presentation.ResolveDelay = interval;
            presentation.MoveTraveled = true;
        }

        return presentation;
    }
}
