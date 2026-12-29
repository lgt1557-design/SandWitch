using System;
using System.Collections.Generic;

// 가게의 진행 상태: 며칠째인가, 가진 돈, 산 물건, 오기로 한 이웃. 바깥에서는 읽기만 하고, 바꿀 때는 아래 메서드를 부른다.
// 파일은 모른다. 저장과 불러오기는 ShopSaveFile이 한다.
public class ShopProgress
{
    private readonly List<string> ownedItems = new List<string>();

    public int Day { get; private set; } = 1;   // 지금 며칠째. 하루를 마치면 곧바로 다음 날이 된다
    public int Money { get; private set; }
    public IReadOnlyList<string> OwnedItems => ownedItems;   // 산 물건의 id. 산 순서대로
    public LunchStock Stock { get; }           // 재료 덩어리와 썬 재료
    public NeighborVisits Neighbors { get; }   // 마을에서 말을 건 이웃과 오늘 올 이웃

    public ShopProgress(int startingMoney)
    {
        if (startingMoney < 0)
            throw new ArgumentOutOfRangeException(nameof(startingMoney));
        Money = startingMoney;
        Stock = new LunchStock();
        Neighbors = new NeighborVisits();
    }

    public ShopProgress(ShopSaveData data)
    {
        Day = data.day;
        Money = data.money;
        ownedItems.AddRange(data.ownedItems);
        Stock = new LunchStock(data.stock);
        Neighbors = new NeighborVisits(data);
    }

    public ShopSaveData ToSaveData()
    {
        var data = new ShopSaveData
        {
            version = ShopSaveData.CurrentVersion,
            day = Day,
            money = Money,
            ownedItems = new List<string>(ownedItems),
            stock = Stock.ToSaveData(),
        };
        Neighbors.WriteTo(data);
        return data;
    }

    public bool Owns(string itemId) => ownedItems.Contains(itemId);

    // 하루를 마친다: 번 돈을 더하고 다음 날로 넘어간다.
    public void FinishDay(int earned)
    {
        if (earned < 0)
            throw new ArgumentOutOfRangeException(nameof(earned));
        Money += earned;
        Day++;
    }

    // 영업 중에 받은 돈
    public void Earn(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        Money += amount;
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
        return true;
    }
}
