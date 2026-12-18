using System.Collections.Generic;
using System.Linq;

// 그날의 장부: 판정서를 모아 두고 리뷰와 정산 숫자를 계산한다. (기획서 4.4 리뷰 표시, 정산)
// 손님은 주문할 때 돈을 낸다. 환불은 받은 돈을 돌려주는 손실로 적는다. 탄 빵은 그대로 팔리므로 수만 센다.
public class DayLedger
{
    private readonly List<SandwichResult> results = new List<SandwichResult>();

    public IReadOnlyList<SandwichResult> Results => results;
    public int BurnedCount => results.Count(r => r.IsBurnt);
    public int MissedCustomers { get; private set; }   // 만들 수 있는 메뉴가 없어 못 받은 손님
    public int Electricity { get; }
    public int Wages { get; }   // 오늘 인건비

    public int SupplyCost { get; private set; }   // 오늘 마감에 발주한 값

    public int SoldOutRefundCount { get; private set; }   // 주문을 받은 뒤 재료가 떨어져 환불
    public int SoldOutRefundLoss { get; private set; }

    public int Sales => results.Sum(r => r.Price) + SoldOutRefundLoss;
    public int Tips => results.Sum(r => r.Tip);
    public int RefundCount => results.Count(r => r.IsRefund);
    public int RefundLoss => results.Where(r => r.IsRefund).Sum(r => r.Price);
    public int Earned => Sales + Tips - RefundLoss - SoldOutRefundLoss;   // 번 돈 (비용을 내기 전)
    public int NetProfit => Earned - Electricity - Wages - SupplyCost;
    public int TotalStars => results.Sum(r => r.TotalStars);
    public int FullStarCount => results.Count(r => r.TotalStars == SandwichResult.MaxStars);
    public float AverageStars => results.Count > 0 ? (float)results.Average(r => r.TotalStars) : 0f;

    public DayLedger(int electricity, int wages)
    {
        Electricity = electricity;
        Wages = wages;
    }

    public void Add(SandwichResult result) => results.Add(result);

    public void AddSupply(int cost) => SupplyCost += cost;

    public void AddMissedCustomer() => MissedCustomers++;

    public void AddSoldOutRefund(int price)
    {
        SoldOutRefundCount++;
        SoldOutRefundLoss += price;
    }
}
