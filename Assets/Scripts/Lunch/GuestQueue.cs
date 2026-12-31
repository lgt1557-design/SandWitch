using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 가게에 있는 손님들. 빈 테이블에 앉은 뒤에 주문하고, 누가 주문을 맡아 만들어 주는지 여기에 적는다. 받으면 먹고 일어난다. 내가 만들 것이 없어 한가하면 포장 손님이 온다. 일반 C# 클래스(게임 중에 바뀌는 값).
public class GuestQueue
{
    private readonly LunchRules rules;
    private readonly int seatCount;
    private readonly List<LunchGuest> here = new List<LunchGuest>();
    private readonly List<LunchGuest> waiting = new List<LunchGuest>();
    private readonly List<LunchGuest> ready = new List<LunchGuest>();
    private LunchOrders orders;
    private float untilNext;
    private float quiet;   // 내가 만들 주문이 없은 지(초). 직원이 맡은 것은 세지 않는다
    private bool doorOpen;
    private float takeoutAfter;

    public IReadOnlyList<LunchGuest> Here => here;         // 가게에 있는 모두. 먹고 있는 손님과 포장 손님까지
    public IReadOnlyList<LunchGuest> Waiting => waiting;   // 주문한 손님 가운데 샌드위치가 아직 만들어지지 않은 손님. 주문한 순서대로
    public IReadOnlyList<LunchGuest> Ready => ready;       // 만들었지만 아직 가져다주지 않은 손님
    public IEnumerable<LunchGuest> OnBar => ready.Where(guest => !guest.IsCarried);   // 그 가운데 아무도 들고 있지 않은 것. 오래된 것부터
    public int CameCount { get; private set; }             // 지금까지 들어온 손님 수
    public LunchGuest Mine => waiting.Find(guest => guest.Maker == OrderMaker.Me);           // 내가 맡은 주문의 손님. 한 번에 하나다
    public LunchGuest Unclaimed => waiting.Find(guest => guest.Maker == OrderMaker.None);    // 아무도 맡지 않은 가장 오래된 주문의 손님

    // 조리 직원이 맡을 가장 오래된 주문의 손님. 포장은 주인공이 한가할 때 하라고 오는 것이라, 주인공이 조리대에 있으면 맡지 않는다
    public LunchGuest NextForCook(bool atCounter) => waiting.Find(guest => guest.Maker == OrderMaker.None && !(atCounter && guest.IsTakeout));

    public GuestQueue(LunchRules rules, int seatCount)
    {
        this.rules = rules;
        this.seatCount = Mathf.Min(seatCount, rules.MaxGuests);
    }

    // 문을 연다. 첫 손님은 바로 온다. stock: 손님은 여기 있는 재료로만 시킨다. kinds: 오늘 들어오는 주문의 종류. takeoutAfter: 내가 만들 주문이 이만큼(초) 없었으면 포장 손님이 온다. 0이면 오지 않는다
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
        quiet = waiting.Any(guest => guest.Maker != OrderMaker.Staff) ? 0f : quiet + deltaTime;
        if (atCounter && takeoutAfter > 0f && quiet >= takeoutAfter && !here.Any(guest => guest.IsTakeout && !guest.HasOrdered))   // 걸어오는 동안 또 부르지 않는다
            WelcomeTakeout();
    }

    // 손님이 자리에 앉았다. 포장 손님은 바 앞에 닿았다. 걷는 것은 LunchGuestsView가 보므로 거기서 알려 준다. 이때 주문이 들어온다
    public void Arrive(LunchGuest guest)
    {
        if (guest.HasArrived || !here.Contains(guest))
            return;
        guest.Arrive();
        PlaceOrder(guest);
    }

    private void PlaceOrder(LunchGuest guest)
    {
        guest.PlaceOrder();
        if (guest.IsBread)   // 만들 것이 없으니 바로 가져다줄 수 있다
        {
            guest.Finish(1f);
            ready.Add(guest);
        }
        else
            waiting.Add(guest);
    }

    // 문을 닫는다. 새 손님은 안 오고, 이미 들어온 손님은 그대로 앉아서 주문하고 기다린다.
    public void CloseDoor() => doorOpen = false;

    // 주문을 맡는다, 다 만들지 않고 놓는다
    public void Claim(LunchGuest guest, OrderMaker maker) => guest.SetMaker(maker);
    public void PutDown(LunchGuest guest) => guest.SetMaker(OrderMaker.None);

    // 손님이 기다리다 지쳐 나간다
    public void Leave(LunchGuest guest)
    {
        waiting.Remove(guest);
        here.Remove(guest);
    }

    // 손님의 샌드위치가 다 만들어졌다. right: 주문대로 만든 비율(0~1)
    public void Finish(LunchGuest guest, float right)
    {
        waiting.Remove(guest);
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
        untilNext = rules.ArriveSeconds;
    }

    private void WelcomeTakeout()
    {
        quiet = 0f;
        LunchGuest guest = orders.NextTakeout();
        if (guest == null)
            return;
        here.Add(guest);
        CameCount++;
    }
}
