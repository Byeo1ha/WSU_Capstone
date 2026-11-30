using UnityEngine;

[RequireComponent(typeof(Animator))]
public class FinalBossAnimation : MonoBehaviour
{
    [SerializeField] private BossApproach approach;

    private Animator animator;

    private readonly int comboState = Animator.StringToHash("Base Layer.ComboPattern.FinalBoss_Combo");
    private readonly int tripleSlashState = Animator.StringToHash("Base Layer.TripleSlashPattern.FinalBossTrippleSlash");
    private readonly int boundSlashState = Animator.StringToHash("Base Layer.BoundSlash.FinalBossBoundSlash");
    private readonly int upSlashState = Animator.StringToHash("Base Layer.UpSlash.FinalBossUpSlash");
    
    public bool CanPlayCombo => isActiveAndEnabled && animator != null && animator.isActiveAndEnabled && animator.HasState(0, comboState);
    public bool CanPlayTripleSlash => isActiveAndEnabled && animator != null && animator.isActiveAndEnabled && animator.HasState(0, tripleSlashState);
    public bool CanPlayBoundSlash => isActiveAndEnabled && animator != null && animator.isActiveAndEnabled && animator.HasState(0, boundSlashState);
    public bool CanPlayUpSlash => isActiveAndEnabled && animator != null && animator.isActiveAndEnabled && animator.HasState(0, upSlashState);

    public bool HasComboClipEnded
    {
        get
        {
            if (!CanPlayCombo)
                return false;

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);

            return state.fullPathHash == comboState && state.normalizedTime >= 1f;
        }
    }
    private void Awake()
    {
        animator = GetComponent<Animator>();

        if (approach != null)
            return;

        Debug.LogError("보스 접근 컴포넌트를 연결해 주세요.", this);
        enabled = false;
    }

    private void Update()
    {
        if (!animator.isActiveAndEnabled)
            return;

        animator.SetBool("isWalk", approach.IsApproaching);
    }

    public void StartComboAnim()
    {
        if (!animator.isActiveAndEnabled)
            return;

        animator.ResetTrigger("FinishCombo");
        animator.ResetTrigger("CancelCombo");
        animator.ResetTrigger("StartCombo");
        animator.SetTrigger("StartCombo");
    }

    public void FinishComboAnim()
    {
        if (!animator.isActiveAndEnabled)
            return;

        animator.ResetTrigger("StartCombo");
        animator.ResetTrigger("CancelCombo");
        animator.SetTrigger("FinishCombo");
    }

    public void CancelComboAnim()
    {
        animator.ResetTrigger("StartCombo");
        animator.ResetTrigger("FinishCombo");

        if (!animator.isActiveAndEnabled)
            return;

        animator.SetTrigger("CancelCombo");
    }

    public void StartDashAnim()
    {
        if (animator == null || !animator.isActiveAndEnabled)
            return;

        animator.ResetTrigger("FinishDash");
        animator.ResetTrigger("CancelDash");
        animator.ResetTrigger("StartDashWindup");
        animator.SetTrigger("StartDashWindup");
    }

    public void FinishDashAnim()
    {
        if (animator == null || !animator.isActiveAndEnabled)
            return;
        
        animator.ResetTrigger("StartDashWindup");
        animator.ResetTrigger("CancelDash");
        animator.SetTrigger("FinishDash");
    }

    public void CancelDashAnim()
    {
        if (animator == null)
            return;

        animator.ResetTrigger("StartDashWindup");
        animator.ResetTrigger("FinishDash");
        
        if (!animator.isActiveAndEnabled)
            return;

        animator.SetTrigger("CancelDash");
    }

    public void StartTripleSlashAnim()
    {
        if (!CanPlayTripleSlash)
            return;

        animator.ResetTrigger("FinishTripleSlash");
        animator.ResetTrigger("CancelTripleSlash");
        animator.ResetTrigger("StartTripleSlash");
        animator.SetTrigger("StartTripleSlash");
    }

    public void FinishTripleSlashAnim()
    {
        if (animator == null || !animator.isActiveAndEnabled)
            return;

        animator.ResetTrigger("StartTripleSlash");
        animator.ResetTrigger("CancelTripleSlash");
        animator.SetTrigger("FinishTripleSlash");
    }

    public void CancelTripleSlashAnim()
    {
        if (animator == null)
            return;

        animator.ResetTrigger("StartTripleSlash");
        animator.ResetTrigger("FinishTripleSlash");

        if (!animator.isActiveAndEnabled)
            return;

        animator.SetTrigger("CancelTripleSlash");
    }

    public void StartUpSlashAnim()
    {
        if (!CanPlayUpSlash)
            return;

        animator.ResetTrigger("FinishUpSlash");
        animator.ResetTrigger("CancelUpSlash");
        animator.ResetTrigger("StartUpSlash");
        animator.SetTrigger("StartUpSlash");
    }

    public void FinishUpSlashAnim()
    {
        if (animator == null || !animator.isActiveAndEnabled)
            return;

        animator.ResetTrigger("StartUpSlash");
        animator.ResetTrigger("CancelUpSlash");
        animator.SetTrigger("FinishUpSlash");
    }

    public void CancelUpSlashAnim()
    {
        if (animator == null)
            return;

        animator.ResetTrigger("StartUpSlash");
        animator.ResetTrigger("FinishUpSlash");

        if (!animator.isActiveAndEnabled)
            return;

        animator.SetTrigger("CancelUpSlash");
    }

    public void StartBoundSlashAnim()
    {
        if (!CanPlayBoundSlash)
            return;

        animator.ResetTrigger("FinishBoundSlash");
        animator.ResetTrigger("CancelBoundSlash");
        animator.ResetTrigger("StartBoundSlash");
        animator.SetTrigger("StartBoundSlash");
    }

    public void FinishBoundSlashAnim()
    {
        if (animator == null || !animator.isActiveAndEnabled)
            return;

        animator.ResetTrigger("StartBoundSlash");
        animator.ResetTrigger("CancelBoundSlash");
        animator.SetTrigger("FinishBoundSlash");
    }

    public void CancelBoundSlashAnim()
    {
        if (animator == null)
            return;

        animator.ResetTrigger("StartBoundSlash");
        animator.ResetTrigger("FinishBoundSlash");

        if (!animator.isActiveAndEnabled)
            return;

        animator.SetTrigger("CancelBoundSlash");
    }
}
