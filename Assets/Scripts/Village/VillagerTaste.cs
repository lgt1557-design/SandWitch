using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 마을 사람 한 명의 입맛. 게임 중에 변하지 않는다. 이것으로 주문을 만드는 일은 NeighborOrder가 한다.
[Serializable]
public class VillagerTaste
{
    // 0 레시피대로 · 1 차례대로 · 2 섞인 순서 · 3 좋아하는 재료 추가.
    // 4(스페셜) 위로는 메뉴도 입맛도 쓰지 않는 주문이라 이웃은 시키지 않는다.
    public const int LastKind = OrderShape.SpecialStage - 1;

    [Tooltip("좋아하는 메뉴. 여럿이면 올 때마다 하나를 고른다. 비우면 좋아하는 재료가 가장 많이 든 메뉴를 시킨다")]
    public List<SandwichRecipe> menus = new List<SandwichRecipe>();
    [Tooltip("좋아하는 재료. 주문 종류가 3(추가)일 때 이 안에서만 더 넣어 달라고 한다")]
    public List<IngredientData> likes = new List<IngredientData>();
    [Tooltip("자주 시키는 주문 종류 (0 레시피대로 · 1 차례대로 · 2 섞인 순서 · 3 좋아하는 재료 추가). 같은 번호를 두 번 적으면 두 배로 자주 나온다. 비우면 0")]
    public List<int> kinds = new List<int>();

    public static bool CanOrder(int kind) => kind >= 0 && kind <= LastKind;

    // 이 메뉴에 좋아하는 재료가 몇 장 들었나.
    public int LikedIn(SandwichRecipe recipe) =>
        recipe.Items.Where(item => likes.Contains(item.Ingredient)).Sum(item => item.Amount);
}
