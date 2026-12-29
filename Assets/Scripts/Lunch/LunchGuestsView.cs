using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 매장의 손님들: 문으로 걸어 들어와 테이블에 앉고, 다 먹거나 지치면 일어나 걸어 나간다.
// 보여 주기만 한다. 주문과 인내심은 손님이 자리에 닿기를 기다리지 않는다.
public class LunchGuestsView : MonoBehaviour
{
    // 손님의 겉모습 하나
    [Serializable]
    public class Look
    {
        [Tooltip("어느 손님인가 (LunchRules의 id)")]
        public string id = "";
        [Tooltip("모델. 여러 개면 손님마다 돌아가며 나온다. GuestFigure가 붙어 있으면 앉고 먹는 동작을 한다")]
        public GameObject[] prefabs = Array.Empty<GameObject>();
        [Min(0.01f)] public float scale = 1f;
        [Tooltip("발에서 머리 위 표시까지(m)")]
        [Min(0f)] public float height = 2f;
        [Header("GuestFigure가 없는 임시 모델(다람쥐, 두더지)만 쓴다")]   // TODO(임시): 두 손님의 모델이 생기면 지운다
        [Tooltip("걷는 동작의 이름. 앉으면 그 자세로 멈춘다")]
        public string walk = "Walk";
        [Tooltip("앉은 자리에서 벤치 위로 올리는 높이(m)")]
        public float sitHeight;
    }

    // 걸어 다니는 손님 하나. 머리 위의 표시(GuestSignView)가 읽는다
    public class Walker
    {
        internal Transform Body;
        internal Animator Moves;
        internal GuestFigure Figure;   // 임시 모델에는 없다
        internal Look Look;
        internal readonly Queue<Vector3> Path = new Queue<Vector3>();
        internal readonly Queue<string> Acts = new Queue<string>();   // 제자리에서 차례로 할 동작
        internal float ActUntil;       // 하고 있는 동작이 끝나는 때
        internal Quaternion Facing;    // 앉았을 때 보는 쪽
        internal bool Walking;
        internal bool Seated;
        internal bool Eating;
        internal bool Vented;          // 지쳐서 떠나며 화를 냈다

        public LunchGuest Guest { get; internal set; }
        public bool IsLeaving { get; internal set; }
        public bool IsHappy => Guest.IsServed;   // 먹고 떠나나, 지쳐서 떠나나
        public Vector3 Head => Body.position + Vector3.up * Look.height;
    }

    [SerializeField] private LunchRun run;
    [SerializeField] private GuestSeats seats;
    [Tooltip("겉모습. 맞는 id가 없으면 맨 앞의 것")]
    [SerializeField] private List<Look> looks = new List<Look>();

    [Header("문에서 통로까지, 통로에서 문까지 (앞에서부터 차례로 지난다). 통로에서 자리까지는 GuestSeats에 있다")]
    [SerializeField] private Transform[] wayIn = Array.Empty<Transform>();
    [SerializeField] private Transform[] wayOut = Array.Empty<Transform>();

    [Header("빠르기")]
    [SerializeField, Min(0.1f)] private float walkSpeed = 4.5f;     // TODO(임시)
    [Tooltip("지쳐서 떠날 때")]
    [SerializeField, Min(0.1f)] private float angrySpeed = 6f;      // TODO(임시)
    [SerializeField, Min(1f)] private float turnSpeed = 600f;       // TODO(임시)

    private readonly List<Walker> walkers = new List<Walker>();
    private int entered;   // 지금까지 들어온 손님 수(임시 모델은 빼고). 모델과 옷을 돌아가며 고른다

    public IReadOnlyList<Walker> Walkers => walkers;

    private void Update()
    {
        if (run.IsOpen)
            foreach (LunchGuest guest in run.Guests.Here)
                if (Find(guest) == null)
                    Enter(guest);
        for (int i = walkers.Count - 1; i >= 0; i--)
        {
            Walker walker = walkers[i];
            if (!walker.IsLeaving && (!run.IsOpen || !run.Guests.Here.Contains(walker.Guest)))
                Leave(walker);
            ShowMood(walker);
            if (Act(walker) || Walk(walker))
                continue;
            Destroy(walker.Body.gameObject);
            walkers.RemoveAt(i);
        }
    }

    private Walker Find(LunchGuest guest) => walkers.Find(walker => walker.Guest == guest);

    public Vector3 HeadOf(LunchGuest guest) => Find(guest)?.Head ?? seats.Of(guest).sit.position;

