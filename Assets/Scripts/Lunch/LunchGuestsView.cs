using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 매장의 손님들: 문으로 걸어 들어와 테이블에 앉고, 다 먹거나 지치면 일어나 걸어 나간다. 포장 손님은 바 앞에 줄을 서서 앞사람이 떠나면 당겨 서고, 받으면 들어온 문으로 나간다.
// 손님이 다 앉거나 바 앞에 닿으면 손님 줄(GuestQueue)에 알려서 그때 주문이 들어온다. 정산은 마지막 손님이 문을 나서기를 기다리므로, 매장에 손님이 보이는지를 LunchRun에 알린다.
public class LunchGuestsView : MonoBehaviour
{
    // 손님의 겉모습 하나
    [Serializable]
    public class Look
    {
        [Tooltip("어느 손님인가 (LunchRules의 id)")]
        public string id = "";
        [Tooltip("모델. 여러 개면 이 손님이 올 때마다 돌아가며 나온다")]
        public GuestFigure[] prefabs = Array.Empty<GuestFigure>();
        [Min(0.01f)] public float scale = 1f;
        [Tooltip("발에서 머리 위 표시까지(m)")]
        [Min(0f)] public float height = 2.6f;
        [NonSerialized] internal int Entered;   // 지금까지 이 겉모습으로 들어온 수. 모델과 옷을 돌아가며 고른다
    }

    // 걸어 다니는 손님 하나. 머리 위의 표시(GuestSignView)와 발밑의 자국(FootShadowsView)이 읽는다
    public class Walker
    {
        internal GuestFigure Figure;
        internal Look Look;
        internal readonly Queue<Vector3> Path = new Queue<Vector3>();
        internal readonly Queue<string> Acts = new Queue<string>();   // 제자리에서 차례로 할 동작
        internal float ActUntil;       // 하고 있는 동작이 끝나는 때
        internal Quaternion Facing;    // 앉았을 때 보는 쪽
        internal Vector3 Beside;       // 앉기 전과 일어난 뒤에 서는 의자 옆
        internal Vector3 OnSeat;       // 앉아 있는 동안의 자리
        internal Vector3 HopFrom, HopTo;
        internal float HopStart = float.MaxValue, HopEnd = float.MaxValue;   // 뛰고 있지 않으면 MaxValue
        internal bool Walking;
        internal bool Seated;
        internal bool Standing;        // 포장 손님이 바 앞에 닿았다
        internal bool Eating;
        internal bool Vented;          // 지쳐서 떠나며 화를 냈다
        internal float Shown;          // 문에서 나타난 만큼(0~1)

        internal Transform Body => Figure.transform;
        public LunchGuest Guest { get; internal set; }
        public bool IsLeaving { get; internal set; }
        public bool IsHappy => Guest.IsServed;   // 먹고 떠나나, 지쳐서 떠나나
        public Vector3 Head => Body.position + Vector3.up * Look.height;
        public Vector3 Feet => Body.position;
        public bool IsVanishing { get; internal set; }   // 문밖에 거의 닿아 사라지는 중이다
        public bool IsSitting => Seated && !IsLeaving;
    }

    [SerializeField] private LunchRun run;
    [SerializeField] private GuestSeats seats;
    [Tooltip("겉모습. 맞는 id가 없으면 맨 앞의 것")]
    [SerializeField] private List<Look> looks = new List<Look>();

    [Header("문에서 통로까지, 통로에서 문까지 (앞에서부터 차례로 지난다). 통로에서 자리까지는 GuestSeats에 있다")]
    [SerializeField] private Transform[] wayIn = Array.Empty<Transform>();
    [SerializeField] private Transform[] wayOut = Array.Empty<Transform>();

    [Header("나타나고 사라지기. 문밖으로 나온 깔개의 바깥 끝에서")]
    [Tooltip("길의 문 자리(In_Door, Out_Door)에서 가게 쪽으로 이만큼(m) 들어온 곳. 깔개의 끝은 어느 가게 크기에서나 1.56m이고, 두 발이 깔개 위에 있게 조금 더 들어온다")]
    [SerializeField, Min(0f)] private float rugInside = 1.8f;       // TODO(임시)
    [Tooltip("스르르 나타나고 사라지는 시간(초). 걸으면서 한다")]
    [SerializeField, Min(0.01f)] private float appearSeconds = 0.25f;   // TODO(임시)

