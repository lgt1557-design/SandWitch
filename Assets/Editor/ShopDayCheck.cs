using System;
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
        Expect(start.Menus.Count == 2 && start.Items.Count == 9 && start.Fresh.Count == 0, "처음에는 메뉴 둘과 재료 아홉이다");
        Expect(rules.Level.MeatBins.Concat(rules.Level.VegetableBins).All(all.Has) && all.StepCount == rules.Steps.Count, "끝에는 모든 재료가 나온다");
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
            Expect(step.IsOrder ? after.Items.Count == before.Items.Count : after.Items.Count > before.Items.Count, $"{step.Id}: 메뉴를 열면 새 재료가 나온다");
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
        Expect(oldShop.LacksReputation && !newShop.LacksReputation && !new ShopProgress(newShop.ToSaveData()).LacksReputation, "평판이 없던 저장을 알아본다");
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
        foreach (ShopItem item in tables.Concat(widens))
            Expect(item.Name != $"shop.item.{item.Id}.name" && item.Description != $"shop.item.{item.Id}.text", $"{item.Id}의 이름과 설명이 있다");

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
        Debug.Log($"[하루 검사] 틀림 {failed}개");
    }
}
