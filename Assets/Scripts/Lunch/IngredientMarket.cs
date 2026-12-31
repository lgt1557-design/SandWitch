using System;
using System.Linq;
using UnityEngine.InputSystem;

// 재료 상점: 앞에서 E를 누르면 판이 열린다. 재료 키로 덩어리를 하나씩 담고, Backspace로 빼고, Enter로 한꺼번에 산다 (사용자가 정함 2026-12-31). 영업 전후에도 영업 중에도 언제든 살 수 있다.
// 마을의 고기 상점과 야채 상점 앞에 하나씩 있다. 마을은 나가 있을 때만 켜지므로, 이것은 마을 밖(Shop 아래)에 두고 자리만 상점 앞으로 맞춘다.
// E는 재료 키이기도 해서 판이 열린 뒤에는 그 재료를 담는다. 닫는 키는 Esc뿐이고(ShopPause가 듣는다), 걸어 나가도 닫힌다.
// 아래는 Claude가 정한 것(2026-12-31, 바꿀 수 있음): Backspace는 마지막에 담은 것부터 하나씩 뺀다. 닫으면 담은 것은 비워지고 돈은 나가지 않는다. 빈 채로 Enter를 치면 아무 일도 없다.
public class IngredientMarket : StockDesk, IEscWindow
{
    private const string NoMoney = "prep.no_money";
    private readonly ShoppingCart cart = new ShoppingCart();
    private bool opened;

    public override bool IsOpen => IsHere && opened;
    public int PriceOf(IngredientData item) => day.ChunkPriceOf(item);
    public int InCart(IngredientData item) => cart.CountOf(item);
    public int CartTotal => cart.TotalOf(PriceOf);
    public bool IsCartEmpty => cart.IsEmpty;

    public event Action<IngredientData> Removed;    // 담은 것을 하나 뺐다. 담았을 때는 Accepted
    public event Action<IngredientData[]> Bought;   // 담은 것을 한꺼번에 샀다. 재료마다 한 번씩만 들어 있다

    public void Close()
    {
        opened = false;
        cart.Clear();
    }

    protected override void Update()
    {
        base.Update();
        if (!IsHere)
            Close();
    }

    // 판을 열기 전에는 E만 듣는다. 여는 E로 재료를 담지 않는다
    protected override bool TakesKey(Key key)
    {
        if (opened)
            return false;
        opened = key == Key.E && !player.Held;
        return true;
    }

    protected override void Pick(IngredientData item)
    {
        if (cart.TryAdd(item, day.Progress.Money, PriceOf))
            Accept(item);
        else
            Refuse(item, NoMoney);
    }

    protected override void OnBackspace()
    {
        if (IsOpen && cart.RemoveLast() is IngredientData item)
            Removed?.Invoke(item);
    }

    // 상점에서 Enter는 사는 키다. 담는 동안 시급이 나가 돈이 줄었을 수 있어서 여기서 합계를 다시 본다
    protected override void OnEnter()
    {
        if (!IsOpen || cart.IsEmpty)
            return;
        IngredientData[] items = cart.Items.Distinct().ToArray();
        if (day.TryBuyChunks(cart))
            Bought?.Invoke(items);
        else
            Refuse(null, NoMoney);
    }
}
