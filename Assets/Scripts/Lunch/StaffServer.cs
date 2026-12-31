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
    [SerializeField] private StaffColors colors = new StaffColors();
    [Tooltip("달리는 동작에서 발이 미끄러지지 않는 빠르기(m/초). 모형의 크기까지 셈한 값")]
    [SerializeField, Min(0.1f)] private float strideSpeed = 1.1f;
    [SerializeField, Min(1f)] private float turnSpeed = 600f;                      // TODO(임시)
    [Tooltip("발에서 든 샌드위치까지. 앞이 +z")]
    [SerializeField] private Vector3 holdOffset = new Vector3(0f, 0.8f, 0.5f);     // TODO(임시): 든 자세가 없어서 앞에 띄운다

    [Tooltip("놓으러 서는 곳이 손님이 앉으려고 서는 줄에서 떨어진 만큼(m)")]
    [SerializeField, Min(0f)] private float guestClearance = 0.9f;                 // TODO(임시)

    private bool running;
    private float walkSpeed;   // 걷는 빠르기(m/초). 테이블과 직원이 하루 동안 그대로라 Assign에서 한 번만 잰다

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
        walkSpeed = MetersPerSecond();
        colors.Wear(body, worker.Color);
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
        Vector3 goal = Carried != null ? SpotOf(seats.At(Carried.Table)) : Home;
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
        body.transform.position = Vector3.MoveTowards(Feet, next, walkSpeed * Time.deltaTime);
        body.transform.rotation = Quaternion.RotateTowards(Facing, moving ? Quaternion.LookRotation(ahead) : transform.rotation, turnSpeed * Time.deltaTime);
        if (moving == running)
            return;
        running = moving;
        body.speed = moving ? walkSpeed / strideSpeed : 1f;
        body.CrossFadeInFixedTime(moving ? "Run" : "StandIdle", 0.1f);
    }

    // 오늘 쓰는 테이블까지 다녀오는 평균 거리를 점수의 초에 맞춘다
    private float MetersPerSecond() => 2f * Enumerable.Range(0, seats.Count).Average(number => WayTo(SpotOf(seats.At(number)))) / rules.CarrySecondsOf(Worker.Speed);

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

    private static Vector3 GuestSide(GuestSeats.Seat seat) => seat.way[seat.way.Length - 1].position;
}