    [Header("빠르기")]
    [SerializeField, Min(0.1f)] private float walkSpeed = 3.6f;     // TODO(임시): 빨라 보여 4.5에서 낮춤(사용자, 2026-12-31)
    [Tooltip("지쳐서 떠날 때")]
    [SerializeField, Min(0.1f)] private float angrySpeed = 4.8f;    // TODO(임시)
    [SerializeField, Min(1f)] private float turnSpeed = 600f;       // TODO(임시)

    [Tooltip("앞사람이 문에서 이만큼(m) 멀어지면 다음 손님이 나타난다")]
    [SerializeField, Min(0.1f)] private float followGap = 1.1f;     // TODO(임시)

    [Tooltip("받아서 나가는 포장 손님이 들어오는 포장 손님을 비켜 걷는 만큼(m). 나가는 쪽을 보고 오른쪽(왼쪽 벽)으로 비킨다")]
    [SerializeField, Min(0f)] private float takeoutAside = 0.8f;    // TODO(임시)
    [Tooltip("나가는 포장 손님이 줄에서 뒤로 물러나 서 있는 사람들을 지나가는 만큼(m). 더 물러나면 바 쪽 탁자에 앉은 손님에게 닿는다")]
    [SerializeField, Min(0f)] private float lineAside = 0.65f;      // TODO(임시)
    [Tooltip("문을 지날 때 비키는 만큼(m). 문이 좁아서 더 비키면 문틀에 닿는다")]
    [SerializeField, Min(0f)] private float doorAside = 0.35f;      // TODO(임시)

    [Header("앉고 일어서기. 의자와 탁자 사이가 좁아서 의자 옆에서 뛰어 앉고 옆으로 뛰어내린다")]
    [Tooltip("의자 가운데에서 옆에 서는 곳까지(m)")]
    [SerializeField, Min(0f)] private float besideSeat = 1.15f;                 // TODO(임시)
    [Tooltip("앉는 동작과 일어서는 동작에서 몸이 떠 있는 동안 (동작 길이의 몇 배부터 몇 배까지)")]
    [SerializeField] private Vector2 hopTime = new Vector2(0.3f, 0.68f);

    private readonly List<Walker> walkers = new List<Walker>();

    public IReadOnlyList<Walker> Walkers => walkers;

    private void Update()
    {
        if (run.IsOpen && walkers.All(walker => Vector3.Distance(walker.Feet, Doorstep(wayIn[0])) >= followGap))   // 문 앞이 비면 한 사람씩
        {
            // 함께 온 일행은 안쪽에 앉을 사람이 앞장선다. 앞사람이 앉은 뒤를 지나가지 않게
            LunchGuest next = run.Guests.Here.Where(guest => Find(guest) == null).OrderByDescending(guest => LengthOf(seats.Of(guest))).FirstOrDefault();
            if (next != null)
                Enter(next);
        }
        for (int i = walkers.Count - 1; i >= 0; i--)
        {
            Walker walker = walkers[i];
            if (!walker.IsLeaving && (!run.IsOpen || !run.Guests.Here.Contains(walker.Guest)))
                Leave(walker);
            if (walker.Guest.IsTakeout && !walker.IsLeaving)
                MoveUp(walker);
            ShowMood(walker);
            bool stays = Act(walker) || Walk(walker);
            Reveal(walker);
            if (stays)
                continue;
            Destroy(walker.Body.gameObject);
            walkers.RemoveAt(i);
        }
        run.GuestsInside = walkers.Count > 0;
    }

    private Walker Find(LunchGuest guest) => walkers.Find(walker => walker.Guest == guest);

    public Vector3 HeadOf(LunchGuest guest) => Find(guest)?.Head ?? seats.Of(guest).sit.position;

    // 줄에서 설 자리가 바뀌었으면 거기까지 이어서 걷는다
    private void MoveUp(Walker walker)
    {
        Transform spot = seats.Of(walker.Guest).sit;
        if (walker.Beside == spot.position)
            return;
        walker.Beside = spot.position;
        walker.Facing = spot.rotation;
        walker.Path.Enqueue(spot.position);
        if (walker.Standing)
            walker.Standing = walker.Walking = false;
    }

