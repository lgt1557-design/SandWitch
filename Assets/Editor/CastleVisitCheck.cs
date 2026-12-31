using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 성 다녀오기의 시험 메뉴(떠나기, 라운드 바로 끝내기)와, 돈이 두 번 들어오거나 사라지지 않는지 보는 검사. 게임 중에는 쓰이지 않고, 검사는 진짜 저장을 건드리지 않는다.
public static class CastleVisitCheck
{
    private const string LeaveMenu = "Sandwich/성으로 떠나기 (시험)";
    private const string WinMenu = "Sandwich/성: 이번 라운드 이기기 (시험)";
    private const string LoseMenu = "Sandwich/성: 이번 라운드 지기 (시험)";
    private const string CheckMenu = "Sandwich/성 다녀오기 검사";

    [MenuItem(LeaveMenu)]
    private static void Leave()
    {
        var day = UnityEngine.Object.FindFirstObjectByType<ShopDay>();
        if (day == null || !day.TryLeaveForCastle())
            Debug.LogWarning("[성] 떠나지 못함. 가게에서 문을 열기 전 아침에, 재료를 썰지 않을 때만 떠난다. 저장하지 못했을 때도 떠나지 않는다.");
    }

    [MenuItem(WinMenu)]
    private static void Win() => EndRound(FeedResult.Full);

    [MenuItem(LoseMenu)]
    private static void Lose() => EndRound(FeedResult.Starved);

    // 게이지를 채우거나 비운 것처럼 끝낸다. 다음 Update에서 PlaytestRun이 보통 때와 같은 길로 라운드를 끝낸다
    private static void EndRound(FeedResult result)
    {
        var run = UnityEngine.Object.FindFirstObjectByType<PlaytestRun>();
        if (run != null && run.InCastle && run.State == PlaytestState.Playing && !run.IsPaused)
            run.Witch.End(result);
        else
            Debug.LogWarning("[성] 성에서 라운드를 하는 중에만 끝낼 수 있다.");
    }

    [MenuItem(LeaveMenu, true), MenuItem(WinMenu, true), MenuItem(LoseMenu, true)]
    private static bool IsPlaying() => Application.isPlaying;

    [MenuItem(CheckMenu, true)]
    private static bool IsStopped() => !Application.isPlaying;   // 하고 있는 방문의 쪽지를 지우지 않게

    [MenuItem(CheckMenu)]
    private static void Check()
    {
        int failed = 0;
        void Expect(bool right, string rule)
        {
            if (right)
                return;
            failed++;
            Debug.LogError($"[성 검사] 틀림: {rule}");
        }

        string folder = Path.Combine(Path.GetTempPath(), "CastleVisitCheck-" + Guid.NewGuid().ToString("N"));
        try
        {
            CheckVisit(Expect);
            CheckPay(Expect);
            CheckCalendar(Expect);
            CheckTalks(Expect);
            CheckHardness(Expect);
            CheckAssets(Expect);
            CheckSaves(Expect, new ShopSaveFile(folder), Path.Combine(folder, "shop-save.json"));
        }
        finally
        {
            CastleVisit.Discard();
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }
        Debug.Log($"[성 검사] 틀림 {failed}개");
    }

    private const int Slot = 1, Evening = 18 * 60, BestDay = 4000, WinPay = 6000;
    private static readonly CastleSchedule Schedule = new CastleSchedule();

    private static CastleVisit Leave(int day) => CastleVisit.Leave(Slot, day, null, 0, null, new CastleCalendar(), new string[0]);
    private static bool Pay(CastleVisit visit, ShopProgress shop, int slot = Slot) => visit.TryPay(slot, shop, new CastlePay(), Schedule, Evening, out _);

    // 3일째 아침, 돈 1000, 평판 40, 가장 많이 번 날이 4000인 가게
    private static ShopProgress NewShop()
    {
        var shop = new ShopProgress(1000);
        shop.StartNextDay(VillageDay.Start);
        shop.StartNextDay(VillageDay.Start);
        shop.GainReputation(40);
        shop.Castle.RecordDay(BestDay);
        return shop;
    }

    private static CastleVisit WinAll(CastleVisit visit)
    {
        for (int round = 1; round <= 4; round++)
            visit.FinishRound(10, true, round == 4);
        return visit;
    }

