using System;
using System.Collections.Generic;
using UnityEngine;

public class FinalBossBoundSlashPool : MonoBehaviour
{
    [Header("참격 보관")]
    [SerializeField] private FinalBossBoundSlashProjectile projectilePrefab;
    [SerializeField] private Transform storageRoot;

    private readonly Queue<FinalBossBoundSlashProjectile> available = new();
    private readonly HashSet<FinalBossBoundSlashProjectile> active = new();
    private readonly List<FinalBossBoundSlashProjectile> projectiles = new();

    public event Action<FinalBossBoundSlashProjectile, Collider2D, Vector3> WallReached;
    public event Action<FinalBossBoundSlashProjectile> ProjectileReturned;

    private void Awake()
    {
        if (projectilePrefab == null || storageRoot == null)
        {
            Debug.LogError("튕겨베기 참격 프리팹과 보관 위치를 연결해 주세요.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < 2; i++)
        {
            FinalBossBoundSlashProjectile projectile = Instantiate(projectilePrefab, storageRoot);

            projectile.gameObject.SetActive(false);
            projectile.WallReached += HandleWallReached;
            projectile.Returned += HandleReturned;

            projectiles.Add(projectile);
            available.Enqueue(projectile);
        }
    }

    public FinalBossBoundSlashProjectile RentAndLaunch(Vector3 position, int direction, float speed,
        FinalBossBoundSlashData.SlashSettings settings, bool firstSlash, Collider2D sourceWall = null)
    {
        if (!isActiveAndEnabled || storageRoot == null ||
            !storageRoot.gameObject.activeInHierarchy || available.Count == 0)
        {
            return null;
        }

        FinalBossBoundSlashProjectile projectile = available.Dequeue();

        active.Add(projectile);
        projectile.gameObject.SetActive(true);

        if (projectile.Launch(position, direction, speed, settings, firstSlash, sourceWall))
            return projectile;

        projectile.gameObject.SetActive(false);
        active.Remove(projectile);
        available.Enqueue(projectile);

        return null;
    }

    private void HandleWallReached(FinalBossBoundSlashProjectile projectile,
        Collider2D wall, Vector3 position)
    {
        if (!active.Contains(projectile))
            return;

        WallReached?.Invoke(projectile, wall, position);
    }

    private void HandleReturned(FinalBossBoundSlashProjectile projectile)
    {
        if (!active.Remove(projectile))
            return;

        available.Enqueue(projectile);
        ProjectileReturned?.Invoke(projectile);
    }

    public void ReturnAll()
    {
        FinalBossBoundSlashProjectile[] remaining = new FinalBossBoundSlashProjectile[active.Count];
        active.CopyTo(remaining);

        foreach (FinalBossBoundSlashProjectile projectile in remaining)
            projectile.ReturnToPool();
    }

    private void OnDisable()
    {
        ReturnAll();
    }

    private void OnDestroy()
    {
        foreach (FinalBossBoundSlashProjectile projectile in projectiles)
        {
            if (projectile == null)
                continue;

            projectile.WallReached -= HandleWallReached;
            projectile.Returned -= HandleReturned;
        }
    }
}
