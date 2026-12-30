using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class RecipeItem //재료,양
{
    [SerializeField] private IngredientData ingredient;
    [SerializeField, Min(1)] private int amount = 1;

    public IngredientData Ingredient => ingredient;
    public int Amount => amount;
}

// 커스텀/스페셜 샌드위치(손님이 재료를 정함)는 나중에 "주문" 클래스를 따로 만들 때 다룬다.
[CreateAssetMenu(fileName = "NewRecipe", menuName = "Sandwich/Recipe")]
public class SandwichRecipe : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField] private BreadData bread; 
    [SerializeField] private List<RecipeItem> items = new List<RecipeItem>();
    [SerializeField] private int price;
    [Tooltip("손님 말풍선에 나오는 재료. 다른 메뉴와 겹치지 않게 고른다. 비우면 첫 재료")]
    [SerializeField] private IngredientData mainIngredient;

    public string DisplayName => displayName;
    public BreadData Bread => bread;
    // IReadOnlyList: 밖에서는 읽기만 할 수 있다. Add, Remove 불가하게 하기 위해서.
    public IReadOnlyList<RecipeItem> Items => items;
    public int Price => price;
    public IngredientData MainIngredient => mainIngredient != null ? mainIngredient : items.Count > 0 ? items[0].Ingredient : null;

    // "재료 → 필요한 장 수" 표를 새로 만들어 돌려준다.
    // 실수로 같은 재료를 두 줄에 적어도 합쳐서 계산된다. (햄 x2, 햄 x2 → 햄 4)
    // 예약(Sandwich)과 판정(SandwichJudge)이 둘 다 이 표를 쓴다.
    public Dictionary<IngredientData, int> BuildRequiredAmounts()
    {
        var required = new Dictionary<IngredientData, int>();//var은 한번 선언하면 타입이 고정됨. 성능상 문제 크게 없음

        foreach (RecipeItem item in items)
        {
            if (item.Ingredient == null)
                continue;
            //amount를 찾는게 아니라 표에 값이 있는지 찾는거임.
            required.TryGetValue(item.Ingredient, out int current);
            required[item.Ingredient] = current + item.Amount;
        }

        return required;
    }
}