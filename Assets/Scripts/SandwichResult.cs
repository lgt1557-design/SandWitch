using System;
using System.Collections.Generic;
using System.Text;

// 재료 하나의 비교 결과. 예: 햄 필요 4, 넣음 5 → 1장 더 넣음
public readonly struct IngredientDiff
{
    public IngredientData Ingredient { get; }
    public int Required { get; }   // 주문서에 적힌 양 (주문에 없는 재료면 0)
    public int Actual { get; }     // 실제로 넣은 양

    public int Missing => Math.Max(0, Required - Actual);
    public int Extra => Math.Max(0, Actual - Required);
    public bool IsCorrect => Required == Actual;

    public IngredientDiff(IngredientData ingredient, int required, int actual)
    {
        Ingredient = ingredient;
        Required = required;
        Actual = actual;
    }
}

// 별점 카테고리 6개 = 정확도 5(고기·치즈·야채·소스·포장) + 속도 1. (기획서 4.4)
public enum StarCategory
{
    Meat,
    Cheese,
    Vegetable,
    Sauce,
    Packaging,
    Speed
}

// 샌드위치 한 개의 판정서. 만들어진 뒤 바뀌지 않는다. 마감 리뷰(4.4)가 이걸 모아 보여 준다.
public class SandwichResult
{
    public const int MaxStars = 6;   // 정확도 5 + 속도 1

    private readonly Dictionary<StarCategory, bool> stars;
    private readonly IReadOnlyDictionary<ZoneType, string> makers;

    public int OrderNumber { get; }
    public string MenuName { get; }
    public IReadOnlyList<IngredientDiff> Diffs { get; }   // 별이 깎인 이유를 보여 줄 때 쓴다
    public int AccuracyStars { get; }    // 0 ~ 5
    public int TotalStars { get; }       // 0 ~ 6 (품절·탄 빵으로 깎인 별까지 뺀 최종 별)
    public IReadOnlyList<string> SoldOutWishes { get; }   // 원했지만 품절이라 못 받은 것
    public bool IsBurnt { get; }   // 빵이 탔다. 그대로 팔고 별이 깎인다
    public bool IsRefund { get; }
    public int Price { get; }
    public int Tip { get; }
    public float ElapsedSeconds { get; }

    public SandwichResult(int orderNumber, string menuName, Dictionary<StarCategory, bool> stars,
                          IReadOnlyList<IngredientDiff> diffs, bool isRefund, int price, int tip, float elapsedSeconds,
                          IReadOnlyList<string> soldOutWishes, int soldOutPenalty, bool isBurnt, int burntPenalty,
                          IReadOnlyDictionary<ZoneType, string> makers)
    {
        this.makers = makers;
        OrderNumber = orderNumber;
        MenuName = menuName;
        this.stars = stars;
        Diffs = diffs;
        IsRefund = isRefund;
        Price = price;
        Tip = tip;
        ElapsedSeconds = elapsedSeconds;
        SoldOutWishes = soldOutWishes;
        IsBurnt = isBurnt;

        foreach (KeyValuePair<StarCategory, bool> pair in stars)
        {
            if (!pair.Value)
                continue;
            TotalStars++;
            if (pair.Key != StarCategory.Speed)
                AccuracyStars++;
        }
        TotalStars = Math.Max(0, TotalStars - soldOutPenalty - (isBurnt ? burntPenalty : 0));
    }

    // 이 재료의 구역을 만든 사람. 아무도 만들지 않았으면 빈 글.
    public string MakerOf(IngredientData ingredient) => makers.TryGetValue(ingredient.Zone, out string maker) ? maker : "";

    public bool HasStar(StarCategory category) => stars.TryGetValue(category, out bool got) && got;

    // 예: [판정] #3 HamSandwich ★★★☆★★ 5/6 | 42.1초 | 판매 7,000원 + 팁 700원 | 놓친 별: Sauce
    public override string ToString()
    {
        var starText = new StringBuilder();
        var missed = new List<string>();
        foreach (StarCategory category in Enum.GetValues(typeof(StarCategory)))
        {
            bool got = HasStar(category);
            starText.Append(got ? '★' : '☆');
            if (!got)
                missed.Add(category.ToString());
        }

        string money = IsRefund ? "환불" : $"판매 {Price:N0}원 + 팁 {Tip:N0}원";
        string missedText = missed.Count > 0 ? $" | 놓친 별: {string.Join(", ", missed)}" : "";
        if (SoldOutWishes.Count > 0)
            missedText += $" | 품절: {string.Join(", ", SoldOutWishes)}";
        if (IsBurnt)
            missedText += " | 빵이 탐";
        return $"[판정] #{OrderNumber} {MenuName} {starText} {TotalStars}/6 | {ElapsedSeconds:F1}초 | {money}{missedText}";
    }
}
