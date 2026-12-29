// 재료 상점: 키 하나에 덩어리 하나를 산다. 영업 전후에도 영업 중에도 언제든 살 수 있다. (Docs/가게_초안.md 7장)
// TODO(임시): 마을의 가게가 생기면 그쪽으로 옮긴다.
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
