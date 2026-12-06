using UnityEngine;

[CreateAssetMenu(fileName = "FinalBossLeapSlashData",
    menuName = "Boss/Final Boss Leap Slash Data")]
public class FinalBossLeapSlashData : ScriptableObject
{
    [Header("준비 마지막 자세 대기")]
    [SerializeField, Min(0f)] private float windupHoldDuration = 0.5f;

    [Header("도약")]
    [SerializeField, Range(0f, 1f)] private float forwardRatio = 0.5f;
    [SerializeField, Min(0.01f)] private float jumpHeight = 4f;
    [SerializeField, Min(0.01f)] private float diveSpeed = 12f;
    [SerializeField, Min(0f)] private float staggerImmunityDuration = 1f;

    [Header("공중 피격 반동")]
    [SerializeField, Min(0f)] private float hitHorizontalSpeed = 3f;
    [SerializeField, Min(0.01f)] private float hitUpwardSpeed = 4f;

    [Header("착지 충격파 - 위쪽 반원")]
    [SerializeField, Min(0)] private int damage = 14;
    [SerializeField, Min(0.01f)] private float shockRadius = 2f;
    [SerializeField] private Vector2 shockOffset;

    [Header("지형 검사")]
    [SerializeField, Min(0.001f)] private float skinWidth = 0.02f;
    [SerializeField, Min(0.001f)] private float groundProbeDistance = 0.08f;

    public float WindupHoldDuration => windupHoldDuration;
    public float ForwardRatio => forwardRatio;
    public float JumpHeight => jumpHeight;
    public float DiveSpeed => diveSpeed;
    public float StaggerImmunityDuration => staggerImmunityDuration;
    public float HitHorizontalSpeed => hitHorizontalSpeed;
    public float HitUpwardSpeed => hitUpwardSpeed;
    public int Damage => damage;
    public float ShockRadius => shockRadius;
    public Vector2 ShockOffset => shockOffset;
    public float SkinWidth => skinWidth;
    public float GroundProbeDistance => groundProbeDistance;
}
