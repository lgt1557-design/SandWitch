using System;
using System.Collections.Generic;
using UnityEngine;

// 직원의 규칙표. 게임 중에 안 바뀐다. (Docs/직원_계획.md) 예전 직원 코드의 StaffRules와는 다른 것이다.
[CreateAssetMenu(menuName = "SandWitch/Shop Staff Rules")]
public class ShopStaffRules : ScriptableObject
{
    public const int MaxPoint = 5;

    // 지원자의 두 점수가 나오는 범위
    [Serializable]
    public struct PointRange
    {
        [Range(1, MaxPoint)] public int min;
        [Range(1, MaxPoint)] public int max;
    }

    [Header("서빙 직원 (1점부터 5점까지)")]
    [Tooltip("빠르기: 바에서 집어 테이블에 놓고 돌아올 때까지의 평균(초). 테이블마다 거리가 달라서 걷는 빠르기로 바꿔 쓴다")]
    [SerializeField] private float[] carrySeconds = { 8f, 6.5f, 5.5f, 4.5f, 3.5f };   // TODO(임시)
    [Tooltip("친절함: 나른 손님의 팁의 최대 비율에 더하는 만큼")]
    [SerializeField] private float[] tips = { 0f, 0.05f, 0.1f, 0.15f, 0.2f };         // TODO(임시)

    [Header("조리 직원 (1점부터 5점까지)")]
    [Tooltip("빠르기: 주문을 맡아 바에 올릴 때까지(초)")]
    [SerializeField] private float[] cookSeconds = { 24f, 21f, 18f, 16f, 14f };       // TODO(임시)
    [Tooltip("정확함: 재료의 종류마다 맞힐 확률. 틀리면 재료 하나가 다르다")]
    [SerializeField] private float[] hitRates = { 0.8f, 0.85f, 0.9f, 0.94f, 0.98f };  // TODO(임시)

    [Header("돈 (브론즈)")]
    [Tooltip("두 점수의 평균 1점마다의 시급. 문을 연 뒤 게임 속 한 시간이 찰 때마다 준다. 평균의 반은 올린다")]
    [SerializeField, Min(0)] private int hourlyPerPoint = 7;                          // TODO(임시): 15시간쯤 열면 전의 일당(1실버)과 비슷하다
    [Tooltip("두 점수의 평균 1점마다의 계약금")]
    [SerializeField, Min(0)] private int feePerPoint = 4 * Coins.Silver;              // TODO(임시)

    [Header("자리와 지원자")]
    [Tooltip("가게 크기마다 하는 일 하나에 둘 수 있는 직원의 수. 작은 가게부터")]
    [SerializeField] private int[] slotsBySize = { 0, 1, 2 };
    [Tooltip("가게 크기마다 지원자의 점수. 작은 가게부터")]
    [SerializeField] private PointRange[] pointsBySize =                              // TODO(임시)
    {
        new PointRange { min = 1, max = 3 }, new PointRange { min = 1, max = 3 }, new PointRange { min = 2, max = 5 },
    };
    [Tooltip("지원자가 오는 일")]
    [SerializeField] private ShopJob[] openJobs = { ShopJob.Server, ShopJob.Cook };
    [Tooltip("하는 일마다 하루에 오는 지원자의 수")]
    [SerializeField, Min(0)] private int applicantsPerJob = 2;
    [Tooltip("번역표에 있는 이름의 수")]
    [SerializeField, Min(1)] private int namesPerJob = 8;
    [Tooltip("털이나 등딱지의 색의 수")]
    [SerializeField, Min(1)] private int colorsPerJob = 4;

    [Header("직원이 일하는 날")]
    [Tooltip("만들 주문이 이만큼(초) 없었으면 포장 손님이 온다. 직원이 없는 날의 값은 LunchRules에 있다")]
    [SerializeField, Min(0.1f)] private float takeoutAfter = 1f;   // 사용자가 정함(2026-12-30)

    public float CarrySecondsOf(int speed) => carrySeconds[speed - 1];
    public float TipOf(int kindness) => tips[kindness - 1];
    public float CookSecondsOf(int speed) => cookSeconds[speed - 1];
    public float HitRateOf(int accuracy) => hitRates[accuracy - 1];
    public float TakeoutAfter => takeoutAfter;

    public int WageOf(ShopWorker worker) => PointOf(worker) * hourlyPerPoint;   // 시급
    public int FeeOf(ShopWorker worker) => PointOf(worker) * feePerPoint;
    private static int PointOf(ShopWorker worker) => (worker.Speed + worker.Skill + 1) / 2;

    // size: 가게의 크기 (ShopLayout.Now)
    public int SlotsAt(int size) => slotsBySize[size];
    public PointRange PointsAt(int size) => pointsBySize[size];
    public IReadOnlyList<ShopJob> OpenJobs => openJobs;
    public int ApplicantsPerJob => applicantsPerJob;
    public int NamesPerJob => namesPerJob;
    public int ColorsPerJob => colorsPerJob;
}
