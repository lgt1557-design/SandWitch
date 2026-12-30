using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 점심 영업의 규칙표. 게임 중에 안 바뀐다. (Docs/가게_초안.md)
[CreateAssetMenu(menuName = "SandWitch/Lunch Rules")]
public class LunchRules : ScriptableObject
{
    [Tooltip("통에 놓을 재료, 메뉴, 주문의 수치는 스테이지 방식에서 쓰던 표를 그대로 읽는다")]
    [SerializeField] private PlaytestRules kitchen;
    [Tooltip("주문의 종류를 몇 개씩 섞어서 내는가와 그림들. 칸 수(bins)도 여기서 정한다")]
    [SerializeField] private EndlessRound orders;

    [Header("하루")]
    [Tooltip("1초에 흐르는 게임 속 분. 2면 06:00~27:00의 하루가 10분 30초다")]
    [SerializeField, Min(0.01f)] private float minutesPerSecond = 2f;       // TODO(임시): 하루 약 10분은 사용자가 정함(2026-12-30)
    [Tooltip("새벽 3시까지 자지 않으면 다음 날 이때 일어난다 (0시부터 지난 분. 10:00 = 600)")]
    [SerializeField, Range(VillageDay.Start, VillageDay.End - 60)] private int lateWakeMinute = 600;   // TODO(임시)

    [Header("돈")]
    [Tooltip("메뉴와 재료에 적힌 값(원) 얼마가 1브론즈인가. 100브론즈가 1실버, 100실버가 1골드 (Coins)")]
    [SerializeField, Min(1)] private int priceUnit = 100;                  // TODO(임시)
    [Tooltip("팁의 최대 비율. 남은 인내심에 비례한다: 인내심이 절반 남았으면 이것의 절반")]
    [SerializeField, Range(0f, 1f)] private float maxTip = 0.5f;   // TODO(임시)

    [Header("손님")]
    [Tooltip("처음에 있는 탁자. 나머지는 목수에게 산다 (ShopItem의 tables)")]
    [SerializeField, Min(1)] private int firstTables = 2;          // 사용자가 정함(2026-12-30)
    [Tooltip("가게에 한 번에 있을 수 있는 손님. 매장의 자리(GuestSeats)보다 많으면 자리만큼만 온다")]
    [SerializeField, Min(1)] private int maxGuests = 6;            // TODO(임시)
    [Tooltip("자리가 있을 때 다음 손님이 올 때까지(초). 문이 열려 있는 동안 늘 같다")]
    [SerializeField, Min(0f)] private float arriveSeconds = 5f;    // TODO(임시)
    [Tooltip("들어온 때부터 떠날 때까지(초). 모두 같아서 늘 먼저 온 손님이 가장 급하다. 샌드위치가 만들어지면 떠나지 않고 팁만 준다")]
    [SerializeField, Min(1f)] private float patienceSeconds = 40f; // TODO(임시): 줄을 서던 때는 22초였다. 서빙이 들어가 늘림(2026-12-29)
    [Tooltip("받은 뒤 먹고 일어날 때까지(초)")]
    [SerializeField, Min(0.1f)] private float eatSeconds = 30f;    // TODO(임시): 회전이 너무 빨라 8초에서 늘림(사용자의 생각, 2026-12-29)
    [Tooltip("인내심이 이만큼 아래로 남으면 급하다고 보여 준다")]
    [SerializeField, Range(0f, 1f)] private float urgentPatience = 0.35f;  // TODO(임시)
    [Tooltip("손님이 떠난 바로 뒤, 치던 손이 다음 주문에 없는 키를 눌러도 흘려보내는 시간(초)")]
    [SerializeField, Min(0f)] private float forgiveSeconds = 0.6f; // TODO(임시)
    [Tooltip("주문의 종류마다 찾아오는 손님. 맡은 손님이 없는 종류는 아래의 기본 손님이 온다. 기본 손님에도 적힌 종류는 돌아가며 온다")]
    [SerializeField] private List<OrderGuest> guests = new List<OrderGuest>();
    [SerializeField] private OrderGuest regular = new OrderGuest("regular", 0f, 0);

