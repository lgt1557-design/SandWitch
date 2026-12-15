using UnityEngine;

// 적 한 종류의 고정 정보 (밤전투 6장, 7장 시간표). 수치는 임시값이고 Inspector에서 조정한다.
[CreateAssetMenu(fileName = "NewEnemy", menuName = "Battle/Enemy")]
public class EnemyData : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField, Min(1)] private int maxHp = 60;

    [Header("공격 장비 (빨간 게이지)")]
    [SerializeField] private bool canAttack = true;
    [Tooltip("플레이어와의 거리가 이 값 이하일 때만 공격을 시작한다 (앞 1, 옆 2, 반대편 3)")]
    [SerializeField, Range(1, 3)] private int attackRange = 2;
    [SerializeField, Min(0.1f)] private float attackChargeSeconds = 4f;
    [Tooltip("공격 모션 = 플레이어가 피할 수 있는 시간")]
    [SerializeField, Min(0.1f)] private float attackMotionSeconds = 1.5f;
    [SerializeField, Min(0)] private int attackDamage = 15;

    [Header("방어 장비 (파란 게이지)")]
    [SerializeField] private bool canDefend = false;
    [SerializeField, Min(0.1f)] private float defendChargeSeconds = 7f;
    [SerializeField, Min(0.1f)] private float defendSeconds = 3f;

    [Header("이동 (연두 게이지)")]
    [Tooltip("플레이어와의 거리가 이 범위를 벗어났을 때만 이동 게이지가 찬다")]
    [SerializeField, Range(1, 3)] private int minDistance = 1;
    [SerializeField, Range(1, 3)] private int maxDistance = 2;
    [SerializeField, Min(0.1f)] private float moveChargeSeconds = 6f;

    public string DisplayName => displayName;
    public int MaxHp => maxHp;
    public bool CanAttack => canAttack;
    public int AttackRange => attackRange;
    public float AttackChargeSeconds => attackChargeSeconds;
    public float AttackMotionSeconds => attackMotionSeconds;
    public int AttackDamage => attackDamage;
    public bool CanDefend => canDefend;
    public float DefendChargeSeconds => defendChargeSeconds;
    public float DefendSeconds => defendSeconds;
    public float MoveChargeSeconds => moveChargeSeconds;

    // 원하는 거리에서 몇 칸 벗어났는가. 0이면 움직일 필요가 없다.
    public int DistanceGap(int distance) =>
        distance < minDistance ? minDistance - distance : Mathf.Max(0, distance - maxDistance);
}