    // 통로에서 자리까지의 길이
    private static float LengthOf(GuestSeats.Seat seat)
    {
        float length = 0f;
        for (int i = 0; i < seat.way.Length; i++)
            length += Vector3.Distance(seat.way[i].position, i + 1 < seat.way.Length ? seat.way[i + 1].position : seat.sit.position);
        return length;
    }

    private void Enter(LunchGuest guest)
    {
        Look look = looks.Find(each => each.id == guest.Who.Id) ?? looks[0];
        GuestSeats.Seat seat = seats.Of(guest);
        GuestFigure figure = Instantiate(look.prefabs[look.Entered % look.prefabs.Length], Doorstep(wayIn[0]), wayIn[0].rotation, transform);
        figure.transform.localScale *= look.scale;
        figure.Wear(look.Entered++ / look.prefabs.Length);   // 모델이 한 바퀴 돌 때마다 옷을 바꾼다
        var walker = new Walker
        {
            Guest = guest, Look = look, Figure = figure, Facing = seat.sit.rotation,
            Beside = guest.IsTakeout ? seat.sit.position : Vector3.MoveTowards(seat.sit.position, seat.way[seat.way.Length - 1].position, besideSeat),
            OnSeat = seat.sit.TransformPoint(figure.SitFrom)
        };
        foreach (Transform point in wayIn.Skip(1).Concat(seat.way))
            walker.Path.Enqueue(point.position);
        walker.Path.Enqueue(walker.Beside);
        walkers.Add(walker);
    }

    // 그 문의 깔개 바깥 끝. 문은 가게 크기마다 옮겨진다
    private Vector3 Doorstep(Transform door) => door.position + Vector3.forward * rugInside;

    // 들어오며 나타나고, 나가는 길의 끝에 닿으며 사라진다
    private void Reveal(Walker walker)
    {
        walker.Shown = Mathf.MoveTowards(walker.Shown, 1f, Time.deltaTime / appearSeconds);
        float left = walker.IsLeaving && walker.Path.Count <= 1
            ? walker.Path.Sum(end => Vector3.Distance(walker.Feet, end)) / (SpeedOf(walker) * appearSeconds)
            : 1f;
        walker.IsVanishing = left < 1f;
        walker.Figure.Reveal(Mathf.Min(walker.Shown, left), walker.Look.height);
    }

    private void ShowMood(Walker walker)
    {
        LunchGuest guest = walker.Guest;
        if (walker.IsLeaving)
            walker.Figure.Show(walker.IsHappy ? GuestFigure.Mood.Happy : GuestFigure.Mood.Angry);
        else if (walker.Eating)
            walker.Figure.Show(GuestFigure.Mood.Eat);
        else if (guest.IsFull)
            walker.Figure.Show(GuestFigure.Mood.Happy);
        else
            walker.Figure.Show(!guest.IsServed && guest.Patience < run.UrgentPatience ? GuestFigure.Mood.Angry : GuestFigure.Mood.Normal);
    }

    // 제자리에서 하는 동작과 앉아 있기. 하는 동안은 참이고 걷지 않는다
    private bool Act(Walker walker)
    {
        Hop(walker);
        if (Time.time < walker.ActUntil)
        {
            walker.Body.rotation = Quaternion.RotateTowards(walker.Body.rotation, walker.Facing, turnSpeed * Time.deltaTime);
            return true;
        }
        if (walker.Acts.Count > 0)
        {
            string act = walker.Acts.Dequeue();
            float length = walker.Figure.Play(act);
            walker.ActUntil = Time.time + length;
            if (act == GuestFigure.SitDown || act == GuestFigure.StandUp)
            {
                walker.HopFrom = walker.Body.position;
                walker.HopTo = act == GuestFigure.SitDown ? walker.OnSeat : walker.Beside;
                walker.HopStart = Time.time + length * hopTime.x;
                walker.HopEnd = Time.time + length * hopTime.y;
            }
            return true;
        }
        if (!walker.Seated || walker.IsLeaving)
            return false;
        run.Guests.Arrive(walker.Guest);   // 앉는 동작까지 끝났다
        bool eating = walker.Guest.IsServed && !walker.Guest.IsFull;   // 다 먹었으면 일행을 앉아서 기다린다
        if (walker.Eating != eating)
        {
            walker.Eating = eating;
            walker.Figure.Play(eating ? GuestFigure.SitEat : GuestFigure.SitIdle);
        }
        return true;
    }

