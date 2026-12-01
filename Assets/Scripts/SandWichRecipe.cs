using System;
using System.Collections.Generic;
using UnityEngine;

// 레시피의 한 줄: "어떤 재료를 몇 장". 예: 햄 x 4
// [Serializable]: 이 표시가 있어야 Inspector에 칸이 보이고 값이 저장된다.
[Serializable]
public class RecipeItem //재료,양
{
    [SerializeField] private IngredientData ingredient;
    [SerializeField, Min(1)] private int amount = 1;   // [Min(1)]: Inspector에서 1보다 작은 값을 못 넣게 막는다

    public IngredientData Ingredient => ingredient;
    public int Amount => amount;
}

// 고정 샌드위치 레시피 = 주문서에 적히는 내용. (게임 중에 안 변함 → ScriptableObject)
// Project 창 우클릭 > Create > SandWitch > Recipe
// 커스텀/스페셜 샌드위치(손님이 재료를 정함)는 나중에 "주문" 클래스를 따로 만들 때 다룬다.
[CreateAssetMenu(fileName = "NewRecipe", menuName = "SandWitch/Recipe")]
public class SandwichRecipe : ScriptableObject
{
    [SerializeField] private string displayName;                        // 주문서 맨 위 메뉴 이름 (예: Ham)
    [SerializeField] private BreadData bread;                           // 정답 빵
    [SerializeField] private List<RecipeItem> items = new List<RecipeItem>();
    [SerializeField] private int price;                                 // 주문서 맨 아래 가격

    public string DisplayName => displayName;
    public BreadData Bread => bread;
    // IReadOnlyList: 밖에서는 읽기만 할 수 있다. (Add, Remove 불가)
    public IReadOnlyList<RecipeItem> Items => items;
    public int Price => price;

    // "재료 → 필요한 장 수" 표를 새로 만들어 돌려준다.
    // 실수로 같은 재료를 두 줄에 적어도 합쳐서 계산된다. (햄 x2, 햄 x2 → 햄 4)
    // 예약(Sandwich)과 판정(SandwichJudge)이 둘 다 이 표를 쓴다.
    public Dictionary<IngredientData, int> BuildRequiredAmounts()
    {
        var required = new Dictionary<IngredientData, int>();   // var: 오른쪽을 보면 타입이 뻔할 때 줄여 쓰기

        foreach (RecipeItem item in items)
        {
            if (item.Ingredient == null)
                continue;   // Inspector에서 비워 둔 줄은 건너뛴다

            // TryGetValue: 있으면 그 값, 없으면 0을 current에 넣는다.
            required.TryGetValue(item.Ingredient, out int current);
            required[item.Ingredient] = current + item.Amount;
        }

        return required;
    }
}