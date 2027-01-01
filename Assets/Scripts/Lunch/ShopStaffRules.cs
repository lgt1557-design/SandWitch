using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 직원이 하는 일의 종류. 숙련도가 얼마나 쌓이는지 고를 때 쓴다
public enum StaffWork { Carry, Clean, Cook, Slice }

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

    [Tooltip("쓰레기 하나를 치우는 시간(초). 그 앞에 선 다음부터")]
    [SerializeField, Min(0.1f)] private float cleanSeconds = 2.5f;                    // TODO(임시)

    [Header("조리 직원 (1점부터 5점까지)")]
    [Tooltip("빠르기: 주문을 맡아 바에 올릴 때까지(초)")]
    [SerializeField] private float[] cookSeconds = { 24f, 21f, 18f, 16f, 14f };       // TODO(임시)
    [Tooltip("정확함: 재료의 종류마다 맞힐 확률. 틀리면 재료 하나가 다르다")]
    [SerializeField] private float[] hitRates = { 0.8f, 0.85f, 0.9f, 0.94f, 0.98f };  // TODO(임시)

    [Tooltip("재료 준비를 맡았을 때 덩어리 하나를 써는 시간(초). 점수는 빠르기다")]
    [SerializeField] private float[] sliceSeconds = { 8f, 7f, 6f, 5.5f, 5f };         // TODO(임시)

    [Header("특성: 직원마다 긍정 하나와 부정 하나. 종류가 서로 다르다")]
    [Tooltip("0.2면 20%다. 팁과 정확함은 비율에 바로 더하고, 빠르기는 그만큼 빨라진다")]
    [SerializeField] private ShopTraitRule[] traits =                                 // TODO(임시): 숫자 모두
    {
        new ShopTraitRule(ShopTrait.Tip, 0.1f, -0.05f, true, false),
        new ShopTraitRule(ShopTrait.Walk, 0.2f, -0.1f, true, false),
        new ShopTraitRule(ShopTrait.Clean, 0.4f, -0.2f, true, false),
        new ShopTraitRule(ShopTrait.Cook, 0.2f, -0.1f, false, true),
        new ShopTraitRule(ShopTrait.Prep, 0.4f, -0.2f, false, true),
        new ShopTraitRule(ShopTrait.Accuracy, 0.06f, -0.03f, false, true),
        new ShopTraitRule(ShopTrait.Wage, -0.2f, 0.1f, true, true),
        new ShopTraitRule(ShopTrait.Learn, 0.4f, -0.2f, true, true),
    };

    [Header("숙련도: 자기 일을 한 만큼 오른다")]
    [Tooltip("1단계부터, 그 단계가 되는 데 필요한 경험. 첫 칸은 0")]
    [SerializeField] private float[] levelAt = { 0f, 40f, 120f, 240f, 400f };          // TODO(임시)
    [Tooltip("한 번 할 때마다 쌓이는 경험: 하나 나르기, 쓰레기 하나 치우기, 하나 만들기, 덩어리 하나 썰기")]
    [SerializeField, Min(0f)] private float carryPractice = 1f;                       // TODO(임시)
    [SerializeField, Min(0f)] private float cleanPractice = 1f;                       // TODO(임시)
    [SerializeField, Min(0f)] private float cookPractice = 2f;                        // TODO(임시)
    [SerializeField, Min(0f)] private float slicePractice = 1f;                       // TODO(임시)
    [Tooltip("서빙 직원이 단계마다 한 번에 나르는 개수")]
    [SerializeField] private int[] carryLimits = { 1, 2, 2, 3, 3 };                   // TODO(임시): 처음 하나와 끝의 셋은 사용자가 정함
    [Tooltip("조리 직원이 한 단계마다 빨라지는 비율. 만들기와 손질 모두")]
    [SerializeField, Min(0f)] private float cookFasterPerLevel = 0.08f;               // TODO(임시)
    [Tooltip("한 단계마다 오르는 시급의 비율")]
    [SerializeField, Min(0f)] private float raisePerLevel = 0.1f;                     // TODO(임시)

    [Header("돈 (브론즈)")]
    [Tooltip("두 점수의 평균 1점마다의 시급. 문을 연 뒤 게임 속 한 시간이 찰 때마다 준다. 평균의 반은 올린다")]
    [SerializeField, Min(0)] private int hourlyPerPoint = 7;                          // TODO(임시): 15시간쯤 열면 전의 일당(1실버)과 비슷하다
    [Tooltip("두 점수의 평균 1점마다의 계약금")]
    [SerializeField, Min(0)] private int feePerPoint = 4 * Coins.Silver;              // TODO(임시)

    [Header("자리와 지원자")]
    [Tooltip("가게 크기마다 둘 수 있는 서빙 직원의 수. 작은 가게부터. 직원을 일찍 만나게 작은 가게에도 하나를 둔다 (사용자, 2027-01-01)")]
    [SerializeField] private int[] serverSlotsBySize = { 1, 1, 2 };
    [Tooltip("가게 크기마다 둘 수 있는 조리 직원의 수. 작은 가게부터")]
    [SerializeField] private int[] cookSlotsBySize = { 0, 1, 2 };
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

    // 점수에 특성과 숙련도를 더한 값. 화면과 일하는 몸이 모두 이것을 읽는다
    public float CarrySecondsOf(ShopWorker worker) => carrySeconds[worker.Speed - 1] / (1f + EffectOf(worker, ShopTrait.Walk));
    public float CleanSecondsOf(ShopWorker worker) => cleanSeconds / (1f + EffectOf(worker, ShopTrait.Clean));
    public float TipOf(ShopWorker worker) => tips[worker.Kindness - 1] + EffectOf(worker, ShopTrait.Tip);   // 덜 친절하면 0보다 작을 수 있다
    public float CookSecondsOf(ShopWorker worker) => cookSeconds[worker.Speed - 1] / (1f + EffectOf(worker, ShopTrait.Cook)) / HandOf(worker);
    public float SliceSecondsOf(ShopWorker worker) => sliceSeconds[worker.Speed - 1] / (1f + EffectOf(worker, ShopTrait.Prep)) / HandOf(worker);
    public float HitRateOf(ShopWorker worker) => Mathf.Clamp01(hitRates[worker.Accuracy - 1] + EffectOf(worker, ShopTrait.Accuracy));
    public int CarryLimitOf(ShopWorker worker) => carryLimits[LevelOf(worker) - 1];
    private float HandOf(ShopWorker worker) => 1f + cookFasterPerLevel * (LevelOf(worker) - 1);   // 숙련된 조리 직원의 손은 몇 배 빠른가

    // 숙련도의 단계. 1부터 MaxLevel까지
    public int MaxLevel => levelAt.Length;
    public int LevelOf(ShopWorker worker) => Mathf.Max(1, levelAt.Count(need => worker.Experience >= need));

    // 일 하나를 마쳤다. 그만큼 경험이 쌓인다
    public void Practice(ShopWorker worker, StaffWork work)
    {
        float amount = work switch
        {
            StaffWork.Carry => carryPractice,
            StaffWork.Clean => cleanPractice,
            StaffWork.Cook => cookPractice,
            _ => slicePractice,
        };
        worker.Learn(amount * (1f + EffectOf(worker, ShopTrait.Learn)));
    }

    public float TakeoutAfter => takeoutAfter;

    public int WageOf(ShopWorker worker) => LunchLedger.Tidy(PointOf(worker) * hourlyPerPoint * (1f + raisePerLevel * (LevelOf(worker) - 1)) * (1f + EffectOf(worker, ShopTrait.Wage)));   // 시급. 숙련도가 오르면 바로 오른다
    public int FeeOf(ShopWorker worker) => PointOf(worker) * feePerPoint;
    private static int PointOf(ShopWorker worker) => (worker.Speed + worker.Skill + 1) / 2;

    public IReadOnlyList<ShopTraitRule> Traits => traits;

    // 이 직원의 특성이 이 종류를 얼마나 바꾸나. 그 특성이 없으면 0
    public float EffectOf(ShopWorker worker, ShopTrait kind)
    {
        ShopTraitRule rule = Array.Find(traits, each => each.kind == kind);
        return rule == null ? 0f : worker.Good == kind ? rule.good : worker.Bad == kind ? rule.bad : 0f;
    }

    // 하는 일에 맞는 긍정 하나와 부정 하나를 가졌나
    public bool HasTraits(ShopWorker worker) => worker.Good != worker.Bad && Suits(worker.Good, worker.Job) && Suits(worker.Bad, worker.Job);
    private bool Suits(ShopTrait kind, ShopJob job) => traits.Any(rule => rule.kind == kind && rule.Suits(job));

    // 하는 일에 맞는 특성 둘을 뽑아 준다. 같은 종류는 함께 나오지 않는다
    public void GiveTraits(ShopWorker worker)
    {
        List<ShopTrait> kinds = traits.Where(rule => rule.Suits(worker.Job)).Select(rule => rule.kind).ToList();
        int good = UnityEngine.Random.Range(0, kinds.Count), bad = (good + UnityEngine.Random.Range(1, kinds.Count)) % kinds.Count;
        worker.SetTraits(kinds[good], kinds[bad]);
    }

    // size: 가게의 크기 (ShopLayout.Now)
    public int SlotsAt(ShopJob job, int size) => (job == ShopJob.Cook ? cookSlotsBySize : serverSlotsBySize)[size];
    public PointRange PointsAt(int size) => pointsBySize[size];
    public IReadOnlyList<ShopJob> OpenJobs => openJobs;
    public int ApplicantsPerJob => applicantsPerJob;
    public int NamesPerJob => namesPerJob;
    public int ColorsPerJob => colorsPerJob;
}
