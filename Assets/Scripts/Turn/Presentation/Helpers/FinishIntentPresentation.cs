public static class FinishIntentPresentation {
    public static void Finish(IntentPlayback playback) {
        if (playback.ClipPlayed && playback.View != null && !playback.View.DeathPresented) {
            playback.View.ResetBodyPose();
        }

        if (playback.MoveTraveled) {
            if (playback.View != null) {
                playback.View.FinishMoveTravel();
            }

            if (playback.PartnerView != null) {
                playback.PartnerView.FinishMoveTravel();
            }

            if (playback.CorpseViews != null) {
                foreach (CharacterController corpseView in playback.CorpseViews) {
                    if (corpseView != null) {
                        corpseView.FinishMoveTravel();
                    }
                }
            }
        }

        playback.PresentationFinished = true;
    }
}
