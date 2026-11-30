using UnityEngine;
using System;
using System.Collections.Generic;

//레시피의 한 줄 : "어떤 재료를 몇 장". 예 : 햄*4
[Serializable]
public class RecipeItem
{
    [SerializeField] private IngredientData ingredient;
    [SerializeField, Min(1)] private int amount = 1;

    public IngredientData Ingredient => ingredient;
    public int Amount => amount;
}

//고정 샌드위치 레시피 = 주문서에 적히는 내용.(게임 중에 안 변함 > ScriptableObject
[CreateAssetMenu(fileName ="NewRecipe",menuName = "SandWich/Recipe")]
public class SandWichRecipe : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField] private BreadData bread;
    [SerializeField] private List<RecipeItem> items= new List<RecipeItem>();
    [SerializeField] private int price;

    //"재료 > 필요한 장 수" 표를 새로 만들어 돌려준다.
    //실수로 같은 재료를 두 줄에 적어도 합쳐서 개산된다.ex) 햄*2,햄*2 > 햄*4
    //예약과 판정이 둘 다 이 표를 쓴다.
    public Dictionary<IngredientData,int> BuildRequiredAmounts()
    {
        var required = new Dictionary<IngredientData,int>();

        foreach(RecipeItem item in items)
        {
            if(item.Ingredient == null)
                continue;

            required.TryGetValue(item.Ingredient, out int current);
            required[item.Ingredient] = current + item.Amount;

        }
            return required;
    }

}
