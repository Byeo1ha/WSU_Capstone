using UnityEngine;

[CreateAssetMenu(fileName = "FinalBossUpSlashData",
    menuName = "Boss/Final Boss Up Slash Data")]
public class FinalBossUpSlashData : ScriptableObject
{
    [Header("피해")]
    [SerializeField, Min(0)] private int damage = 14;
    [SerializeField, Min(0f)] private float extraVerticalImpulse = 3f;

    [Header("공격 범위")]
    [SerializeField] private Vector2 attackSize = new Vector2(2f, 1.5f);
    [SerializeField] private Vector2 attackOffset = new Vector2(1f, 0f);

    public int Damage => damage;
    public float ExtraVerticalImpulse => extraVerticalImpulse;
    public Vector2 AttackSize => attackSize;
    public Vector2 AttackOffset => attackOffset;
}
