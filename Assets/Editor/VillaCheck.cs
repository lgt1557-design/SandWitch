using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 영주의 별장의 시험 메뉴(라운드 바로 끝내기)와 검사(메뉴 Sandwich > 별장 검사). 게임 중에는 쓰이지 않고, 진짜 저장을 건드리지 않는다.
// 경비대가 오는 때와 본 것의 저장은 ShopDayCheck가 본다.
public static class VillaCheck
{
    private const string WinMenu = "Sandwich/별장: 이번 라운드 이기기 (시험)";
    private const string LoseMenu = "Sandwich/별장: 이번 라운드 지기 (시험)";
    private const string CheckMenu = "Sandwich/별장 검사";

    [MenuItem(WinMenu)]
    private static void Win() => EndRound(FeedResult.Full);

    [MenuItem(LoseMenu)]
    private static void Lose() => EndRound(FeedResult.Starved);

    // 게이지를 채우거나 비운 것처럼 끝낸다. 다음 Update에서 PlaytestRun이 보통 때와 같은 길로 라운드를 끝낸다
    private static void EndRound(FeedResult result)
    {
        var run = UnityEngine.Object.FindFirstObjectByType<PlaytestRun>();
        if (run != null && run.InVilla && run.State == PlaytestState.Playing && !run.IsPaused)
            run.Witch.End(result);
        else
            Debug.LogWarning("[별장] 별장에서 라운드를 하는 중에만 끝낼 수 있다.");
    }

    [MenuItem(WinMenu, true), MenuItem(LoseMenu, true)]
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
            Debug.LogError($"[별장 검사] 틀림: {rule}");
        }
        CheckVisit(Expect);
        CheckTalks(Expect);
        CheckAssets(Expect);
        Debug.Log($"[별장 검사] 틀림 {failed}개");
    }

    private static void CheckVisit(Action<bool, string> expect)
    {
        VillaVisit.Discard();
        expect(!VillaVisit.IsUnderway, "쪽지가 없으면 별장이 아니다");
        VillaVisit visit = VillaVisit.Leave(1, "guards", null, 0, null, new[] { "Basics" }, new LunchLedger());
        expect(VillaVisit.IsUnderway && !visit.Won && visit.Known.Contains("Basics"), "떠나면 별장이고, 가게에서 배운 안내를 안다");
        visit.Win();
        expect(!VillaVisit.IsUnderway && VillaVisit.Now == visit, "다 이기면 별장이 끝나고, 가게가 읽을 때까지 쪽지가 남는다");
        VillaVisit.Discard();
        expect(PlaytestRun.LessonOf(2) == PlaytestGuide.Mixed && PlaytestRun.LessonOf(3) == PlaytestGuide.Extra && PlaytestRun.LessonOf(OrderShape.SpecialStage) == PlaytestGuide.Special, "가게의 주문마다 별장에서 뺄 안내가 있다");

        var witch = new WitchHungerNumbers();
        WitchHungerNumbers lord = witch.WithTimeLimit(120f);
        expect(lord.TimeLimit == 120f && witch.TimeLimit == 90f && lord.FullPoints == witch.FullPoints, "영주의 제한 시간만 바뀌고 숲의 것은 그대로다");
    }

    // 대화 하나를 끝까지 넘기며, 쿵 하는 줄(Q)과 방이 다 무너지는 줄(F)을 적는다. 예: "-Q----"
    private static string Lines(string scene)
    {
        var talk = new WitchTalk($"story.villa_{scene}.", 1f, 1f, 1f, 1f);
        if (talk.IsEmpty)
            return "";
        string lines = "";
        for (int tries = 0; tries < 100; tries++)
        {
            WitchTalk.Line now = talk.Now;
            lines += now.Forest ? "F" : now.Quake ? "Q" : "-";
            bool landedBefore = talk.Landed;
            talk.Next();   // 글자를 모두 보이고, 뛰는 중이면 바로 떨어진다
            if (now.Quake && (landedBefore || !talk.Landed))
                return "떨어지지 않음";
            if (!talk.Next())
                return lines;
        }
        return "끝나지 않음";
    }

    private static void CheckTalks(Action<bool, string> expect)
    {
        foreach ((string scene, string lines) in new[] { ("open", "--------"), ("win1", "-Q----"), ("win2", "-F----------"), ("lose", "-") })
            expect(Lines(scene) == lines, $"별장의 대화 {scene}은 {lines}이다: {Lines(scene)}");
        foreach (string key in new[] { "villa.result.full", "villa.result.starved", "villa.result.time", "villa.quit", "villa.name.Witch", "villa.guide.gauge.title", "villa.guide.gauge.drop", "villa.guide.penalty.text", "talk.name.lord", "story.name.guard" })
            expect(GameText.Has(key), $"{key}의 글이 있다");
    }

    // 에셋: 라운드가 정한 대로이고, 가게가 어디까지 열렸든 별장에서 낼 주문을 만들 수 있다
    private static void CheckAssets(Action<bool, string> expect)
    {
        var villa = AssetDatabase.LoadAssetAtPath<VillaRules>("Assets/_Project/Data/Lunch/VillaRules.asset");
        var shop = AssetDatabase.LoadAssetAtPath<LunchRules>("Assets/_Project/Data/Lunch/LunchRules.asset");
        if (villa == null || shop == null)
        {
            expect(false, "VillaRules와 LunchRules 에셋이 있다");
            return;
        }
        expect(villa.Rounds.Count == 2 && villa.Rounds.All(round => !round.Bugs && !round.Race && !round.Guests), "두 라운드이고, 벌레와 경주와 조리대 위의 토끼와 거북이가 없다");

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
    }
}
