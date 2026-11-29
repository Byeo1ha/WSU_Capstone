using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class FinalBossBoundSlashProjectile : MonoBehaviour
{
    [Header("참격 표시")]
    [SerializeField] private SpriteRenderer slashRenderer;
    [SerializeField] private bool originalFacesRight = true;

    [Header("충돌 대상")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask damageLayer;

    private Rigidbody2D body;
    private BoxCollider2D hitCollider;

    private readonly HashSet<IDamageable> damagedTargets = new();

    private Collider2D ignoredWall;
    private float moveSpeed;
    private float wallBoundaryX;
    private int moveDirection;
    private int attackDamage;

    private bool isFlying;
    private bool isFirstSlash;
    private bool isHiding;

    public int MoveDirection => moveDirection;

    public event Action<FinalBossBoundSlashProjectile, Collider2D, Vector3> WallReached;
    public event Action<FinalBossBoundSlashProjectile> Returned;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        hitCollider = GetComponent<BoxCollider2D>();
    }

    public bool Launch(Vector3 position, int direction, float speed,
        FinalBossBoundSlashData.SlashSettings settings,
        bool firstSlash, Collider2D sourceWall = null)
    {
        if (!isActiveAndEnabled || slashRenderer == null ||
            settings == null || settings.Sprite == null ||
            direction == 0 || speed <= 0f || settings.Scale <= 0f ||
            settings.ColliderSize.x <= 0f || settings.ColliderSize.y <= 0f)
        {
            return false;
        }

        moveDirection = direction > 0 ? 1 : -1;
        moveSpeed = speed;
        attackDamage = settings.Damage;

        isFirstSlash = firstSlash;
        isHiding = false;
        ignoredWall = sourceWall;
        damagedTargets.Clear();

        transform.localScale = new Vector3(settings.Scale, settings.Scale, 1f);
        transform.position = position;
        body.position = new Vector2(position.x, position.y);
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;

        bool flipX = (moveDirection > 0) != originalFacesRight;

        slashRenderer.sprite = settings.Sprite;
        slashRenderer.flipX = flipX;

        Vector2 offset = settings.ColliderOffset;

        if (flipX)
            offset.x = -offset.x;

        hitCollider.size = settings.ColliderSize;
        hitCollider.offset = offset;
        hitCollider.enabled = true;

        isFlying = true;
        return true;
    }

    private void FixedUpdate()
    {
        if (!isFlying)
            return;

        if (isHiding)
        {
            Bounds bounds = slashRenderer.bounds;

            bool fullyHidden = moveDirection > 0
                ? bounds.min.x >= wallBoundaryX
                : bounds.max.x <= wallBoundaryX;

            if (fullyHidden)
            {
                ReturnToPool();
                return;
            }
        }

        Vector2 movement = Vector2.right * moveDirection * moveSpeed * Time.fixedDeltaTime;
        body.MovePosition(body.position + movement);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleContact(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandleContact(other);
    }

    private void HandleContact(Collider2D other)
    {
        if (!isFlying || isHiding || other == null)
            return;

        int layerBit = 1 << other.gameObject.layer;

        if ((groundLayer.value & layerBit) != 0 && other.CompareTag("Wall"))
        {
            if (other != ignoredWall)
                HandleWall(other);

            return;
        }

        if ((damageLayer.value & layerBit) == 0)
            return;

        if (!other.TryGetComponent<IDamageable>(out var target))
            return;

        if (!damagedTargets.Add(target))
            return;

        target.TakeDamage(attackDamage);
    }

    private void HandleWall(Collider2D wall)
    {
        if (!isFirstSlash)
        {
            ReturnToPool();
            return;
        }

        wallBoundaryX = moveDirection > 0 ? wall.bounds.min.x : wall.bounds.max.x;

        isHiding = true;
        hitCollider.enabled = false;

        Vector3 position = transform.position;
        position.x = wallBoundaryX;

        WallReached?.Invoke(this, wall, position);
    }

    public void ReturnToPool()
    {
        if (!isFlying)
            return;

        isFlying = false;
        gameObject.SetActive(false);

        Returned?.Invoke(this);
    }

    private void OnDisable()
    {
        isFlying = false;
        isHiding = false;
        ignoredWall = null;
        damagedTargets.Clear();

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
    }
}
