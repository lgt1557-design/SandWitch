using UnityEngine.InputSystem;

// 재료 상점: 앞에서 E를 누르면 판이 열리고, 키 하나에 덩어리 하나를 산다. 영업 전후에도 영업 중에도 언제든 살 수 있다. (Docs/가게_초안.md 7장)
// 마을의 고기 상점과 야채 상점 앞에 하나씩 있다. 마을은 나가 있을 때만 켜지므로, 이것은 마을 밖(Shop 아래)에 두고 자리만 상점 앞으로 맞춘다.
// E는 재료 키이기도 해서 판이 열린 뒤에는 그 재료를 산다. 닫는 키는 Esc뿐이고(ShopPause가 듣는다), 걸어 나가도 닫힌다.
public class IngredientMarket : StockDesk, IEscWindow
{
    private bool opened;

    public override bool IsOpen => IsHere && opened;
    public int PriceOf(IngredientData item) => run.Rules.ChunkPriceOf(item);

    public void Close() => opened = false;

    protected override void Update()
    {
        base.Update();
        if (!IsHere)
            Close();
    }

    // 판을 열기 전에는 E만 듣는다. 여는 E로 재료를 사지 않는다
    protected override bool TakesKey(Key key)
    {
        if (opened)
            return false;
        opened = key == Key.E && !player.Held;
        return true;
    }

    protected override void Pick(IngredientData item)
    {
        if (day.TryBuyChunk(item))
            Accept(item);
        else
            Refuse(item, "prep.no_money");
    }
}