    // 쪽지: 라운드를 세는 법과 돈을 주는 조건
    private static void CheckVisit(Action<bool, string> expect)
    {
        CastleVisit.Discard();
        expect(!CastleVisit.IsUnderway, "쪽지가 없으면 성이 아니다");

        ShopProgress shop = NewShop();
        CastleVisit won = Leave(shop.Day);
        expect(CastleVisit.IsUnderway && !Pay(won, shop, Slot) && shop.Money == 1000 && !shop.HasTraded, "라운드가 끝나기 전에는 돈을 받지 못한다");
        for (int round = 1; round <= 3; round++)
            won.FinishRound(10, true, false);
        expect(!won.IsOver && won.RoundsWon == 3 && won.SandwichesFed == 30, "이기면 이어지고, 먹인 수는 라운드마다 더해진다");
        won.FinishRound(10, true, true);
        expect(won.IsOver && won.Won && !CastleVisit.IsUnderway && won.SandwichesFed == 40, "마지막 라운드를 이기면 이긴 채로 끝난다");
        won.FinishRound(10, false, false);
        expect(won.Won && won.SandwichesFed == 40, "끝난 쪽지는 더 바뀌지 않는다");

        expect(!Pay(won, shop, Slot + 1) && shop.Money == 1000 && !shop.HasTraded, "다른 세이브 칸에는 돈이 들어가지 않는다");
        var otherDay = NewShop();
        otherDay.StartNextDay(VillageDay.Start);
        expect(!Pay(won, otherDay, Slot) && otherDay.Money == 1000, "떠난 날이 아니면 돈이 들어가지 않는다");

        expect(Pay(won, shop, Slot) && shop.Money == 1000 + WinPay && shop.TotalEarned == WinPay, "이긴 보수를 받는다. 번 돈의 합에도 더해진다");
        expect(shop.HasTraded && shop.Minute == Evening && shop.Day == 3 && shop.Reputation == 40, "그날 영업을 마친 저녁이 되고, 날짜와 평판은 그대로다");
        expect(!Pay(won, shop, Slot) && shop.Money == 1000 + WinPay, "같은 쪽지로 두 번 받지 못한다");

        CastleVisit lost = Leave(3);
        lost.FinishRound(10, true, false);
        lost.FinishRound(5, false, false);
        expect(lost.IsOver && !lost.Won && lost.RoundsWon == 1, "한 번 지면 끝이다");
        CastleVisit lostAtOnce = Leave(3);
        lostAtOnce.FinishRound(0, false, false);
        int PaidFor(CastleVisit visit)
        {
            ShopProgress paidShop = NewShop();
            expect(Pay(visit, paidShop), "진 쪽지도 돈으로 바뀐다");
            return paidShop.Money - 1000;
        }
        expect(PaidFor(lost) == 5 * Coins.Silver && PaidFor(lostAtOnce) == 5 * Coins.Silver && WinPay > 5 * Coins.Silver, "지면 먹인 수와 상관없이 5실버만 받는다");
        CastleVisit lostLast = Leave(3);
        lostLast.FinishRound(5, false, true);
        expect(lostLast.IsOver && !lostLast.Won, "마지막 라운드에서 져도 진 것이다");

        ShopProgress late = NewShop();
        late.Pass(Evening + 60 - VillageDay.Start);
        expect(Pay(lost, late, Slot) && late.Minute == Evening + 60, "저녁보다 늦게 떠났으면 시계가 거꾸로 가지 않는다");
    }

    // 보수: 최근에 장사한 사흘 가운데 가장 많이 번 날의 1.5배
    private static void CheckPay(Action<bool, string> expect)
    {
        var pay = new CastlePay();
        var shop = new ShopProgress(0);
        expect(shop.Castle.BestDay == 0 && pay.For(true, 0) == 5 * Coins.Silver, "번 날이 없어도 이기면 진 것보다 적게 받지 않는다");
        foreach (int earned in new[] { 9000, 1000, 5500, 3000 })
            shop.Castle.RecordDay(earned);
        expect(shop.Castle.BestDay == 5500 && pay.For(true, shop.Castle.BestDay) == 8250, "사흘 전보다 오래된 날은 잊는다. 55실버를 번 날이 가장 많으면 82실버 50브론즈다");
        shop.StartNextDay(VillageDay.Start);
        CastleVisit visit = WinAll(Leave(shop.Day));
        visit.Guides.Add("Gauge");
        expect(!shop.Castle.Guides.Any(), "성에서 본 안내는 돌아오기 전에는 가게에 적히지 않는다");
        expect(visit.TryPay(Slot, shop, pay, Schedule, Evening, out int paid) && paid == 8250 && shop.Money == 8250, "받은 돈을 알려 준다");
        expect(shop.Castle.Guides.Single() == "Gauge" && CastleVisit.Leave(Slot, 9, null, 0, null, shop.Castle, new string[0]).Guides.Contains("Gauge"), "한 번 본 안내는 다음 방문의 쪽지에 담긴다");
        expect(shop.Castle.BestDay == 5500, "성에 다녀온 날은 번 날로 세지 않는다");
    }

