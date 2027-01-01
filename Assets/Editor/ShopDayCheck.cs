using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 하루, 돈, 저장의 규칙이 기획대로인지 확인한다 (메뉴 Sandwich > 가게 하루 검사). 게임 중에는 쓰이지 않고 진짜 저장은 건드리지 않는다.
public static class ShopDayCheck
{
    [MenuItem("Sandwich/가게 하루 검사")]
    private static void Check()
    {
        int failed = 0;
        void Expect(bool right, string rule)
        {
            if (right)
                return;
            failed++;
            Debug.LogError($"[하루 검사] 틀림: {rule}");
        }

        string Money(int bronze) => string.Join(" ", Coins.Split(bronze).Select(part => $"{part.count}{part.coin}"));
        Expect(Money(0) == "0Bronze" && Money(90) == "90Bronze" && Money(20000) == "2Gold" && Money(10040) == "1Gold 40Bronze", "0인 단위는 적지 않는다");
        Expect(Money(13540) == "1Gold 35Silver 40Bronze" && Money(-120) == "1Silver 20Bronze", "골드, 실버, 브론즈로 나눠 적는다");

        var progress = new ShopProgress(0);
        Expect(progress.Minute == VillageDay.Start && progress.Today == Weekday.Monday, "첫날은 월요일 아침 6시다");
        progress.Pass(100000f);
        Expect(progress.Minute == VillageDay.End, "시계는 새벽 3시에서 멈춘다");
        progress.FinishTrading();
        progress.StartNextDay(600);
        Expect(progress.Day == 2 && progress.Today == Weekday.Tuesday && progress.Minute == 600 && !progress.HasTraded, "자고 나면 다음 날이고 다시 열 수 있다");
        for (int i = 0; i < 6; i++)
            progress.StartNextDay(VillageDay.Start);
        Expect(progress.Day == 8 && progress.Today == Weekday.Monday, "일주일 뒤는 같은 요일이다");

        var rules = AssetDatabase.LoadAssetAtPath<LunchRules>("Assets/_Project/Data/Lunch/LunchRules.asset");
        OpenGoods start = rules.GoodsAt(0), all = rules.GoodsAt(rules.FullReputation);
        Expect(start.Orders.Count == 1 && start.Orders[0].Id == "basic", "처음에는 기본 주문만 들어온다");
        Expect(start.Menus.Count == 6 && start.Items.Count == 18 && start.Fresh.Count == 0, "처음에는 메뉴 여섯과 재료 열여덟이다");
        Expect(rules.Level.MeatBins.Concat(rules.Level.VegetableBins).All(all.Has) && all.StepCount == rules.Steps.Count, "끝에는 모든 재료가 나온다");
        Expect(rules.Level.Keys.Count == 18 && rules.Level.Keys.Distinct().Count() == 18, "가게의 조리대는 구역마다 18칸이다 (LunchRules의 Orders > Bins)");
        Expect(rules.Steps.SelectMany(step => step.Menus).SelectMany(menu => menu.Items).All(item => rules.Level.MeatBins.Concat(rules.Level.VegetableBins).Contains(item.Ingredient)), "여는 메뉴의 재료는 모두 가게의 조리대에 있다");
        Expect(rules.Level.HasOwnKeys, "가게의 판은 숲의 칸 수 고르기에 나오지 않는다");
        Expect(rules.Steps.Select(step => step.Reputation).SequenceEqual(rules.Steps.Select(step => step.Reputation).OrderBy(value => value)), "단계는 평판이 작은 것부터 적혀 있다");
        Expect(rules.Steps.Select(step => step.Id).Distinct().Count() == rules.Steps.Count, "단계마다 이름이 다르다");
        Expect(rules.ReputationFor(1f) == 10 && rules.ReputationFor(0.5f) == 5 && rules.ReputationFor(0f) == 0, "틀린 만큼 평판을 덜 받는다");
        Expect(rules.NextStep(0).Reputation == 100 && rules.NextStep(rules.FullReputation) == null, "다음 단계를 안다");
        Expect(all.Orders.Select(order => order.Stage).OrderBy(stage => stage)
                    .SequenceEqual(Enumerable.Range(0, rules.Orders.OrdersByStage.Count).Where(kind => rules.Orders.OrdersByStage[kind] > 0)), "끝에는 모든 종류가 들어온다");
        foreach (ShopStep step in rules.Steps.Where(step => step.Reputation > 0))
        {
            OpenGoods before = rules.GoodsAt(step.Reputation - 1), after = rules.GoodsAt(step.Reputation);
            Expect(after.StepCount == before.StepCount + 1, $"{step.Id}은 정한 평판에 닿을 때 하나만 열린다");
            Expect(step.IsOrder ? after.Items.Count == before.Items.Count : after.Menus.Count == before.Menus.Count + 1, $"{step.Id}: 메뉴 단계는 메뉴 하나를, 주문 단계는 재료 없이 주문만 연다");
        }
        foreach (ShopStep unlock in all.Orders)
            foreach (string part in new[] { "title", "text", "detail" })
                Expect(GameText.Get($"shop.order.{unlock.Id}.{part}") != $"shop.order.{unlock.Id}.{part}", $"{unlock.Id}의 안내 글이 있다");
        var earner = new ShopProgress(0);
        earner.Earn(500);
        earner.TrySpend(300);
        Expect(earner.Money == 200 && earner.TotalEarned == 500, "돈을 써도 번 돈의 합은 줄지 않는다");

        // 탁자: 처음 2개에서 하나씩 사서 매장의 자리를 모두 채운다
        ShopItem[] tables = AssetDatabase.FindAssets("t:ShopItem").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ShopItem>).Where(item => item.Tables > 0).ToArray();
        var newShop = new ShopProgress(0);
        Expect(!tables.Any(item => newShop.Owns(item.Id)) && rules.FirstTables == 2, "새 가게는 탁자 2개로 시작한다");
        Expect(rules.FirstTables + tables.Sum(item => item.Tables) == rules.MaxGuests, "탁자를 다 사면 손님이 가장 많이 온다");
        var oldShop = new ShopProgress(new ShopSaveData { version = 5, day = 3 });
        Expect(tables.All(item => oldShop.Owns(item.Id)), "탁자를 팔기 전의 저장은 탁자가 모두 있다");
        CheckMovedReputation(Expect);
        var fullStock = new LunchStock();
        foreach (IngredientData item in rules.Level.MeatBins.Concat(rules.Level.VegetableBins))
            fullStock.Add(item, 1, 1000000);
        CheckGuests(Expect, rules, fullStock);
        var buyer = new ShopProgress(500);
        buyer.TryBuy("table_3", 100);
        buyer.GainReputation(40);
        var reopened = new ShopProgress(buyer.ToSaveData());
        Expect(reopened.Owns("table_3") && !reopened.IsInUse("table_3") && reopened.Reputation == 40, "산 날에 껐다 켜도 물건은 다음 날부터 쓴다. 평판은 그대로다");
        reopened.StartNextDay(VillageDay.Start);
        Expect(reopened.IsInUse("table_3"), "자고 나면 산 물건을 쓴다");
        Expect(!new ShopProgress(newShop.ToSaveData()).OwnedItems.Any(), "새 저장을 다시 읽어도 사지 않은 탁자는 생기지 않는다");
        // 가게의 크기: 처음에는 가장 작고, 두 번 사면 가장 크다. 크기를 팔기 전의 저장은 줄어들지 않는다
        ShopItem[] widens = AssetDatabase.FindAssets("t:ShopItem").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ShopItem>).Where(item => item.Wider > 0).ToArray();
        Expect(widens.Sum(item => item.Wider) == 2 && !widens.Any(item => newShop.Owns(item.Id)), "가게는 두 번 넓힐 수 있고, 새 가게는 가장 작다");
        var bigShop = new ShopProgress(new ShopSaveData { version = 7, day = 3 });
        Expect(widens.All(item => bigShop.IsInUse(item.Id)) && !bigShop.Owns("table_4"), "가게를 넓히기 전의 저장은 가장 큰 가게이고, 탁자는 산 만큼만 있다");
        Expect(oldShop.OwnedItems.Distinct().Count() == oldShop.OwnedItems.Count, "옛 저장을 읽어도 같은 물건이 두 번 생기지 않는다");
        // 고치기: 바닥과 벽을 하나씩 산다. 먼저 넓힌 가게는 고친 것으로 본다
        ShopItem[] repairs = AssetDatabase.FindAssets("t:ShopItem").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ShopItem>).Where(item => item.Repairs != ShopPart.None).ToArray();
        Expect(repairs.Length == 2 && repairs.Aggregate(ShopPart.None, (sum, item) => sum | item.Repairs) == (ShopPart.Floor | ShopPart.Walls) && !repairs.Any(item => newShop.Owns(item.Id)), "바닥과 벽을 따로 고치고, 새 가게는 낡았다");
        var widened = new ShopProgress(new ShopSaveData { version = 9, day = 3, ownedItems = { "table_3", "widen_1" } });
        Expect(repairs.All(item => bigShop.IsInUse(item.Id) && widened.IsInUse(item.Id)) && widened.OwnedItems.Count == 4, "고치기를 팔기 전에 넓힌 가게는 고쳐져 있다");
        var halfway = new ShopProgress(new ShopSaveData { version = 9, day = 3, ownedItems = { "table_3", "repair_floor" } });
        Expect(!halfway.Owns("repair_wall"), "바닥만 고친 저장은 벽이 낡은 그대로다");
        ShopItem[] furniture = CheckFurniture(Expect, rules, widens);
        foreach (ShopItem item in tables.Concat(widens).Concat(repairs).Concat(furniture))
            Expect(item.Name != $"shop.item.{item.Id}.name" && item.Description != $"shop.item.{item.Id}.text", $"{item.Id}의 이름과 설명이 있다");

        CheckEffects(Expect, rules, repairs, widens);
        CheckStaff(Expect);
        CheckTraits(Expect);
        CheckPractice(Expect);
        CheckCastleSave(Expect);
        CheckTales(Expect, rules);

        string folder = Path.Combine(Path.GetTempPath(), "ShopDayCheck-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            string old = "{\"version\":3,\"day\":7,\"money\":43210,\"ownedItems\":[\"tip_jar\"],\"promisedNeighbors\":[\"sally\"]}";
            File.WriteAllText(Path.Combine(folder, "shop-save.json"), old);
            var file = new ShopSaveFile(folder);
            ShopProgress loaded = file.Load(out bool damaged);
            Expect(loaded != null && !damaged, "옛 저장을 깨진 것으로 보지 않는다");
            Expect(loaded.Day == 7 && loaded.Money == 4321 && loaded.Owns("tip_jar"), "옛 저장의 돈은 10분의 1이 되고 날짜와 물건은 그대로다");
            Expect(loaded.Minute == VillageDay.Start && !loaded.HasTraded, "옛 저장은 문을 열기 전 아침에서 시작한다");
            loaded.Pass(300f);
            loaded.FinishTrading();
            loaded.Earn(100);
            loaded.Learn("basic");
            Expect(file.TrySave(loaded, out _), "저장한다");
            ShopProgress again = file.Load(out _);
            Expect(again.Money == 4421 && again.TotalEarned == 4421 && again.Knows("basic") && !again.Knows("mixed") && again.Minute == VillageDay.Start + 300 && again.HasTraded, "다시 읽어도 돈과 시각이 같고, 그날은 또 열 수 없다");
            Expect(file.Exists && file.Peek(out _).Money == 4421, "세이브를 고르는 화면이 미리 본 돈도 같다");
            Expect(file.TryDelete() && !file.Exists && file.Peek(out _) == null && file.Load(out _) == null, "지운 칸은 빈 칸이다. 백업에서 되살아나지 않는다");
            Expect(Directory.GetFiles(folder, "*.deleted-*").Length == 2, "지운 파일은 이름을 바꿔 남긴다");

            // 더 새 게임이 쓴 저장. 옆에 옛 백업이 있어도 그것으로 이어 하지 않는다
            string save = Path.Combine(folder, "shop-save.json");
            string newerText = old.Replace("\"version\":3", $"\"version\":{ShopSaveData.CurrentVersion + 1}");
            File.WriteAllText(save, newerText);
            File.WriteAllText(save + ".backup", old);
            bool refused = false;
            try { file.Load(out _); }
            catch (NewerSaveException) { refused = true; }
            Expect(refused && !file.TrySave(loaded, out _), "더 새 게임의 저장은 읽지도 덮어쓰지도 않는다");
            Expect(file.Peek(out bool newer) == null && newer, "세이브를 고르는 화면이 더 새 게임의 저장인 줄 안다");
            Expect(File.ReadAllText(save) == newerText && File.ReadAllText(save + ".backup") == old && Directory.GetFiles(folder, "*.broken-*").Length == 0, "더 새 게임의 저장은 그 자리에 그대로 남는다");
        }
        finally
        {
            Directory.Delete(folder, true);
        }
        CheckSkills(Expect, rules);
        CheckCart(Expect, rules);
        Debug.Log($"[하루 검사] 틀림 {failed}개");
    }

    // 이야기 장면: 나오는 때, 본 것의 저장, 첫 직원, 대본의 모양
    private static void CheckTales(Action<bool, string> expect, LunchRules rules)
    {
        TaleRules tales = AssetDatabase.LoadAssetAtPath<TaleRules>(TaleSetup.RulesPath);
        bool made = tales == null;   // 아직 메뉴를 누르지 않았으면 처음 값으로 본다
        if (made)
            tales = ScriptableObject.CreateInstance<TaleRules>();
        string Next(ShopProgress shop, TaleTime time) => tales.NextFor(shop, time)?.Id;

        var shop = new ShopProgress(0);
        expect(Next(shop, TaleTime.Morning) == "prologue" && Next(shop, TaleTime.Evening) == null, "새 가게는 아침에 시작 컷신이 나온다");
        expect(!tales.StaffIsOpen(shop), "첫 직원을 소개받기 전에는 알림판이 닫혀 있다");
        shop.See("prologue");
        expect(Next(shop, TaleTime.Morning) == null && Next(shop, TaleTime.Evening) == null, "본 장면은 다시 나오지 않고, 장사를 하기 전에는 토끼가 오지 않는다");
        shop.FinishTrading();
        shop.FinishTrading();
        expect(shop.TradedDays == 1 && Next(shop, TaleTime.Evening) == "rabbit", "처음 장사한 날 저녁에 토끼가 온다. 같은 날을 두 번 세지 않는다");
        shop.See("rabbit");
        expect(tales.StaffIsOpen(shop) && Next(shop, TaleTime.Evening) == null, "토끼를 소개받으면 알림판이 열린다");

        ShopSaveData saved = JsonUtility.FromJson<ShopSaveData>(JsonUtility.ToJson(shop.ToSaveData()));
        var again = new ShopProgress(saved);
        expect(again.HasSeen("prologue") && again.HasSeen("rabbit") && again.TradedDays == 1, "본 장면과 장사한 날의 수가 저장에 남는다");
        expect(!new ShopProgress(new ShopProgress(0).ToSaveData()).HasSeen("prologue"), "장면을 보다가 끈 새 가게는 처음부터 다시 본다");
        var old = new ShopProgress(JsonUtility.FromJson<ShopSaveData>("{\"version\":15,\"day\":3,\"traded\":true}"));
        expect(tales.StaffIsOpen(old) && Next(old, TaleTime.Morning) == null && Next(old, TaleTime.Evening) == null && old.TradedDays == 3, "장면이 없던 저장은 시작과 토끼를 본 것으로 읽고 알림판이 열려 있다");
        expect(new ShopProgress(old.ToSaveData()).TradedDays == 3, "옛 저장을 다시 읽어도 장사한 날이 늘지 않는다");

        var staff = new ShopStaff();
        ShopWorker friend = tales.FirstStaff.Copy();
        staff.Welcome(friend);
        expect(staff.Workers.Count == 0 && staff.Joining.Count == 1, "소개받은 토끼는 내일부터 일한다");
        staff.StartNextDay();
        friend.Learn(5f);
        expect(staff.Workers.Count == 1 && tales.FirstStaff.Experience == 0f, "자고 나면 일하고, 숙련도는 데이터 에셋에 쌓이지 않는다");
        expect(TaleLine.Of("rabbit").Any(line => line.Text.Contains(tales.FirstStaff.Name)), "대사에 나오는 첫 토끼의 이름이 직원의 이름과 같다");
        List<TaleLine> first = TaleLine.Of("prologue");
        int treat = first.FindIndex(line => line.Makes);
        expect(treat >= 0 && first.FindIndex(line => line.Eats) > treat, "시작 컷신에서 만들어 준 다음에 먹는다");

        expect(tales.Tales.Select(tale => tale.Id).Distinct().Count() == tales.Tales.Count, "장면마다 이름이 다르다");
        foreach (Tale tale in tales.Tales)
        {
            List<TaleLine> lines = TaleLine.Of(tale.Id);
            expect(lines.Count > 0, $"{tale.Id}의 대사가 있다");
            foreach (TaleLine line in lines)
            {
                expect(line.UnknownTag == null, $"{tale.Id}의 꼬리표를 안다: {line.UnknownTag}");
                expect(line.Who == TaleLine.Tell || line.Who == TaleLine.Think || GameText.Has($"story.name.{line.Who}"), $"{tale.Id}에서 말하는 {line.Who}의 이름이 있다");
                foreach (string who in line.Enters.Where(_ => !made))
                    expect(tales.CastOf(who)?.prefab != null, $"{tale.Id}에 들어오는 {who}의 모형이 있다");
            }
        }
        foreach (string key in new[] { "story.ui.hint", "story.ui.make" })
            expect(GameText.Has(key), $"장면의 글({key})이 있다");
        if (made)
            UnityEngine.Object.DestroyImmediate(tales);
    }

    // 재료 상점의 장바구니: 가진 돈만큼만 담기고, 마지막에 담은 것부터 빠지고, 전부 사거나 하나도 안 산다
    private static void CheckCart(Action<bool, string> expect, LunchRules rules)
    {
        IngredientData first = rules.Level.MeatBins[0], second = rules.Level.MeatBins[1];
        int Price(IngredientData item) => rules.ChunkPriceOf(item);
        int money = Price(first) * 2 + Price(second);
        var progress = new ShopProgress(money);
        var cart = new ShoppingCart();
        bool Add(IngredientData item) => cart.TryAdd(item, progress.Money, Price);

        expect(cart.RemoveLast() == null && cart.TotalOf(Price) == 0, "빈 장바구니에서는 뺄 것이 없다");
        expect(Add(first) && Add(second) && Add(first) && cart.CountOf(first) == 2 && cart.TotalOf(Price) == money, "가진 돈만큼 꼭 맞게 담긴다");
        expect(!Add(second) && cart.Items.Count == 3, "가진 돈을 넘으면 더 담기지 않는다");
        expect(progress.Money == money && progress.Stock.ChunksOf(first) == 0, "담기만 해서는 돈도 재료도 바뀌지 않는다");
        expect(cart.RemoveLast() == first && cart.RemoveLast() == second && cart.CountOf(first) == 1, "마지막에 담은 것부터 빠진다");
        expect(Add(second) && Add(first), "뺀 만큼 다시 담긴다");

        progress.TrySpend(1);   // 담는 동안 시급이 나갔다
        expect(!cart.TryBuy(progress, Price) && progress.Money == money - 1 && progress.Stock.ChunksOf(first) == 0 && cart.Items.Count == 3, "살 때 돈이 모자라면 하나도 사지 않고, 담은 것은 남는다");
        cart.RemoveLast();
        expect(cart.TryBuy(progress, Price) && progress.Money == Price(first) - 1 && progress.Stock.ChunksOf(first) == 1 && progress.Stock.ChunksOf(second) == 1 && cart.IsEmpty, "담은 것을 한꺼번에 사고 비운다");
        foreach (string key in new[] { "prep.cart.total", "prep.cart.left", "prep.cart.keys" })
            expect(GameText.Has(key), $"장바구니의 글({key})이 있다");
    }

    // 플레이어의 스킬: 포인트는 연 단계의 수이고, 올린 것은 저장에 남는다
    private static void CheckSkills(Action<bool, string> expect, LunchRules rules)
    {
        var skills = AssetDatabase.LoadAssetAtPath<ShopSkillRules>("Assets/_Project/Data/Lunch/ShopSkillRules.asset");
        int steps = rules.StepsBetween(0, rules.FullReputation).Count();
        var none = new ShopSkills();
        expect(skills.Skills.Select(skill => skill.Id).Distinct().Count() == skills.Skills.Count && skills.Skills.All(skill => !string.IsNullOrEmpty(skill.Id)), "스킬마다 이름이 다르다");
        expect(skills.Skills.All(skill => skill.Icon != null && skill.MaxLevel > 0), "스킬마다 그림과 올릴 단계가 있다");
        expect(skills.TotalPoints >= steps, $"받는 포인트({steps})를 모두 쓸 곳이 있다({skills.TotalPoints})");
        expect(Enum.GetValues(typeof(ShopSkill)).Cast<ShopSkill>().All(kind => skills.Skills.Count(skill => skill.Kind == kind) == 1), "스킬의 종류마다 하나씩 있다");
        IngredientData chunk = rules.Level.MeatBins[0];
        expect(rules.ChunkPriceOf(chunk, 0.2f) < rules.ChunkPriceOf(chunk), "깎아 주면 덩어리가 싸진다");
        expect(rules.ReputationFor(1f, 0.1f) > rules.ReputationFor(1f), "소문은 한 단계만 올려도 평판이 는다");
        foreach (ShopSkillData skill in skills.Skills)
        {
            expect(Enumerable.Range(0, skill.MaxLevel).All(level => skill.AmountAt(level + 1) > skill.AmountAt(level)), $"{skill.Id}는 올릴 때마다 는다");
            foreach (string part in new[] { "name", "text", "value" })
                expect(GameText.Has($"skill.{skill.Id}.{part}"), $"{skill.Id}의 글({part})이 있다");
        }
        foreach (string key in new[] { "title", "points", "keys", "full", "same" })
            expect(GameText.Has($"skill.{key}"), $"수첩의 글({key})이 있다");

        expect(skills.PointsLeft(0, none) == 0 && skills.PointsLeft(3, none) == 3, "단계가 하나 열릴 때마다 포인트를 하나 받는다");
        expect(skills.AmountOf(ShopSkill.Carry, none) == 1f && skills.AmountOf(ShopSkill.Walk, none) == 0f, "처음에는 하나씩 들고, 나머지는 그대로다");
        var progress = new ShopProgress(0);
        foreach (ShopSkillData skill in skills.Skills)
            for (int i = 0; i < skill.MaxLevel; i++)
                progress.Skills.Raise(skill.Id);
        expect(skills.PointsLeft(steps, progress.Skills) == 0, "모두 올리면 포인트가 남지 않는다");
        expect(skills.AmountOf(ShopSkill.Carry, progress.Skills) == 3f, "끝까지 올리면 셋을 든다");
        ShopSaveData saved = JsonUtility.FromJson<ShopSaveData>(JsonUtility.ToJson(progress.ToSaveData()));
        ShopSkills again = new ShopProgress(saved).Skills;
        expect(skills.Skills.All(skill => again.LevelOf(skill.Id) == skill.MaxLevel), "저장했다가 다시 읽어도 올린 단계가 같다");
        ShopSaveData old = JsonUtility.FromJson<ShopSaveData>("{\"version\":14,\"day\":3,\"reputation\":500}");
        expect(skills.PointsLeft(rules.StepsBetween(0, new ShopProgress(old).Reputation).Count(), new ShopProgress(old).Skills) == 3, "스킬이 없던 저장은 이미 연 단계만큼 포인트를 받는다");
    }

    // 손님의 줄: 일행, 포장 줄, 주문을 맡는 사람, 먹는 시간과 오는 간격. 화면 없이 시간을 빨리 보낸다
    private static void CheckGuests(Action<bool, string> expect, LunchRules rules, LunchStock stock)
    {
        const float Step = 0.1f;
        const int LineLength = 3, Times = 200;
        OpenGoods open = rules.GoodsAt(0);
        GuestQueue OpenShop(bool hasPairs, float takeoutAfter)
        {
            var shop = new GuestQueue(rules, 1, hasPairs, LineLength);
            shop.OpenDoor(stock, open.Orders, open, takeoutAfter);
            return shop;
        }
        void ServeAll(GuestQueue shop)
        {
            foreach (LunchGuest guest in shop.Waiting.ToList())
            {
                shop.Finish(guest, 1f);
                shop.Serve(guest);
            }
        }

        // 한 가게에 한 일행씩. 둘이 온 가게만 본다
        List<GuestQueue> pairs = Enumerable.Range(0, Times).Select(_ => OpenShop(true, 0f)).Where(shop => shop.Here.Count == 2).ToList();
        expect(pairs.Count > 0 || rules.PairChance == 0f, "둘이 온 일행이 있다");
        if (pairs.Count > 0)
        {
            GuestQueue shop = pairs[0];
            LunchGuest first = shop.Here[0], second = shop.Here[1];
            shop.Arrive(first);
            expect(shop.Waiting.Count == 0, "일행은 둘 다 앉아야 주문한다");
            shop.Arrive(second);
            expect(shop.Waiting.Count == 2, "둘 다 앉으면 함께 주문한다");

            shop.Claim(first, OrderMaker.Staff);
            shop.Claim(second, OrderMaker.Staff);
            shop.PutDown(first);
            expect(shop.Unclaimed == first, "직원이 놓은 주문은 내가 맡을 수 있다");
            shop.Claim(first, OrderMaker.Me);
            expect(shop.Mine == first && shop.NextForCook(false) == null, "내가 맡은 주문은 직원이 맡지 않는다");
            shop.PutDown(first);
            expect(shop.Mine == null && shop.NextForCook(true) == first, "내가 놓은 주문은 직원이 맡을 수 있다");

            shop.Leave(first);
            ServeAll(shop);
            expect(second.IsServed && shop.Here.SequenceEqual(new[] { second }), "한 사람이 떠나도 남은 사람은 받는다");
        }

        GuestQueue line = OpenShop(false, rules.TakeoutAfter);
        for (float t = 0f; t < LineLength * 2f; t += Step)
            line.Tick(Step, false, 1f);
        List<LunchGuest> takeouts = line.Here.Where(guest => guest.IsTakeout).ToList();
        expect(takeouts.Count == LineLength, "포장 줄은 정한 수까지만 선다");
        while (takeouts.Count > 0)
        {
            expect(takeouts.Select(guest => guest.LinePlace).SequenceEqual(Enumerable.Range(0, takeouts.Count)), "포장 줄은 앞사람이 떠나면 한 칸씩 당겨진다");
            line.Leave(takeouts[0]);
            takeouts.RemoveAt(0);
        }

        // 먹는 시간과 오는 간격은 불규칙하지만 평균은 그대로다. 평균이 바뀌면 돈과 평판의 속도가 달라진다
        void InRange(List<float> seconds, Vector2 range, string what)
        {
            float middle = (range.x + range.y) / 2f, wide = range.y - range.x;
            expect(range.x > 0f && seconds.All(each => each >= range.x - Step * 1.5f && each <= range.y + Step * 1.5f), $"{what}이 정한 범위 안이다");
            expect(Mathf.Abs(seconds.Average() - middle) < wide * 0.1f + Step, $"{what}의 평균이 맞는다");
            expect(seconds.Max() - seconds.Min() > wide * 0.5f, $"{what}이 저마다 다르다");
        }
        float Until(GuestQueue shop, Func<bool> isDone)   // 끝날 때까지 걸린 초
        {
            float seconds = 0f;
            for (; !isDone() && seconds < 600f; seconds += Step)
                shop.Tick(Step, false);
            return seconds;
        }
        var eating = new List<float>();
        var arriving = new List<float>();
        for (int i = 0; i < Times; i++)
        {
            GuestQueue shop = OpenShop(false, 0f);
            LunchGuest guest = shop.Here[0];
            shop.Arrive(guest);
            ServeAll(shop);
            eating.Add(Until(shop, () => guest.IsFull));
            arriving.Add(Until(shop, () => shop.Here.Any(each => each != guest)));
        }
        InRange(eating, rules.EatRange, "먹는 시간");
        InRange(arriving, rules.ArriveRange, "다음 일행이 오는 간격");
        if (pairs.Count > 1)   // 한 사람이 지쳐 떠났으면 남은 사람은 기다리지 않고 일어난다
        {
            GuestQueue shop = pairs[1];
            LunchGuest left = shop.Here[0], stays = shop.Here[1];
            shop.Arrive(left);
            shop.Arrive(stays);
            shop.Leave(left);
            ServeAll(shop);
            Until(shop, () => stays.IsFull);
            expect(!shop.Here.Contains(stays), "혼자 남은 사람은 다 먹으면 일어난다");
        }
        foreach (GuestQueue shop in pairs.Skip(2).Take(20))
        {
            LunchGuest one = shop.Here[0], other = shop.Here[1];
            shop.Arrive(one);
            shop.Arrive(other);
            shop.Finish(one, 1f);
            shop.Serve(one);
            Until(shop, () => one.IsFull);
            shop.Tick(Step, false);
            expect(shop.Here.Contains(one), "먼저 먹은 사람은 일행을 앉아서 기다린다");
            ServeAll(shop);
            Until(shop, () => !shop.Here.Contains(one) || !shop.Here.Contains(other));
            expect(one.IsFull && other.IsFull && !shop.Here.Contains(one) && !shop.Here.Contains(other), "일행은 둘 다 먹으면 같이 일어난다");
        }
    }

    // 옛 저장의 평판이 지금의 자로 옮겨질 때 앞뒤 단계로 넘어가지 않는다. 그 평판에서 무엇이 열려 있어야 하는지는 CounterMenuCheck가 본다 (Docs/해금속도_제안.md)
    private static void CheckMovedReputation(Action<bool, string> expect)
    {
        // 버전 12부터의 자에서 단계가 열리던 평판
        int[] now = { 0, 100, 250, 600, 1100, 1650, 2350, 3200, 4100, 4950, 5850, 6800, 7900, 9000, 10100, 11200, 12300, 13400, 14500, 15600, 16700 };
        int StepAt(int reputation) => Array.FindLastIndex(now, each => each <= reputation);
        int Moved(int version, int reputation) => new ShopProgress(new ShopSaveData { version = version, day = 3, reputation = reputation }).Reputation;
        // 버전 10까지의 숫자와, 그 단계가 지금 열리는 평판. 야채(6800)가 열리면 매운 이탈리안(7900)도 함께 열렸다
        (int old, int moved)[] tens =
        {
            (0, 0), (100, 100), (250, 250), (500, 600), (800, 1100), (1150, 1650), (1550, 2350), (1950, 3200),
            (2400, 4100), (2850, 4950), (3300, 5850), (3800, 7900), (4300, 9000), (4800, 10100)
        };
        for (int i = 0; i < tens.Length; i++)
        {
            int end = i + 1 < tens.Length ? tens[i + 1].old : 20000;
            foreach (int reputation in new[] { tens[i].old, (tens[i].old + end) / 2, end - 1 })
                foreach (int version in new[] { 7, 10 })
                    if (i + 1 < tens.Length)   // 마지막은 아래에서 따로 본다
                        expect(StepAt(Moved(version, reputation)) == StepAt(tens[i].moved), $"버전 {version}의 평판 {reputation}은 {tens[i].moved}의 단계까지 열린 그대로다");
        }
        expect(Moved(10, 200) == 200 && Moved(10, 6446) == 10100, "이미 맞는 평판은 줄지 않고, 다 열었던 저장은 그 자리에서 이어진다");
        expect(StepAt(Moved(6, 0)) == StepAt(10100), "평판이 없던 저장은 그때 있던 메뉴가 모두 열려 있다");
        int[] elevens = { 0, 100, 250, 550, 900, 1300, 1750, 2250, 2800, 3400, 4050, 4750, 5500, 6250, 7000, 7750, 8500, 9250, 10000, 10750, 11500 };
        for (int i = 0; i < elevens.Length; i++)
        {
            int end = i + 1 < elevens.Length ? elevens[i + 1] : 20000;
            foreach (int reputation in new[] { elevens[i], (elevens[i] + end) / 2, end - 1 })
                expect(StepAt(Moved(11, reputation)) == i && Moved(11, reputation) >= reputation, $"버전 11의 평판 {reputation}은 연 단계가 그대로이고 줄지 않는다");
        }
        expect(Moved(11, 2500) == 3609 && Moved(11, 7700) == 11126, "버전 11의 저장은 막대가 찬 비율도 그대로다");
        expect(Moved(ShopSaveData.CurrentVersion, 540) == 540 && Moved(ShopSaveData.CurrentVersion, 4800) == 4800, "새 저장의 평판은 옮기지 않는다");
        var once = new ShopProgress(new ShopSaveData { version = 10, day = 3, reputation = 3900 });
        expect(new ShopProgress(once.ToSaveData()).Reputation == once.Reputation, "옮긴 저장을 다시 읽어도 두 번 옮기지 않는다");
    }

    // 고치면 평판이, 넓히면 팁이 20%씩 는다. 장부는 가게 덕분인 몫을 따로 센다 (Docs/가게_효과_제안.md)
    private static void CheckEffects(Action<bool, string> expect, LunchRules rules, ShopItem[] repairs, ShopItem[] widens)
    {
        expect(repairs.All(item => item.ExtraReputation == 0.2f && item.ExtraTip == 0f && item.ImprovesShop), "고치기는 평판을 20%씩 더한다");
        expect(repairs.All(item => item.Description.Contains($"{Mathf.RoundToInt(item.ExtraReputation * 100f)}%")), "고치기의 설명에 적힌 비율이 효과와 같다");
        expect(widens.All(item => item.ExtraTip == 0.2f && item.ExtraReputation == 0f && item.ImprovesShop), "넓히기는 팁을 20%씩 더한다");
        ShopItem jar = AssetDatabase.LoadAssetAtPath<ShopItem>("Assets/_Project/Data/Lunch/Item_TipJar.asset");
        expect(!jar.ImprovesShop && jar.ExtraReputation == 0f, "팁 항아리는 가게 덕분에 넣지 않는다");

        float one = repairs[0].ExtraReputation, both = repairs.Sum(item => item.ExtraReputation);
        expect(rules.ReputationFor(1f, 0f) == 10 && rules.ReputationFor(1f, one) == 12 && rules.ReputationFor(1f, both) == 14, "평판은 낡은 가게 1배, 하나 고치면 1.2배, 다 고치면 1.4배다");
        float takeout = rules.TakeoutRate;
        expect(rules.ReputationFor(takeout, 0f) == 5 && rules.ReputationFor(takeout, one) == 6 && rules.ReputationFor(takeout, both) == 7, "포장 손님의 평판도 같은 비율로 는다");
        expect(rules.ReputationFor(0f, both) == 0, "다 틀리면 고친 가게에서도 평판이 없다");

        // 다 넓히고 항아리와 친절한 직원까지 있는 가게에서, 인내심이 절반 남은 손님
        float shop = widens.Sum(item => item.ExtraTip), staff = 0.2f, patience = 0.5f;
        var ledger = new LunchLedger();
        int paid = ledger.Serve(100, 1f, (rules.MaxTip + shop + jar.ExtraTip + staff) * patience, shop * patience);
        expect(paid == 180 && ledger.Tips == 80 && ledger.ShopTips == 20, "가게 덕분인 팁에 항아리와 직원의 몫이 섞이지 않는다");
        ledger.Serve(100, 1f, 0f);
        ledger.AddReputation(14, 4);
        ledger.AddReputation(5, 0);
        expect(ledger.ShopTips == 20 && ledger.Earned == 280 && ledger.Reputation == 19 && ledger.ShopReputation == 4, "팁이 없는 손님은 가게 덕분도 없고, 번 돈은 두 번 세지 않는다");
    }

    // 가구와 장식: 천, 꽃무늬 천, 달 깔개, 황금 샌드위치. 목수의 줄 맨 뒤에 이 차례로 있고, 천만 팁을 10%p씩 더한다 (Docs/가구와장식_제안.md)
    private static ShopItem[] CheckFurniture(Action<bool, string> expect, LunchRules rules, ShopItem[] widens)
    {
        ShopItem[] all = AssetDatabase.FindAssets("t:ShopItem").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ShopItem>).ToArray();
        ShopItem[] furniture = all.Where(item => item.Decor != ShopDecor.None).OrderBy(item => item.Price).ToArray();
        expect(furniture.Select(item => item.Id).SequenceEqual(new[] { "cloth", "cloth_flower", "moon_rug", "gold_sandwich" }), "가구와 장식은 천, 꽃무늬 천, 달 깔개, 황금 샌드위치다");
        expect(furniture.Select(item => item.Price).SequenceEqual(new[] { 60 * Coins.Silver, 120 * Coins.Silver, 150 * Coins.Silver, 400 * Coins.Silver }), "가구와 장식의 값은 60, 120, 150, 400실버다");
        expect(furniture.All(item => item.Picture != null && item.ExtraReputation == 0f && item.Tables == 0 && item.Wider == 0 && item.Repairs == ShopPart.None), "가구와 장식은 그림이 있고, 평판과 탁자와 크기를 바꾸지 않는다");
        expect(furniture.All(item => item.ImprovesShop && Mathf.Approximately(item.ExtraTip, item.Decor == ShopDecor.Tables ? 0.1f : 0f)), "천은 팁을 10%씩 더해 가게 덕분에 들고, 깔개와 황금 샌드위치는 효과가 없다");

        // 다 넓히고 천을 둘 다 깐 가게에서, 인내심이 그대로인 손님
        float shop = widens.Concat(furniture).Sum(item => item.ExtraTip);
        var ledger = new LunchLedger();
        int paid = ledger.Serve(100, 1f, rules.MaxTip + shop, shop);
        expect(paid == 210 && ledger.Tips == 110 && ledger.ShopTips == 60, "천의 팁은 넓히기와 함께 영수증의 가게 덕분에 나온다");

        // 하던 저장: 산 날에는 쓰지 않고, 자고 나면 쓰고, 껐다 켜도 그대로다. 저장 버전은 올리지 않는다
        var old = new ShopProgress(new ShopSaveData { version = 12, day = 9, money = 100 * Coins.Silver, ownedItems = { "table_3", "table_4", "table_5", "table_6" } });
        expect(!furniture.Any(item => old.Owns(item.Id)), "가구를 팔기 전의 저장에는 가구가 생기지 않는다");
        expect(old.TryBuy("cloth", 60 * Coins.Silver) && old.Owns("cloth") && !old.IsInUse("cloth") && !old.TryBuy("cloth_flower", 120 * Coins.Silver), "천은 산 날에는 깔리지 않고, 돈이 모자라면 꽃무늬 천을 살 수 없다");
        old.StartNextDay(VillageDay.Start);
        expect(new ShopProgress(JsonUtility.FromJson<ShopSaveData>(JsonUtility.ToJson(old.ToSaveData()))).IsInUse("cloth"), "자고 나면 천이 깔리고, 껐다 켜도 그대로다");

        // 열려 있는 씬에서 목수의 줄을 본다
        ItemShop carpenter = UnityEngine.Object.FindObjectsByType<ItemShop>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(each => each.Items.Any(item => item.Tables > 0));
        if (carpenter == null)
            Debug.LogWarning("[가게 하루 검사] Lunch 씬이 열려 있지 않아 목수의 줄은 보지 않았습니다.");
        else
        {
            expect(carpenter.Items.Skip(carpenter.Items.Count - furniture.Length).SequenceEqual(furniture), "목수의 줄 맨 뒤는 천, 꽃무늬 천, 달 깔개, 황금 샌드위치다 (메뉴 Sandwich > 가구를 씬에 넣기)");
            expect(carpenter.Items.Distinct().Count() == carpenter.Items.Count, "목수의 줄에 같은 물건이 두 번 없다");
        }
        return furniture;
    }

    // 특성: 하는 일에 맞는 긍정 하나와 부정 하나. 긍정이 부정보다 크고, 옛 저장의 직원도 받는다
    private static void CheckTraits(Action<bool, string> expect)
    {
        var rules = AssetDatabase.LoadAssetAtPath<ShopStaffRules>("Assets/_Project/Data/Lunch/ShopStaffRules.asset");
        foreach (ShopTraitRule rule in rules.Traits)
        {
            expect(rule.good * rule.bad < 0f && Mathf.Abs(rule.good) > Mathf.Abs(rule.bad), $"{rule.kind}: 긍정과 부정이 반대이고 긍정이 더 크다");
            expect(rule.kind == ShopTrait.Wage ? rule.good < 0f : rule.good > 0f, $"{rule.kind}: 긍정이 이로운 쪽이다");
            foreach (string side in new[] { "good", "bad" })
            {
                string id = $"shop.staff.trait.{rule.kind.ToString().ToLowerInvariant()}.{side}";
                expect(GameText.Get(id, 1) != id, $"번역표에 {id}가 있다");
            }
        }
        foreach (ShopJob job in Enum.GetValues(typeof(ShopJob)))
        {
            ShopWorker[] many = Enumerable.Range(0, 300).Select(_ => new ShopWorker(job, 0, 0, 3, 3)).ToArray();
            expect(many.All(who => !rules.HasTraits(who)), "만들기만 한 사람은 특성이 없다");
            foreach (ShopWorker who in many)
                rules.GiveTraits(who);
            expect(many.All(rules.HasTraits), $"{job}: 특성은 하는 일에 맞고, 같은 종류가 함께 나오지 않는다");
        }
        var old = new ShopProgress(new ShopSaveData { version = 13, day = 3, money = 100, staff = { new ShopWorker(ShopJob.Server, 0, 0, 3, 3) }, joiningStaff = { new ShopWorker(ShopJob.Cook, 1, 0, 3, 3) } });
        old.Staff.GiveTraits(rules);
        ShopWorker kept = old.Staff.Workers.Single();
        ShopTrait good = kept.Good, bad = kept.Bad;
        expect(rules.HasTraits(kept) && old.Staff.Joining.All(rules.HasTraits), "특성이 생기기 전의 저장에서 온 직원도 특성을 받는다");
        old.Staff.GiveTraits(rules);
        expect(kept.Good == good && kept.Bad == bad, "이미 있는 특성은 바뀌지 않는다");
    }

    // 숙련도: 일한 만큼 오르고, 드는 개수와 빠르기와 시급이 함께 오른다
    private static void CheckPractice(Action<bool, string> expect)
    {
        var rules = AssetDatabase.LoadAssetAtPath<ShopStaffRules>("Assets/_Project/Data/Lunch/ShopStaffRules.asset");
        ShopWorker server = new ShopWorker(ShopJob.Server, 0, 0, 3, 3), cook = new ShopWorker(ShopJob.Cook, 0, 0, 3, 3);
        int wage = rules.WageOf(server), fee = rules.FeeOf(server);
        float seconds = rules.CookSecondsOf(cook);
        expect(rules.LevelOf(server) == 1 && rules.CarryLimitOf(server) == 1, "처음에는 1단계이고 하나씩 나른다");
        bool rises = true;
        for (int i = 0; i < 1000; i++)
        {
            (int level, int carries, int pay) before = (rules.LevelOf(server), rules.CarryLimitOf(server), rules.WageOf(server));
            rules.Practice(server, i % 2 == 0 ? StaffWork.Carry : StaffWork.Clean);
            rules.Practice(cook, i % 2 == 0 ? StaffWork.Cook : StaffWork.Slice);
            rises &= rules.LevelOf(server) >= before.level && rules.CarryLimitOf(server) >= before.carries && rules.WageOf(server) >= before.pay;
        }
        expect(rises, "일해서 줄어드는 것은 없다");
        expect(rules.LevelOf(server) == rules.MaxLevel && rules.CarryLimitOf(server) == 3, "끝까지 오르면 세 개를 나른다");
        float clean = rules.CleanSecondsOf(server);
        server.SetTraits(ShopTrait.Clean, ShopTrait.Tip);
        expect(rules.CleanSecondsOf(server) < clean, "청소 특성이 있으면 더 빨리 치운다");
        expect(rules.WageOf(server) > wage && rules.FeeOf(server) == fee, "숙련도가 오르면 시급이 오르고 계약금은 그대로다");
        expect(rules.CookSecondsOf(cook) < seconds, "숙련된 조리 직원은 더 빨리 만든다");
        float slice = rules.SliceSecondsOf(cook);
        cook.SetTraits(ShopTrait.Prep, ShopTrait.Cook);
        expect(rules.SliceSecondsOf(cook) < slice, "손질 특성이 있으면 더 빨리 썬다");
        cook.SwitchDuty();
        var data = new ShopSaveData { version = ShopSaveData.CurrentVersion, day = 2, staff = { server, cook } };
        ShopWorker[] saved = new ShopProgress(JsonUtility.FromJson<ShopSaveData>(JsonUtility.ToJson(data))).Staff.Workers.ToArray();
        expect(saved[0].Experience == server.Experience && !saved[0].Preps && saved[1].Preps && saved[1].Good == ShopTrait.Prep, "숙련도와 특성과 맡은 일이 저장된다");
        ShopWorker quick = new ShopWorker(ShopJob.Server, 0, 0, 3, 3), slow = new ShopWorker(ShopJob.Server, 0, 0, 3, 3);
        quick.SetTraits(ShopTrait.Learn, ShopTrait.Tip);
        slow.SetTraits(ShopTrait.Tip, ShopTrait.Learn);
        rules.Practice(quick, StaffWork.Carry);
        rules.Practice(slow, StaffWork.Carry);
        expect(quick.Experience > slow.Experience && slow.Experience > 0f, "배움 특성만큼 경험이 다르게 쌓인다");
    }

    // 직원: 지원자, 자리, 계약금, 시급, 저장 (Docs/직원_계획.md)
    private static void CheckStaff(Action<bool, string> expect)
    {
        var rules = AssetDatabase.LoadAssetAtPath<ShopStaffRules>("Assets/_Project/Data/Lunch/ShopStaffRules.asset");
        int[] SlotsOf(ShopJob job) => Enumerable.Range(0, 3).Select(size => rules.SlotsAt(job, size)).ToArray();
        expect(SlotsOf(ShopJob.Server).SequenceEqual(new[] { 1, 1, 2 }) && SlotsOf(ShopJob.Cook).SequenceEqual(new[] { 0, 1, 2 }), "자리는 가게 크기마다 서빙 1, 1, 2명, 조리 0, 1, 2명이다");
        ShopWorker Server(int speed, int skill) => new ShopWorker(ShopJob.Server, 0, 0, speed, skill);
        expect(rules.WageOf(Server(1, 1)) == 7 && rules.WageOf(Server(2, 3)) == 21 && rules.WageOf(Server(5, 5)) == 35, "시급은 두 점수의 평균(반은 올림) 1점에 7브론즈다");
        expect(rules.FeeOf(Server(1, 1)) == 4 * Coins.Silver && rules.FeeOf(Server(5, 5)) == 20 * Coins.Silver, "계약금은 1점에 4실버다");

        for (int size = 0; size <= 2; size++)
        {
            ShopStaffRules.PointRange points = rules.PointsAt(size);
            bool right = true;
            var staff = new ShopStaff();
            for (int day = 1; day <= 200; day++)
            {
                staff.DrawApplicants(day, size, rules);
                right &= staff.Applicants.Count == 4 && staff.Applicants.Count(who => who.Job == ShopJob.Cook) == 2;
                right &= staff.Applicants.All(who => who.Speed >= points.min && who.Speed <= points.max && who.Skill >= points.min && who.Skill <= points.max);
                foreach (ShopJob job in Enum.GetValues(typeof(ShopJob)))
                {
                    ShopWorker[] all = staff.Workers.Concat(staff.Joining).Concat(staff.Applicants).Where(who => who.Job == job).ToArray();
                    right &= all.Select(who => who.NameNumber).Distinct().Count() == all.Length && all.Select(who => who.Color).Distinct().Count() == all.Length;
                    if (staff.FreeSlots(job, size, rules) > 0)
                        staff.Hire(staff.Applicants.First(who => who.Job == job));
                }
            }
            expect(right, $"크기 {size}: 날마다 서빙과 조리 지원자가 둘씩이고, 점수가 범위 안이고, 같은 일끼리 이름과 색이 겹치지 않는다");
        }

        var shop = new ShopProgress(100 * Coins.Silver);
        shop.Staff.DrawApplicants(shop.Day, 1, rules);
        ShopWorker first = shop.Staff.Applicants[0], second = shop.Staff.Applicants[1];
        shop.Staff.DrawApplicants(shop.Day, 1, rules);
        expect(shop.Staff.Applicants[0] == first && shop.Staff.Applicants[1] == second, "같은 날에는 지원자가 바뀌지 않는다");
        ShopWorker turtle = shop.Staff.Applicants.First(who => who.Job == ShopJob.Cook);
        expect(!shop.TryHire(turtle, 0, rules) && shop.Money == 100 * Coins.Silver, "좁은 가게에서는 조리 직원을 고용할 수 없고 돈도 그대로다");
        var small = new ShopProgress(100 * Coins.Silver);
        small.Staff.DrawApplicants(small.Day, 0, rules);
        ShopWorker[] rabbits = small.Staff.Applicants.Where(who => who.Job == ShopJob.Server).ToArray();
        expect(small.TryHire(rabbits[0], 0, rules) && !small.TryHire(rabbits[1], 0, rules) && small.Staff.Joining.Single() == rabbits[0], "좁은 가게에서도 서빙 직원은 하나를 고용한다");
        expect(shop.TryHire(first, 1, rules) && shop.Money == 100 * Coins.Silver - rules.FeeOf(first) && shop.Staff.Workers.Count == 0 && shop.Staff.Joining.Single() == first && shop.Staff.Applicants.Count == 3 && !shop.Staff.Applicants.Contains(first), "고용하면 계약금을 바로 내고, 문을 열기 전이라도 일은 내일부터 한다");
        expect(!shop.TryHire(first, 2, rules) && !shop.TryHire(second, 1, rules) && shop.Staff.Count == 1, "같은 사람을 두 번, 자리보다 많이 고용할 수 없다");
        expect(shop.TryHire(second, 2, rules), "가장 큰 가게에서는 둘을 고용한다");
        expect(shop.Staff.Fire(second) && !shop.Staff.Fire(second) && !shop.Staff.Applicants.Contains(second), "내보낸 직원은 지원자로 돌아오지 않는다");

        var both = new ShopProgress(100 * Coins.Silver);
        both.Staff.DrawApplicants(both.Day, 1, rules);
        ShopWorker[] cooks = both.Staff.Applicants.Where(who => who.Job == ShopJob.Cook).ToArray();
        expect(both.TryHire(both.Staff.Applicants[0], 1, rules) && both.TryHire(cooks[0], 1, rules) && !both.TryHire(cooks[1], 1, rules), "서빙과 조리 직원의 자리는 따로다");
        expect(both.Staff.WagesDue(rules) == 0, "뽑은 날에는 시급이 없다");
        both.StartNextDay(VillageDay.Start);
        expect(both.Staff.WagesDue(rules) == both.Staff.Workers.Sum(rules.WageOf) && both.Staff.Workers.Count == 2, "시급은 서빙과 조리 직원의 것을 더한다");

        shop.StartNextDay(VillageDay.Start);
        shop.Staff.DrawApplicants(shop.Day, 1, rules);
        expect(shop.Staff.Workers.Single() == first && shop.Staff.Joining.Count == 0, "자고 일어나면 뽑은 사람이 일을 시작한다");
        int due = rules.WageOf(first), before = shop.Money;
        expect(shop.PayWage(first, rules) == due && shop.Money == before - due, "시급을 준다");
        shop.TrySpend(shop.Money - 1);
        expect(shop.PayWage(first, rules) == 1 && shop.Money == 0 && shop.PayWage(first, rules) == 0, "돈이 모자라면 있는 만큼만 주고 빚은 없다");
        var ledger = new LunchLedger();
        ledger.Serve(500, 1f, 0f);
        ledger.PayWages(due);
        ledger.PayWages(due);
        expect(ledger.Wages == 2 * due && ledger.Earned == 500, "장부는 시급을 따로 적는다");

        var poor = new ShopProgress(0);
        poor.Staff.DrawApplicants(1, 1, rules);
        expect(!poor.TryHire(poor.Staff.Applicants[0], 1, rules) && poor.Staff.Count == 0 && poor.Staff.Applicants.Count == 4, "돈이 모자라면 아무것도 바뀌지 않는다");

        // 진짜 저장처럼 글로 바꿨다가 다시 읽는다
        shop.StartNextDay(VillageDay.Start);
        shop.Staff.DrawApplicants(shop.Day, 1, rules);
        expect(shop.Staff.Workers.Single() == first && shop.Staff.Applicants.Count == 4 && !shop.Staff.Applicants.Contains(first), "자고 나면 직원은 그대로이고 지원자는 새로 온다");
        ShopProgress Reopen(ShopSaveData data) => new ShopProgress(JsonUtility.FromJson<ShopSaveData>(JsonUtility.ToJson(data)));
        string People(IEnumerable<ShopWorker> people) => string.Join(" ", people.Select(who => $"{who.Job}{who.NameNumber}-{who.Color}-{who.Speed}-{who.Skill}-{who.Good}-{who.Bad}-{who.Experience}-{who.Preps}"));
        ShopProgress again = Reopen(shop.ToSaveData());
        expect(People(again.Staff.Workers) == People(shop.Staff.Workers) && People(again.Staff.Applicants) == People(shop.Staff.Applicants), "껐다 켜도 직원과 지원자가 그대로다");
        again.Staff.DrawApplicants(shop.Staff.ApplicantDay, 1, rules);
        expect(People(again.Staff.Applicants) == People(shop.Staff.Applicants), "껐다 켜서 지원자를 다시 뽑을 수 없다");

        ShopProgress old = Reopen(new ShopSaveData { version = 8, day = 5, money = 700 });
        expect(old.Staff.Workers.Count == 0 && old.Money == 700, "직원이 생기기 전의 저장은 직원이 없고 돈은 그대로다");
        old.Staff.DrawApplicants(old.Day, 1, rules);
        expect(old.Staff.Applicants.Count == 4, "직원이 생기기 전의 저장도 켜면 지원자가 온다");

        CheckWageClock(expect);
        CheckHiringWhileOpen(expect, rules, Reopen);

        foreach (ShopJob job in Enum.GetValues(typeof(ShopJob)))
            for (int i = 0; i < rules.NamesPerJob; i++)
                expect(!new ShopWorker(job, i, 0, 1, 1).Name.StartsWith("shop."), $"{job} {i}번의 이름이 있다");
    }

    // 버전 13에서 더한 것: 성의 일정과 최근의 벌이. 버전 12와 그 전의 저장도 잃는 것 없이 읽는다
    private static void CheckCastleSave(Action<bool, string> expect)
    {
        ShopProgress Read(string text) => new ShopProgress(JsonUtility.FromJson<ShopSaveData>(text));
        // 버전 12의 게임이 쓴 그대로. 새 칸이 없다
        const string twelve = "{\"version\":12,\"day\":6,\"money\":1200,\"totalEarned\":20000,\"ownedItems\":[\"table_3\",\"tip_jar\"],\"reputation\":640,\"boughtToday\":[\"tip_jar\"],\"knownOrders\":[\"basic\",\"mixed\"],\"minute\":1100.0,\"traded\":true,\"stock\":[],\"staff\":[],\"leavingStaff\":[],\"joiningStaff\":[],\"applicants\":[],\"applicantDay\":6}";
        ShopProgress old = Read(twelve);
        expect(old.Day == 6 && old.Money == 1200 && old.TotalEarned == 20000 && old.Reputation == 640 && old.HasTraded && old.Minute == 1100f, "버전 12의 저장은 날짜, 돈, 평판, 시각이 그대로다");
        expect(old.Owns("table_3") && !old.IsInUse("tip_jar") && old.Knows("mixed"), "버전 12의 저장은 산 물건과 알려 준 주문이 그대로다");
        expect(!old.Castle.HasWon && !old.Castle.WonLast && old.Castle.TripDay == 0 && old.Castle.BestDay == 20000 / 6, "버전 12의 저장은 성에 간 적이 없고, 하루 벌이는 장사한 날의 평균으로 어림한다");
        expect(old.Castle.ServantComes(6, new CastleSchedule()), "버전 12의 저장도 켠 날 저녁부터 하인이 온다");
        expect(Read(twelve.Replace("\"traded\":true", "\"traded\":false")).Castle.BestDay == 20000 / 5, "오늘 아직 장사하지 않았으면 어제까지로 나눈다");
        for (int version = 1; version <= 12; version++)
        {
            ShopProgress each = Read($"{{\"version\":{version},\"day\":1,\"money\":0,\"ownedItems\":[]}}");
            expect(each.Day == 1 && each.Castle.BestDay == 0 && each.Castle.TripDay == 0, $"버전 {version}의 첫날 저장도 읽는다");
        }

        var schedule = new CastleSchedule();
        var shop = new ShopProgress(0);
        foreach (int earned in new[] { 100, 5000, 2000, 1000 })
            shop.Castle.RecordDay(earned);
        shop.Castle.Return(3, true, schedule);
        shop.Castle.Accept(9);
        shop.Castle.LearnGuides(new[] { "Gauge", "Race" });
        ShopProgress again = Read(JsonUtility.ToJson(shop.ToSaveData()));
        expect(again.Castle.HasWon && again.Castle.WonLast && again.Castle.TripDay == 10 && again.Castle.BestDay == 5000 && again.Castle.Guides.Count() == 2 && !old.Castle.Guides.Any(), "껐다 켜도 성에서 본 안내, 이긴 기록, 떠날 날, 최근의 벌이가 그대로다");
        again.Castle.RecordDay(10);
        again.Castle.RecordDay(10);
        expect(again.Castle.BestDay == 1000, "껐다 켠 뒤에도 사흘까지만 센다");
        again.Castle.Return(10, false, schedule);
        ShopProgress lost = Read(JsonUtility.ToJson(again.ToSaveData()));
        expect(lost.Castle.HasWon && !lost.Castle.WonLast && !lost.Castle.ServantComes(15, schedule) && lost.Castle.ServantComes(16, schedule), "껐다 켜도 진 기록과 하인이 다시 올 날이 그대로다");
    }

    // 시급은 문을 연 때부터 꽉 찬 시간마다 한 번 (Docs/가게_다음작업.md 3장)
    private static void CheckWageClock(Action<bool, string> expect)
    {
        var clock = new WageClock();
        clock.Open(605.5f);
        expect(clock.HoursUntil(605.5f + 59f) == 0, "59분에 마감하면 시급이 없다");
        expect(clock.HoursUntil(605.5f + 60f) == 1 && clock.HoursUntil(605.5f + 61f) == 0, "60분이면 한 번만 준다");
        expect(clock.HoursUntil(605.5f + 185f) == 2, "한꺼번에 많이 지나도 빠뜨리지 않는다");
        clock.Open(VillageDay.End - 90f);
        expect(clock.HoursUntil(VillageDay.End) == 1, "다시 열면 처음부터 세고, 새벽 3시에 닫혀도 꽉 찬 시간만 준다");
        clock.Open(VillageDay.End - 120f);
        expect(clock.HoursUntil(VillageDay.End) == 2, "새벽 3시에 딱 찬 시간도 준다");
    }

    // 고용은 내일부터, 영업 중의 해고는 오늘까지 (Docs/가게_다음작업.md 4장)
    private static void CheckHiringWhileOpen(Action<bool, string> expect, ShopStaffRules rules, Func<ShopSaveData, ShopProgress> reopen)
    {
        ShopWorker Server(int name) => new ShopWorker(ShopJob.Server, name, name, 3, 3);
        ShopWorker old = Server(0), next = Server(1), other = Server(2);
        var shop = new ShopProgress(new ShopSaveData { version = 9, day = 3, money = 100 * Coins.Silver, staff = { old }, applicants = { next, other }, applicantDay = 3 });
        expect(shop.Staff.Workers.Single() == old && !shop.Staff.IsLeaving(old) && shop.Staff.Joining.Count == 0, "버전 9의 저장은 직원이 그대로 일한다");
        string atOpening = JsonUtility.ToJson(shop.ToSaveData());   // 문을 열 때의 저장
        int wage = rules.WageOf(old), money = shop.Money;

        expect(!shop.TryHire(next, 1, rules), "자리가 찼으면 영업 중에도 뽑을 수 없다");
        expect(shop.Staff.Fire(old, true) && shop.Staff.Workers.Contains(old) && shop.Staff.IsLeaving(old) && !shop.Staff.Fire(old, true), "영업 중에 내보낸 직원은 오늘까지 일하고, 두 번 내보낼 수 없다");
        expect(shop.TryHire(next, 1, rules) && shop.Money == money - rules.FeeOf(next), "오늘까지인 직원의 자리에 바로 새 사람을 뽑고, 계약금은 바로 낸다");
        expect(!shop.Staff.Workers.Contains(next) && shop.Staff.IsJoining(next) && shop.Staff.WagesDue(rules) == wage, "영업 중에 뽑은 사람은 오늘 일하지 않고 시급도 없다");
        expect(!shop.TryHire(other, 1, rules), "내일부터인 사람도 자리를 차지한다");
        (ShopWorker worker, ShopWorker instead) seat = shop.Staff.Seats(ShopJob.Server, 1).Single();
        expect(seat.worker == next && seat.instead == old, "채용창의 자리에는 새 사람이 보이고 누구의 자리인지 안다");

        ShopProgress evening = reopen(shop.ToSaveData());
        expect(evening.Money == shop.Money && evening.Staff.Workers.Count == 1 && evening.Staff.IsLeaving(evening.Staff.Workers[0]) && evening.Staff.Joining.Single().NameNumber == next.NameNumber, "저녁에 껐다 켜도 오늘까지와 내일부터가 그대로다");
        evening.StartNextDay(VillageDay.Start);
        expect(evening.Staff.Workers.Single().NameNumber == next.NameNumber && evening.Staff.Joining.Count == 0 && !evening.Staff.IsLeaving(evening.Staff.Workers[0]), "자고 나면 오늘까지인 직원은 없고 새 사람이 일한다");

        ShopProgress rewound = reopen(JsonUtility.FromJson<ShopSaveData>(atOpening));
        expect(rewound.Money == money && rewound.Staff.Workers.Single().NameNumber == old.NameNumber && !rewound.Staff.IsLeaving(rewound.Staff.Workers[0]) && rewound.Staff.Applicants.Count == 2, "영업하다가 끄면 고용과 해고와 계약금이 함께 문을 연 때로 돌아간다");

        expect(shop.Staff.Fire(next, true) && shop.Staff.Joining.Count == 0 && shop.Staff.Seats(ShopJob.Server, 1).Single().worker == old, "내일부터인 사람은 내보내면 바로 없어지고 계약금은 돌려받지 못한다");
        shop.StartNextDay(VillageDay.Start);
        expect(shop.Staff.Workers.Count == 0, "해고만 했으면 다음 날 직원이 없다");
    }
}
