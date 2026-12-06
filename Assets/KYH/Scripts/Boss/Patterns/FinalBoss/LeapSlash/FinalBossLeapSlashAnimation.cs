using UnityEngine;

[RequireComponent(typeof(Animator))]
public class FinalBossLeapSlashAnimation : MonoBehaviour
{
    [Header("도약 시작 이펙트 - 보스 Animator와 별도")]
    [SerializeField] private Animator startEffectAnimator;
    [SerializeField] private SpriteRenderer startEffectRenderer;

    private Animator bossAnimator;
    private float originalSpeed;
    private bool isPlaying;
    private bool isHolding;
    private bool effectPlaying;
    private Vector3 effectPosition;

    private readonly int windupState = Animator.StringToHash("Base Layer.LeapSlash.LeapSlash_Windup");
    private readonly int jumpState = Animator.StringToHash("Base Layer.LeapSlash.LeapSlash_Jump");
    private readonly int diveState = Animator.StringToHash("Base Layer.LeapSlash.LeapSlash_Dive");
    private readonly int landState = Animator.StringToHash("Base Layer.LeapSlash.LeapSlash_Land");
    private readonly int damageState = Animator.StringToHash("Base Layer.LeapSlash.FinalBossDamage");
    private readonly int effectState = Animator.StringToHash("Base Layer.LeapSlash_StartEffect");

    public bool CanPlay => isActiveAndEnabled && bossAnimator != null &&
        bossAnimator.isActiveAndEnabled &&
        bossAnimator.HasState(0, windupState) && bossAnimator.HasState(0, jumpState) &&
        bossAnimator.HasState(0, diveState) && bossAnimator.HasState(0, landState) &&
        bossAnimator.HasState(0, damageState) && startEffectAnimator != null &&
        startEffectAnimator != bossAnimator && startEffectAnimator.gameObject.activeInHierarchy &&
        startEffectAnimator.HasState(0, effectState) && startEffectRenderer != null &&
        startEffectRenderer.gameObject.activeInHierarchy;

    private void Awake()
    {
        bossAnimator = GetComponent<Animator>();
        StopEffect();
    }

    public void StartLeapSlashAnim()
    {
        if (!CanPlay)
            return;

        originalSpeed = bossAnimator.speed;
        isPlaying = true;
        ResetTriggers();
        StopEffect();
        bossAnimator.SetTrigger("StartLeapSlash");
    }

    public void HoldWindup()
    {
        if (!isPlaying || isHolding)
            return;

        isHolding = true;
        bossAnimator.speed = 0f;
    }

    public void StartJumpAnim(Vector3 position)
    {
        if (!isPlaying || !CanPlay)
            return;

        RestoreSpeed();
        ResetTriggers();
        bossAnimator.SetTrigger("JumpLeapSlash");

        effectPosition = position;
        startEffectAnimator.transform.position = position;
        startEffectAnimator.enabled = true;
        startEffectAnimator.speed = 1f;
        startEffectAnimator.Rebind();
        startEffectAnimator.Update(0f);
        startEffectRenderer.enabled = true;
        effectPlaying = true;
    }

    public bool TryGetJumpProgress(out float progress)
    {
        progress = 0f;

        if (!CanPlay)
            return false;

        AnimatorStateInfo state = bossAnimator.GetCurrentAnimatorStateInfo(0);

        if (state.fullPathHash != jumpState)
        {
            if (!bossAnimator.IsInTransition(0))
                return false;

            state = bossAnimator.GetNextAnimatorStateInfo(0);

            if (state.fullPathHash != jumpState)
                return false;
        }

        progress = Mathf.Clamp01(state.normalizedTime);
        return true;
    }

    public void StartDiveAnim()
    {
        if (!isPlaying || !CanPlay)
            return;

        ResetTriggers();
        bossAnimator.SetTrigger("DiveLeapSlash");
    }

    public void StartLandAnim()
    {
        if (!isPlaying || !CanPlay)
            return;

        ResetTriggers();
        bossAnimator.SetTrigger("LandLeapSlash");
    }

    public void StartDamageAnim()
    {
        if (!isPlaying || !CanPlay)
            return;

        RestoreSpeed();
        ResetTriggers();
        bossAnimator.SetTrigger("DamageLeapSlash");
    }

    public void FinishLeapSlashAnim()
    {
        EndAnimation("EndLeapSlash");
    }

    public void CancelLeapSlashAnim()
    {
        EndAnimation("CancelLeapSlash");
    }

    private void EndAnimation(string trigger)
    {
        StopEffect();

        if (!isPlaying)
            return;

        RestoreSpeed();
        isPlaying = false;

        if (bossAnimator == null)
            return;

        ResetTriggers();

        if (bossAnimator.isActiveAndEnabled)
            bossAnimator.SetTrigger(trigger);
    }

    private void LateUpdate()
    {
        if (!effectPlaying)
            return;

        // 보스의 자식이어도 시작 이펙트는 도약한 바닥 위치에 남긴다.
        startEffectAnimator.transform.position = effectPosition;

        if (startEffectAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f)
            StopEffect();
    }

    private void RestoreSpeed()
    {
        if (!isHolding)
            return;

        isHolding = false;

        if (bossAnimator != null)
            bossAnimator.speed = originalSpeed;
    }

    private void StopEffect()
    {
        effectPlaying = false;

        if (startEffectAnimator != null && startEffectAnimator != bossAnimator)
            startEffectAnimator.enabled = false;

        if (startEffectRenderer != null)
            startEffectRenderer.enabled = false;
    }

    private void ResetTriggers()
    {
        bossAnimator.ResetTrigger("StartLeapSlash");
        bossAnimator.ResetTrigger("JumpLeapSlash");
        bossAnimator.ResetTrigger("DiveLeapSlash");
        bossAnimator.ResetTrigger("LandLeapSlash");
        bossAnimator.ResetTrigger("DamageLeapSlash");
        bossAnimator.ResetTrigger("EndLeapSlash");
        bossAnimator.ResetTrigger("CancelLeapSlash");
    }

    private void OnDisable()
    {
        CancelLeapSlashAnim();
    }
}
