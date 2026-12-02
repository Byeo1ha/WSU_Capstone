using UnityEngine;

[CreateAssetMenu(
    fileName = "FinalBossSpinSlashData",
    menuName = "Boss/Final Boss Spin Slash Data")]
public class FinalBossSpinSlashData : ScriptableObject
{
    [Header("중거리 발동 거리")]
    [SerializeField, Min(0.01f)] private float approachDistance = 5f;

    [Header("추적 이동")]
    [SerializeField, Min(0.01f)] private float chaseDuration = 5f;
    [SerializeField, Min(0.01f)] private float maxMoveSpeed = 5f;
    [SerializeField, Min(0.01f)] private float acceleration = 8f;
    [SerializeField, Min(0.01f)] private float turnDeceleration = 6f;

    [Header("회전칼 피해")]
    [SerializeField, Min(0)] private int spinDamage = 6;
    [SerializeField, Min(0.01f)] private float damageInterval = 1f;
    [SerializeField] private Vector2 spinAttackSize = new Vector2(3f, 3f);

    [Header("마지막 베기")]
    [SerializeField, Min(0)] private int finishDamage = 8;
    [SerializeField] private Vector2 finishAttackSize = new Vector2(2f, 1.5f);
    [SerializeField] private Vector2 finishAttackOffset = new Vector2(1f, 0f);

    public float ApproachDistance => approachDistance;

    public float ChaseDuration => chaseDuration;
    public float MaxMoveSpeed => maxMoveSpeed;
    public float Acceleration => acceleration;
    public float TurnDeceleration => turnDeceleration;

    public int SpinDamage => spinDamage;
    public float DamageInterval => damageInterval;
    public Vector2 SpinAttackSize => spinAttackSize;

    public int FinishDamage => finishDamage;
    public Vector2 FinishAttackSize => finishAttackSize;
    public Vector2 FinishAttackOffset => finishAttackOffset;
}
