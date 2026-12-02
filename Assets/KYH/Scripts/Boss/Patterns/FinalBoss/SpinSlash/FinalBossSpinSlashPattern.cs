using System.Collections.Generic;
using UnityEngine;

public class FinalBossSpinSlashPattern : BossAttackPattern, IBossApproachRange
{
    [Header("전투 연결")]
    [SerializeField] private BossPatternRunner patternRunner;
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossTargetFinder targetFinder;
    [SerializeField] private Rigidbody2D bossBody;

    [Header("패턴 설정")]
    [SerializeField] private FinalBossSpinSlashData data;

    [Header("피해 대상")]
    [SerializeField] private LayerMask damageLayer = 1 << 10;

    [Header("모션과 방향")]
    [SerializeField] private FinalBossSpinSlashAnimation bossAnimation;
    [SerializeField] private SpriteRenderer bossRenderer;
    [SerializeField] private Transform bladeRoot;

    private enum ExecutionStage
    {
        None,
        Windup,
        Chase,
        Finish
    }

    private ExecutionStage stage;
    private Vector3 originalBladePosition;
    private float chaseTimeRemaining;
    private float currentMoveSpeed;
    private int attackDirection = 1;
    private bool finishDamageActive;
    private bool hasStartedFinishDamage;

    private readonly List<Collider2D> foundColliders = new();
    private readonly Dictionary<IDamageable, float> nextSpinDamageTimes = new();
    private readonly HashSet<IDamageable> finishDamagedTargets = new();
    private ContactFilter2D damageFilter;

    public Vector2 ApproachStartRange =>
        new Vector2(data != null ? data.ApproachDistance : 0f, 0f);

    private bool OwnsExecution => stage != ExecutionStage.None;

    private void OnEnable()
    {
        if (patternRunner == null || bossHealth == null ||
            targetFinder == null || bossBody == null || data == null ||
            bossAnimation == null || bossRenderer == null ||
            bladeRoot == null || bladeRoot.parent != transform)
        {
            Debug.LogError(
                "회전추격 참조와 보스의 직접 자식인 Blade Root를 연결해 주세요.", this);

            enabled = false;
            return;
        }

        originalBladePosition = bladeRoot.localPosition;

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
    }

    private bool CanExecute()
    {
        return isActiveAndEnabled &&
               patternRunner.IsStartAllowed &&
               !bossHealth.IsDead &&
               bossBody.simulated &&
               bossAnimation.CanPlay;
    }

    private void Update()
    {
        if (!OwnsExecution)
            return;

        if (!CanExecute())
        {
            AbortPattern();
            return;
        }

        if (stage != ExecutionStage.Chase || Time.timeScale <= 0f)
            return;

        if (!FaceTarget())
            AbortPattern();
    }

    private void FixedUpdate()
    {
        if (!OwnsExecution || Time.timeScale <= 0f)
            return;

        if (!CanExecute())
        {
            AbortPattern();
            return;
        }

        if (stage == ExecutionStage.Finish)
        {
            if (finishDamageActive)
                CheckFinishDamage();

            return;
        }

        if (stage != ExecutionStage.Chase)
            return;

        chaseTimeRemaining -= Time.fixedDeltaTime;

        if (chaseTimeRemaining <= 0f)
        {
            BeginFinish();
            return;
        }

        MoveTowardsTarget();

        if (stage == ExecutionStage.Chase)
            CheckSpinDamage();
    }

    private void HandleStateChanged(BossPatternState state)
    {
        switch (state)
        {
            case BossPatternState.Windup:
                if (!patternRunner.IsSelectedPattern(this))
                    return;

                stage = ExecutionStage.Windup;
                nextSpinDamageTimes.Clear();
                finishDamagedTargets.Clear();
                finishDamageActive = false;
                hasStartedFinishDamage = false;

                if (!CanExecute() || !FaceTarget())
                {
                    AbortPattern();
                    return;
                }

                StopHorizontalMovement();
                bossAnimation.StartSpinSlashAnim();
                break;

            case BossPatternState.Recovery:
                EndExecution(completedNormally: true);
                break;

            case BossPatternState.Idle:
                EndExecution(completedNormally: false);
                break;
        }
    }

