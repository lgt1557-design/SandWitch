using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 가게의 재료, 메뉴, 열리는 차례가 정한 대로인지 확인한다 (메뉴 Sandwich > 메뉴와 칸 검사). 게임 중에는 쓰이지 않는다. (Docs/조리대와_메뉴_계획.md)
// 옛 저장에서 열려 있던 것이 닫히지 않는지도 본다. 단계의 평판이나 메뉴를 바꾸면 다시 누른다.
public static class CounterMenuCheck
{
    // 바꾸기 전(커밋 4ed6116)에 메뉴가 열리던 평판. 이름이 같으면 같은 메뉴로 본다
    private static readonly (int reputation, string menu)[] OldMenus =
    {
        (0, "HamSandwich"), (0, "EggSandwich"), (100, "TunaSandwich"), (600, "BaconSandwich"), (1650, "TurkeySandwich"), (3200, "ChickenSandwich"), (4950, "ItalianSandwich"),
        (6800, "VeggieSandwich"), (7900, "SpicyItalian"), (10100, "RoastBeefSandwich"), (11200, "BbqBaconSandwich"), (12300, "MushroomCheeseSandwich"), (13400, "ShrimpAvocadoSandwich"),
        (14500, "CrabSandwich"), (15600, "SalmonArugulaSandwich"), (16700, "SeafoodSandwich"),
    };
    // 그때 메뉴를 따라 열리던 재료 가운데 처음 18개가 아닌 것
    private static readonly (int reputation, string items)[] OldItems =
    {
        (1650, "Avocado"), (3200, "Chicken Mozzarella Jalapeno"), (6800, "Olive"), (10100, "RoastBeef"), (11200, "BBQ"), (12300, "Mushroom"), (13400, "Shrimp"), (14500, "Crab"), (15600, "SmokedSalmon Arugula"),
    };
    private static readonly (int reputation, string order)[] OldOrders = { (0, "basic"), (250, "mixed"), (1100, "extra"), (2350, "picture"), (4100, "burst"), (5850, "thick"), (9000, "special") };

