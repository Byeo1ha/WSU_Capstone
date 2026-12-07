using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class FinalBossRushComboPattern : BossAttackPattern, IBossApproachRange
{
    [Header("전투 연결")]
    [SerializeField] private BossPatternRunner patternRunner;
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossTargetFinder targetFinder;
    [SerializeField] private Rigidbody2D bossBody;
    [SerializeField] private SpriteRenderer bossRenderer;
    [SerializeField] private FinalBossRushComboAnimation bossAnimation;
    [SerializeField] private FinalBossRushComboData data;

    [Header("기존 DashPattern과 같은 보스 중심 이동 한계")]
    [SerializeField] private Transform leftDashLimit;
    [SerializeField] private Transform rightDashLimit;

    [Header("돌진 피해 대상")]
    [SerializeField] private LayerMask damageLayer = 1 << 10;

    [Header("선택 사항 - 기존 돌진 경고 프리팹")]
    [SerializeField] private BossLineWarning dashWarningPrefab;

    private enum ExecutionStage
    {
        None, Preparing, Dashing
    }

    private ExecutionStage stage;
    private int hitNumber;
    private int attackDirection = 1;
    private bool hasPrepared;
    private bool preparationFinished;
    private bool dashMovementFinished;
    private Coroutine windupWait;
    private Tween dashTween;
    private BossLineWarning dashWarning;
    private ContactFilter2D damageFilter;
    private Vector2 lastHitPosition;
    private readonly List<Collider2D> dashHits = new();
    private readonly HashSet<IDamageable> damagedTargets = new();

    public Vector2 ApproachStartRange =>
        new Vector2(data != null ? data.ApproachDistance : 0f, 0f);

    private bool OwnsExecution => stage != ExecutionStage.None;

    private void Awake()
    {
        if (dashWarningPrefab != null)
        {
            dashWarning = Instantiate(dashWarningPrefab);
            dashWarning.Hide();
        }
    }

    private void OnEnable()
    {
        if (patternRunner == null || bossHealth == null || targetFinder == null ||
            bossBody == null || bossRenderer == null || bossAnimation == null ||
            data == null || leftDashLimit == null || rightDashLimit == null)
        {
            Debug.LogError("질풍연참의 전투·모션·Data와 좌우 돌진 한계를 연결해 주세요.", this);
            enabled = false;
            return;
        }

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
        return isActiveAndEnabled && patternRunner.IsStartAllowed && !bossHealth.IsDead &&
               bossBody.simulated && bossBody.bodyType != RigidbodyType2D.Static &&
               leftDashLimit.position.x < rightDashLimit.position.x && bossAnimation.CanPlay;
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

        if (stage == ExecutionStage.Preparing)
        {
            if (!FaceTarget())
            {
                AbortPattern();
                return;
            }

            if (dashWarning != null)
                dashWarning.Show(bossBody.position.x, GetDestinationX(),
                    bossBody.position.y + data.WarningOffsetY, data.WarningHeight, attackDirection < 0);
        }
        else if (stage == ExecutionStage.Dashing && dashMovementFinished)
        {
            CheckDashDamage();

            if (stage != ExecutionStage.Dashing || Time.timeScale <= 0f)
                return;

            StopHorizontalMovement();
            bossAnimation.HideAfterimage();

            if (hitNumber >= data.DashCount)
            {
                patternRunner.CompleteActive();
                return;
            }

            hitNumber++;
            BeginPreparation();
            // 다음 모션으로 바꾸기 전에 방금 돌진을 끝낸 자세를 유지한다.
            hasPrepared = true;
            bossAnimation.HoldPreparation();
            windupWait = StartCoroutine(WaitForPreparation(advanceMotion: true));
        }
    }

    private void FixedUpdate()
    {
        if (stage != ExecutionStage.Dashing || Time.timeScale <= 0f)
            return;

        if (!CanExecute())
        {
            AbortPattern();
            return;
        }

        CheckDashDamage();
    }

    private void HandleStateChanged(BossPatternState state)
    {
        if (state == BossPatternState.Windup && patternRunner.IsSelectedPattern(this))
        {
            hitNumber = 1;
            stage = ExecutionStage.Preparing;

            if (!CanExecute() || !FaceTarget())
            {
                AbortPattern();
                return;
            }

            BeginPreparation();
            bossAnimation.StartRushComboAnim();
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

    private void BeginPreparation()
    {
        stage = ExecutionStage.Preparing;
        hasPrepared = false;
        preparationFinished = false;
        dashMovementFinished = false;
        StopHorizontalMovement();
    }

    public void OnRushComboReady(int number)
    {
        if (stage != ExecutionStage.Preparing || number != hitNumber || hasPrepared)
            return;

        hasPrepared = true;
        bossAnimation.HoldPreparation();
        windupWait = StartCoroutine(WaitForPreparation());
    }

    private IEnumerator WaitForPreparation(bool advanceMotion = false)
    {
        yield return new WaitForSeconds(data.WindupDuration);
        windupWait = null;

        if (stage != ExecutionStage.Preparing)
            yield break;

        if (!CanExecute())
        {
            AbortPattern();
            yield break;
        }

        preparationFinished = true;

        if (advanceMotion)
            bossAnimation.StartNextRushComboAnim();
        else
            bossAnimation.ResumePreparation();
    }

    public void OnRushComboDashStart(int number)
    {
        if (stage != ExecutionStage.Preparing || number != hitNumber)
            return;

        if (!preparationFinished)
        {
            Debug.LogWarning("각 돌진 시작 이벤트 앞에 번호가 같은 OnRushComboReady 이벤트를 넣어 주세요.", this);
            return;
        }

        if (!CanExecute() || !FaceTarget())
        {
            AbortPattern();
            return;
        }

        if (hitNumber == 1)
            patternRunner.EnterActiveFromEvent(this);

        if (!OwnsExecution || patternRunner.CurrentState != BossPatternState.Active)
            return;

        float startX = bossBody.position.x;
        float destinationX = GetDestinationX();
        stage = ExecutionStage.Dashing;
        dashMovementFinished = false;
        damagedTargets.Clear();
        lastHitPosition = bossBody.position;
        dashWarning?.Hide();
        bossAnimation.StartAfterimage(hitNumber, attackDirection,
            startX, destinationX, data.AfterimageDistance,
            hitNumber == 2 ? data.SecondAfterimageOffsetX : 0f);

        CheckDashDamage();

        if (stage != ExecutionStage.Dashing)
            return;

        dashTween = bossBody.DOMoveX(destinationX, data.DashDuration)
            .SetUpdate(UpdateType.Fixed)
            .OnComplete(HandleDashCompleted);
    }

    private void HandleDashCompleted()
    {
        dashTween = null;
        dashMovementFinished = true;
    }

    private bool FaceTarget()
    {
        if (!targetFinder.TryGetTargetPosition(out Vector2 targetPosition))
            return false;

        float difference = targetPosition.x - bossBody.position.x;
        if (Mathf.Abs(difference) > 0.01f)
            attackDirection = difference < 0f ? -1 : 1;

        bossRenderer.flipX = attackDirection < 0;
        return true;
    }

    private float GetDestinationX()
    {
        float startX = bossBody.position.x;
        float limitX = attackDirection < 0 ? leftDashLimit.position.x : rightDashLimit.position.x;
        float availableDistance = Mathf.Max(0f, (limitX - startX) * attackDirection);
        return startX + attackDirection * Mathf.Min(data.GetDashDistance(hitNumber), availableDistance);
    }

    private void CheckDashDamage()
    {
        if (stage != ExecutionStage.Dashing || Time.timeScale <= 0f || data.Damage <= 0)
            return;

        Vector2 position = bossBody.position;
        Vector2 center = (lastHitPosition + position) * 0.5f;
        center.y += data.HitboxOffsetY;
        Vector2 movement = position - lastHitPosition;
        Vector2 size = new Vector2(
            Mathf.Max(0.01f, data.HitboxSize.x) + Mathf.Abs(movement.x),
            Mathf.Max(0.01f, data.HitboxSize.y) + Mathf.Abs(movement.y));

        lastHitPosition = position;
        dashHits.Clear();
        Physics2D.OverlapBox(center, size, 0f, damageFilter, dashHits);

        foreach (Collider2D other in dashHits)
        {
            if (stage != ExecutionStage.Dashing || Time.timeScale <= 0f)
                return;

            if (other == null || !other.TryGetComponent<IDamageable>(out var target))
                continue;

            if (damagedTargets.Add(target))
                target.TakeDamage(data.Damage);
        }
    }

    private void StopHorizontalMovement()
    {
        Vector2 velocity = bossBody.linearVelocity;
        velocity.x = 0f;
        bossBody.linearVelocity = velocity;
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        if (currentHealth <= 0)
            AbortPattern();
    }

    private void EndExecution(bool completedNormally)
    {
        if (!OwnsExecution)
            return;

        stage = ExecutionStage.None;

        if (windupWait != null)
        {
            StopCoroutine(windupWait);
            windupWait = null;
        }

        dashTween?.Kill(false);
        dashTween = null;
        dashMovementFinished = false;
        damagedTargets.Clear();
        dashWarning?.Hide();
        StopHorizontalMovement();

        if (completedNormally)
            bossAnimation.FinishRushComboAnim();
        else
            bossAnimation.CancelRushComboAnim();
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

    private void OnDestroy()
    {
        if (dashWarning != null)
            Destroy(dashWarning.gameObject);
    }

    [ContextMenu("테스트/질풍연참 시작")]
    private void TestStartRushCombo()
    {
        if (Application.isPlaying && !TryStartAttack())
            Debug.LogWarning("질풍연참을 시작하지 못했습니다. Idle 상태와 전투·Animator 연결을 확인해 주세요.", this);
    }
}
