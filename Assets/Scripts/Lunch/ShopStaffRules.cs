using UnityEngine;

// 직원의 규칙표. 게임 중에 안 바뀐다. (Docs/직원_계획.md) 예전 직원 코드의 StaffRules와는 다른 것이다.
[CreateAssetMenu(menuName = "SandWitch/Shop Staff Rules")]
public class ShopStaffRules : ScriptableObject
{
    public const int MaxPoint = 5;

    [Header("서빙 직원 (1점부터 5점까지)")]
    [Tooltip("빠르기: 바에서 집어 테이블에 놓고 돌아올 때까지의 평균(초). 테이블마다 거리가 달라서 걷는 빠르기로 바꿔 쓴다")]
    [SerializeField] private float[] carrySeconds = { 8f, 6.5f, 5.5f, 4.5f, 3.5f };   // TODO(임시)
    [Tooltip("친절함: 나른 손님의 팁의 최대 비율에 더하는 만큼")]
    [SerializeField] private float[] tips = { 0f, 0.05f, 0.1f, 0.15f, 0.2f };         // TODO(임시)

    [Header("직원이 일하는 날")]
    [Tooltip("만들 주문이 이만큼(초) 없었으면 포장 손님이 온다. 직원이 없는 날의 값은 LunchRules에 있다")]
    [SerializeField, Min(0.1f)] private float takeoutAfter = 1f;   // 사용자가 정함(2026-12-30)

    public float CarrySecondsOf(int speed) => carrySeconds[speed - 1];
    public float TipOf(int kindness) => tips[kindness - 1];
    public float TakeoutAfter => takeoutAfter;
}
