using System.Collections.Generic;
using System.Linq;

// 이웃 명단과 입맛을 잘못 적은 곳을 찾아 무엇이 틀렸는지 문장으로 알려 준다. 고치지는 않는다.
public static class NeighborCheck
{
    // menu: 가게에서 파는 메뉴. bins: 칸에 놓이는 재료 (두 구역 모두)
    public static List<string> Problems(IReadOnlyList<VillagerData> villagers, ICollection<SandwichRecipe> menu, ICollection<IngredientData> bins)
    {
        var problems = new List<string>();
        var ids = new HashSet<string>();
        for (int i = 0; i < villagers.Count; i++)
        {
            VillagerData villager = villagers[i];
            if (villager == null)
            {
                problems.Add($"명단의 {i + 1}번째 칸이 비어 있습니다.");
                continue;
            }
            if (string.IsNullOrWhiteSpace(villager.id))
                problems.Add($"{villager.name}: id가 비어 있습니다.");
            else if (!ids.Add(villager.id))
                problems.Add($"{villager.name}: id '{villager.id}'를 다른 사람이 이미 씁니다.");
            CheckTaste(villager.name, villager.taste, menu, bins, problems);
        }
        return problems;
    }

    private static void CheckTaste(string who, VillagerTaste taste, ICollection<SandwichRecipe> menu, ICollection<IngredientData> bins, List<string> problems)
    {
        if (taste.menus.Count == 0 && taste.likes.Count == 0)
            problems.Add($"{who}: 좋아하는 메뉴도 재료도 없습니다. 아무 메뉴나 시키게 됩니다.");
        if (taste.menus.Any(recipe => recipe == null) || taste.likes.Any(item => item == null))
            problems.Add($"{who}: 좋아하는 메뉴나 재료에 빈 칸이 있습니다.");
        foreach (SandwichRecipe recipe in taste.menus.Where(recipe => recipe != null && !menu.Contains(recipe)))
            problems.Add($"{who}: 좋아하는 메뉴 '{recipe.name}'은(는) 가게에서 팔지 않습니다.");
        foreach (IngredientData item in taste.likes.Where(item => item != null && !bins.Contains(item)))
            problems.Add($"{who}: 좋아하는 재료 '{item.name}'은(는) 칸에 없습니다.");
        foreach (int kind in taste.kinds.Where(kind => !VillagerTaste.CanOrder(kind)))
            problems.Add($"{who}: 주문 종류 {kind}은(는) 이웃이 시킬 수 없습니다. 0~{VillagerTaste.LastKind}만 적어 주세요.");
        if (taste.kinds.Contains(VillagerTaste.LastKind) && taste.likes.Count == 0)
            problems.Add($"{who}: 좋아하는 재료를 추가하는 주문(3)인데 좋아하는 재료가 없습니다.");
    }
}
