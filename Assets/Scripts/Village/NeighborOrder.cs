using System;
using System.Collections.Generic;
using System.Linq;
using Random = UnityEngine.Random;

// 이웃 한 명이 가게에서 시킬 샌드위치. 입맛(VillagerTaste)으로 메뉴와 주문의 종류를 고른다.
public class NeighborOrder
{
    public VillagerData Who { get; }
    public SandwichRecipe Recipe { get; }
    public OrderShape Order { get; }   // 넣을 재료와 순서

    private NeighborOrder(VillagerData who, SandwichRecipe recipe, OrderShape order)
    {
        Who = who;
        Recipe = recipe;
        Order = order;
    }

    // menu: 오늘 파는 메뉴. openIn: 구역마다 지금 열린 칸의 재료. numbers·plan: 다른 손님의 주문을 만들 때 쓰는 것 그대로.
    // 좋아해도 오늘 메뉴나 칸에 없는 것은 시키지 않는다.
    public static NeighborOrder Make(VillagerData who, IReadOnlyList<SandwichRecipe> menu, Func<ZoneType, IEnumerable<IngredientData>> openIn,
                                     OrderStageNumbers numbers, KeyPlan plan = null)
    {
        SandwichRecipe recipe = PickMenu(who.taste, menu);
        OrderShape order = OrderShape.Make(PickKind(who.taste), recipe, zone => openIn(zone).Where(who.taste.likes.Contains), numbers, plan);
        return new NeighborOrder(who, recipe, order);
    }

    // 좋아하는 메뉴가 오늘 없으면 좋아하는 재료가 가장 많이 든 메뉴. 그것도 없으면 아무거나.
    private static SandwichRecipe PickMenu(VillagerTaste taste, IReadOnlyList<SandwichRecipe> menu)
    {
        List<SandwichRecipe> favorites = menu.Where(taste.menus.Contains).ToList();
        if (favorites.Count == 0)
        {
            int most = menu.Max(taste.LikedIn);
            favorites = menu.Where(recipe => taste.LikedIn(recipe) == most).ToList();
        }
        return favorites[Random.Range(0, favorites.Count)];
    }

    // 잘못 적은 번호는 NeighborCheck가 알려 주고, 여기서는 고르지 않는다.
    private static int PickKind(VillagerTaste taste)
    {
        List<int> kinds = taste.kinds.Where(VillagerTaste.CanOrder).ToList();
        return kinds.Count > 0 ? kinds[Random.Range(0, kinds.Count)] : 0;
    }
}