    // 하인이 오는 날과 떠나는 날. 첫날은 월요일이라 2는 화요일, 4는 목요일, 8은 월요일이다
    private static void CheckCalendar(Action<bool, string> expect)
    {
        string Days(CastleCalendar castle, int from, int to)
        {
            string days = "";
            for (int day = from; day <= to; day++)
                if (castle.ServantComes(day, Schedule))
                    days += (days == "" ? "" : " ") + day;
            return days;
        }

        var castle = new CastleCalendar();
        expect(Days(castle, 1, 4) == "2 3 4", "하인은 2일째 저녁에 처음 오고, 답하지 않으면 다음 저녁에도 온다");
        castle.Refuse(2, Schedule);
        expect(Days(castle, 2, 4) == "3 4", "첫 성공 전에 거절하면 그날은 가고 다음 날 저녁에 다시 온다");
        castle.Accept(3);
        expect(castle.TripDay == 4 && Days(castle, 3, 20) == "", "수락하면 다음 날 떠나고, 다녀올 때까지 하인은 오지 않는다");
        castle.Miss();
        expect(castle.TripDay == 0 && Days(castle, 3, 5) == "4 5", "떠나지 못했으면 하인이 그날 저녁에 다시 온다");
        castle.Accept(4);
        castle.Return(5, false, Schedule);
        expect(!castle.HasWon && !castle.WonLast && castle.TripDay == 0 && Days(castle, 5, 8) == "7 8", "첫 성공 전에 지면 이틀 뒤에 다시 온다");
        foreach ((int lostOn, int back) in new[] { (2, 5), (3, 5), (4, 6), (5, 7), (6, 9), (7, 9), (8, 10) })
        {
            var loser = new CastleCalendar();
            loser.Accept(lostOn - 1);
            loser.Return(lostOn, false, Schedule);
            expect(Days(loser, lostOn, back) == back.ToString(), $"{lostOn}일째에 지면 {back}일째 저녁에 온다 (목요일은 금요일로, 월요일은 화요일로 미룬다)");
        }
        castle.Accept(8);
        castle.Return(9, true, Schedule);
        expect(castle.HasWon && castle.WonLast && Days(castle, 9, 17) == "16 17", "이기면 하인이 왔던 8일째의 7일 뒤에 온다. 월요일(15)이면 화요일로 미룬다");
        expect(Days(castle, 18, 23) == "19 20 21 23", "성공한 뒤에는 목요일(18)과 월요일(22)에 오지 않는다");
        castle.Refuse(16, Schedule);
        expect(Days(castle, 16, 24) == "23 24", "성공한 뒤에 거절하면 7일 뒤에 온다");
        castle.Accept(23);
        castle.Return(24, false, Schedule);
        expect(castle.HasWon && !castle.WonLast && Days(castle, 24, 31) == "30 31", "성공한 뒤에는 져도 7일 뒤에 온다");
    }