    public void OnSpinSlashChaseStart()
    {
        if (stage != ExecutionStage.Windup)
            return;

        if (!CanExecute())
        {
            AbortPattern();
            return;
        }

        patternRunner.EnterActiveFromEvent(this);

        if (!OwnsExecution ||
            patternRunner.CurrentState != BossPatternState.Active)
            return;

        stage = ExecutionStage.Chase;
        chaseTimeRemaining = data.ChaseDuration;
        currentMoveSpeed = 0f;

        bossAnimation.StartSpinSlashChaseAnim();
        CheckSpinDamage();
    }

    private bool FaceTarget()
    {
        if (!targetFinder.TryGetTargetPosition(out Vector2 targetPosition))
            return false;

        float difference = targetPosition.x - bossBody.position.x;

        if (Mathf.Abs(difference) > 0.01f)
            attackDirection = difference < 0f ? -1 : 1;

        bossRenderer.flipX = attackDirection < 0;

        Vector3 position = originalBladePosition;
        position.x *= attackDirection;
        bladeRoot.localPosition = position;

        return true;
    }

    private void MoveTowardsTarget()
    {
        if (!targetFinder.TryGetTargetPosition(out Vector2 targetPosition))
        {
            AbortPattern();
            return;
        }

        float difference = targetPosition.x - bossBody.position.x;

        float targetSpeed = Mathf.Abs(difference) <= 0.01f
            ? 0f
            : Mathf.Sign(difference) * data.MaxMoveSpeed;

        bool reversing = currentMoveSpeed * targetSpeed < 0f;

        if (reversing || targetSpeed == 0f)
        {
            currentMoveSpeed = Mathf.MoveTowards(
                currentMoveSpeed, 0f,
                data.TurnDeceleration * Time.fixedDeltaTime);
        }
        else
        {
            currentMoveSpeed = Mathf.MoveTowards(
                currentMoveSpeed, targetSpeed,
                data.Acceleration * Time.fixedDeltaTime);
        }

        Vector2 velocity = bossBody.linearVelocity;
        velocity.x = currentMoveSpeed;
        bossBody.linearVelocity = velocity;
    }

    private void BeginFinish()
    {
        StopHorizontalMovement();
        finishDamageActive = false;

        if (!FaceTarget())
        {
            AbortPattern();
            return;
        }

        stage = ExecutionStage.Finish;
        bossAnimation.StartSpinSlashFinishAnim();
    }

    private void FindDamageTargets(Vector2 center, Vector2 size)
    {
        foundColliders.Clear();

        Vector2 attackSize = new Vector2(
            Mathf.Max(0.01f, size.x), Mathf.Max(0.01f, size.y));

        Physics2D.OverlapBox(center, attackSize, 0f, damageFilter, foundColliders);
    }

    private void CheckSpinDamage()
    {
        if (stage != ExecutionStage.Chase || Time.timeScale <= 0f || data.SpinDamage <= 0)
            return;

        FindDamageTargets(bladeRoot.position, data.SpinAttackSize);

        foreach (Collider2D other in foundColliders)
        {
            if (stage != ExecutionStage.Chase || Time.timeScale <= 0f)
                return;

            if (other == null || !other.TryGetComponent<IDamageable>(out var target))
                continue;

            if (nextSpinDamageTimes.TryGetValue(target, out float nextTime) && Time.time < nextTime)
                continue;

            nextSpinDamageTimes[target] = Time.time + Mathf.Max(0.01f, data.DamageInterval);
            target.TakeDamage(data.SpinDamage);
        }
    }

