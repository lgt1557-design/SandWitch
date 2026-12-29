using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

// 이웃 손님의 규칙(방문·저장·주문)이 기획대로인지 확인한다. 메뉴 Sandwich > 이웃 손님 검사. 게임 중에는 쓰이지 않는다.
// 저장은 임시 폴더에서만 시험하므로 진짜 저장은 건드리지 않는다. 명령줄에서는 -executeMethod NeighborRuleCheck.RunAndExit
public static class NeighborRuleCheck
{
    private const string RulesPath = "Assets/_Project/Data/Lunch/LunchRules.asset";
    private const int Orders = 300;

    private static readonly List<string> failures = new List<string>();
    private static int passed;

    [MenuItem("Sandwich/이웃 손님 검사")]
    private static void Run()
    {
        failures.Clear();
        passed = 0;
        CheckVisits();
        CheckSave();
        CheckOrders();
        CheckDataCheck();
        CheckAssets();
        foreach (string failure in failures)
            Debug.LogError($"[이웃 검사] 틀림: {failure}");
        Debug.Log($"[이웃 검사] 맞음 {passed}개, 틀림 {failures.Count}개");
    }

    public static void RunAndExit()
    {
        Run();
        EditorApplication.Exit(failures.Count == 0 ? 0 : 1);
    }

    private static void Expect(bool right, string rule)
    {
        if (right)
            passed++;
        else
            failures.Add(rule);
    }

    private static void ExpectList(IEnumerable<string> actual, string expected, string rule) =>
        Expect(string.Join(",", actual) == expected, $"{rule} (나온 값: {string.Join(",", actual)})");

    private static void CheckVisits()
    {
        var progress = new ShopProgress(0);
        NeighborVisits visits = progress.Neighbors;
        visits.StartDay(progress.Day);
        ExpectList(visits.Visitors, "", "첫날에는 이웃이 오지 않는다");

        Expect(visits.Talk("sally", 2) == TalkResult.WillVisit, "처음 말을 걸면 오기로 한다");
        Expect(visits.Talk("sally", 2) == TalkResult.AlreadyPromised, "같은 날 또 말을 걸어도 한 번만 온다");
        ExpectList(visits.Visitors, "", "아침에 말을 건 이웃은 그날 오지 않는다");
        visits.StartDay(progress.Day);
        ExpectList(visits.Visitors, "", "같은 날을 다시 열어도 약속이 앞당겨지지 않는다");

        progress.FinishDay(0);   // 정산하면 날짜가 바로 넘어간다. 그 뒤의 저녁에 말을 건다
        Expect(visits.Talk("emma", 2) == TalkResult.WillVisit, "저녁에 말을 걸어도 오기로 한다");
        Expect(visits.Talk("lucy", 2) == TalkResult.Full, "다 차면 더 오지 않는다");
        visits.StartDay(progress.Day);
        ExpectList(visits.Visitors, "sally,emma", "다음 날 말을 건 순서대로 온다");
        ExpectList(visits.Promised, "", "아침이 되면 약속은 비워진다");
        Expect(visits.Talk("sally", 2) == TalkResult.WillVisit, "온 날에 말을 걸면 다음 날 또 온다");

        progress.FinishDay(0);
        visits.StartDay(progress.Day);
        ExpectList(visits.Visitors, "sally", "말을 걸지 않은 이웃은 다시 오지 않는다");
        progress.FinishDay(0);
        visits.StartDay(progress.Day);
        ExpectList(visits.Visitors, "", "아무에게도 말을 걸지 않으면 아무도 오지 않는다");
    }