    // 하인의 말, 여는 대화, 건너뛰는 대화. 저장하는 칸은 그대로 두고 지난 기록만으로 가른다
    private static void CheckTalks(Action<bool, string> expect)
    {
        string basics = PlaytestGuide.Basics.ToString();   // 떠날 때 가게가 늘 넣는다
        CastleVisit Visit(ShopProgress shop) => CastleVisit.Leave(Slot, shop.Day, null, 0, null, shop.Castle, new[] { basics });
        void GoAndReturn(ShopProgress shop, bool win)
        {
            shop.StartNextDay(VillageDay.Start);
            CastleVisit visit = Visit(shop);
            if (win)
                WinAll(visit);
            else
                visit.FinishRound(0, false, false);
            expect(Pay(visit, shop), "다녀온 것이 적힌다");
        }
        // 저장했다가 읽어도 같은가
        ServantReason ReasonOf(ShopProgress shop)
        {
            var data = new ShopSaveData { version = 13 };
            shop.Castle.SaveTo(data);
            expect(new CastleCalendar(data).Reason == shop.Castle.Reason, "하인의 까닭은 껐다 켜도 같다");
            return shop.Castle.Reason;
        }

        ShopProgress shop = NewShop();
        CastleVisit first = Visit(shop);
        expect(ReasonOf(shop) == ServantReason.First && first.Opening == "open" && !first.SkipsTalks, "처음에는 하인이 처음 하는 말을 하고, 성의 대화가 모두 나온다");
        shop.Castle.Refuse(shop.Day, Schedule);
        expect(ReasonOf(shop) == ServantReason.Refused && Visit(shop).Opening == "open", "거절하면 하인의 말이 바뀐다. 성은 아직 처음이다");
        GoAndReturn(shop, win: false);
        CastleVisit again = Visit(shop);
        expect(ReasonOf(shop) == ServantReason.Lost && again.Opening == "again_lost" && !again.SkipsTalks, "지면 다음에는 여는 말이 한 줄이고, 첫 성공 전이라 나머지 대화는 모두 나온다");
        shop.Castle.Refuse(shop.Day, Schedule);
        expect(ReasonOf(shop) == ServantReason.Lost, "진 뒤에 거절해도 진 뒤의 말이다");
        GoAndReturn(shop, win: true);
        CastleVisit after = Visit(shop);
        expect(ReasonOf(shop) == ServantReason.Weekly && after.Opening == "again_won" && after.SkipsTalks, "이긴 뒤에는 여는 말 한 줄만 나오고 라운드 사이의 대화를 건너뛴다");
        GoAndReturn(shop, win: false);
        CastleVisit later = Visit(shop);
        expect(ReasonOf(shop) == ServantReason.Lost && later.Opening == "again_lost" && later.SkipsTalks, "성공한 뒤에 져도 라운드 사이의 대화는 다시 나오지 않는다");

        expect(PlaytestRun.LessonOf(2) == PlaytestGuide.Mixed && PlaytestRun.LessonOf(3) == PlaytestGuide.Extra && PlaytestRun.LessonOf(OrderShape.SpecialStage) == PlaytestGuide.Special, "가게의 주문마다 성에서 뺄 안내가 있다");
        CastleVisit taught = CastleVisit.Leave(Slot, 3, null, 0, null, new CastleCalendar(), new[] { "Mixed" });
        expect(taught.Guides.Contains("Mixed") && !taught.Guides.Contains("Special") && taught.Opening == "open", "가게에서 배운 주문의 안내만 빠지고, 배운 것이 있어도 첫 방문이다");

        var race = new TurtleRaceNumbers();
        expect(new TurtleRace(race).HareIsFaster && !new TurtleRace(race.WithHareSpeed(CastleRules.NewGentle().HareSpeed)).HareIsFaster && new TurtleRace(race.WithHareSpeed(CastleRules.NewNormal().HareSpeed)).HareIsFaster,
               "숲과 그 뒤용 숫자에서는 토끼가, 쉬운 숫자에서는 거북이가 더 빠르다고 알려 준다");
    }

    // 대화 하나를 끝까지 넘기며 줄마다 까만 화면인지 적는다. 예: "-#-#"
    private static string DarkLines(string scene)
    {
        var talk = new WitchTalk(scene, 1f, 1f, 1f);
        if (talk.IsEmpty)
            return "";
        string lines = talk.Now.Dark ? "#" : "-";
        for (int tries = 0; tries < 100; tries++)
        {
            WitchTalk.Line before = talk.Now;
            if (!talk.Next() || talk.Parting)
                return lines;
            if (talk.Now != before)
                lines += talk.Now.Dark ? "#" : "-";
        }
        return "끝나지 않음";
    }

