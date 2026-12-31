using System.Collections.Generic;
using UnityEngine;

// 가게와 성(숲 씬) 사이의 쪽지: 누가(세이브 칸) 언제(며칠째) 무엇을 가지고(열린 재료와 주문, 어려움) 떠나서 몇 라운드를 이기고 몇 개를 먹였나. (Docs/성_계획.md 1장)
// 메모리에만 있다. 게임을 끄면 사라지고, 가게의 저장은 떠나기 전 아침 그대로다.
// ShopDay가 떠날 때 쓰고, PlaytestRun이 라운드마다 적고, 돌아온 ShopDay가 돈으로 바꾼 뒤 지운다.
public class CastleVisit
{
    public static CastleVisit Now { get; private set; }                       // 없으면 null
    public static bool IsUnderway => Now != null && !Now.IsOver;              // 성에서 라운드를 하는 중이다. 숲 씬이 켜질 때 이것으로 성인지 안다

    public int Slot { get; }
    public int Day { get; }
    public OpenGoods Goods { get; }            // 떠나는 날 가게에서 열려 있던 메뉴, 재료, 주문. 성은 이것만 쓴다
    public int Bins { get; }                   // 가게 조리대의 칸 (숲의 규칙표 Levels의 번호). 성의 키가 가게와 같게
    public CastleHardness Hardness { get; }    // 이번 방문의 어려움
    public HashSet<string> Guides { get; }     // 지금까지 본 안내의 이름. 성에서 본 것을 더하고, 돌아오면 가게가 저장한다
    public int RoundsWon { get; private set; }
    public int SandwichesFed { get; private set; }
    public bool IsOver { get; private set; }   // 졌거나 마지막 라운드까지 이겼다
    public bool Won { get; private set; }

    private CastleVisit(int slot, int day, OpenGoods goods, int bins, CastleHardness hardness, IEnumerable<string> guides)
    {
        Slot = slot;
        Day = day;
        Goods = goods;
        Bins = bins;
        Hardness = hardness;
        Guides = new HashSet<string>(guides);
    }

    // 에디터에서 Play를 다시 켜면 앞의 쪽지가 남지 않게
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Discard() => Now = null;

    public static CastleVisit Leave(int slot, int day, OpenGoods goods, int bins, CastleHardness hardness, IEnumerable<string> guides) => Now = new CastleVisit(slot, day, goods, bins, hardness, guides);

    // 라운드 하나가 끝났다. 지면 거기서 끝이다. last: 마지막 라운드였다
    public void FinishRound(int fed, bool won, bool last)
    {
        if (IsOver)
            return;
        SandwichesFed += fed;
        if (won)
            RoundsWon++;
        Won = won && last;
        IsOver = !won || last;
    }

    // 떠났던 그 가게의 그날로 돌아왔으면 결과를 적고 돈을 더하고, 그날 영업을 마친 저녁으로 만든다. 평판은 그대로다. 아니면 아무것도 바꾸지 않고 false. paid: 받은 돈
    // 한 번 받은 날은 영업을 마친 날이 되므로, 쪽지가 남아 있어도 같은 가게에 두 번 들어가지 않는다.
    public bool TryPay(int slot, ShopProgress progress, CastlePay pay, CastleSchedule schedule, int eveningMinute, out int paid)
    {
        paid = 0;
        if (!IsOver || slot != Slot || progress.Day != Day || progress.HasTraded)
            return false;
        paid = pay.For(Won, progress.Castle.BestDay);
        progress.Earn(paid);
        progress.Castle.LearnGuides(Guides);
        progress.Castle.Return(Day, Won, schedule);
        progress.FinishTrading();
        progress.Pass(Mathf.Max(0f, eveningMinute - progress.Minute));
        return true;
    }
}
