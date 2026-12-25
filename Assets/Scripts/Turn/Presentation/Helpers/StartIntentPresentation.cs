using UnityEngine;

public struct IntentPresentation {
    public float Duration;
    public bool ClipPlayed;
    public bool MoveTraveled;
    public CharacterController PartnerView;
    public CharacterController[] CorpseViews;
}

public static class StartIntentPresentation {
    public static IntentPresentation Start(
        Intent intent,
        CharacterController view,
        Character[,] occupants,
        Grid grid,
        CharacterController[] views,
        float interval
    ) {
        IntentPresentation presentation = new IntentPresentation { Duration = interval };

        if (intent.IntentAction == IntentAction.Attack && view != null && view.HasAttackAnimation) {
            presentation.Duration = view.PlayAttack();
            presentation.ClipPlayed = true;
            return presentation;
        }

        if (
            intent.IntentAction == IntentAction.Move
            && MoveTravelHelper.TryGetTravel(
                intent,
                occupants,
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
                    intent.IsEnemy
                );
                if (partnerView != null) {
                    partnerView.BeginMoveTravel(to, from, interval);
                    presentation.PartnerView = partnerView;
                }
            } else {
                CharacterController[] corpseViews = FindCharacterView.FindAllDeadAtCell(
                    views,
                    intent.Destination.Row,
                    intent.Destination.Column,
                    intent.IsEnemy
                );
                foreach (CharacterController corpseView in corpseViews) {
                    if (corpseView != null) {
                        corpseView.BeginMoveTravel(to, from, interval);
                    }
                }

                presentation.CorpseViews = corpseViews;
            }

            presentation.Duration = interval;
            presentation.MoveTraveled = true;
        }

        return presentation;
    }
}