    // 어려움: 숲의 수치를 바탕으로 정한 것만 바뀌고, 숲의 것은 그대로다
    private static void CheckHardness(Action<bool, string> expect)
    {
        var witch = new WitchHungerNumbers();
        WitchHungerNumbers lord = witch.WithTimeLimit(120f);
        expect(lord.TimeLimit == 120f && witch.TimeLimit == 90f && lord.FullPoints == witch.FullPoints && lord.SleepSeconds == witch.SleepSeconds, "영주의 제한 시간만 바뀌고 숲의 것은 그대로다");
        var race = new TurtleRaceNumbers();
        float hare = race.HareSpeed;
        TurtleRaceNumbers slow = race.WithHareSpeed(0.022f);
        expect(slow.HareSpeed == 0.022f && race.HareSpeed == hare && slow.Laps == race.Laps, "성의 토끼 빠르기만 바뀌고 숲의 것은 그대로다");
        foreach (CastleHardness set in new[] { CastleRules.NewGentle(), CastleRules.NewNormal() })
            expect(set.Rounds.Count == 4 && set.Rounds[0].BackspacePenalty == 0 && !set.Rounds[1].Bugs && set.Rounds[2].Bugs && set.Rounds.Select(round => round.Race).SequenceEqual(new[] { false, false, false, true }), "네 라운드이고, 벌칙은 2, 벌레는 3, 경주는 4라운드부터다");
    }

    // 에셋: 수치가 정한 대로이고, 가게가 어디까지 열렸든 성에서 낼 주문을 만들 수 있고, 글이 모두 있다
    private static void CheckAssets(Action<bool, string> expect)
    {
        var castle = AssetDatabase.LoadAssetAtPath<CastleRules>("Assets/_Project/Data/Castle/CastleRules.asset");
        var shop = AssetDatabase.LoadAssetAtPath<LunchRules>("Assets/_Project/Data/Lunch/LunchRules.asset");
        if (castle == null || shop == null)
        {
            expect(false, "CastleRules와 LunchRules 에셋이 있다");
            return;
        }
        string Numbers(CastleHardness set) => $"{set.TimeLimit} {set.HareSpeed} " + string.Join(" / ", set.Rounds.Select(round => $"{round.BackspacePenalty} {round.DigestRate} {round.BugChance} {round.Race} {round.Guests}"));
        expect(Numbers(castle.HardnessAfter(false)) == Numbers(CastleRules.NewGentle()), "처음이거나 지난번에 졌으면 쉬운 숫자다");
        expect(Numbers(castle.HardnessAfter(true)) == Numbers(CastleRules.NewNormal()), "지난번에 이겼으면 그 뒤용 숫자다");

        PlaytestLevel level = shop.Level;
        expect(level.DigestRate == shop.Kitchen.Levels[shop.Kitchen.StageLevel].DigestRate && !level.NewItems.Any(), "가게의 칸은 소화력의 배수가 숲과 같고, 새 칸 안내가 나오지 않는다");
        var binned = new HashSet<IngredientData>(level.MeatBins.Concat(level.VegetableBins));
        foreach (int reputation in shop.Steps.Select(step => step.Reputation).Distinct())
        {
            OpenGoods goods = shop.GoodsAt(reputation);
            expect(goods.Menus.Count > 0 && goods.Orders.Any(order => order.Stage == 0), $"평판 {reputation}: 낼 메뉴와 기본 주문이 있다");
            foreach (int stage in goods.Orders.Select(order => order.Stage).Where(stage => stage < shop.Kitchen.OrdersByStage.Count && shop.Kitchen.OrdersByStage[stage] > 0))
                foreach (SandwichRecipe menu in goods.Menus)
                {
                    OrderShape order = OrderShape.Make(stage, menu, zone => (zone == ZoneType.Meat ? level.MeatBins : level.VegetableBins).Where(goods.Has), shop.Kitchen.StageNumbers);
                    expect(order.Amounts.Count > 0 && order.Amounts.Keys.All(item => goods.Has(item) && binned.Contains(item)), $"평판 {reputation}, 주문 {stage}: 열린 재료로만 만든다");
                }
        }

        foreach (string id in new[] { "servant.look", "invite.title", "invite.from", "invite.closed", "invite.once", "invite.prize", "invite.yes", "invite.no", "invite.keys", "invite.accepted", "invite.refused",
                                      "receipt.won", "receipt.lost", "receipt.fed", "receipt.count", "receipt.reward", "receipt.tip", "receipt.next",
                                      "result.turtle", "result.hare", "result.full", "result.starved", "result.time", "quit", "missed",
                                      "guide.gauge.title", "guide.gauge.drop", "guide.penalty.text", "guide.nap.title", "guide.nap.text", "guide.nap.half", "guide.nap.percent", "guide.nap.leader", "guide.herbs.sleepy_witch", "guide.herbs.zippy_witch",
                                      "herb.wakes", "name.Witch" }.Concat(Enum.GetNames(typeof(ServantReason)).Select(reason => "invite.ask." + reason)))
            expect(GameText.Has("castle." + id), $"castle.{id}의 글이 있다");
        expect(GameText.Has("talk.name.lord") && GameText.Has("guide.race.detail_turtle"), "영주의 이름표와, 거북이가 더 빠를 때의 안내가 있다");
        // 줄의 수와 까만 화면(#)의 자리. 곤장(win4)은 가운데에서 까매졌다가 다시 밝아진다
        foreach ((string scene, string lines) in new[] { ("open", "----"), ("win1", "----"), ("win2", "----"), ("win3", "----"), ("win4", "-#-#"), ("lose", "--#"), ("again_lost", "-"), ("again_won", "-") })
            expect(DarkLines("castle_" + scene) == lines, $"성의 대화 {scene}은 {lines}이다: {DarkLines("castle_" + scene)}");
        expect(DarkLines("open").Length == 14 && DarkLines("win4").Length == 5, "숲의 대화는 그대로다");
        expect(GameText.Get("castle.invite.prize").Contains("{0}"), "초대장의 보수에 돈이 들어갈 자리가 있다");
    }

