using System;
using System.Collections.Generic;
using System.Linq;

// 가게의 진행 상태: 며칠째 몇 시인가, 오늘 영업을 마쳤나, 가진 돈, 산 물건, 재료, 직원, 올린 스킬, 본 이야기 장면, 평균 초당 점수. 바깥에서는 읽기만 하고, 바꿀 때는 아래 메서드를 부른다.
// 파일은 모른다. 저장과 불러오기는 ShopSaveFile이 한다.
public class ShopProgress
{
    private const int OldMoneyPerBronze = 10;   // 저장 버전 3까지의 돈
    private static readonly string[] OldTables = { "table_3", "table_4", "table_5", "table_6" };   // 저장 버전 5까지는 탁자 6개가 처음부터 있었다
    private static readonly string[] OldSize = { "widen_1", "widen_2" };   // 저장 버전 7까지는 가게가 처음부터 크고 깨끗했다
    private static readonly string[] Repairs = { "repair_floor", "repair_wall" };

    // 저장 버전 10까지 단계가 열리던 평판과, 버전 11에서 같은 단계가 열리는 평판. 옛 저장을 읽는 데만 쓰므로 나중에 LunchRules의 숫자를 바꿔도 여기는 그대로 둔다.
    // LunchRules의 숫자를 다시 올리면 열었던 메뉴가 닫힌다. 그때는 저장 버전을 올리고 표를 하나 더 만든다.
    private static readonly (int old, int now)[] MovedSteps =
    {
        (0, 0), (100, 100), (250, 250), (500, 550), (800, 900), (1150, 1300), (1550, 1750), (1950, 2250),
        (2400, 2800), (2850, 3400), (3300, 4050), (3800, 5500), (4300, 6250), (4800, 7000)
    };
    private const int NextStepAfterMoved = 7750;   // 버전 11에서 새로 생긴 첫 단계. 다 열었던 저장도 이것은 새로 열어야 한다

    // 버전 11에서 단계가 열리던 평판과, 버전 12에서 같은 단계가 열리는 평판 (Docs/해금속도_제안.md 5장). 위의 표와 같이 나중에도 그대로 둔다.
    private static readonly (int old, int now)[] SlowerSteps =
    {
        (0, 0), (100, 100), (250, 250), (550, 600), (900, 1100), (1300, 1650), (1750, 2350),
        (2250, 3200), (2800, 4100), (3400, 4950), (4050, 5850), (4750, 6800), (5500, 7900), (6250, 9000),
        (7000, 10100), (7750, 11200), (8500, 12300), (9250, 13400), (10000, 14500), (10750, 15600), (11500, 16700)
    };

    private static readonly string[] OldTales = { "prologue", "rabbit" };   // 저장 버전 15까지의 가게는 이미 열려 있었고, 직원도 소개 없이 뽑았다

    private readonly List<string> seenTales = new List<string>();
    private readonly List<string> ownedItems = new List<string>();
    private readonly List<string> boughtToday = new List<string>();
    private readonly List<string> knownOrders = new List<string>();

    public int Day { get; private set; } = 1;   // 지금 며칠째. 자고 일어나면 다음 날이 된다
    public Weekday Today => WeekdayOf(Day);
    public static Weekday WeekdayOf(int day) => (Weekday)(1 << (day - 1) % 7);   // 첫날은 월요일
    public float Minute { get; private set; } = VillageDay.Start;   // 0시부터 지난 분. 새벽 1시는 25시로 센다
    public bool HasTraded { get; private set; }   // 오늘 영업을 마쳤다. 하루에 한 번만 연다
    public int TradedDays { get; private set; }   // 장사를 마친 날의 수. 이야기 장면이 나올 때를 정한다
    public int Money { get; private set; }        // 브론즈 (Coins)
    public int TotalEarned { get; private set; }  // 지금까지 번 돈. 써도 줄지 않는다
    public int Reputation { get; private set; }   // 평판. 줄지 않는다. 메뉴와 재료와 주문이 이것으로 열린다 (LunchRules)
    public IReadOnlyList<string> OwnedItems => ownedItems;   // 산 물건의 id. 산 순서대로
    public LunchStock Stock { get; }           // 재료 덩어리와 썬 재료
    public ShopStaff Staff { get; }            // 고용한 직원과 오늘의 지원자
    public ShopSkills Skills { get; }          // 플레이어가 올린 스킬
    public PaceRecord Pace { get; }            // 플레이어의 평균 초당 점수. 축제의 상대가 이것으로 빠르기를 정한다

