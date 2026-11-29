using UnityEngine;

public class FinalBossBoundSlashPattern : BossAttackPattern
{
    [Header("전투 연결")]
    [SerializeField] private BossPatternRunner patternRunner;
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossTargetFinder targetFinder;

    [Header("참격 연결")]
    [SerializeField] private FinalBossBoundSlashData data;
    [SerializeField] private FinalBossBoundSlashPool projectilePool;
    [SerializeField] private Transform firePoint;

    [Header("보스 모션")]
    [SerializeField] private FinalBossAnimation bossAnimation;
    [SerializeField] private SpriteRenderer bossRenderer;

    private FinalBossBoundSlashProjectile firstProjectile;
    private FinalBossBoundSlashProjectile secondProjectile;
    private int attackDirection;
    private bool hasFired;
    private bool ownsExecution;

    private void OnEnable()
    {
        if (patternRunner == null || bossHealth == null || targetFinder == null ||
            data == null || projectilePool == null || firePoint == null ||
            bossAnimation == null || bossRenderer == null)
        {
            Debug.LogError("튕겨베기의 전투·참격·모션 참조를 연결해 주세요.", this);
            enabled = false;
            return;
        }

        patternRunner.StateChanged += HandleStateChanged;
        bossHealth.HealthChanged += HandleHealthChanged;
        projectilePool.WallReached += HandleWallReached;
        projectilePool.ProjectileReturned += HandleProjectileReturned;
    }

    private void OnDisable()
    {
        if (patternRunner != null)
            patternRunner.StateChanged -= HandleStateChanged;

        if (bossHealth != null)
            bossHealth.HealthChanged -= HandleHealthChanged;

        if (projectilePool != null)
        {
            projectilePool.WallReached -= HandleWallReached;
            projectilePool.ProjectileReturned -= HandleProjectileReturned;
        }

        AbortPattern();
    }

    private bool CanExecute()
    {
        return isActiveAndEnabled &&
               patternRunner.IsStartAllowed &&
               !bossHealth.IsDead &&
               projectilePool.isActiveAndEnabled &&
               bossAnimation.CanPlayBoundSlash;
    }

    private void Update()
    {
        if (ownsExecution && !CanExecute())
            AbortPattern();
    }

    private void HandleStateChanged(BossPatternState state)
    {
        switch (state)
        {
            case BossPatternState.Windup:
                if (!patternRunner.IsSelectedPattern(this))
                    return;

                ownsExecution = true;
                hasFired = false;
                firstProjectile = null;
                secondProjectile = null;

                if (!CanExecute() ||
                    !targetFinder.TryGetTargetPosition(out Vector2 targetPosition))
                {
                    AbortPattern();
                    return;
                }

                attackDirection = targetPosition.x < transform.position.x ? -1 : 1;
                bossRenderer.flipX = attackDirection < 0;
                bossAnimation.StartBoundSlashAnim();
                break;

            case BossPatternState.Recovery:
                EndExecution(completedNormally: true);
                break;

            case BossPatternState.Idle:
                EndExecution(completedNormally: false);
                break;
        }
    }

    public void OnBoundSlashFire()
    {
        if (!ownsExecution || hasFired)
            return;

        if (!CanExecute())
        {
            AbortPattern();
            return;
        }

        patternRunner.EnterActiveFromEvent(this);

        if (patternRunner.CurrentState != BossPatternState.Active)
            return;

        hasFired = true;

        Vector3 localPoint = firePoint.localPosition;
        localPoint.x *= attackDirection;

        Vector3 position = transform.TransformPoint(localPoint);

        firstProjectile = projectilePool.RentAndLaunch(
            position, attackDirection, data.MoveSpeed, data.FirstSlash,
            firstSlash: true);

        if (firstProjectile == null)
        {
            Debug.LogWarning("튕겨베기의 첫 참격을 발사하지 못했습니다.", this);
            AbortPattern();
        }
    }

    private void HandleWallReached(FinalBossBoundSlashProjectile projectile,
        Collider2D wall, Vector3 position)
    {
        if (!ownsExecution || projectile != firstProjectile)
            return;

        firstProjectile = null;

        if (!CanExecute())
        {
            AbortPattern();
            return;
        }

        secondProjectile = projectilePool.RentAndLaunch(
            position, -projectile.MoveDirection, data.MoveSpeed, data.SecondSlash,
            firstSlash: false, sourceWall: wall);

        if (secondProjectile == null)
        {
            Debug.LogWarning("튕겨베기의 두 번째 참격을 발사하지 못했습니다.", this);
            AbortPattern();
        }
    }

    public void OnBoundSlashAnimationFinished()
    {
        if (ownsExecution)
            bossAnimation.FinishBoundSlashAnim();
    }

    private void HandleProjectileReturned(FinalBossBoundSlashProjectile projectile)
    {
        if (!ownsExecution || projectile != secondProjectile)
            return;

        secondProjectile = null;

        if (patternRunner.CurrentState == BossPatternState.Active)
            patternRunner.CompleteActive();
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
        hasFired = false;
        firstProjectile = null;
        secondProjectile = null;

        projectilePool.ReturnAll();

        if (completedNormally)
            bossAnimation.FinishBoundSlashAnim();
        else
            bossAnimation.CancelBoundSlashAnim();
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

    [ContextMenu("테스트/튕겨베기 시작")]
    private void TestStartBoundSlash()
    {
        if (Application.isPlaying)
            TryStartAttack();
    }
}
