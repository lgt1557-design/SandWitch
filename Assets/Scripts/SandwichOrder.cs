using System.Collections.Generic;
using System.Linq;

// 주문 하나: 샌드위치 + 사이드 0~2개. (기획서 4.3 손님과 주문)
// 주문 번호는 모든 단계의 영수증에 보인다.
public class SandwichOrder
{
    private readonly Dictionary<IngredientData, int> required;

    public int Number { get; }
    public SandwichRecipe Recipe { get; }
    public IReadOnlyList<IngredientData> Sides { get; }
    public float OrderTime { get; }   // 키오스크에서 주문한 시각. 속도 별·팁 기준
    public int Price { get; }         // 샌드위치 + 사이드
    public IReadOnlyList<string> SoldOutWishes { get; }   // 원했지만 품절이라 못 받은 것. 있으면 별이 깎인다 (4.4)
    public OrderShape Shape { get; }   // 주문 난이도 단계에 따른 재료와 순서 (기획서 4.3)

    public SandwichOrder(int number, SandwichRecipe recipe, IReadOnlyList<IngredientData> sides,
                         float orderTime, IReadOnlyList<string> soldOutWishes = null, OrderShape shape = null)
    {
        Number = number;
        Recipe = recipe;
        Sides = sides;
        OrderTime = orderTime;
        Shape = shape ?? OrderShape.Recipe(recipe);
        Price = PriceOf(recipe, Shape) + sides.Sum(side => side.Price);
        SoldOutWishes = soldOutWishes ?? new List<string>();
        required = BuildRequiredAmounts();
    }

    // 아래 둘은 자주 묻는 쪽(품절 계산)이 표를 매번 새로 만들지 않게 한다.
    public IReadOnlyDictionary<IngredientData, int> Required => required;
    public int AmountOf(IngredientData ingredient) => required.TryGetValue(ingredient, out int amount) ? amount : 0;

    // 품절된 사이드를 뺀 같은 주문 (번호와 주문 시각은 그대로, 값은 그만큼 준다).
    public SandwichOrder WithoutSide(IngredientData side) =>
        new SandwichOrder(Number, Recipe, Sides.Where(item => item != side).ToList(), OrderTime,
                          SoldOutWishes.Append(side.DisplayName).ToList(), Shape);

    // 샌드위치 값 (게임데이터 3.5): 0~2단계는 메뉴 가격, 3단계는 더해진 재료의 매장가를 더하고, 4단계는 재료 매장가의 합.
    // TODO(임시): 4단계의 빵 값. 빵 데이터에 가격이 아직 없다.
    public static int PriceOf(SandwichRecipe recipe, OrderShape shape) => shape.IsSpecial
        ? shape.Amounts.Sum(pair => pair.Key.Price * pair.Value)
        : recipe.Price + shape.Extras.Sum(item => item.Price * shape.Amounts[item]);

    // 주문 전체에 필요한 것 → 양. 예약(Sandwich)과 판정(SandwichJudge)이 둘 다 이 표를 쓴다.
    public Dictionary<IngredientData, int> BuildRequiredAmounts()
    {
        var required = new Dictionary<IngredientData, int>(Shape.Amounts);
        foreach (IngredientData item in Sides)
        {
            required.TryGetValue(item, out int current);
            required[item] = current + 1;
        }
        return required;
    }
}
