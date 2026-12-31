using UnityEngine;

// 손님의 주문을 만드는 사람
public enum OrderMaker { None, Me, Staff }

// 가게에 온 손님 하나와 그 손님이 시킬 샌드위치. 무엇을 시킬지는 들어올 때 정해지지만, 자리에 앉거나 바에 닿은 뒤에 주문한다. 인내심은 주문한 때부터 받을 때까지 닳는다.
public class LunchGuest
{
    private readonly float patienceSeconds;
    private readonly float eatSeconds;
    private float waited;
    private float ate;

    public OrderGuest Who { get; }
    public int Table { get; }        // 몇 번째 테이블에 앉나. 같은 테이블의 손님은 함께 온 일행이다. 포장 손님은 -1
    public bool IsAcross { get; }    // 일행의 맞은편 자리에 앉는다. 화면에 등을 보이는 쪽이다
    public bool IsTakeout => Table < 0;   // 앉지 않고 바 앞에 서 있다가, 다 만들면 바로 받아 간다
    public int LinePlace { get; private set; }   // 포장 손님이 바 앞의 줄에서 몇 번째인가. 맨 앞이 0. 앞사람이 떠나면 GuestQueue가 당긴다
    public SandwichRecipe Recipe { get; }   // 물과 빵이면 비어 있다
    public OrderShape Order { get; }        // 위와 같음
    public bool IsBread => Order == null;   // 재료가 없어서 물과 빵을 받는다. 만들 것이 없고 팁도 없다
    public int Price { get; }   // 주문대로 만들었을 때 내는 돈. 팁은 따로
    public bool HasArrived { get; private set; }   // 자리에 앉았다. 포장 손님은 바 앞에 닿았다
    public bool HasOrdered { get; private set; }   // 주문했다. 그전에는 주문서, 막대, 조리 직원, 나르기의 대상이 아니다. GuestQueue가 적는다
    public OrderMaker Maker { get; private set; }   // 누가 주문을 맡았나. GuestQueue가 적고 다른 곳은 읽기만 한다
    public bool IsMade { get; private set; }     // 샌드위치가 다 만들어졌다. 이때부터는 지쳐도 떠나지 않고 팁만 준다
    public float Right { get; private set; }     // 주문대로 만든 비율(0~1)
    public bool IsCarried { get; private set; }  // 누가 들고 오는 중이다. 나와 직원이 같은 것을 집지 않게 GuestQueue가 적는다
    public bool IsWithStaff { get; private set; }   // 직원이 들고 있거나 직원이 가져다주었다
    public bool IsServed { get; private set; }   // 받아서 먹고 있다
    public float Patience => Mathf.Clamp01(1f - waited / patienceSeconds);   // 남은 인내심. 1에서 0으로
    public bool IsFedUp => !IsMade && Maker != OrderMaker.Staff && waited >= patienceSeconds;   // 직원이 만들고 있으면 떠나지 않는다
    public float Eaten => Mathf.Clamp01(ate / eatSeconds);   // 먹은 만큼. 0에서 1로
    public bool IsFull => IsServed && ate >= eatSeconds;     // 다 먹었다. 함께 온 일행은 둘 다 먹으면 일어난다. 포장 손님은 집어 들었다

    public LunchGuest(OrderGuest who, int table, bool isAcross, SandwichRecipe recipe, OrderShape order, int price, float patienceSeconds, float eatSeconds)
    {
        Who = who;
        Table = table;
        IsAcross = isAcross;
        Recipe = recipe;
        Order = order;
        Price = price;
        this.patienceSeconds = patienceSeconds;
        this.eatSeconds = eatSeconds;
    }

    public void Tick(float seconds)
    {
        if (IsServed)
            ate += seconds;
        else if (HasOrdered)
            waited += seconds;
    }

    public void MoveTo(int linePlace) => LinePlace = linePlace;
    public void Arrive() => HasArrived = true;
    public void PlaceOrder() => HasOrdered = true;
    public void SetMaker(OrderMaker maker) => Maker = maker;

    public void Finish(float right)
    {
        IsMade = true;
        Right = right;
    }

    public void PickUp(bool byStaff)
    {
        IsCarried = true;
        IsWithStaff = byStaff;
    }

    public void PutBack() => IsCarried = IsWithStaff = false;
    public void Serve() => IsServed = true;
}