    [MenuItem("Sandwich/메뉴와 칸 검사")]
    private static void Check()
    {
        int count = 0, failed = 0;
        void Expect(bool right, string rule)
        {
            count++;
            if (right)
                return;
            failed++;
            Debug.LogError($"[메뉴와 칸 검사] 틀림: {rule}");
        }

        var rules = AssetDatabase.LoadAssetAtPath<LunchRules>("Assets/_Project/Data/Lunch/LunchRules.asset");
        PlaytestLevel level = rules.Level;
        List<IngredientData> binned = level.MeatBins.Concat(level.VegetableBins).ToList();
        OpenGoods start = rules.GoodsAt(0), all = rules.GoodsAt(rules.FullReputation);

        Expect(level.MeatBins.Count == 18 && level.VegetableBins.Count == 18, "조리대마다 18칸이다");
        Expect(string.Concat(level.Keys.Select(TypingKeyLayout.Label)) == "QWEASDZXCRFVTGBYHN", "칸이 왼쪽부터 한 줄씩 열린다");
        Expect(binned.All(item => item != null) && binned.Distinct().Count() == binned.Count, "재료마다 칸이 하나다");
        Expect(level.MeatBins.All(item => item.Zone == ZoneType.Meat) && level.VegetableBins.All(item => item.Zone == ZoneType.Vegetable), "재료가 제 조리대에 있다");
        Expect(start.Items.ToHashSet().SetEquals(level.MeatBins.Take(9).Concat(level.VegetableBins.Take(9))), "처음에는 두 조리대의 앞 9칸이 모두 열려 있다");
        Expect(all.Items.ToHashSet().SetEquals(binned), "끝에는 모든 칸이 열린다");

        foreach (ShopStep step in rules.Steps.Where(step => step.Reputation > 0 && !step.IsOrder))
        {
            OpenGoods before = rules.GoodsAt(step.Reputation - 1), after = rules.GoodsAt(step.Reputation);
            List<IngredientData> fresh = after.Items.Except(before.Items).ToList();
            Expect(step.Menus.Count == 1 && fresh.Count == 1 && step.Menus[0].Items.Any(item => item.Ingredient == fresh[0]), $"{step.Id}: 새 메뉴 하나에 새 재료가 하나다 ({string.Join(", ", fresh.Select(item => item.name))})");
        }
        foreach (ShopStep step in all.Orders)
            Expect(step.Demo.All(key => OpenKeys(rules, step.Reputation).Contains(key)), $"{step.Id}: 안내의 시범에 나오는 키가 그때 열려 있다");
        foreach (ShopStep step in all.Orders.Where(step => step.Stage == OrderShape.PictureStage))
            Expect(OpenKeys(rules, step.Reputation, ZoneType.Meat).IsSupersetOf(step.Demo) && OpenKeys(rules, step.Reputation, ZoneType.Vegetable).IsSupersetOf(step.Demo), "그림의 시범은 두 조리대에서 모두 그릴 수 있다");

        Expect(all.Menus.Select(menu => menu.MainIngredient).Distinct().Count() == all.Menus.Count, "메뉴마다 대표 재료가 다르다");
        foreach (SandwichRecipe menu in all.Menus)
        {
            Expect(GameText.Has("name." + menu.DisplayName), $"{menu.name}의 이름이 GameText에 있다 (name.{menu.DisplayName})");
            Expect(menu.Items.Select(item => item.Ingredient).Distinct().Count() == menu.Items.Count && menu.Items.Any(item => item.Ingredient.Zone == ZoneType.Meat) && menu.Items.Any(item => item.Ingredient.Zone == ZoneType.Vegetable), $"{menu.name}: 두 조리대의 재료가 겹치지 않게 적혀 있다");
        }

        var look = AssetDatabase.LoadAssetAtPath<BinFoodLook>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:BinFoodLook").First()));
        foreach (IngredientData item in binned)
        {
            BinFoodLook.Entry entry = look.Find(item);
            Expect(entry != null && entry.mesh != null && entry.icon != null && entry.tint == Color.white, $"{item.name}: 통 속 모습과 주문서 그림이 있고, 다른 재료의 것을 색칠해 빌리지 않는다");
            Expect(entry != null && (item.IsPoured || entry.chunkMesh != null), $"{item.name}: 손질할 덩어리의 모형이 있다");
            Expect(GameText.Has("name." + item.DisplayName), $"{item.name}의 이름이 GameText에 있다");
        }

        foreach ((int reputation, string name) in OldMenus)
            Expect(rules.GoodsAt(reputation).Menus.Any(menu => menu.DisplayName == name), $"옛 저장의 평판 {reputation}에서 열려 있던 {name}이 그대로 열려 있다");
        foreach ((int reputation, string items) in OldItems)
            Expect(items.Split(' ').All(id => rules.GoodsAt(reputation).Items.Any(item => item.name == id)), $"옛 저장의 평판 {reputation}에서 열려 있던 재료({items})가 그대로 열려 있다");
        foreach ((int reputation, string id) in OldOrders)
            Expect(rules.GoodsAt(reputation).Orders.Any(order => order.Id == id), $"옛 저장의 평판 {reputation}에서 들어오던 주문 {id}이 그대로 들어온다");
        Debug.Log($"[메뉴와 칸 검사] {count}개 가운데 틀림 {failed}개");
    }

    // 그 평판에 열려 있는 키의 글자. zone을 비우면 어느 조리대든 열려 있는 것
    private static HashSet<char> OpenKeys(LunchRules rules, int reputation, ZoneType? zone = null)
    {
        OpenGoods open = rules.GoodsAt(reputation);
        PlaytestLevel level = rules.Level;
        IEnumerable<char> Of(IReadOnlyList<IngredientData> bins) => bins.Select((item, i) => (item, i)).Where(pair => open.Has(pair.item)).Select(pair => TypingKeyLayout.Label(level.Keys[pair.i])[0]);
        return (zone == ZoneType.Meat ? Of(level.MeatBins) : zone == ZoneType.Vegetable ? Of(level.VegetableBins) : Of(level.MeatBins).Concat(Of(level.VegetableBins))).ToHashSet();
    }
}
