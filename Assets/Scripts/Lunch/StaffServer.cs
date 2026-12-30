using System.Linq;
using UnityEngine;

// 서빙 직원의 몸: 바 앞에서 기다리다가, 만들어 둔 샌드위치를 하나 집어 손님의 테이블에 놓고 돌아온다. 누가 일하는지는 ShopDay가 알려 준다.
// 기다리는 자리는 이 물체의 자리다. 충돌체가 없어서 주인공을 막지 않는다. 포장은 바에서 바로 받아 가므로 나르지 않는다.
public class StaffServer : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private GuestSeats seats;
    [SerializeField] private ShopStaffRules rules;
    [Tooltip("움직이는 모형. Animator에 Run과 StandIdle이 있다")]
    [SerializeField] private Animator body;
    [Tooltip("달리는 동작에서 발이 미끄러지지 않는 빠르기(m/초). 모형의 크기까지 셈한 값")]
    [SerializeField, Min(0.1f)] private float strideSpeed = 1.1f;
    [SerializeField, Min(1f)] private float turnSpeed = 600f;                      // TODO(임시)
    [Tooltip("발에서 든 샌드위치까지. 앞이 +z")]
    [SerializeField] private Vector3 holdOffset = new Vector3(0f, 0.8f, 0.5f);     // TODO(임시): 든 자세가 없어서 앞에 띄운다

    private bool running;

    public ShopWorker Worker { get; private set; }     // 없으면 null이고 보이지 않는다
    public LunchGuest Carried { get; private set; }    // 들고 있는 샌드위치의 손님
    public Vector3 Feet => body.transform.position;
    public Vector3 Hold => body.transform.position + body.transform.rotation * holdOffset;
    public Quaternion Facing => body.transform.rotation;

    private Vector3 Home => transform.position;

    public void Assign(ShopWorker worker)
    {
        Worker = worker;
        if (Carried != null)
            run.Guests.PutBack(Carried);   // 들고 있던 것은 바에 도로 올려놓는다. 어제의 손님이면 아무 일도 없다
        Carried = null;
        running = false;
        body.transform.SetPositionAndRotation(transform.position, transform.rotation);
        body.gameObject.SetActive(worker != null);
        if (worker == null)
            return;
        body.speed = 1f;
        body.Play("StandIdle");   // 모형을 켜면 앉은 동작부터 시작한다
    }

    private void Update()
    {
        if (Worker == null)
            return;
        if (run.IsOpen && Carried == null && Feet == Home)
        {
            Carried = run.Guests.OnBar.FirstOrDefault();
            if (Carried != null)
                run.Guests.PickUp(Carried, true);
        }
        Vector3 goal = Carried != null ? SpotOf(seats.Of(Carried)) : Home;
        Walk(goal);
        if (Carried == null || Feet != goal)
            return;
        run.Serve(Carried, rules.TipOf(Worker.Kindness));
        Carried = null;
    }

    // 바를 따라 옆으로 간 다음 탁자 옆으로 내려간다. 올 때는 거꾸로다
    private void Walk(Vector3 goal)
    {
        Vector3 next = Mathf.Approximately(Feet.x, goal.x) ? goal
                     : Mathf.Approximately(Feet.z, Home.z) ? new Vector3(goal.x, Home.y, Home.z)
                     : new Vector3(Feet.x, Home.y, Home.z);
        Vector3 ahead = next - Feet;
        bool moving = ahead != Vector3.zero;
        float speed = MetersPerSecond();
        body.transform.position = Vector3.MoveTowards(Feet, next, speed * Time.deltaTime);
        body.transform.rotation = Quaternion.RotateTowards(Facing, moving ? Quaternion.LookRotation(ahead) : transform.rotation, turnSpeed * Time.deltaTime);
        if (moving == running)
            return;
        running = moving;
        body.speed = moving ? speed / strideSpeed : 1f;
        body.CrossFadeInFixedTime(moving ? "Run" : "StandIdle", 0.1f);
    }

    // 오늘 쓰는 테이블까지 다녀오는 평균 거리를 점수의 초에 맞춘다
    private float MetersPerSecond() => 2f * Enumerable.Range(0, seats.Count).Average(number => WayTo(SpotOf(seats.At(number)))) / rules.CarrySecondsOf(Worker.Speed);

    private float WayTo(Vector3 spot) => Mathf.Abs(spot.x - Home.x) + Mathf.Abs(spot.z - Home.z);

    // 샌드위치를 놓으러 서는 곳. 손님이 앉고 일어서는 쪽(way의 끝)의 맞은편이라 서로 부딪히지 않고, 바 앞에 선 포장 손님도 지나치지 않는다
    private Vector3 SpotOf(GuestSeats.Seat seat)
    {
        Vector3 guestSide = seat.way[seat.way.Length - 1].position;
        return new Vector3(2f * seat.sit.position.x - guestSide.x, Home.y, guestSide.z);
    }
}
