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
    [Tooltip("재료가 준비된 메뉴 하나마다 팁의 최대 비율에 더하는 만큼과 그 한도. 비싼 것 하나만 준비하지 않게")]
    [SerializeField, Range(0f, 0.2f)] private float tipPerMenu = 0.02f;   // TODO(임시)
    [SerializeField, Range(0f, 1f)] private float maxMenuTip = 0.2f;      // TODO(임시)

    [Header("손님")]
    [Tooltip("처음에 있는 탁자. 나머지는 목수에게 산다 (ShopItem의 tables)")]
    [SerializeField, Min(1)] private int firstTables = 2;          // 사용자가 정함(2026-12-30)
    [Tooltip("가게에 한 번에 있을 수 있는 일행. 한 테이블에 한 일행이라 탁자의 수와 같다. 매장의 탁자(GuestSeats)보다 많으면 탁자만큼만 온다")]
    [SerializeField, Min(1)] private int maxGuests = 6;            // TODO(임시)
    [Tooltip("일행이 둘일 확률. 나머지는 혼자 온다")]
    [SerializeField, Range(0f, 1f)] private float pairChance = 0.8f;   // TODO(임시)
    [Tooltip("빈 탁자가 있을 때 다음 일행이 올 때까지(초)의 평균. 돈과 평판의 속도가 여기에 맞춰져 있다")]
    [SerializeField, Min(0f)] private float arriveSeconds = 5f;    // TODO(임시)
    [Tooltip("올 때마다 평균에서 이만큼(초)까지 빠르거나 늦다. 평균보다 작아야 한다")]
    [SerializeField, Min(0f)] private float arriveSpread = 3f;     // TODO(임시)
    [Tooltip("주문한 때부터 떠날 때까지(초). 모두 같아서 늘 먼저 주문한 손님이 가장 급하다. 샌드위치가 만들어지면 떠나지 않고 팁만 준다")]
    [SerializeField, Min(1f)] private float patienceSeconds = 50f; // TODO(임시): 40초에서는 느린 손이 손님을 너무 많이 놓쳐 늘림(Docs/수치_제안_2027-01-01.md)
    [Tooltip("받은 뒤 먹고 일어날 때까지(초)의 평균. 돈과 평판의 속도가 여기에 맞춰져 있다")]
    [SerializeField, Min(0.1f)] private float eatSeconds = 30f;    // TODO(임시): 회전이 너무 빨라 8초에서 늘림(사용자의 생각, 2026-12-29)
    [Tooltip("일행마다 평균에서 이만큼(초)까지 빠르거나 늦다. 여러 테이블이 한꺼번에 비지 않게")]
    [SerializeField, Min(0f)] private float eatSpread = 10f;       // TODO(임시)
    [Tooltip("인내심이 이만큼 아래로 남으면 급하다고 보여 준다")]
    [SerializeField, Range(0f, 1f)] private float urgentPatience = 0.35f;  // TODO(임시)
    [Tooltip("손님이 떠난 바로 뒤, 치던 손이 다음 주문에 없는 키를 눌러도 흘려보내는 시간(초)")]
    [SerializeField, Min(0f)] private float forgiveSeconds = 0.6f; // TODO(임시)
    [Header("포장 손님 (자리에 앉지 않고 바 앞에서 받아 간다. 팁이 없다)")]
    [Tooltip("한 명씩 오는 간격(초). 줄이 꽉 찼으면 그냥 지나간다")]
    [SerializeField, Min(0.1f)] private float takeoutSeconds = 12f;       // TODO(임시)
    [Tooltip("붐비는 시간의 간격(초)")]
    [SerializeField, Min(0.1f)] private float busyTakeoutSeconds = 6f;    // TODO(임시)
    [Tooltip("조리 직원이 없는 날에는 혼자 다 만들므로 두 간격이 이 배로 길어진다")]
    [SerializeField, Min(1f)] private float aloneTakeoutRate = 2f;        // TODO(임시)
    [Tooltip("붐비는 시간: 언제부터(x) 언제까지(y). 0시부터 지난 분이다 (11:30 = 690)")]
    [SerializeField] private Vector2Int[] busyTimes = { new Vector2Int(690, 810), new Vector2Int(1050, 1170) };   // TODO(임시): 점심 11:30~13:30, 저녁 17:30~19:30
    [Tooltip("만들 주문이 이만큼(초) 없었으면 간격을 기다리지 않고 바로 온다. 조리대에 서 있을 때만. 직원이 일하는 날의 값은 ShopStaffRules에 있다. 0이면 포장 손님이 아예 오지 않는다")]
    [SerializeField, Min(0f)] private float takeoutAfter = 5f;       // TODO(임시)
    [Tooltip("앉는 손님에 비해 내는 값과 쌓이는 평판")]
    [SerializeField, Range(0f, 1f)] private float takeoutRate = 0.5f;   // 값의 절반은 사용자가 정함(2026-12-30)
    [Tooltip("만든 것을 바에서 집어 들 때까지(초)")]
    [SerializeField, Min(0f)] private float pickUpSeconds = 0.8f;    // TODO(임시)

    [Header("누가 오나")]
    [Tooltip("주문의 종류마다 찾아오는 손님. 맡은 손님이 없는 종류는 아래의 기본 손님이 온다. 기본 손님에도 적힌 종류는 돌아가며 온다")]
    [SerializeField] private List<OrderGuest> guests = new List<OrderGuest>();
    [SerializeField] private OrderGuest regular = new OrderGuest("regular", 0f, 0);

    [Header("평판")]
    [Tooltip("샌드위치 하나를 주문대로 만들어 줬을 때의 평판. 틀린 만큼 덜 받고, 물과 빵은 0이다")]
    [SerializeField, Min(0)] private int reputationPerSandwich = 10;   // TODO(임시)
    [Tooltip("평판에 따라 열리는 메뉴와 주문. 평판이 작은 것부터 적는다. 주문이 섞이는 비율은 위의 orders를 따른다")]
    [SerializeField] private List<ShopStep> steps = new List<ShopStep>();   // TODO(임시): 평판의 숫자 (Docs/가게_값_제안.md 1장)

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
    public float MenuTip(int readyMenus) => Mathf.Min(maxMenuTip, tipPerMenu * readyMenus);
    public int FirstTables => firstTables;
    public int MaxGuests => maxGuests;
    public float PairChance => pairChance;
    public Vector2 ArriveRange => new Vector2(arriveSeconds - arriveSpread, arriveSeconds + arriveSpread);
    public float ArriveSeconds => ArriveRange.y;   // 가장 늦게 올 때. 에디터의 검사가 기다리는 시간이다
    public float PickArriveSeconds() => Random.Range(ArriveRange.x, ArriveRange.y);
    public float PatienceSeconds => patienceSeconds;
    public Vector2 EatRange => new Vector2(eatSeconds - eatSpread, eatSeconds + eatSpread);
    public float EatSeconds => EatRange.y;   // 가장 오래 먹을 때. 위와 같다
    public float PickEatSeconds() => Random.Range(EatRange.x, EatRange.y);
    public float UrgentPatience => urgentPatience;
    public bool IsBusyAt(int minute) => busyTimes.Any(time => minute >= time.x && minute < time.y);
    public float TakeoutSeconds(bool isBusy, bool hasCook) => (isBusy ? busyTakeoutSeconds : takeoutSeconds) * (hasCook ? 1f : aloneTakeoutRate);
    public float TakeoutAfter => takeoutAfter;
    public float TakeoutRate => takeoutRate;
    public float PickUpSeconds => pickUpSeconds;
    public float ForgiveSeconds => forgiveSeconds;
    public float SliceSeconds => sliceSeconds;
    public int SlicesPerChunk => slicesPerChunk;
    public int LowSlices => lowSlices;
    public int FirstChunks => firstChunks;
    public int FirstSlices => firstSlices;
    public int BreadPrice => breadPrice;
    public int ChunkPriceOf(IngredientData item, float discount = 0f) => Mathf.Max(1, LunchLedger.Tidy((float)item.Price * slicesPerChunk * chunkPriceRate / priceUnit * (1f - discount)));   // discount: 깎아 주는 비율
    public OrderGuest Regular => regular;
    public IReadOnlyList<ShopStep> Steps => steps;
    public int FullReputation => steps.Max(step => step.Reputation);   // 모두 열리는 평판
    public OpenGoods GoodsAt(int reputation) => new OpenGoods(steps, reputation);
    public ShopStep NextStep(int reputation) => steps.FirstOrDefault(step => step.Reputation > reputation);   // 다 열렸으면 null
    public IEnumerable<ShopStep> StepsBetween(int from, int to) => steps.Where(step => step.Reputation > from && step.Reputation <= to);   // from에서 to가 되며 열린 것

    // 앞 단계에서 다음 단계까지 얼마나 왔나 (0~1). 다 열렸으면 1
    public float StepPart(int reputation)
    {
        ShopStep next = NextStep(reputation);
        if (next == null)
            return 1f;
        int last = steps.Where(step => step.Reputation <= reputation).Select(step => step.Reputation).DefaultIfEmpty(0).Max();
        return (float)(reputation - last) / (next.Reputation - last);
    }

    // right: 주문대로 만든 비율(0~1), extra: 산 물건이 더해 주는 비율
    public int ReputationFor(float right, float extra = 0f) => Mathf.RoundToInt(reputationPerSandwich * right * (1f + extra));

    public OrderGuest GuestFor(int stage)
    {
        List<OrderGuest> who = guests.Append(regular).Where(guest => guest.Orders(stage)).ToList();
        return who.Count > 0 ? who[Random.Range(0, who.Count)] : regular;
    }
}
