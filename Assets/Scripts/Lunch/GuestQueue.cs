using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 가게에 있는 손님들. 빈 테이블에 앉아 온 순서대로 주문이 만들어지고, 받으면 먹고 일어난다. 만들 것이 없어 한가하면 포장 손님이 온다. 일반 C# 클래스(게임 중에 바뀌는 값).
public class GuestQueue
{
    private readonly LunchRules rules;
    private readonly int seatCount;
    private readonly List<LunchGuest> here = new List<LunchGuest>();
    private readonly List<LunchGuest> waiting = new List<LunchGuest>();
    private readonly List<LunchGuest> ready = new List<LunchGuest>();
    private LunchOrders orders;
    private float untilNext;
    private float quiet;   // 만들 주문이 없은 지(초)
    private bool doorOpen;
    private float takeoutAfter;

    public IReadOnlyList<LunchGuest> Here => here;         // 가게에 있는 모두. 먹고 있는 손님과 포장 손님까지
    public IReadOnlyList<LunchGuest> Waiting => waiting;   // 샌드위치가 아직 만들어지지 않은 손님
    public IReadOnlyList<LunchGuest> Ready => ready;       // 만들었지만 아직 가져다주지 않은 손님
    public IEnumerable<LunchGuest> OnBar => ready.Where(guest => !guest.IsCarried);   // 그 가운데 아무도 들고 있지 않은 것. 오래된 것부터
    public int CameCount { get; private set; }             // 지금까지 들어온 손님 수
    public LunchGuest Front => waiting.Count > 0 ? waiting[0] : null;

    public GuestQueue(LunchRules rules, int seatCount)
    {
        this.rules = rules;
        this.seatCount = Mathf.Min(seatCount, rules.MaxGuests);
    }

    // 문을 연다. 첫 손님은 바로 온다. stock: 손님은 여기 있는 재료로만 시킨다. kinds: 오늘 들어오는 주문의 종류. takeoutAfter: 만들 주문이 이만큼(초) 없었으면 포장 손님이 온다. 0이면 오지 않는다
    public void OpenDoor(LunchStock stock, IEnumerable<ShopStep> kinds, OpenGoods open, float takeoutAfter)
    {
        this.takeoutAfter = takeoutAfter;
        orders = new LunchOrders(rules, stock, kinds, open);
        doorOpen = true;
        Welcome();
    }

    // 영업 중에 새 메뉴가 열렸다. 문을 열기 전이면 할 일이 없다
    public void SetOpen(OpenGoods open) => orders?.SetOpen(open);

    // atCounter: 주인공이 조리대에 서 있다. 나르거나 썰거나 마을에 간 동안에는 포장 손님이 오지 않는다
    public void Tick(float deltaTime, bool atCounter)
    {
        foreach (LunchGuest guest in here)
            guest.Tick(deltaTime);
        here.RemoveAll(guest => guest.IsFull);
        if (!doorOpen)
            return;
        if (here.Count(guest => !guest.IsTakeout) < seatCount)
        {
            untilNext -= deltaTime;
            if (untilNext <= 0f)
                Welcome();
        }
        quiet = waiting.Count > 0 ? 0f : quiet + deltaTime;
        if (atCounter && takeoutAfter > 0f && quiet >= takeoutAfter)
            WelcomeTakeout();
    }

    // 문을 닫는다. 새 손님은 안 오고, 이미 앉은 손님은 그대로 기다린다.
    public void CloseDoor() => doorOpen = false;

    // 맨 앞 손님이 기다리다 지쳐 나간다.
    public LunchGuest ReleaseFront()
    {
        LunchGuest guest = Front;
        waiting.RemoveAt(0);
        here.Remove(guest);
        return guest;
    }

    // 맨 앞 손님의 샌드위치가 다 만들어졌다. right: 주문대로 만든 비율(0~1)
    public void FinishFront(float right)
    {
        LunchGuest guest = Front;
        waiting.RemoveAt(0);
        guest.Finish(right);
        ready.Add(guest);
    }

    // 만들어 둔 샌드위치를 집었다, 도로 올려놓았다
    public void PickUp(LunchGuest guest, bool byStaff = false) => guest.PickUp(byStaff);
    public void PutBack(LunchGuest guest) => guest.PutBack();

    public void Serve(LunchGuest guest)
    {
        ready.Remove(guest);
        guest.Serve();
    }

    private void Welcome()
    {
        List<int> free = Enumerable.Range(0, seatCount).Where(seat => here.All(guest => guest.Seat != seat)).ToList();
        LunchGuest guest = orders.Next(free[Random.Range(0, free.Count)]);
        here.Add(guest);
        CameCount++;
        if (guest.IsBread)   // 만들 것이 없으니 바로 가져다줄 수 있다
        {
            guest.Finish(1f);
            ready.Add(guest);
        }
        else
            waiting.Add(guest);
        untilNext = rules.ArriveSeconds;
    }

    private void WelcomeTakeout()
    {
        quiet = 0f;
        LunchGuest guest = orders.NextTakeout();
        if (guest == null)
            return;
        here.Add(guest);
        waiting.Add(guest);
        CameCount++;
    }
}
