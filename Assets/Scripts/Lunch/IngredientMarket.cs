// 재료 상점: 키 하나에 덩어리 하나를 산다. 영업 전후에도 영업 중에도 언제든 살 수 있다. (Docs/가게_초안.md 7장)
// 마을의 고기 상점과 야채 상점 앞에 하나씩 있다. 마을은 나가 있을 때만 켜지므로, 이것은 마을 밖(Shop 아래)에 두고 자리만 상점 앞으로 맞춘다.
public class IngredientMarket : StockDesk
{
    public int PriceOf(IngredientData item) => run.Rules.ChunkPriceOf(item);

    protected override void Pick(IngredientData item)
    {
        if (day.TryBuyChunk(item))
            Accept(item);
        else
            Refuse(item, "prep.no_money");
    }
}