    public ShopProgress(int startingMoney)
    {
        if (startingMoney < 0)
            throw new ArgumentOutOfRangeException(nameof(startingMoney));
        Money = startingMoney;
        Stock = new LunchStock();
        Staff = new ShopStaff();
        Skills = new ShopSkills();
        Pace = new PaceRecord();
    }

    public ShopProgress(ShopSaveData data)
    {
        Day = data.day;
        Minute = Math.Clamp(data.minute, VillageDay.Start, VillageDay.End);
        HasTraded = data.traded;
        Money = data.version < 4 ? data.money / OldMoneyPerBronze : data.money;
        TotalEarned = data.version < 5 ? Money : data.totalEarned;   // 옛 저장에는 적혀 있지 않아 가진 돈으로 어림한다
        ownedItems.AddRange(data.ownedItems);
        if (data.version < 6)
            ownedItems.AddRange(OldTables);
        if (data.version < 8)
            ownedItems.AddRange(OldSize);
        if (Owns("widen_1"))   // 고쳐야 넓힐 수 있다. 고치기를 팔기 전에 넓힌 가게는 고친 것으로 본다
            ownedItems.AddRange(Repairs.Where(id => !Owns(id)).ToList());
        int reputation = data.version < 7 ? MovedSteps.Last().now   // 평판이 생기기 전의 저장. 그때 있던 메뉴를 빼앗지 않게 모두 연다
                       : data.version < 11 ? MoveReputation(data.reputation) : Math.Max(0, data.reputation);
        Reputation = data.version < 12 ? StretchReputation(reputation) : reputation;
        seenTales.AddRange(data.version < 16 ? OldTales.ToList() : data.seenTales);
        TradedDays = data.version < 16 ? data.day - (data.traded ? 0 : 1) : Math.Max(0, data.tradedDays);   // 옛 저장에는 적혀 있지 않아 지난 날마다 장사한 것으로 본다
        boughtToday.AddRange(data.boughtToday);
        knownOrders.AddRange(data.knownOrders);
        Stock = new LunchStock(data.stock);
        Staff = new ShopStaff(data);
        Skills = new ShopSkills(data.skills);
        Pace = new PaceRecord(data.pacePoints, data.paceSeconds);
    }

    public ShopSaveData ToSaveData()
    {
        var data = new ShopSaveData
        {
            version = ShopSaveData.CurrentVersion,
            day = Day,
            minute = Minute,
            traded = HasTraded,
            money = Money,
            totalEarned = TotalEarned,
            reputation = Reputation,
            boughtToday = new List<string>(boughtToday),
            knownOrders = new List<string>(knownOrders),
            ownedItems = new List<string>(ownedItems),
            seenTales = new List<string>(seenTales),
            tradedDays = TradedDays,
            pacePoints = Pace.Points,
            paceSeconds = Pace.Seconds,
            stock = Stock.ToSaveData(),
            skills = Skills.ToSaveData(),
        };
        Staff.SaveTo(data);
        return data;
    }

    // 옛 평판으로 열었던 단계가 새 숫자에서도 열려 있고, 그다음 단계는 아직 닫혀 있게 옮긴다. 이미 그 사이면 그대로 둔다
    private static int MoveReputation(int old)
    {
        int step = Array.FindLastIndex(MovedSteps, each => each.old <= old);
        if (step < 0)
            return 0;
        int from = MovedSteps[step].now, next = step + 1 < MovedSteps.Length ? MovedSteps[step + 1].now : NextStepAfterMoved;
        return old >= from && old < next ? old : from;
    }

