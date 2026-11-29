using UnityEngine;

[CreateAssetMenu( fileName = "FinalBossBoundSlashData",
    menuName = "Boss/Final Boss Bound Slash Data")]
public class FinalBossBoundSlashData : ScriptableObject
{
    [Header("참격 이동")]
    [SerializeField, Min(0.01f)] private float moveSpeed = 8f;

    [Header("첫 참격")]
    [SerializeField] private SlashSettings firstSlash = new SlashSettings(8, 1f);

    [Header("벽에서 나오는 두 번째 참격")]
    [SerializeField] private SlashSettings secondSlash = new SlashSettings(10, 1.5f);

    public float MoveSpeed => moveSpeed;
    public SlashSettings FirstSlash => firstSlash;
    public SlashSettings SecondSlash => secondSlash;

    [System.Serializable]
    public class SlashSettings
    {
        [SerializeField] private Sprite sprite;
        [SerializeField, Min(0)] private int damage;
        [SerializeField, Min(0.01f)] private float scale = 1f;

        [Header("원본 크기 기준 피해 판정")]
        [SerializeField] private Vector2 colliderSize = Vector2.one;
        [SerializeField] private Vector2 colliderOffset;

        public Sprite Sprite => sprite;
        public int Damage => damage;
        public float Scale => scale;
        public Vector2 ColliderSize => colliderSize;
        public Vector2 ColliderOffset => colliderOffset;

        public SlashSettings(int damage, float scale)
        {
            this.damage = damage;
            this.scale = scale;
        }
    }
}
