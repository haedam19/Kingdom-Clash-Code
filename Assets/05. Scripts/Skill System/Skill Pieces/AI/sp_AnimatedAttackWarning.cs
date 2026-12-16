using UnityEngine;

/// <summary>
/// 공격 경고 표시와 동시에 지정된 애니메이터 state를 경고 시간에 맞춰 재생합니다.
/// </summary>
public class sp_AnimatedAttackWarning : sp_AttackWarning
{
    private readonly Animator animator;
    private readonly float animationClipLength;
    private readonly string animatorStateName;
    private readonly string speedParameterName;
    private readonly AudioClip warningSound;
    private readonly float warningVolume;

    public sp_AnimatedAttackWarning(
        Skill skill,
        GameObject indicator,
        IndicatorType type,
        float warningTime,
        Animator animator,
        float animationClipLength,
        string animatorStateName,
        string speedParameterName,
        AudioClip warningSound = null,
        float warningVolume = 1f) : base(skill, indicator, type, warningTime)
    {
        this.animator = animator;
        this.animationClipLength = animationClipLength;
        this.animatorStateName = animatorStateName;
        this.speedParameterName = speedParameterName;
        this.warningSound = warningSound;
        this.warningVolume = Mathf.Clamp01(warningVolume);
    }

    public override void ActionEnter()
    {
        base.ActionEnter();

        if (warningSound != null && AudioManager.Instance != null)
        {
            float pitch = 1f;
            float animationDuration = animationClipLength / CalculateAnimationSpeed();
            if (animationDuration > 0f)
                pitch = Mathf.Clamp(warningSound.length / (animationDuration * 1.5f), 1f, 3f);

            AudioManager.Instance.Play(AudioChannel.SFX, warningSound, volume: warningVolume, pitch: pitch, startTime: 0.05f, followTarget: skill.controller.transform);
        }

        if (animator == null || string.IsNullOrEmpty(animatorStateName))
            return;

        if (!string.IsNullOrEmpty(speedParameterName))
            animator.SetFloat(speedParameterName, CalculateAnimationSpeed());

        animator.Play(animatorStateName);
    }

    public override void ActionExit()
    {
        ResetAnimationSpeed();
        base.ActionExit();
    }

    public override void ActionForceStop()
    {
        ResetAnimationSpeed();
        base.ActionForceStop();
    }

    private float CalculateAnimationSpeed()
    {
        if (animationClipLength <= 0f || _warningTime <= 0f)
            return 1f;

        return animationClipLength / _warningTime;
    }

    private void ResetAnimationSpeed()
    {
        if (animator == null || string.IsNullOrEmpty(speedParameterName))
            return;

        animator.SetFloat(speedParameterName, 1f);
    }
}