    // 의자 옆과 앉는 자리 사이를 옮겨 간다. 위로 뜨는 것은 동작에 들어 있다
    private void Hop(Walker walker)
    {
        if (Time.time < walker.HopStart)
            return;
        walker.Body.position = Vector3.Lerp(walker.HopFrom, walker.HopTo, Mathf.InverseLerp(walker.HopStart, walker.HopEnd, Time.time));
        if (Time.time >= walker.HopEnd)
            walker.HopStart = walker.HopEnd = float.MaxValue;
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
            if (!walker.IsLeaving || walker.IsHappy || walker.Vented)
                continue;
            // 통로로 나온 다음에 화를 낸다. 앉았던 자리에서는 몸이 테이블에 가린다
            walker.Vented = true;
            walker.Walking = false;
            walker.Acts.Enqueue(GuestFigure.Angry);
            return true;
        }
        if (!walker.Walking && walker.Path.Count > 0)
        {
            walker.Walking = true;
            walker.Figure.PlayWalk(SpeedOf(walker));
        }
        walker.Body.rotation = Quaternion.RotateTowards(walker.Body.rotation, facing, turnSpeed * Time.deltaTime);
        if (walker.Guest.IsTakeout && !walker.IsLeaving && walker.Path.Count == 0 && !walker.Standing)
        {
            walker.Standing = true;
            run.Guests.Arrive(walker.Guest);
            walker.Figure.Play(GuestFigure.Idle);
        }
        else if (!walker.Guest.IsTakeout && !walker.IsLeaving && walker.Path.Count == 0 && Quaternion.Angle(walker.Body.rotation, walker.Facing) < 1f)
        {
            walker.Seated = true;
            walker.Acts.Enqueue(GuestFigure.SitDown);   // 끝나면 저절로 앉아 있는 동작이 된다
        }
        return !walker.IsLeaving || walker.Path.Count > 0;
    }

    private float SpeedOf(Walker walker) => walker.IsLeaving && !walker.IsHappy ? angrySpeed : walkSpeed;

    private void Leave(Walker walker)
    {
        walker.IsLeaving = true;
        walker.Walking = false;   // 나가는 빠르기로 걷는 동작을 새로 시작한다
        walker.Acts.Clear();
        if (walker.Seated)
            walker.Acts.Enqueue(GuestFigure.StandUp);
        walker.Path.Clear();
        Transform[] way = seats.Of(walker.Guest).way;
        if (walker.Guest.IsTakeout)
        {
            // 줄에서 한 걸음 물러나 뒤에 선 사람들을 지나고, 들어온 길의 옆으로 나간다. 통로까지는 넓게 비키고, 문에 닿기 전에 문틀에 걸리지 않을 만큼 모인다
            Vector3 corner = way[way.Length - 1].position, aisle = way[0].position, door = wayIn[0].position;
            Vector3 right = Vector3.Cross(Vector3.up, aisle - corner).normalized;
            Vector3 back = (aisle - corner).normalized * lineAside;
            walker.Path.Enqueue(walker.Body.position + back);
            walker.Path.Enqueue(corner + right * takeoutAside + back);
            walker.Path.Enqueue(aisle + right * takeoutAside);
            walker.Path.Enqueue(Vector3.Lerp(wayIn[wayIn.Length - 1].position, door, 0.2f) + right * doorAside);
            walker.Path.Enqueue(Doorstep(wayIn[0]) + right * doorAside);
            return;
        }
        foreach (Transform point in way.Reverse().Concat(wayOut.SkipLast(1)))
            walker.Path.Enqueue(point.position);
        walker.Path.Enqueue(Doorstep(wayOut[wayOut.Length - 1]));
    }
}
