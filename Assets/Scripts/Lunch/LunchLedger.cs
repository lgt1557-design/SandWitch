using UnityEngine;

// 오늘의 장부. 주문이 끝날 때마다(받았거나 놓쳤거나) 한 줄씩 더한다. 정산의 영수증이 이것을 그대로 읽는다.
// 들어온 주문의 값 - 놓친 값 - 잘못 만든 값 + 팁 = 오늘 번 돈
public class LunchLedger
{
    public int OrderCount { get; private set; }     // 들어온 주문. 받은 것과 놓친 것 모두
    public int OrderValue { get; private set; }
    public int LostCount { get; private set; }
    public int LostValue { get; private set; }
    public int MistakeValue { get; private set; }   // 틀리거나 덜 만들어서 못 받은 값
    public int Tips { get; private set; }
    public int ShopTips { get; private set; }       // 그 가운데 가게를 넓힌 덕분에 더 받은 것. 항아리와 직원의 몫은 넣지 않는다
    public int Reputation { get; private set; }     // 오늘 쌓은 평판
    public int ShopReputation { get; private set; } // 그 가운데 가게를 고친 덕분에 더 쌓은 것
    public int Wages { get; private set; }          // 직원에게 준 시급의 합. 오늘 번 돈에서는 빼지 않는다
    public int Earned => OrderValue - LostValue - MistakeValue + Tips;

    // right: 주문대로 만든 비율(0~1), tipRate: 받은 값에 붙는 팁의 비율, shopTipRate: 그 가운데 가게 덕분인 비율. 손님이 낸 돈을 돌려준다.
    public int Serve(int price, float right, float tipRate, float shopTipRate = 0f)
    {
        int paid = Tidy(price * right);
        int tip = Tidy(paid * tipRate);
        OrderCount++;
        OrderValue += price;
        MistakeValue += price - paid;
        Tips += tip;
        ShopTips += tip - Tidy(paid * (tipRate - shopTipRate));
        return paid + tip;
    }

    // 돈은 브론즈 하나까지만 센다 (Coins)
    public static int Tidy(float amount) => Mathf.RoundToInt(amount);

    // fromShop: amount 가운데 가게 덕분인 것
    public void AddReputation(int amount, int fromShop)
    {
        Reputation += amount;
        ShopReputation += fromShop;
    }

    public void PayWages(int paid) => Wages += paid;

    public void Lose(int price)
    {
        OrderCount++;
        OrderValue += price;
        LostCount++;
        LostValue += price;
    }
}
