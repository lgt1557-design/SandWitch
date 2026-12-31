using System;
using System.Collections.Generic;
using System.Linq;

// 가게의 진행 상태: 며칠째 몇 시인가, 오늘 영업을 마쳤나, 가진 돈, 산 물건, 재료, 직원. 바깥에서는 읽기만 하고, 바꿀 때는 아래 메서드를 부른다.
// 파일은 모른다. 저장과 불러오기는 ShopSaveFile이 한다.
public class ShopProgress
{
    private const int OldMoneyPerBronze = 10;   // 저장 버전 3까지의 돈
    private static readonly string[] OldTables = { "table_3", "table_4", "table_5", "table_6" };   // 저장 버전 5까지는 탁자 6개가 처음부터 있었다
    private static readonly string[] OldSize = { "widen_1", "widen_2" };   // 저장 버전 7까지는 가게가 처음부터 크고 깨끗했다
    private static readonly string[] Repairs = { "repair_floor", "repair_wall" };

    private readonly List<string> ownedItems = new List<string>();
    private readonly List<string> boughtToday = new List<string>();
    private readonly List<string> knownOrders = new List<string>();

    public int Day { get; private set; } = 1;   // 지금 며칠째. 자고 일어나면 다음 날이 된다
    public Weekday Today => (Weekday)(1 << (Day - 1) % 7);   // 첫날은 월요일
    public float Minute { get; private set; } = VillageDay.Start;   // 0시부터 지난 분. 새벽 1시는 25시로 센다
    public bool HasTraded { get; private set; }   // 오늘 영업을 마쳤다. 하루에 한 번만 연다
    public int Money { get; private set; }        // 브론즈 (Coins)
    public int TotalEarned { get; private set; }  // 지금까지 번 돈. 써도 줄지 않는다
    public int Reputation { get; private set; }   // 평판. 줄지 않는다. 메뉴와 재료와 주문이 이것으로 열린다 (LunchRules)
    public bool LacksReputation { get; private set; }   // 평판이 생기기 전의 저장이다. ShopDay가 모두 열린 만큼 준다
    public IReadOnlyList<string> OwnedItems => ownedItems;   // 산 물건의 id. 산 순서대로
    public LunchStock Stock { get; }           // 재료 덩어리와 썬 재료
    public ShopStaff Staff { get; }            // 고용한 직원과 오늘의 지원자

    public ShopProgress(int startingMoney)
    {
        if (startingMoney < 0)
            throw new ArgumentOutOfRangeException(nameof(startingMoney));
        Money = startingMoney;
        Stock = new LunchStock();
        Staff = new ShopStaff();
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
        Reputation = Math.Max(0, data.reputation);
        LacksReputation = data.version < 7;
        boughtToday.AddRange(data.boughtToday);
        knownOrders.AddRange(data.knownOrders);
        Stock = new LunchStock(data.stock);
        Staff = new ShopStaff(data);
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
            stock = Stock.ToSaveData(),
        };
        Staff.SaveTo(data);
        return data;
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

    public void FinishTrading() => HasTraded = true;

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
        LacksReputation = false;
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

    // 계약금을 내고 오늘의 지원자를 고용한다. 지원자가 아니거나, 자리가 없거나, 돈이 모자라면 아무것도 바꾸지 않고 false. fromTomorrow: 영업 중이라 내일부터 일한다
    public bool TryHire(ShopWorker applicant, int size, ShopStaffRules rules, bool fromTomorrow = false)
    {
        if (!Staff.Applicants.Contains(applicant) || Staff.FreeSlots(applicant.Job, size, rules) == 0 || !TrySpend(rules.FeeOf(applicant)))
            return false;
        Staff.Hire(applicant, fromTomorrow);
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