    [Header("새 주문")]
    [Tooltip("번 돈에 따라 늘어나는 주문. 금액이 작은 것부터 적는다. 섞이는 비율은 위의 orders를 따른다")]
    [SerializeField] private List<OrderUnlock> unlocks = new List<OrderUnlock>   // TODO(임시): 금액. 보통 손이 하루 60실버쯤 번다는 모의 계산으로 이틀에 하나쯤
    {
        new OrderUnlock("basic", 0, 0, "QWE"),
        new OrderUnlock("mixed", 2, 12000, "QEQWE"),
        new OrderUnlock("picture", 5, 24000, "ZAWEFVCXZ"),
        new OrderUnlock("extra", 3, 36000, "QWER"),
        new OrderUnlock("burst", 6, 48000, "WWWWWWWW"),
        new OrderUnlock("thick", 7, 60000, "WE"),
        new OrderUnlock("special", 4, 72000, "RADFW"),
    };

    [Header("재료 준비")]
    [Tooltip("덩어리 하나를 써는 시간(초). 그동안 주인공은 다른 일을 못 한다")]
    [SerializeField, Min(0.1f)] private float sliceSeconds = 4f;    // 사용자가 정함(2026-12-29)
    [Tooltip("덩어리 하나에서 나오는 장 수")]
    [SerializeField, Min(1)] private int slicesPerChunk = 30;       // TODO(임시)
    [Tooltip("썬 것이 이만큼 이하이면 모자라다고 보여 주고, Space가 함께 썬다")]
    [SerializeField, Min(0)] private int lowSlices = 20;            // TODO(임시)
    [Tooltip("덩어리의 값: 거기서 나온 재료를 모두 팔았을 때의 값에 대한 비율")]
    [SerializeField, Range(0f, 1f)] private float chunkPriceRate = 1f / 3f;   // TODO(임시)
    [Tooltip("첫날 재료마다 가지고 있는 덩어리와 썬 것. 합쳐서 하루치가 되게")]
    [SerializeField, Min(0)] private int firstChunks = 1;           // TODO(임시)
    [SerializeField, Min(0)] private int firstSlices = 30;          // TODO(임시)
    [Tooltip("만들 수 있는 주문이 하나도 없을 때 나가는 물과 빵의 값")]
    [SerializeField, Min(0)] private int breadPrice = 10;           // TODO(임시)

    public PlaytestRules Kitchen => kitchen;
    public EndlessRound Orders => orders;
    public PlaytestLevel Level => kitchen.Levels[orders.Bins];
    public float MinutesPerSecond => minutesPerSecond;
    public int LateWakeMinute => lateWakeMinute;
    public int PriceUnit => priceUnit;
    public float MaxTip => maxTip;
    public int FirstTables => firstTables;
    public int MaxGuests => maxGuests;
    public float ArriveSeconds => arriveSeconds;
    public float PatienceSeconds => patienceSeconds;
    public float EatSeconds => eatSeconds;
    public float UrgentPatience => urgentPatience;
    public float ForgiveSeconds => forgiveSeconds;
    public float SliceSeconds => sliceSeconds;
    public int SlicesPerChunk => slicesPerChunk;
    public int LowSlices => lowSlices;
    public int FirstChunks => firstChunks;
    public int FirstSlices => firstSlices;
    public int BreadPrice => breadPrice;
    public int ChunkPriceOf(IngredientData item) => LunchLedger.Tidy((float)item.Price * slicesPerChunk * chunkPriceRate / priceUnit);
    public OrderGuest Regular => regular;
    // 지금까지 이만큼 벌었으면 들어오는 주문. 열린 차례대로
    public IEnumerable<OrderUnlock> UnlockedBy(int totalEarned) => unlocks.Where(unlock => unlock.Earned <= totalEarned).OrderBy(unlock => unlock.Earned);

    public OrderGuest GuestFor(int stage)
    {
        List<OrderGuest> who = guests.Append(regular).Where(guest => guest.Orders(stage)).ToList();
        return who.Count > 0 ? who[Random.Range(0, who.Count)] : regular;
    }
}
