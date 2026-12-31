using System;
using System.Collections.Generic;
using System.Linq;

// 재료 상점에서 담아 둔 덩어리. 담은 차례를 기억해서 마지막에 담은 것부터 뺀다. 사기 전에는 돈도 재료도 바뀌지 않는다.
// 값은 스킬에 따라 달라지므로 가지고 있지 않고, 부르는 쪽(IngredientMarket, ShopDay)이 셈하는 법을 준다.
public class ShoppingCart
{
    private readonly List<IngredientData> items = new List<IngredientData>();

    public IReadOnlyList<IngredientData> Items => items;
    public bool IsEmpty => items.Count == 0;
    public int CountOf(IngredientData item) => items.Count(each => each == item);
    public int TotalOf(Func<IngredientData, int> price) => items.Sum(price);

    // 하나 담는다. 담은 것까지 합쳐 가진 돈을 넘으면 담지 않고 false. (Claude가 정함 2026-12-31)
    public bool TryAdd(IngredientData item, int money, Func<IngredientData, int> price)
    {
        if (TotalOf(price) + price(item) > money)
            return false;
        items.Add(item);
        return true;
    }

    // 마지막에 담은 것을 빼서 돌려준다. 비어 있으면 null
    public IngredientData RemoveLast()
    {
        if (IsEmpty)
            return null;
        IngredientData last = items[items.Count - 1];
        items.RemoveAt(items.Count - 1);
        return last;
    }

    public void Clear() => items.Clear();

    // 담은 것을 한꺼번에 사고 비운다. 돈이 모자라면 하나도 사지 않고, 담은 것도 그대로 둔 채 false
    public bool TryBuy(ShopProgress progress, Func<IngredientData, int> price)
    {
        if (!progress.TrySpend(TotalOf(price)))
            return false;
        foreach (IngredientData item in items)
            progress.Stock.Add(item, 1, 0);
        Clear();
        return true;
    }
}