    public void OnSpinSlashFinishDamageStart()
    {
        if (stage != ExecutionStage.Finish || hasStartedFinishDamage)
            return;

        if (!CanExecute())
        {
            AbortPattern();
            return;
        }

        hasStartedFinishDamage = true;
        finishDamageActive = true;
        CheckFinishDamage();
    }

    public void OnSpinSlashFinishDamageEnd()
    {
        finishDamageActive = false;
    }

    private void CheckFinishDamage()
    {
        if (!finishDamageActive || stage != ExecutionStage.Finish ||
            Time.timeScale <= 0f || data.FinishDamage <= 0)
            return;

        Vector2 offset = data.FinishAttackOffset;
        offset.x *= attackDirection;

        FindDamageTargets((Vector2)transform.position + offset, data.FinishAttackSize);

        foreach (Collider2D other in foundColliders)
        {
            if (stage != ExecutionStage.Finish || !finishDamageActive || Time.timeScale <= 0f)
                return;

            if (other == null || !other.TryGetComponent<IDamageable>(out var target))
                continue;

            if (!finishDamagedTargets.Add(target))
                continue;

            target.TakeDamage(data.FinishDamage);
        }
    }

    public void OnSpinSlashAnimationFinished()
    {
        if (stage != ExecutionStage.Finish)
            return;

        finishDamageActive = false;

        if (patternRunner.CurrentState == BossPatternState.Active)
            patternRunner.CompleteActive();
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        if (currentHealth <= 0)
            AbortPattern();
    }

    private void StopHorizontalMovement()
    {
        currentMoveSpeed = 0f;

        if (bossBody == null)
            return;

        Vector2 velocity = bossBody.linearVelocity;
        velocity.x = 0f;
        bossBody.linearVelocity = velocity;
    }

    private void EndExecution(bool completedNormally)
    {
        if (!OwnsExecution)
            return;

        stage = ExecutionStage.None;
        chaseTimeRemaining = 0f;
        finishDamageActive = false;
        hasStartedFinishDamage = false;
        nextSpinDamageTimes.Clear();
        finishDamagedTargets.Clear();

        StopHorizontalMovement();
        bladeRoot.localPosition = originalBladePosition;

        if (completedNormally)
            bossAnimation.FinishSpinSlashAnim();
        else
            bossAnimation.CancelSpinSlashAnim();
    }

    private void AbortPattern()
    {
        bool shouldStopRunner = OwnsExecution;
        EndExecution(completedNormally: false);

        if (shouldStopRunner && patternRunner != null)
            patternRunner.StopPattern();
    }

    public override bool TryStartAttack()
    {
        if (!CanSelect || !CanExecute() ||
            !patternRunner.TrySelectPattern(this))
            return false;

        patternRunner.StartPatternWaitingForActiveEvent();

        return OwnsExecution &&
               patternRunner.CurrentState == BossPatternState.Windup;
    }

    [ContextMenu("테스트/회전추격 시작")]
    private void TestStartSpinSlash()
    {
        if (Application.isPlaying)
            TryStartAttack();
    }

       private void OnDrawGizmosSelected()
    {
        if (data == null)
            return;

        // 회전칼 범위: 청록색
        if (bladeRoot != null)
        {
            Vector3 spinSize = new Vector3(
                Mathf.Max(0.01f, data.SpinAttackSize.x),
                Mathf.Max(0.01f, data.SpinAttackSize.y),
                0.01f);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(bladeRoot.position, spinSize);
        }

        // 마지막 베기 범위: 빨간색
        int direction = Application.isPlaying && OwnsExecution
            ? attackDirection
            : (bossRenderer != null && bossRenderer.flipX ? -1 : 1);

        Vector2 offset = data.FinishAttackOffset;
        offset.x *= direction;

        Vector3 finishCenter = transform.position +
            new Vector3(offset.x, offset.y, 0f);

        Vector3 finishSize = new Vector3(
            Mathf.Max(0.01f, data.FinishAttackSize.x),
            Mathf.Max(0.01f, data.FinishAttackSize.y),
            0.01f);

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(finishCenter, finishSize);
    }
}
