using System;
using System.IO;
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

    private const int Slot = 1, Evening = 18 * 60;

    // 3일째 아침, 돈 1000, 평판 40인 가게
    private static ShopProgress NewShop()
    {
        var shop = new ShopProgress(1000);
        shop.StartNextDay(VillageDay.Start);
        shop.StartNextDay(VillageDay.Start);
        shop.GainReputation(40);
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
        var pay = new CastlePay();
        CastleVisit.Discard();
        expect(!CastleVisit.IsUnderway, "쪽지가 없으면 성이 아니다");

        ShopProgress shop = NewShop();
        CastleVisit won = CastleVisit.Leave(Slot, shop.Day);
        expect(CastleVisit.IsUnderway && !won.TryPay(Slot, shop, pay, Evening) && shop.Money == 1000 && !shop.HasTraded, "라운드가 끝나기 전에는 돈을 받지 못한다");
        for (int round = 1; round <= 3; round++)
            won.FinishRound(10, true, false);
        expect(!won.IsOver && won.RoundsWon == 3 && won.SandwichesFed == 30, "이기면 이어지고, 먹인 수는 라운드마다 더해진다");
        won.FinishRound(10, true, true);
        expect(won.IsOver && won.Won && !CastleVisit.IsUnderway && won.SandwichesFed == 40, "마지막 라운드를 이기면 이긴 채로 끝난다");
        won.FinishRound(10, false, false);
        expect(won.Won && won.SandwichesFed == 40, "끝난 쪽지는 더 바뀌지 않는다");

        expect(!won.TryPay(Slot + 1, shop, pay, Evening) && shop.Money == 1000 && !shop.HasTraded, "다른 세이브 칸에는 돈이 들어가지 않는다");
        var otherDay = NewShop();
        otherDay.StartNextDay(VillageDay.Start);
        expect(!won.TryPay(Slot, otherDay, pay, Evening) && otherDay.Money == 1000, "떠난 날이 아니면 돈이 들어가지 않는다");

        expect(won.TryPay(Slot, shop, pay, Evening) && shop.Money == 1000 + pay.For(won) && shop.TotalEarned == pay.For(won), "이긴 보수를 받는다. 번 돈의 합에도 더해진다");
        expect(shop.HasTraded && shop.Minute == Evening && shop.Day == 3 && shop.Reputation == 40, "그날 영업을 마친 저녁이 되고, 날짜와 평판은 그대로다");
        expect(!won.TryPay(Slot, shop, pay, Evening) && shop.Money == 1000 + pay.For(won), "같은 쪽지로 두 번 받지 못한다");

        CastleVisit lost = CastleVisit.Leave(Slot, 3);
        lost.FinishRound(10, true, false);
        lost.FinishRound(5, false, false);
        expect(lost.IsOver && !lost.Won && lost.RoundsWon == 1, "한 번 지면 끝이다");
        CastleVisit lostAtOnce = CastleVisit.Leave(Slot, 3);
        lostAtOnce.FinishRound(0, false, false);
        expect(pay.For(lost) == pay.For(lostAtOnce) && pay.For(lost) < pay.For(won), "지면 먹인 수와 상관없이 푼돈만 받는다");
        CastleVisit lostLast = CastleVisit.Leave(Slot, 3);
        lostLast.FinishRound(5, false, true);
        expect(lostLast.IsOver && !lostLast.Won, "마지막 라운드에서 져도 진 것이다");

        ShopProgress late = NewShop();
        late.Pass(Evening + 60 - VillageDay.Start);
        expect(lost.TryPay(Slot, late, pay, Evening) && late.Minute == Evening + 60, "저녁보다 늦게 떠났으면 시계가 거꾸로 가지 않는다");
    }

    // 저장: 껐다 켜기, 잠긴 파일, 저장하지 못한 채 다시 읽기
    private static void CheckSaves(Action<bool, string> expect, ShopSaveFile file, string path)
    {
        var pay = new CastlePay();
        ShopProgress shop = NewShop();
        expect(file.TrySave(shop, out _), "떠나기 전에 저장한다");
        string morning = File.ReadAllText(path);

        WinAll(CastleVisit.Leave(Slot, shop.Day));
        expect(File.ReadAllText(path) == morning, "성에서는 저장 파일이 바뀌지 않는다");
        CastleVisit.Discard();   // 게임을 껐다: 메모리의 쪽지가 사라진다
        ShopProgress again = file.Load(out _);
        expect(CastleVisit.Now == null && again.Money == 1000 && again.Day == 3 && !again.HasTraded && again.Minute == VillageDay.Start, "도중에 끄면 떠나기 전 아침이다");

        // 돌아왔는데 다른 프로그램이 파일을 잡고 있다: 읽지 못하면 돈을 더할 가게가 없다. 풀리면 떠나기 전 아침 그대로다
        CastleVisit visit = WinAll(CastleVisit.Leave(Slot, 3));
        bool locked = false;
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            try { file.Load(out _); }
            catch (IOException) { locked = true; }
        }
        expect(locked && File.ReadAllText(path) == morning, "잠긴 저장은 새 가게로 바뀌지 않고 그대로 남는다");

        // 읽은 뒤에 잠겨서 저장하지 못했다. 저장되지 않은 돈은 파일에 없으므로, 다시 읽어 받아도 한 번이다
        ShopProgress first = file.Load(out _);
        expect(visit.TryPay(Slot, first, pay, Evening), "돌아와서 돈을 받는다");
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            expect(!file.TrySave(first, out _), "잠긴 파일에는 저장하지 못한다");
        ShopProgress second = file.Load(out _);
        expect(second.Money == 1000 && !second.HasTraded, "저장하지 못했으면 파일은 떠나기 전 아침이다");
        expect(visit.TryPay(Slot, second, pay, Evening) && file.TrySave(second, out _), "다시 읽어서 받고 저장한다");

        // 저장된 뒤에는 쪽지가 남아 있어도 또 받지 못한다
        ShopProgress third = file.Load(out _);
        expect(third.Money == 1000 + pay.For(visit) && third.HasTraded && third.Minute == Evening && third.Reputation == 40, "다시 켜도 받은 돈과 저녁이 그대로다");
        expect(!visit.TryPay(Slot, third, pay, Evening) && third.Money == 1000 + pay.For(visit), "저장한 뒤에는 같은 쪽지로 또 받지 못한다");
        third.StartNextDay(VillageDay.Start);
        expect(!visit.TryPay(Slot, third, pay, Evening) && third.Money == 1000 + pay.For(visit), "자고 난 다음 날에도 또 받지 못한다");
    }
}
