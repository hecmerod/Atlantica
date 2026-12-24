using UnityEngine;

public static class CharacterAnimationHelper {
    public static bool UsesAnimator(Animator animator) =>
        animator != null && animator.runtimeAnimatorController != null;

    public static bool HasState(Animator animator, string state) {
        if (!UsesAnimator(animator)) {
            return false;
        }

        return animator.HasState(0, Animator.StringToHash(state));
    }

    public static float PlayState(
        Animator animator,
        string state,
        AnimationClip clip,
        float fade
    ) {
        if (clip == null || !UsesAnimator(animator)) {
            return 0f;
        }

        animator.CrossFadeInFixedTime(state, fade, 0, 0f);
        return clip.length;
    }

    public static float PlayLegacy(Animation animation, AnimationClip clip, bool hold) {
        if (clip == null || animation == null) {
            return 0f;
        }

        animation.Stop();
        if (hold) {
            clip.wrapMode = WrapMode.ClampForever;
        }

        if (animation.GetClip(clip.name) == null) {
            animation.AddClip(clip, clip.name);
        }

        animation.Play(clip.name);
        if (hold) {
            AnimationState state = animation[clip.name];
            if (state != null) {
                state.wrapMode = WrapMode.ClampForever;
            }
        }

        return clip.length;
    }
}