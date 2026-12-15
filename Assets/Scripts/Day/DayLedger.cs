using System.Collections.Generic;
using System.Linq;

// 그날의 장부: 판정서를 모아 두고 리뷰와 정산 숫자를 계산한다. (기획서 4.4 리뷰 표시, 정산)
// 손님은 주문할 때 돈을 낸다. 환불과 탄 빵은 받은 돈을 돌려주는 손실로 적는다.
// TODO(발주 단계): 발주 비용. TODO(직원 단계): 인건비.
public class DayLedger
{
    private readonly List<SandwichResult> results = new List<SandwichResult>();
    private int burnedLoss;

    public IReadOnlyList<SandwichResult> Results => results;
    public int BurnedCount { get; private set; }
    public int Electricity { get; }

    public int Sales => results.Sum(r => r.Price) + burnedLoss;
    public int Tips => results.Sum(r => r.Tip);
    public int RefundCount => results.Count(r => r.IsRefund);
    public int RefundLoss => results.Where(r => r.IsRefund).Sum(r => r.Price);
    public int BurnedLoss => burnedLoss;
    public int NetProfit => Sales + Tips - RefundLoss - BurnedLoss - Electricity;
    public float AverageStars => results.Count > 0 ? (float)results.Average(r => r.TotalStars) : 0f;

    public DayLedger(int electricity)
    {
        Electricity = electricity;
    }

    public void Add(SandwichResult result) => results.Add(result);

    public void AddBurned(int price)
    {
        BurnedCount++;
        burnedLoss += price;
    }
}
