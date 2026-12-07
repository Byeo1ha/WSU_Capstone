using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "FinalBossRushComboData",
    menuName = "Boss/Final Boss Rush Combo Data")]
public class FinalBossRushComboData : ScriptableObject
{
    [Header("중거리 발동 거리")]
    [SerializeField, Min(0.1f)] private float approachDistance = 3f;

    [Header("각 준비 자세 대기 - 네 번 모두 동일")]
    [SerializeField, Min(0f)] private float windupDuration = 0.5f;

    [Header("타격별 돌진 거리")]
    [FormerlySerializedAs("dashDistance")]
    [SerializeField, Min(0.1f)] private float firstDashDistance = 4f;
    [SerializeField, Min(0.1f)] private float secondDashDistance = 4f;
    [SerializeField, Min(0.1f)] private float thirdDashDistance = 4f;
    [SerializeField, Min(0.1f)] private float fourthDashDistance = 4f;

    [Header("돌진 시간 - 네 번 모두 동일")]
    [SerializeField, Min(0.05f)] private float dashDuration = 0.15f;

    [Header("돌진별 대상당 1회 피해")]
    [SerializeField, Min(0)] private int damage = 6;
    [SerializeField] private Vector2 hitboxSize = new Vector2(1f, 1.5f);
    [SerializeField] private float hitboxOffsetY;

    [Header("2·3·4타 잔상")]
    [SerializeField, Min(0f)] private float afterimageDistance = 1f;

    [Header("2타 잔상 위치 - 양수는 돌진 방향 앞쪽")]
    [SerializeField] private float secondAfterimageOffsetX = 0.5f;

    [Header("경로 경고 - 프리팹을 연결한 경우에만 사용")]
    [SerializeField, Min(0.01f)] private float warningHeight = 1.5f;
    [SerializeField] private float warningOffsetY;

    public int DashCount => 4;
    public float ApproachDistance => approachDistance;
    public float WindupDuration => windupDuration;
    public float DashDuration => dashDuration;
    public int Damage => damage;
    public Vector2 HitboxSize => hitboxSize;
    public float HitboxOffsetY => hitboxOffsetY;
    public float AfterimageDistance => afterimageDistance;
    public float SecondAfterimageOffsetX => secondAfterimageOffsetX;
    public float WarningHeight => warningHeight;
    public float WarningOffsetY => warningOffsetY;

    public float GetDashDistance(int hitNumber)
    {
        switch (hitNumber)
        {
            case 1:
                return firstDashDistance;
            case 2:
                return secondDashDistance;
            case 3:
                return thirdDashDistance;
            case 4:
                return fourthDashDistance;
            default:
                return 0f;
        }
    }
}
