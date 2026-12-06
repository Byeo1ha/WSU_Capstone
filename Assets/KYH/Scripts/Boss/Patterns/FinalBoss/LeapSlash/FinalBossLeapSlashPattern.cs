using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FinalBossLeapSlashPattern : BossAttackPattern
{
    [Header("전투 연결")]
    [SerializeField] private BossPatternRunner patternRunner;
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossTargetFinder targetFinder;
    [SerializeField] private Rigidbody2D bossBody;
    [SerializeField] private Collider2D bodyCollider;

    [Header("패턴 설정")]
    [SerializeField] private FinalBossLeapSlashData data;
    [SerializeField] private Collider2D targetGround;
    [SerializeField] private LayerMask groundLayer = 1 << 6;
    [SerializeField] private LayerMask damageLayer = 1 << 10;

    [Header("모션과 방향")]
    [SerializeField] private FinalBossLeapSlashAnimation bossAnimation;
    [SerializeField] private SpriteRenderer bossRenderer;

    private enum ExecutionStage
    {
        None, Windup, Waiting, Jump, Dive, Falling, Land
    }

    private ExecutionStage stage;
    private Coroutine windupWait;
    private ContactFilter2D terrainFilter;
    private ContactFilter2D damageFilter;
    private readonly List<RaycastHit2D> terrainHits = new();
    private readonly List<Collider2D> damageHits = new();
    private readonly HashSet<IDamageable> damagedTargets = new();

    private Vector2 jumpStart;
    private Vector2 jumpDestination;
    private Vector2 diveDestination;
    private float originalGravity;
    private float jumpStartedAt;
    private int previousHealth;
    private int attackDirection = 1;
    private bool ownsPhysics;
    private bool shockActive;
    private bool hasStartedShock;

    private bool OwnsExecution => stage != ExecutionStage.None;

    private void OnEnable()
    {
        if (patternRunner == null || bossHealth == null || targetFinder == null ||
            bossBody == null || bodyCollider == null || data == null || targetGround == null ||
            bossAnimation == null || bossRenderer == null ||
            bodyCollider.attachedRigidbody != bossBody)
        {
            Debug.LogError("도약격추의 전투·지형·모션 참조와 보스 본체 Collider를 연결해 주세요.", this);
            enabled = false;
            return;
        }

        terrainFilter = new ContactFilter2D();
        terrainFilter.SetLayerMask(groundLayer);
        terrainFilter.useTriggers = false;
        damageFilter = new ContactFilter2D();
        damageFilter.SetLayerMask(damageLayer);
        damageFilter.useTriggers = true;

        previousHealth = bossHealth.CurrentHealth;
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
        return isActiveAndEnabled && patternRunner.IsStartAllowed && !bossHealth.IsDead &&
               bossBody.simulated && bossBody.bodyType == RigidbodyType2D.Dynamic &&
               bodyCollider.enabled && targetGround.isActiveAndEnabled && bossAnimation.CanPlay;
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

        if (Time.timeScale <= 0f)
            return;

        if (stage == ExecutionStage.Windup || stage == ExecutionStage.Waiting ||
            stage == ExecutionStage.Jump)
        {
            if (!TryFaceTarget(out _))
                AbortPattern();
        }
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

        if (stage == ExecutionStage.Jump)
        {
            if (!bossAnimation.TryGetJumpProgress(out float progress))
                return;

            Vector2 destination = Vector2.Lerp(jumpStart, jumpDestination, progress);
            MoveControlled(destination - bossBody.position, out _);

            if (progress >= 1f)
                BeginDive();
        }
        else if (stage == ExecutionStage.Dive)
        {
            Vector2 destination = Vector2.MoveTowards(
                bossBody.position, diveDestination, data.DiveSpeed * Time.fixedDeltaTime);

            MoveControlled(destination - bossBody.position, out bool landed);

            if (landed || IsGroundBelow())
                BeginLand();
        }
        else if (stage == ExecutionStage.Land && shockActive)
        {
            CheckShockDamage();
        }
    }

    private void HandleStateChanged(BossPatternState state)
    {
        if (state == BossPatternState.Windup && patternRunner.IsSelectedPattern(this))
        {
            stage = ExecutionStage.Windup;
            previousHealth = bossHealth.CurrentHealth;
            damagedTargets.Clear();
            hasStartedShock = false;
            shockActive = false;

            if (!CanExecute() || !TryFaceTarget(out _))
            {
                AbortPattern();
                return;
            }

            StopHorizontalMovement();
            bossAnimation.StartLeapSlashAnim();
        }
        else if (state == BossPatternState.Recovery)
        {
            EndExecution(completedNormally: true);
        }
        else if (state == BossPatternState.Idle)
        {
            EndExecution(completedNormally: false);
        }
    }

    public void OnLeapSlashWindupFinished()
    {
        if (stage != ExecutionStage.Windup)
            return;

        stage = ExecutionStage.Waiting;
        bossAnimation.HoldWindup();
        windupWait = StartCoroutine(WaitForJump());
    }

    private IEnumerator WaitForJump()
    {
        yield return new WaitForSeconds(data.WindupHoldDuration);
        windupWait = null;

        if (stage != ExecutionStage.Waiting)
            yield break;

        if (!CanExecute() || !TryFaceTarget(out Vector2 targetPosition))
        {
            AbortPattern();
            yield break;
        }

        patternRunner.EnterActiveFromEvent(this);

        if (!OwnsExecution || patternRunner.CurrentState != BossPatternState.Active)
            yield break;

        jumpStart = bossBody.position;
        jumpDestination = new Vector2(
            Mathf.Lerp(jumpStart.x, targetPosition.x, data.ForwardRatio),
            jumpStart.y + data.JumpHeight);

        originalGravity = bossBody.gravityScale;
        ownsPhysics = true;
        bossBody.gravityScale = 0f;
        bossBody.linearVelocity = Vector2.zero;
        jumpStartedAt = Time.time;
        stage = ExecutionStage.Jump;

        Vector3 effectPosition = new Vector3(
            bodyCollider.bounds.center.x, bodyCollider.bounds.min.y, transform.position.z);
        bossAnimation.StartJumpAnim(effectPosition);
    }

    private void BeginDive()
    {
        if (!TryFaceTarget(out Vector2 targetPosition))
        {
            AbortPattern();
            return;
        }

        // 목표 Ground의 표면에는 보스 중심이 아니라 Collider의 바닥을 맞춘다.
        float bottomOffset = bossBody.position.y - bodyCollider.bounds.min.y;
        diveDestination = new Vector2(targetPosition.x,
            targetGround.bounds.max.y + bottomOffset + data.SkinWidth);

        stage = ExecutionStage.Dive;
        bossAnimation.StartDiveAnim();
    }

    private bool TryFaceTarget(out Vector2 targetPosition)
    {
        if (!targetFinder.TryGetTargetPosition(out targetPosition))
            return false;

        float difference = targetPosition.x - bossBody.position.x;

        if (Mathf.Abs(difference) > 0.01f)
            attackDirection = difference < 0f ? -1 : 1;

        bossRenderer.flipX = attackDirection < 0;
        return true;
    }

    private void MoveControlled(Vector2 movement, out bool landed)
    {
        landed = false;

        if (movement.sqrMagnitude <= 0.000001f)
            return;

        if (FindBlockingHit(movement, out RaycastHit2D hit))
        {
            if (Mathf.Abs(hit.normal.x) > 0.5f)
            {
                // 벽을 향한 X 이동을 버리고 Y 이동만 다시 검사한다.
                movement.x = 0f;

                if (movement.sqrMagnitude <= 0.000001f)
                    return;

                if (!FindBlockingHit(movement, out hit))
                {
                    bossBody.MovePosition(bossBody.position + movement);
                    return;
                }
            }

            landed = movement.y < 0f && hit.normal.y > 0.5f;
            float distance = Mathf.Max(0f, hit.distance - data.SkinWidth);
            movement = movement.normalized * Mathf.Min(movement.magnitude, distance);
        }

        bossBody.MovePosition(bossBody.position + movement);
    }

    private bool FindBlockingHit(Vector2 movement, out RaycastHit2D blockingHit)
    {
        terrainHits.Clear();
        Vector2 direction = movement.normalized;
        bossBody.Cast(direction, terrainFilter, terrainHits, movement.magnitude + data.SkinWidth);

        foreach (RaycastHit2D hit in terrainHits)
        {
            if (hit.collider == null || Vector2.Dot(direction, hit.normal) >= -0.001f)
                continue;

            blockingHit = hit;
            return true;
        }

        blockingHit = default;
        return false;
    }

    private bool IsGroundBelow()
    {
        terrainHits.Clear();
        bossBody.Cast(Vector2.down, terrainFilter, terrainHits, data.GroundProbeDistance);

        foreach (RaycastHit2D hit in terrainHits)
        {
            if (hit.collider != null && hit.normal.y > 0.5f)
                return true;
        }

        return false;
    }

    private void BeginLand()
    {
        if (stage != ExecutionStage.Dive)
            return;

        stage = ExecutionStage.Land;
        bossBody.linearVelocity = Vector2.zero;
        bossBody.gravityScale = originalGravity;
        bossAnimation.StartLandAnim();
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        bool tookDamage = currentHealth < previousHealth;
        previousHealth = currentHealth;

        if (currentHealth <= 0)
        {
            AbortPattern();
            return;
        }

        if (!tookDamage || (stage != ExecutionStage.Jump && stage != ExecutionStage.Dive) ||
            Time.time - jumpStartedAt < data.StaggerImmunityDuration)
            return;

        int awayDirection = -attackDirection;

        if (targetFinder.TryGetTargetPosition(out Vector2 targetPosition))
        {
            float difference = bossBody.position.x - targetPosition.x;
            if (Mathf.Abs(difference) > 0.01f)
                awayDirection = difference < 0f ? -1 : 1;
        }

        stage = ExecutionStage.Falling;
        shockActive = false;
        bossBody.gravityScale = originalGravity > 0f ? originalGravity : 1f;
        bossBody.linearVelocity = new Vector2(
            awayDirection * data.HitHorizontalSpeed, data.HitUpwardSpeed);
        bossAnimation.StartDamageAnim();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleGroundContact(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleGroundContact(collision);
    }

    private void HandleGroundContact(Collision2D collision)
    {
        if (stage != ExecutionStage.Dive && stage != ExecutionStage.Falling)
            return;

        if ((groundLayer.value & (1 << collision.gameObject.layer)) == 0)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y <= 0.5f)
                continue;

            if (stage == ExecutionStage.Dive)
                BeginLand();
            else if (bossBody.linearVelocity.y <= 0.01f)
                patternRunner.CompleteActive();

            return;
        }
    }

    public void OnLeapSlashShockStart()
    {
        if (stage != ExecutionStage.Land || hasStartedShock || !CanExecute())
            return;

        hasStartedShock = true;
        shockActive = true;
        CheckShockDamage();
    }

    public void OnLeapSlashShockEnd()
    {
        shockActive = false;
    }

    private Vector2 GetShockCenter()
    {
        Vector2 offset = data.ShockOffset;
        offset.x *= attackDirection;
        return (Vector2)transform.position + offset;
    }

    private void CheckShockDamage()
    {
        if (stage != ExecutionStage.Land || !shockActive || Time.timeScale <= 0f || data.Damage <= 0)
            return;

        Vector2 center = GetShockCenter();
        float radius = Mathf.Max(0.01f, data.ShockRadius);
        damageHits.Clear();
        Physics2D.OverlapCircle(center, radius, damageFilter, damageHits);

        foreach (Collider2D other in damageHits)
        {
            if (stage != ExecutionStage.Land || !shockActive || Time.timeScale <= 0f)
                return;

            if (other == null || other.bounds.max.y < center.y ||
                !other.TryGetComponent<IDamageable>(out var target))
                continue;

            Vector2 point = other.ClosestPoint(center);
            if (point.y < center.y)
                point = other.ClosestPoint(new Vector2(point.x, center.y));

            if (point.y < center.y - 0.001f || (point - center).sqrMagnitude > radius * radius)
                continue;

            if (damagedTargets.Add(target))
                target.TakeDamage(data.Damage);
        }
    }

    public void OnLeapSlashLandFinished()
    {
        if (stage != ExecutionStage.Land)
            return;

        shockActive = false;
        patternRunner.CompleteActive();
    }

    private void StopHorizontalMovement()
    {
        Vector2 velocity = bossBody.linearVelocity;
        velocity.x = 0f;
        bossBody.linearVelocity = velocity;
    }

    private void EndExecution(bool completedNormally)
    {
        if (!OwnsExecution)
            return;

        stage = ExecutionStage.None;
        shockActive = false;
        hasStartedShock = false;
        damagedTargets.Clear();

        if (windupWait != null)
        {
            StopCoroutine(windupWait);
            windupWait = null;
        }

        if (ownsPhysics)
        {
            ownsPhysics = false;
            bossBody.gravityScale = originalGravity;
            bossBody.linearVelocity = Vector2.zero;
        }
        else
        {
            StopHorizontalMovement();
        }

        if (completedNormally)
            bossAnimation.FinishLeapSlashAnim();
        else
            bossAnimation.CancelLeapSlashAnim();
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
        if (!CanSelect || !CanExecute() || !patternRunner.TrySelectPattern(this))
            return false;

        patternRunner.StartPatternWaitingForActiveEvent();
        return OwnsExecution && patternRunner.CurrentState == BossPatternState.Windup;
    }

    private void OnDrawGizmosSelected()
    {
        if (data == null)
            return;

        int direction = Application.isPlaying && OwnsExecution
            ? attackDirection : (bossRenderer != null && bossRenderer.flipX ? -1 : 1);
        Vector2 offset = data.ShockOffset;
        offset.x *= direction;
        Vector3 center = transform.position + (Vector3)offset;
        Gizmos.color = Color.red;
        Vector3 previous = center + Vector3.right * data.ShockRadius;

        for (int i = 1; i <= 24; i++)
        {
            float angle = Mathf.PI * i / 24f;
            Vector3 point = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * data.ShockRadius;
            Gizmos.DrawLine(previous, point);
            previous = point;
        }

        Gizmos.DrawLine(center - Vector3.right * data.ShockRadius, center + Vector3.right * data.ShockRadius);
    }

    [ContextMenu("테스트/도약격추 시작")]
    private void TestStartLeapSlash()
    {
        if (Application.isPlaying && !TryStartAttack())
            Debug.LogWarning("도약격추를 시작하지 못했습니다. Idle 상태와 전투·Animator 연결을 확인해 주세요.", this);
    }
}
