using System.Collections.Generic;
using System.Linq;

// 어떤 평판에서 열려 있는 것 모두: 주문의 종류, 메뉴, 그 메뉴에 드는 재료. 바뀌지 않는다. 평판이 다음 단계에 닿으면 새로 만든다.
// 저장하지 않는다. 평판과 규칙표(LunchRules)에서 언제나 다시 계산할 수 있다.
public class OpenGoods
{
    private readonly HashSet<IngredientData> items;

    public int StepCount { get; }
    public IReadOnlyList<ShopStep> Orders { get; }
    public IReadOnlyList<SandwichRecipe> Menus { get; }
    public IReadOnlyCollection<IngredientData> Items => items;
    public IReadOnlyCollection<IngredientData> Fresh { get; }   // 바로 앞 단계에서 열린 재료. 주문에 조금 더 자주 나온다

    // steps: 평판이 작은 것부터 모든 단계
    public OpenGoods(IReadOnlyList<ShopStep> steps, int reputation)
    {
        List<ShopStep> open = steps.Where(step => step.Reputation <= reputation).ToList();
        StepCount = open.Count;
        Orders = open.Where(step => step.IsOrder).ToList();
        Menus = open.SelectMany(step => step.Menus).ToList();
        items = ItemsOf(open);
        bool growing = open.Count > 0 && open.Count < steps.Count && open.Last().Reputation > 0;   // 처음과 끝에는 새것이 따로 없다
        Fresh = growing ? ItemsOf(open.Skip(open.Count - 1)).Except(ItemsOf(open.Take(open.Count - 1))).ToList() : new List<IngredientData>();
    }

    public bool Has(IngredientData item) => items.Contains(item);

    // 메뉴에 드는 재료와, 그 재료를 손질할 때 섞는 재료
    private static HashSet<IngredientData> ItemsOf(IEnumerable<ShopStep> steps)
    {
        List<IngredientData> used = steps.SelectMany(step => step.Menus).SelectMany(menu => menu.Items)
                                         .Select(item => item.Ingredient).Where(item => item != null).ToList();
        return used.Concat(used.Where(item => item.NeedsMix).Select(item => item.MixWith)).ToHashSet();
    }
}
