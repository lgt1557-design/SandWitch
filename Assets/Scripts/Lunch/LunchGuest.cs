using UnityEngine;

// 가게에 온 손님 하나와 그 손님이 시킬 샌드위치. 주문은 줄을 설 때 정해지고, 인내심도 그때부터 닳는다.
public class LunchGuest
{
    private readonly float patienceSeconds;
    private float waited;

    public OrderGuest Who { get; }
    public SandwichRecipe Recipe { get; }
    public OrderShape Order { get; }
    public int Price { get; }   // 주문대로 만들었을 때 내는 돈. 팁은 따로
    public float Patience => Mathf.Clamp01(1f - waited / patienceSeconds);   // 남은 인내심. 1에서 0으로
    public bool IsFedUp => waited >= patienceSeconds;

    public LunchGuest(OrderGuest who, SandwichRecipe recipe, OrderShape order, int price, float patienceSeconds)
    {
        Who = who;
        Recipe = recipe;
        Order = order;
        Price = price;
        this.patienceSeconds = patienceSeconds;
    }

    public void Wait(float seconds) => waited += seconds;
}
