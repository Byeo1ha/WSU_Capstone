using System.Collections.Generic;
using UnityEngine;

public class FinalBossUpSlashPattern : BossAttackPattern
{
    [Header("전투 연결")]
    [SerializeField] private BossPatternRunner patternRunner;
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossTargetFinder targetFinder;

    [Header("공격 연결")]
    [SerializeField] private FinalBossUpSlashData data;
    [SerializeField] private Transform attackOrigin;
    [SerializeField] private LayerMask damageLayer;

    [Header("보스 모션과 준비 표시")]
    [SerializeField] private FinalBossAnimation bossAnimation;
    [SerializeField] private SpriteRenderer bossRenderer;
    [SerializeField] private SpriteRenderer warningRenderer;

    private readonly List<Collider2D> foundColliders = new();
    private readonly HashSet<IDamageable> damagedTargets = new();
    private ContactFilter2D damageFilter;
    private int attackDirection;
    private bool ownsExecution;
    private bool hasStartedDamage;
    private bool isDamageActive;

    private void OnEnable()
    {
        if (patternRunner == null || bossHealth == null || targetFinder == null ||
            data == null || attackOrigin == null || bossAnimation == null ||
            bossRenderer == null || warningRenderer == null ||
            warningRenderer.gameObject == gameObject)
        {
            Debug.LogError("올려베기의 전투·공격·모션과 별도 자식의 경고 Renderer를 연결해 주세요.", this);
            enabled = false;
            return;
        }

        warningRenderer.enabled = false;

        damageFilter = new ContactFilter2D();
        damageFilter.SetLayerMask(damageLayer);
        damageFilter.useTriggers = true;

        patternRunner.StateChanged += HandleStateChanged;
        bossHealth.HealthChanged += HandleHealthChanged;
    }

    private void OnDisable()
    {
        if (patternRunner != null)
            patternRunner.StateChanged -= HandleStateChanged;

        if (bossHealth != null)
            bossHealth.HealthChanged -= HandleHealthChanged;

        AbortPattern();

        if (warningRenderer != null)
            warningRenderer.enabled = false;
    }

    private bool CanExecute()
    {
        return isActiveAndEnabled && patternRunner.IsStartAllowed &&
               !bossHealth.IsDead && bossAnimation.CanPlayUpSlash;
    }

    private void Update()
    {
        if (ownsExecution && !CanExecute())
            AbortPattern();
    }

    private void FixedUpdate()
    {
        if (!ownsExecution || !isDamageActive || Time.timeScale <= 0f)
            return;

        if (!CanExecute())
        {
            AbortPattern();
            return;
        }

        CheckDamage();
    }

    private void HandleStateChanged(BossPatternState state)
    {
        switch (state)
        {
            case BossPatternState.Windup:
                if (!patternRunner.IsSelectedPattern(this))
                    return;

                ownsExecution = true;
                hasStartedDamage = false;
                isDamageActive = false;
                damagedTargets.Clear();

                if (!CanExecute() ||
                    !targetFinder.TryGetTargetPosition(out Vector2 targetPosition))
                {
                    AbortPattern();
                    return;
                }

                attackDirection = targetPosition.x < transform.position.x ? -1 : 1;
                bossRenderer.flipX = attackDirection < 0;
                warningRenderer.enabled = true;
                bossAnimation.StartUpSlashAnim();
                break;

            case BossPatternState.Recovery:
                EndExecution(completedNormally: true);
                break;

            case BossPatternState.Idle:
                EndExecution(completedNormally: false);
                break;
        }
    }

    public void OnUpSlashDamageStart()
    {
        if (!ownsExecution || hasStartedDamage)
            return;

        if (!CanExecute())
        {
            AbortPattern();
            return;
        }

        patternRunner.EnterActiveFromEvent(this);

        if (!ownsExecution || patternRunner.CurrentState != BossPatternState.Active)
            return;

        hasStartedDamage = true;
        isDamageActive = true;
        warningRenderer.enabled = false;
        CheckDamage();
    }

    public void OnUpSlashDamageEnd()
    {
        isDamageActive = false;
    }

    private void CheckDamage()
    {
        Vector2 offset = data.AttackOffset;
        offset.x *= attackDirection;

        Vector2 center = (Vector2)attackOrigin.position + offset;
        Vector2 size = new Vector2(
            Mathf.Max(0.01f, data.AttackSize.x),
            Mathf.Max(0.01f, data.AttackSize.y));

        foundColliders.Clear();
        Physics2D.OverlapBox(center, size, 0f, damageFilter, foundColliders);

        foreach (Collider2D other in foundColliders)
        {
            if (!ownsExecution || !isDamageActive || Time.timeScale <= 0f)
                return;

            if (other == null || !other.TryGetComponent<IDamageable>(out var target))
                continue;

            if (!damagedTargets.Add(target))
                continue;

            if (target is PlayerDamaged player)
                player.TakeDamage(data.Damage, 0f, data.ExtraVerticalImpulse);
            else
                target.TakeDamage(data.Damage);
        }
    }

    public void OnUpSlashAnimationFinished()
    {
        if (!ownsExecution)
            return;

        isDamageActive = false;

        if (patternRunner.CurrentState == BossPatternState.Active)
            patternRunner.CompleteActive();
        else
            AbortPattern();
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        if (currentHealth <= 0)
            AbortPattern();
    }

    private void EndExecution(bool completedNormally)
    {
        if (!ownsExecution)
            return;

        ownsExecution = false;
        isDamageActive = false;
        hasStartedDamage = false;
        damagedTargets.Clear();
        warningRenderer.enabled = false;

        if (completedNormally)
            bossAnimation.FinishUpSlashAnim();
        else
            bossAnimation.CancelUpSlashAnim();
    }

    private void AbortPattern()
    {
        bool shouldStopRunner = ownsExecution;
        EndExecution(completedNormally: false);

        if (shouldStopRunner && patternRunner != null)
            patternRunner.StopPattern();
    }

    public override bool TryStartAttack()
    {
        if (!CanSelect || !CanExecute() || !patternRunner.TrySelectPattern(this))
            return false;

        patternRunner.StartPatternWaitingForActiveEvent();

        return ownsExecution && patternRunner.CurrentState == BossPatternState.Windup;
    }

    [ContextMenu("테스트/올려베기 시작")]
    private void TestStartUpSlash()
    {
        if (Application.isPlaying)
            TryStartAttack();
    }
}
