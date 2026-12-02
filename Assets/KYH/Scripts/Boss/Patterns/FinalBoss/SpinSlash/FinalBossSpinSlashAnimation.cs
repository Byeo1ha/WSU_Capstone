using UnityEngine;

[RequireComponent(typeof(Animator))]
public class FinalBossSpinSlashAnimation : MonoBehaviour
{
    [Header("회전칼 표시와 Animator")]
    [SerializeField] private Animator bladeAnimator;
    [SerializeField] private SpriteRenderer bladeRenderer;

    private Animator bossAnimator;
    private bool isPlaying;

    private readonly int windupState =
        Animator.StringToHash("Base Layer.SpinSlash.SpinSlash_Windup");
    private readonly int chaseState =
        Animator.StringToHash("Base Layer.SpinSlash.SpinSlash_Chase");
    private readonly int finishState =
        Animator.StringToHash("Base Layer.SpinSlash.SpinSlash_Finish");
    private readonly int bladeState =
        Animator.StringToHash("Base Layer.SpinSlash_Blade");

    public bool CanPlay =>
        isActiveAndEnabled &&
        bossAnimator != null && bossAnimator.isActiveAndEnabled &&
        bossAnimator.HasState(0, windupState) &&
        bossAnimator.HasState(0, chaseState) &&
        bossAnimator.HasState(0, finishState) &&
        bladeAnimator != null && bladeAnimator != bossAnimator &&
        bladeAnimator.gameObject.activeInHierarchy &&
        bladeAnimator.runtimeAnimatorController != null &&
        bladeAnimator.HasState(0, bladeState) &&
        bladeRenderer != null && bladeRenderer.gameObject.activeInHierarchy;

    private void Awake()
    {
        bossAnimator = GetComponent<Animator>();
        StopBlade();
    }

    public void StartSpinSlashAnim()
    {
        if (!CanPlay)
            return;

        StopBlade();
        ResetTriggers();
        isPlaying = true;
        bossAnimator.SetTrigger("StartSpinSlash");
    }

    public void StartSpinSlashChaseAnim()
    {
        if (!isPlaying || !CanPlay)
            return;

        ResetTriggers();
        bossAnimator.SetTrigger("ChaseSpinSlash");

        bladeAnimator.enabled = true;
        bladeAnimator.speed = 1f;
        bladeAnimator.Rebind();
        bladeAnimator.Update(0f);
        bladeRenderer.enabled = true;
    }

    public void StartSpinSlashFinishAnim()
    {
        StopBlade();

        if (!isPlaying || !CanPlay)
            return;

        ResetTriggers();
        bossAnimator.SetTrigger("FinishSpinSlash");
    }

    public void FinishSpinSlashAnim()
    {
        StopBlade();

        if (!isPlaying)
            return;

        isPlaying = false;

        if (bossAnimator == null)
            return;

        ResetTriggers();

        if (bossAnimator.isActiveAndEnabled)
            bossAnimator.SetTrigger("EndSpinSlash");
    }

    public void CancelSpinSlashAnim()
    {
        StopBlade();

        if (!isPlaying)
            return;

        isPlaying = false;

        if (bossAnimator == null)
            return;

        ResetTriggers();

        if (bossAnimator.isActiveAndEnabled)
            bossAnimator.SetTrigger("CancelSpinSlash");
    }

    private void StopBlade()
    {
        if (bladeAnimator != null && bladeAnimator != bossAnimator)
            bladeAnimator.enabled = false;

        if (bladeRenderer != null)
            bladeRenderer.enabled = false;
    }

    private void ResetTriggers()
    {
        bossAnimator.ResetTrigger("StartSpinSlash");
        bossAnimator.ResetTrigger("ChaseSpinSlash");
        bossAnimator.ResetTrigger("FinishSpinSlash");
        bossAnimator.ResetTrigger("EndSpinSlash");
        bossAnimator.ResetTrigger("CancelSpinSlash");
    }

    private void OnDisable()
    {
        CancelSpinSlashAnim();
    }
}
