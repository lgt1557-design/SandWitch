using System.Collections.Generic;

// 손님 줄. 온 순서대로 서고, 맨 앞 손님만 주문을 말한다. 일반 C# 클래스(게임 중에 바뀌는 값).
public class GuestQueue
{
    private readonly LunchRules rules;
    private readonly LunchOrders orders;
    private readonly List<LunchGuest> waiting = new List<LunchGuest>();
    private float untilNext;
    private bool doorClosed;

    public IReadOnlyList<LunchGuest> Waiting => waiting;
    public LunchGuest Front => waiting.Count > 0 ? waiting[0] : null;

    // 문을 열 때 첫 손님은 이미 와 있다.
    public GuestQueue(LunchRules rules)
    {
        this.rules = rules;
        orders = new LunchOrders(rules);
        Welcome();
    }

    public void Tick(float deltaTime)
    {
        foreach (LunchGuest guest in waiting)
            guest.Wait(deltaTime);
        if (doorClosed || waiting.Count >= rules.MaxGuests)
            return;
        untilNext -= deltaTime;
        if (untilNext <= 0f)
            Welcome();
    }

    // 문을 닫는다. 새 손님은 안 오고, 이미 선 손님은 그대로 기다린다.
    public void CloseDoor() => doorClosed = true;

    // 맨 앞 손님이 줄에서 나간다: 샌드위치를 받았거나, 기다리다 지쳤거나.
    public LunchGuest ReleaseFront()
    {
        LunchGuest guest = Front;
        waiting.RemoveAt(0);
        return guest;
    }

    private void Welcome()
    {
        waiting.Add(orders.Next());
        untilNext = rules.ArriveSeconds;
    }
}
