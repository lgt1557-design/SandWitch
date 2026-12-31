using System;
using UnityEngine;

// 성에서 받는 돈 (브론즈). 게임 중에 안 바뀐다. ShopDay의 Inspector에서 바꾼다.
[Serializable]
public class CastlePay
{
    [Tooltip("네 라운드를 다 이기면: 영주가 먹은 샌드위치 하나마다 (브론즈)")]
    [SerializeField, Min(0)] private int perSandwich = Coins.Silver;        // TODO(임시): 사용자가 정할 값
    [Tooltip("네 라운드를 다 이기면: 위에 더 받는 돈 (브론즈)")]
    [SerializeField, Min(0)] private int winBonus = 20 * Coins.Silver;      // TODO(임시): 사용자가 정할 값
    [Tooltip("한 번이라도 지면: 먹인 수와 상관없이 받는 푼돈 (브론즈)")]
    [SerializeField, Min(0)] private int consolation = 5 * Coins.Silver;    // TODO(임시): 사용자가 정할 값

    public int For(CastleVisit visit) => visit.Won ? winBonus + perSandwich * visit.SandwichesFed : consolation;
}

// 가게와 성(숲 씬) 사이의 쪽지: 누가(세이브 칸) 언제(며칠째) 떠나서 몇 라운드를 이기고 몇 개를 먹였나. (Docs/성_계획.md 1장)
// 메모리에만 있다. 게임을 끄면 사라지고, 가게의 저장은 떠나기 전 아침 그대로다.
// ShopDay가 떠날 때 쓰고, PlaytestRun이 라운드마다 적고, 돌아온 ShopDay가 돈으로 바꾼 뒤 지운다.
public class CastleVisit
{
    public static CastleVisit Now { get; private set; }                       // 없으면 null
    public static bool IsUnderway => Now != null && !Now.IsOver;              // 성에서 라운드를 하는 중이다. 숲 씬이 켜질 때 이것으로 성인지 안다

    public int Slot { get; }
    public int Day { get; }
    public int RoundsWon { get; private set; }
    public int SandwichesFed { get; private set; }
    public bool IsOver { get; private set; }   // 졌거나 마지막 라운드까지 이겼다
    public bool Won { get; private set; }

    private CastleVisit(int slot, int day)
    {
        Slot = slot;
        Day = day;
    }

    // 에디터에서 Play를 다시 켜면 앞의 쪽지가 남지 않게
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Discard() => Now = null;

    public static CastleVisit Leave(int slot, int day) => Now = new CastleVisit(slot, day);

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

    // 떠났던 그 가게의 그날로 돌아왔으면 돈을 더하고, 그날 영업을 마친 저녁으로 만든다. 평판은 그대로다. 아니면 아무것도 바꾸지 않고 false.
    // 한 번 받은 날은 영업을 마친 날이 되므로, 쪽지가 남아 있어도 같은 가게에 두 번 들어가지 않는다.
    public bool TryPay(int slot, ShopProgress progress, CastlePay pay, int eveningMinute)
    {
        if (!IsOver || slot != Slot || progress.Day != Day || progress.HasTraded)
            return false;
        progress.Earn(pay.For(this));
        progress.FinishTrading();
        progress.Pass(Mathf.Max(0f, eveningMinute - progress.Minute));
        return true;
    }
}
