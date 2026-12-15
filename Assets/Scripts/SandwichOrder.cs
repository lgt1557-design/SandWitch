using System.Collections.Generic;
using System.Linq;

// 주문 하나: 샌드위치 + 사이드 0~2개 + 포장(포장지, 봉투). (기획서 4.3 손님과 주문)
// 주문 번호는 모든 단계의 영수증에 보인다.
public class SandwichOrder
{
    private readonly IReadOnlyList<IngredientData> packing;   // 모든 주문에 하나씩 들어가는 포장 재료

    public int Number { get; }
    public SandwichRecipe Recipe { get; }
    public IReadOnlyList<IngredientData> Sides { get; }
    public float OrderTime { get; }   // 키오스크에서 주문한 시각. 속도 별·팁 기준
    public int Price { get; }         // 샌드위치 + 사이드

    public SandwichOrder(int number, SandwichRecipe recipe, IReadOnlyList<IngredientData> sides,
                         IReadOnlyList<IngredientData> packing, float orderTime)
    {
        Number = number;
        Recipe = recipe;
        Sides = sides;
        this.packing = packing;
        OrderTime = orderTime;
        Price = recipe.Price + sides.Sum(side => side.Price);
    }

    // 주문 전체에 필요한 것 → 양. 예약(Sandwich)과 판정(SandwichJudge)이 둘 다 이 표를 쓴다.
    public Dictionary<IngredientData, int> BuildRequiredAmounts()
    {
        Dictionary<IngredientData, int> required = Recipe.BuildRequiredAmounts();
        foreach (IngredientData item in packing.Concat(Sides))
        {
            required.TryGetValue(item, out int current);
            required[item] = current + 1;
        }
        return required;
    }
}