    private void Enter(LunchGuest guest)
    {
        Look look = looks.Find(each => each.id == guest.Who.Id) ?? looks[0];
        GuestSeats.Seat seat = seats.Of(guest);
        GameObject body = Instantiate(look.prefabs[entered % look.prefabs.Length], wayIn[0].position, wayIn[0].rotation, transform);
        body.transform.localScale *= look.scale;
        var walker = new Walker
        {
            Guest = guest, Look = look, Facing = seat.sit.rotation, Body = body.transform,
            Moves = body.GetComponentInChildren<Animator>(), Figure = body.GetComponent<GuestFigure>()
        };
        if (walker.Moves != null)
            walker.Moves.applyRootMotion = false;
        if (walker.Figure != null)
            walker.Figure.Wear(entered++ / look.prefabs.Length);   // 모델이 한 바퀴 돌 때마다 옷을 바꾼다
        foreach (Transform point in wayIn.Skip(1).Concat(seat.way))
            walker.Path.Enqueue(point.position);
        walker.Path.Enqueue(walker.Figure != null
            ? seat.sit.TransformPoint(walker.Figure.SitFrom)
            : seat.sit.position + Vector3.up * look.sitHeight);
        walkers.Add(walker);
    }

    private void ShowMood(Walker walker)
    {
        if (walker.Figure == null)
            return;
        LunchGuest guest = walker.Guest;
        if (walker.IsLeaving)
            walker.Figure.Show(walker.IsHappy ? GuestFigure.Mood.Happy : GuestFigure.Mood.Angry);
        else if (walker.Eating)
            walker.Figure.Show(GuestFigure.Mood.Eat);
        else
            walker.Figure.Show(!guest.IsServed && guest.Patience < run.UrgentPatience ? GuestFigure.Mood.Angry : GuestFigure.Mood.Normal);
    }

    // 제자리에서 하는 동작과 앉아 있기. 하는 동안은 참이고 걷지 않는다
    private bool Act(Walker walker)
    {
        if (Time.time < walker.ActUntil)
        {
            walker.Body.rotation = Quaternion.RotateTowards(walker.Body.rotation, walker.Facing, turnSpeed * Time.deltaTime);
            return true;
        }
        if (walker.Acts.Count > 0)
        {
            walker.ActUntil = Time.time + walker.Figure.Play(walker.Acts.Dequeue());
            return true;
        }
        if (!walker.Seated || walker.IsLeaving)
            return false;
        if (walker.Guest.IsServed && !walker.Eating)
        {
            walker.Eating = true;
            walker.Figure.Play(GuestFigure.SitEat);
        }
        return true;
    }

    // 길을 따라 한 걸음. 나가는 길의 끝에 닿았으면 거짓
    private bool Walk(Walker walker)
    {
        float left = SpeedOf(walker) * Time.deltaTime;
        Quaternion facing = walker.Facing;
        while (left > 0f && walker.Path.Count > 0)
        {
            Vector3 way = walker.Path.Peek() - walker.Body.position;
            Vector3 ahead = Vector3.ProjectOnPlane(way, Vector3.up);
            if (ahead != Vector3.zero)
                facing = Quaternion.LookRotation(ahead);
            float step = Mathf.Min(left, way.magnitude);
            walker.Body.position = Vector3.MoveTowards(walker.Body.position, walker.Path.Peek(), step);
            left -= step;
            if (way.magnitude > step)
                continue;
            walker.Path.Dequeue();
            if (walker.Figure == null || !walker.IsLeaving || walker.IsHappy || walker.Vented)
                continue;
            // 의자 옆으로 나온 다음에 화를 낸다. 앉았던 자리에서는 몸이 테이블에 가린다
            walker.Vented = true;
            walker.Walking = false;
            walker.Acts.Enqueue(GuestFigure.Angry);
            return true;
        }
        SetWalking(walker, walker.Path.Count > 0);
        walker.Body.rotation = Quaternion.RotateTowards(walker.Body.rotation, facing, turnSpeed * Time.deltaTime);
        if (walker.Figure != null && !walker.IsLeaving && walker.Path.Count == 0 && Quaternion.Angle(walker.Body.rotation, walker.Facing) < 1f)
        {
            walker.Seated = true;
            walker.Acts.Enqueue(GuestFigure.SitDown);   // 끝나면 저절로 앉아 있는 동작이 된다
        }
        return !walker.IsLeaving || walker.Path.Count > 0;
    }

    private float SpeedOf(Walker walker) => walker.IsLeaving && !walker.IsHappy ? angrySpeed : walkSpeed;

    private void SetWalking(Walker walker, bool on)
    {
        if (walker.Moves == null || walker.Walking == on)
            return;
        walker.Walking = on;
        if (walker.Figure == null)
        {
            if (on)
                walker.Moves.CrossFadeInFixedTime(walker.Look.walk, 0.15f);
            walker.Moves.speed = on ? 1f : 0f;
        }
        else if (on)
            walker.Figure.PlayWalk(SpeedOf(walker));
    }

    private void Leave(Walker walker)
    {
        walker.IsLeaving = true;
        walker.Walking = false;   // 나가는 빠르기로 걷는 동작을 새로 시작한다
        walker.Acts.Clear();
        if (walker.Seated)
            walker.Acts.Enqueue(GuestFigure.StandUp);
        walker.Path.Clear();
        foreach (Transform point in seats.Of(walker.Guest).way.Reverse().Concat(wayOut))
            walker.Path.Enqueue(point.position);
    }
}
