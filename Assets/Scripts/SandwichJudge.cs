using System.Collections.Generic;
using UnityEngine;

// 완성된 샌드위치를 주문서와 비교해 별점을 매긴다. (기획서 4.4 판정과 리뷰)
//  - 정확도 별: 카테고리(고기·치즈·야채·소스·포장)가 주문과 정확히 같으면 1개.
//    하나라도 틀리면(빠짐, 더 넣음, 주문에 없는 재료) 그 카테고리 전체가 틀림.
//    주문에 없는 카테고리는 아무것도 안 넣어야 별.
//  - 속도 별: 주문부터 완성까지 기준 시간 안이면 1개.
//  - 원하던 것이 품절이었으면 총 별에서 깎는다. 환불과 팁에는 영향이 없다.
//  - 빵이 탔으면 총 별에서 깎는다(기본 3개). 그대로 팔고, 환불과 팁에는 영향이 없다.
//  - 정확도 별이 기준 이하이면 환불. 빠르면 팁.
// 수치는 MakingRules(데이터 에셋)에서 읽는다.
public static class SandwichJudge
{
    public static SandwichResult Judge(Sandwich sandwich, float finishTime, MakingRules rules)
    {
        Dictionary<IngredientData, int> required = sandwich.Order.BuildRequiredAmounts();
        IReadOnlyDictionary<IngredientData, int> actual = sandwich.Confirmed;

        var allIngredients = new HashSet<IngredientData>(required.Keys);
        allIngredients.UnionWith(actual.Keys);

        var stars = new Dictionary<StarCategory, bool>
        {
            [StarCategory.Meat] = true,
            [StarCategory.Cheese] = true,
            [StarCategory.Vegetable] = true,
            [StarCategory.Sauce] = true,
            [StarCategory.Packaging] = true,
        };

        var diffs = new List<IngredientDiff>();
        foreach (IngredientData ingredient in allIngredients)
        {
            required.TryGetValue(ingredient, out int requiredAmount);
            actual.TryGetValue(ingredient, out int actualAmount);

            var diff = new IngredientDiff(ingredient, requiredAmount, actualAmount);
            diffs.Add(diff);
            if (!diff.IsCorrect)
                stars[ToStar(ingredient.Category)] = false;
        }

        // 순서가 틀린 것(주문 1·2단계)은 재료 수만 봐서는 모른다. 구역 작업서 판정에서 틀린 묶음도 별을 잃는다.
        foreach (string group in sandwich.WrongGroups)
            if (System.Enum.TryParse(group, out IngredientCategory category))
                stars[ToStar(category)] = false;

        float elapsed = finishTime - sandwich.Order.OrderTime;
        stars[StarCategory.Speed] = elapsed <= rules.SpeedStarSeconds;

        int accuracyStars = 0;
        foreach (KeyValuePair<StarCategory, bool> pair in stars)
            if (pair.Value && pair.Key != StarCategory.Speed)
                accuracyStars++;

        // 환불은 정확도 별만 본다 (속도 별 제외). 팁은 주문 금액 기준, 가격은 깎지 않는다.
        bool refund = accuracyStars <= rules.RefundMaxAccuracyStars;
        int price = sandwich.Order.Price;
        int tip = refund ? 0 : Mathf.RoundToInt(price * rules.TipPercentFor(elapsed) / 100f);

        IReadOnlyList<string> soldOutWishes = sandwich.Order.SoldOutWishes;
        int soldOutPenalty = soldOutWishes.Count > 0 ? rules.SoldOutStarPenalty : 0;

        return new SandwichResult(sandwich.Order.Number, sandwich.Recipe.DisplayName, stars, diffs,
                                  refund, price, tip, elapsed, soldOutWishes, soldOutPenalty,
                                  sandwich.IsBurnt, rules.BurntStarPenalty, sandwich.Makers);
    }

    private static StarCategory ToStar(IngredientCategory category) => category switch
    {
        IngredientCategory.Meat => StarCategory.Meat,
        IngredientCategory.Cheese => StarCategory.Cheese,
        IngredientCategory.Vegetable => StarCategory.Vegetable,
        IngredientCategory.Sauce => StarCategory.Sauce,
        _ => StarCategory.Packaging,
    };
}
