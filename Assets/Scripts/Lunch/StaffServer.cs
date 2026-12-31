using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 서빙 직원의 몸: 바 앞에서 기다리다가, 만들어 둔 샌드위치를 숙련도만큼(하나부터 셋까지) 집어 손님의 테이블마다 놓고 돌아온다. 나를 것이 없으면 바닥의 쓰레기를 치운다. 누가 일하고 언제 오고 가는지는 ShopDay가 알려 준다.
// 기다리는 자리는 이 물체의 자리다. 충돌체가 없어서 주인공을 막지 않는다. 포장은 바에서 바로 받아 가므로 나르지 않는다.
public class StaffServer : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private GuestSeats seats;
    [SerializeField] private ShopStaffRules rules;
    [Tooltip("움직이는 모형. Animator에 Run과 StandIdle이 있다")]
    [SerializeField] private Animator body;
    [SerializeField] private StaffColors colors = new StaffColors();
    [Tooltip("달리는 동작에서 발이 미끄러지지 않는 빠르기(m/초). 모형의 크기까지 셈한 값")]
    [SerializeField, Min(0.1f)] private float strideSpeed = 1.1f;
    [SerializeField, Min(1f)] private float turnSpeed = 600f;                      // TODO(임시)
    [Tooltip("발에서 든 샌드위치까지. 앞이 +z")]
    [SerializeField] private Vector3 holdOffset = new Vector3(0f, 0.8f, 0.5f);     // TODO(임시): 든 자세가 없어서 앞에 띄운다

    [Tooltip("여러 개를 들면 위로 쌓는 간격(m)")]
    [SerializeField, Min(0f)] private float stackHeight = 0.18f;                   // TODO(임시)

    [Tooltip("놓으러 서는 곳이 손님이 앉으려고 서는 줄에서 떨어진 만큼(m)")]
    [SerializeField, Min(0f)] private float guestClearance = 0.9f;                 // TODO(임시)

    [Tooltip("문을 열면 걸어 들어오고 영업이 끝나면 걸어 나가는 길")]
    [SerializeField] private StaffCommute commute = new StaffCommute();

    [Tooltip("바닥의 쓰레기. 비어 있으면 치우지 않는다 (메뉴 Sandwich > 직원의 새 일을 씬에 넣기)")]
    [SerializeField] private ShopLitter litter;

    private ShopLitter.Piece cleaning;   // 치우러 가거나 치우고 있는 것. 없으면 null
    private float cleaned;               // 그 앞에 서서 치운 지(초)
    private readonly List<LunchGuest> carried = new List<LunchGuest>();   // 놓을 차례대로
    private bool running;
    private bool backHome;     // 나가기 전에 제자리로 돌아왔다. 문까지의 길은 제자리에서 시작한다
    private float walkSpeed;   // 걷는 빠르기(m/초). 테이블과 직원이 하루 동안 그대로라 Assign에서 한 번만 잰다

    public ShopWorker Assigned { get; private set; }   // 오늘 이 자리에서 일하는 직원. 아직 안 왔거나 돌아갔어도 있다
    public ShopWorker Worker => commute.IsSeen ? Assigned : null;   // 가게에 나와 있는 직원. 없으면 null이고 보이지 않는다
    public bool IsComing => commute.Place == StaffPlace.Coming;
    public LunchGuest Carried => carried.FirstOrDefault();   // 들고 있는 샌드위치의 손님. 여럿이면 다음에 놓을 손님
    public bool Holds(LunchGuest guest) => carried.Contains(guest);
    public Vector3 HoldOf(LunchGuest guest) => Hold + Vector3.up * (stackHeight * carried.IndexOf(guest));   // 그 손님의 것이 있는 자리
    public Vector3 Feet => body.transform.position;
    public Vector3 Hold => body.transform.position + body.transform.rotation * holdOffset;
    public Quaternion Facing => body.transform.rotation;

    private Vector3 Home => transform.position;

    // 오늘 일할 직원을 정한다. 몸은 Come을 부를 때 나타난다
    public void Assign(ShopWorker worker)
    {
        Assigned = worker;
        commute.Reset();
        foreach (LunchGuest guest in carried)
            run.Guests.PutBack(guest);   // 들고 있던 것은 바에 도로 올려놓는다. 어제의 손님이면 아무 일도 없다
        carried.Clear();
        StopCleaning();
        running = false;
        body.transform.SetPositionAndRotation(transform.position, transform.rotation);
        body.gameObject.SetActive(false);
        if (worker == null)
            return;
        walkSpeed = MetersPerSecond();
        colors.Wear(body, worker.Color);
    }

    // 문을 열었다. 문에서 걸어 들어온다
    public void Come()
    {
        if (Assigned == null)
            return;
        commute.Come(body.transform, transform);
        running = false;
    }

    // 영업이 끝났다. 걸어 나간다. 손님이 모두 나간 뒤라 들고 있는 것은 없다
    public void GoHome()
    {
        StopCleaning();
        backHome = commute.Place != StaffPlace.AtWork;
        commute.Leave();
        ShowBody();   // 길이 없으면 바로 사라진다
    }

    // 문과 자리 사이를 걷는다
    private void Commute()
    {
        if (commute.Place == StaffPlace.Leaving && !backHome)
        {
            Walk(Home);
            backHome = Feet == Home;
            return;
        }
        commute.Walk(body.transform, Home);
        ShowBody();
        if (body.gameObject.activeSelf)
            Run(commute.Place != StaffPlace.AtWork, commute.MoveRate);
    }

    // 모형을 켜면 앉은 동작부터 시작하므로 켤 때마다 선 동작으로 바꾼다
    private void ShowBody()
    {
        if (body.gameObject.activeSelf == commute.IsSeen)
            return;
        body.gameObject.SetActive(commute.IsSeen);
        running = false;
        if (!commute.IsSeen)
            return;
        body.speed = 1f;
        body.Play("StandIdle");
    }

    private void Update()
    {
        if (Assigned == null || commute.Place == StaffPlace.Away)
            return;
        ShowBody();   // 길이 없으면 자리에 바로 나타난다
        if (commute.Place != StaffPlace.AtWork)
        {
            Commute();
            return;
        }
        if (run.IsOpen && Carried == null && Feet == Home)
            PickUp();
        if (Carried == null && Clean())
            return;
        Vector3 goal = Carried != null ? SpotOf(seats.At(Carried.Table)) : Home;
        Walk(goal);
        if (Carried != null && Feet == goal)
            PutDownHere();
    }

    // 한가하면 쓰레기를 치운다. 바에 나를 것이 생기면 바로 그만두고 돌아간다. 치우는 동안은 참
    private bool Clean()
    {
        if (cleaning != null && (!litter.Has(cleaning) || run.Guests.OnBar.Any()))   // 주인공이 먼저 치웠거나 나를 것이 생겼다
            StopCleaning();
        if (cleaning == null && litter != null && run.IsOpen && !run.Guests.OnBar.Any())
            cleaning = litter.ClaimFor(this);
        if (cleaning == null)
            return false;
        Walk(cleaning.Stand);
        if (Feet != cleaning.Stand)
            return true;
        Vector3 toLitter = cleaning.At - Feet;
        if (toLitter != Vector3.zero)
            body.transform.rotation = Quaternion.RotateTowards(Facing, Quaternion.LookRotation(toLitter), 2f * turnSpeed * Time.deltaTime);   // Walk가 바 쪽으로 돌리는 것보다 빨리
        cleaned += Time.deltaTime;
        if (cleaned < rules.CleanSecondsOf(Worker))
            return true;
        litter.Clean(cleaning);
        cleaning = null;
        cleaned = 0f;
        rules.Practice(Worker, StaffWork.Clean);
        return true;
    }

    private void StopCleaning()
    {
        if (cleaning != null)
            litter.Release(cleaning);
        cleaning = null;
        cleaned = 0f;
    }

    // 바에 있는 것을 오래된 것부터 들 수 있는 만큼 든다
    private void PickUp()
    {
        foreach (LunchGuest guest in run.Guests.OnBar.Take(rules.CarryLimitOf(Worker)).ToList())
        {
            run.Guests.PickUp(guest, true);
            carried.Add(guest);
        }
    }

    // 이 자리에서 놓을 수 있는 것을 모두 놓는다. 마주 앉은 두 손님의 것은 한꺼번에 놓는다
    private void PutDownHere()
    {
        int table = Carried.Table;
        foreach (LunchGuest guest in carried.Where(guest => guest.Table == table).ToList())
        {
            carried.Remove(guest);
            run.Serve(guest, rules.TipOf(Worker));
            rules.Practice(Worker, StaffWork.Carry);
        }
    }

    // 바를 따라 옆으로 간 다음 탁자 옆으로 내려간다. 올 때는 거꾸로다
    private void Walk(Vector3 goal)
    {
        Vector3 next = Mathf.Approximately(Feet.x, goal.x) ? goal
                     : Mathf.Approximately(Feet.z, Home.z) ? new Vector3(goal.x, Home.y, Home.z)
                     : new Vector3(Feet.x, Home.y, Home.z);
        Vector3 ahead = next - Feet;
        bool moving = ahead != Vector3.zero;
        body.transform.position = Vector3.MoveTowards(Feet, next, walkSpeed * Time.deltaTime);
        body.transform.rotation = Quaternion.RotateTowards(Facing, moving ? Quaternion.LookRotation(ahead) : transform.rotation, turnSpeed * Time.deltaTime);
        Run(moving, walkSpeed / strideSpeed);
    }

    // 달리는 동작과 서 있는 동작을 바꾼다. rate: 달리는 동작의 빠르기 배율
    private void Run(bool moving, float rate)
    {
        body.speed = moving ? rate : 1f;
        if (moving == running)
            return;
        running = moving;
        body.CrossFadeInFixedTime(moving ? "Run" : "StandIdle", 0.1f);
    }

    // 오늘 쓰는 테이블까지 다녀오는 평균 거리를 점수의 초에 맞춘다
    private float MetersPerSecond() => 2f * Enumerable.Range(0, seats.Count).Average(number => WayTo(SpotOf(seats.At(number)))) / rules.CarrySecondsOf(Assigned);

    private float WayTo(Vector3 spot) => Mathf.Abs(spot.x - Home.x) + Mathf.Abs(spot.z - Home.z);

    // 샌드위치를 놓으러 서는 곳. 마주 앉은 두 손님의 것을 같은 곳에서 놓는다. seat는 바 쪽의 자리. 손님이 앉고 일어서는 쪽의 맞은편, 옆 탁자와의 사이다. 바 앞에 선 포장 손님은 지나치지 않는다.
    // 그 사이는 옆자리 손님이 드나드는 곳이라, 두 줄 사이의 통로에서 더 먼 쪽(바 쪽 줄은 바 쪽, 문 쪽 줄은 문 쪽)으로 비켜 선다.
    // 맨 오른쪽 자리는 옆 탁자가 없고 나가는 손님들이 지나는 곳이라, 왼쪽 사이에 선다.
    private Vector3 SpotOf(GuestSeats.Seat seat)
    {
        Vector3 sit = seat.sit.position;
        float lastGap = Enumerable.Range(0, seats.Count).Max(number => GuestSide(seats.At(number)).x);
        float fromAisle = Mathf.Sign(sit.z - seat.way[0].position.z);
        return new Vector3(Mathf.Min(2f * sit.x - GuestSide(seat).x, lastGap), Home.y, sit.z + fromAisle * guestClearance);
    }

    public float LaneOf(int table) => SpotOf(seats.At(table)).x;   // 이 테이블에 갈 때 지나는 탁자 사이의 줄(x)

    private static Vector3 GuestSide(GuestSeats.Seat seat) => seat.way[seat.way.Length - 1].position;
}