    private static void CheckSave()
    {
        string folder = Path.Combine(Path.GetTempPath(), "neighbor-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            // 이웃이 생기기 전(버전 1)에 게임이 쓰던 파일 그대로
            File.WriteAllText(Path.Combine(folder, "shop-save.json"),
                "{\n    \"version\": 1,\n    \"day\": 7,\n    \"money\": 43210,\n    \"ownedItems\": [\n        \"tipjar\"\n    ]\n}");
            var file = new ShopSaveFile(folder);
            ShopProgress old = file.Load(out bool damaged);
            Expect(old != null && !damaged, "옛 저장을 깨진 것으로 보지 않는다");
            if (old == null)
                return;
            Expect(old.Day == 7 && old.Money == 43210 && old.OwnedItems.SequenceEqual(new[] { "tipjar" }), "옛 저장의 날짜·돈·산 물건이 그대로다");
            old.Neighbors.StartDay(old.Day);
            ExpectList(old.Neighbors.Visitors, "", "옛 저장으로 시작한 날에는 이웃이 없다");

            old.Neighbors.Talk("sally", 3);
            old.FinishDay(100);
            Expect(file.TrySave(old, out _), "저장한다");
            ShopProgress evening = file.Load(out _);
            evening.Neighbors.StartDay(evening.Day);
            ExpectList(evening.Neighbors.Visitors, "sally", "저녁에 끄고 켜도 약속한 이웃이 온다");
            Expect(evening.Day == 8 && evening.Money == 43310 && evening.Owns("tipjar"), "다시 저장해도 날짜·돈·산 물건이 맞다");

            evening.Neighbors.Talk("emma", 3);
            file.TrySave(evening, out _);
            ShopProgress noon = file.Load(out damaged);
            noon.Neighbors.StartDay(noon.Day);
            ExpectList(noon.Neighbors.Visitors, "sally", "영업하다 끄고 켜도 오늘 올 이웃이 그대로다");
            ExpectList(noon.Neighbors.Promised, "emma", "영업하다 끄고 켜도 내일의 약속이 그대로다");
            Expect(!damaged && Directory.GetFiles(folder, "*.broken-*").Length == 0, "깨진 파일이 생기지 않는다");
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static void CheckOrders()
    {
        var rules = AssetDatabase.LoadAssetAtPath<LunchRules>(RulesPath);
        Expect(rules != null, $"{RulesPath}를 읽는다");
        if (rules == null)
            return;
        PlaytestLevel level = rules.Level;
        IngredientData Item(string name) => level.MeatBins.Concat(level.VegetableBins).First(item => item.name == name);
        SandwichRecipe Menu(string name) => level.Menu.First(recipe => recipe.name == name);

        VillagerData favorite = Person("favorite", new[] { Menu("TunaSandwich"), Menu("EggSandwich") }, new[] { Item("Bacon") }, 0);
        VillagerData adder = Person("adder", new[] { Menu("EggSandwich") }, new[] { Item("Ham"), Item("Cheddar"), Item("Avocado") }, 3);
        VillagerData liker = Person("liker", new SandwichRecipe[0], new[] { Item("Olive"), Item("Jalapeno") }, 1, 2);
        VillagerData meatOnly = Person("meatOnly", new[] { Menu("HamSandwich") }, new[] { Item("Bacon") }, 3);
        VillagerData blank = Person("blank", new SandwichRecipe[0], new IngredientData[0]);
        VillagerData wrongKind = Person("wrongKind", new[] { Menu("HamSandwich") }, new IngredientData[0], 5, 9);

        foreach (bool planned in new[] { true, false })
        {
            string mode = planned ? "키 연습 계획 있음" : "키 연습 계획 없음";
            KeyPlan plan = planned ? PlanOf(rules) : null;
            List<NeighborOrder> Many(VillagerData who) => Enumerable.Range(0, Orders).Select(_ =>
                NeighborOrder.Make(who, level.Menu, zone => zone == ZoneType.Meat ? level.MeatBins : level.VegetableBins, rules.Kitchen.StageNumbers, plan)).ToList();

            List<NeighborOrder> orders = Many(favorite);
            Expect(orders.Select(order => order.Recipe).Distinct().Count() == 2 && orders.All(order => favorite.taste.menus.Contains(order.Recipe)),
                   $"좋아하는 메뉴 둘을 섞어 시키고 다른 것은 시키지 않는다 ({mode})");
            Expect(orders.All(order => SameAsRecipe(order) && !order.Order.InOrder), $"종류 0은 레시피대로다 ({mode})");

            orders = Many(adder);
            Expect(orders.All(order => order.Order.Extras.Count >= 2 && order.Order.Extras.All(adder.taste.likes.Contains)),
                   $"종류 3은 좋아하는 재료만 더 넣는다 ({mode})");
            Expect(orders.All(order => SandwichOrder.PriceOf(order.Recipe, order.Order) > order.Recipe.Price), $"더 넣은 만큼 비싸다 ({mode})");

            orders = Many(liker);
            Expect(orders.All(order => order.Recipe.name == "SpicyItalian"), $"메뉴를 안 적으면 좋아하는 재료가 가장 많이 든 메뉴다 ({mode})");
            Expect(orders.All(order => SameAsRecipe(order) && order.Order.InOrder) && orders.Select(order => order.Order.Stage).Distinct().Count() == 2,
                   $"종류 1과 2가 섞여 나오고 순서가 있다 ({mode})");

            Expect(Many(meatOnly).All(order => order.Order.Extras.Single().name == "Bacon"), $"고기만 좋아하면 고기만 더 넣는다 ({mode})");
            Expect(Many(blank).All(SameAsRecipe), $"입맛이 비어도 메뉴에 있는 것을 시킨다 ({mode})");
            Expect(Many(wrongKind).All(order => order.Order.Stage == 0), $"시킬 수 없는 종류는 레시피대로 시킨다 ({mode})");
        }

        var list = ScriptableObject.CreateInstance<NeighborList>();
        using (var edit = new SerializedObject(list))
        {
            SerializedProperty villagers = edit.FindProperty("villagers");
            villagers.arraySize = 2;
            villagers.GetArrayElementAtIndex(0).objectReferenceValue = favorite;
            villagers.GetArrayElementAtIndex(1).objectReferenceValue = adder;
            edit.ApplyModifiedPropertiesWithoutUndo();
        }
        var visits = new NeighborVisits();
        foreach (string id in new[] { "adder", "moved-away", "favorite" })
            visits.Talk(id, list.MaxPerDay);
        visits.StartDay(1);
        ExpectList(list.VisitorsOf(visits).Select(villager => villager.id), "adder,favorite", "명단에 없는 사람은 건너뛰고 순서대로 찾는다");
    }

    private static void CheckDataCheck()
    {
        var rules = AssetDatabase.LoadAssetAtPath<LunchRules>(RulesPath);
        if (rules == null)
            return;
        PlaytestLevel level = rules.Level;
        List<IngredientData> bins = level.MeatBins.Concat(level.VegetableBins).ToList();
        var unsold = ScriptableObject.CreateInstance<SandwichRecipe>();
        var unknown = ScriptableObject.CreateInstance<IngredientData>();

        List<string> Problems(params VillagerData[] villagers) => NeighborCheck.Problems(villagers, level.Menu.ToList(), bins);
        VillagerData good = Person("good", new[] { level.Menu[0] }, new[] { bins[0] }, 0, 3);
        Expect(Problems(good).Count == 0, "바르게 적은 입맛에는 할 말이 없다");
        Expect(Problems(good, good).Count == 1, "같은 id를 찾는다");
        Expect(Problems(good, null).Count == 1, "명단의 빈 칸을 찾는다");
        Expect(Problems(Person("", new[] { level.Menu[0] }, new IngredientData[0])).Count == 1, "빈 id를 찾는다");
        Expect(Problems(Person("a", new[] { unsold }, new IngredientData[0])).Count == 1, "팔지 않는 메뉴를 찾는다");
        Expect(Problems(Person("a", new SandwichRecipe[0], new[] { unknown })).Count == 1, "칸에 없는 재료를 찾는다");
        Expect(Problems(Person("a", new[] { level.Menu[0] }, new IngredientData[0], 5)).Count == 1, "시킬 수 없는 종류를 찾는다");
        Expect(Problems(Person("a", new[] { level.Menu[0] }, new IngredientData[0], 3)).Count == 1, "더 넣을 재료가 없는 종류 3을 찾는다");
        Expect(Problems(Person("a", new SandwichRecipe[0], new IngredientData[0])).Count == 1, "빈 입맛을 찾는다");
    }

    // 프로젝트에 있는 진짜 명단을 본다. 아직 없으면 그렇다고 알린다.
    private static void CheckAssets()
    {
        var rules = AssetDatabase.LoadAssetAtPath<LunchRules>(RulesPath);
        string[] found = AssetDatabase.FindAssets("t:NeighborList");
        if (rules == null || found.Length == 0)
        {
            Debug.Log("[이웃 검사] 이웃 명단 에셋이 아직 없어 진짜 데이터는 보지 못함");
            return;
        }
        foreach (string guid in found)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var list = AssetDatabase.LoadAssetAtPath<NeighborList>(path);
            List<string> problems = NeighborCheck.Problems(list.Villagers, rules.Level.Menu.ToList(), rules.Level.MeatBins.Concat(rules.Level.VegetableBins).ToList());
            Expect(problems.Count == 0, $"{path}: {string.Join(" ", problems)}");
        }
    }

    private static bool SameAsRecipe(NeighborOrder order)
    {
        Dictionary<IngredientData, int> recipe = order.Recipe.BuildRequiredAmounts();
        return order.Order.Extras.Count == 0 && order.Order.Amounts.Count == recipe.Count
            && recipe.All(pair => order.Order.Amounts.TryGetValue(pair.Key, out int amount) && amount == pair.Value);
    }

    private static KeyPlan PlanOf(LunchRules rules)
    {
        PlaytestLevel level = rules.Level;
        var keys = new Dictionary<IngredientData, Key>();
        foreach (IReadOnlyList<IngredientData> bins in new[] { level.MeatBins, level.VegetableBins })
            for (int i = 0; i < bins.Count; i++)
                keys[bins[i]] = level.Keys[i];
        return new KeyPlan(rules.Kitchen.KeyPlan, keys, level.NewItems);
    }

    private static VillagerData Person(string id, SandwichRecipe[] menus, IngredientData[] likes, params int[] kinds)
    {
        var person = ScriptableObject.CreateInstance<VillagerData>();
        person.name = person.id = id;
        person.taste.menus.AddRange(menus);
        person.taste.likes.AddRange(likes);
        person.taste.kinds.AddRange(kinds);
        return person;
    }
}