    // 버전 11의 평판을 버전 12의 숫자로 옮긴다. 연 단계와 함께, 다음 단계까지 막대가 찬 비율도 지킨다. 버리는 소수점 때문에 다음 단계가 저절로 열리는 일은 없다
    private static int StretchReputation(int old)
    {
        int step = Array.FindLastIndex(SlowerSteps, each => each.old <= old);
        (int old, int now) from = SlowerSteps[step];
        if (step == SlowerSteps.Length - 1)
            return Math.Max(old, from.now);
        (int old, int now) next = SlowerSteps[step + 1];
        return from.now + (old - from.old) * (next.now - from.now) / (next.old - from.old);
    }

    public bool Owns(string itemId) => ownedItems.Contains(itemId);
    public bool IsInUse(string itemId) => Owns(itemId) && !boughtToday.Contains(itemId);   // 산 날에는 아직 쓰지 않는다

    // 만드는 방법을 이미 알려 준 주문인가 (ShopStep의 id)
    public bool Knows(string orderId) => knownOrders.Contains(orderId);

    public void Learn(string orderId)
    {
        if (!Knows(orderId))
            knownOrders.Add(orderId);
    }

    // 시계가 간다. 하루의 끝(새벽 3시)에서 멈춘다.
    public void Pass(float minutes) => Minute = Math.Min(VillageDay.End, Minute + minutes);

    public void FinishTrading()
    {
        if (!HasTraded)
            TradedDays++;
        HasTraded = true;
    }

    // 이 이야기 장면을 봤나 (Tale의 id). 건너뛴 것도 본 것이다
    public bool HasSeen(string taleId) => seenTales.Contains(taleId);

    public void See(string taleId)
    {
        if (!HasSeen(taleId))
            seenTales.Add(taleId);
    }

    // 자고 일어난다. wakeMinute: 일어나는 시각
    public void StartNextDay(int wakeMinute)
    {
        Day++;
        Minute = wakeMinute;
        HasTraded = false;
        boughtToday.Clear();
        Staff.StartNextDay();
    }

    // 영업 중에 받은 돈
    public void Earn(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        Money += amount;
        TotalEarned += amount;
    }

    public void GainReputation(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        Reputation += amount;
    }

    // 재료처럼 여러 번 사는 것에 쓴다. 모자라면 아무것도 바꾸지 않고 false.
    public bool TrySpend(int price)
    {
        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price));
        if (Money < price)
            return false;
        Money -= price;
        return true;
    }

    // 계약금을 내고 오늘의 지원자를 고용한다. 지원자가 아니거나, 자리가 없거나, 돈이 모자라면 아무것도 바꾸지 않고 false. 일은 내일부터 한다
    public bool TryHire(ShopWorker applicant, int size, ShopStaffRules rules)
    {
        if (!Staff.Applicants.Contains(applicant) || Staff.FreeSlots(applicant.Job, size, rules) == 0 || !TrySpend(rules.FeeOf(applicant)))
            return false;
        Staff.Hire(applicant);
        return true;
    }

    // 직원 한 사람에게 한 시간의 시급을 준다. 모자라면 있는 만큼만 주고 빚은 남지 않는다. 준 돈을 돌려준다.
    public int PayWage(ShopWorker worker, ShopStaffRules rules)
    {
        int paid = Math.Min(Money, rules.WageOf(worker));
        Money -= paid;
        return paid;
    }

    // 물건을 산다. 이미 샀거나 돈이 모자라면 아무것도 바꾸지 않고 false.
    public bool TryBuy(string itemId, int price)
    {
        if (string.IsNullOrEmpty(itemId))
            throw new ArgumentException("물건의 id가 비어 있다", nameof(itemId));
        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price));
        if (Owns(itemId) || Money < price)
            return false;

        Money -= price;
        ownedItems.Add(itemId);
        boughtToday.Add(itemId);
        return true;
    }
}