    // 저장: 껐다 켜기, 잠긴 파일, 저장하지 못한 채 다시 읽기
    private static void CheckSaves(Action<bool, string> expect, ShopSaveFile file, string path)
    {
        ShopProgress shop = NewShop();
        expect(file.TrySave(shop, out _), "떠나기 전에 저장한다");
        string morning = File.ReadAllText(path);

        WinAll(Leave(shop.Day));
        expect(File.ReadAllText(path) == morning, "성에서는 저장 파일이 바뀌지 않는다");
        CastleVisit.Discard();   // 게임을 껐다: 메모리의 쪽지가 사라진다
        ShopProgress again = file.Load(out _);
        expect(CastleVisit.Now == null && again.Money == 1000 && again.Day == 3 && !again.HasTraded && again.Minute == VillageDay.Start, "도중에 끄면 떠나기 전 아침이다");

        // 돌아왔는데 다른 프로그램이 파일을 잡고 있다: 읽지 못하면 돈을 더할 가게가 없다. 풀리면 떠나기 전 아침 그대로다
        CastleVisit visit = WinAll(Leave(3));
        bool locked = false;
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            try { file.Load(out _); }
            catch (IOException) { locked = true; }
        }
        expect(locked && File.ReadAllText(path) == morning, "잠긴 저장은 새 가게로 바뀌지 않고 그대로 남는다");

        // 읽은 뒤에 잠겨서 저장하지 못했다. 저장되지 않은 돈은 파일에 없으므로, 다시 읽어 받아도 한 번이다
        ShopProgress first = file.Load(out _);
        expect(Pay(visit, first, Slot), "돌아와서 돈을 받는다");
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            expect(!file.TrySave(first, out _), "잠긴 파일에는 저장하지 못한다");
        ShopProgress second = file.Load(out _);
        expect(second.Money == 1000 && !second.HasTraded, "저장하지 못했으면 파일은 떠나기 전 아침이다");
        expect(Pay(visit, second, Slot) && file.TrySave(second, out _), "다시 읽어서 받고 저장한다");

        // 저장된 뒤에는 쪽지가 남아 있어도 또 받지 못한다
        ShopProgress third = file.Load(out _);
        expect(third.Money == 1000 + WinPay && third.HasTraded && third.Minute == Evening && third.Reputation == 40, "다시 켜도 받은 돈과 저녁이 그대로다");
        expect(!Pay(visit, third, Slot) && third.Money == 1000 + WinPay, "저장한 뒤에는 같은 쪽지로 또 받지 못한다");
        third.StartNextDay(VillageDay.Start);
        expect(!Pay(visit, third, Slot) && third.Money == 1000 + WinPay, "자고 난 다음 날에도 또 받지 못한다");
    }
}
