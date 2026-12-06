using UnityEngine;

[CreateAssetMenu(fileName = "FinalBossRushComboData",
    menuName = "Boss/Final Boss Rush Combo Data")]
public class FinalBossRushComboData : ScriptableObject
{
    [Header("중거리 발동 거리")]
    [SerializeField, Min(0.1f)] private float approachDistance = 3f;

    [Header("각 준비 자세 대기 - 네 번 모두 동일")]
    [SerializeField, Min(0f)] private float windupDuration = 0.5f;

    [Header("돌진 이동 - 네 번 모두 동일")]
    [SerializeField, Min(0.1f)] private float dashDistance = 4f;
    [SerializeField, Min(0.05f)] private float dashDuration = 0.15f;

    [Header("돌진별 대상당 1회 피해")]
    [SerializeField, Min(0)] private int damage = 6;
    [SerializeField] private Vector2 hitboxSize = new Vector2(1f, 1.5f);
    [SerializeField] private float hitboxOffsetY;

    [Header("3·4타 잔상")]
    [SerializeField, Min(0f)] private float afterimageDistance = 1f;

    [Header("경로 경고 - 프리팹을 연결한 경우에만 사용")]
    [SerializeField, Min(0.01f)] private float warningHeight = 1.5f;
    [SerializeField] private float warningOffsetY;

    public int DashCount => 4;
    public float ApproachDistance => approachDistance;
    public float WindupDuration => windupDuration;
    public float DashDistance => dashDistance;
    public float DashDuration => dashDuration;
    public int Damage => damage;
    public Vector2 HitboxSize => hitboxSize;
    public float HitboxOffsetY => hitboxOffsetY;
    public float AfterimageDistance => afterimageDistance;
    public float WarningHeight => warningHeight;
    public float WarningOffsetY => warningOffsetY;
}
