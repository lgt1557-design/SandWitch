using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 매장의 손님들: 문으로 걸어 들어와 테이블에 앉고, 다 먹거나 지치면 걸어 나간다.
// 보여 주기만 한다. 주문과 인내심은 손님이 자리에 닿기를 기다리지 않는다.
public class LunchGuestsView : MonoBehaviour
{
    // 손님의 겉모습 하나
    [Serializable]
    public class Look
    {
        [Tooltip("어느 손님인가 (LunchRules의 id)")]
        public string id = "";
        public GameObject prefab;
        [Min(0.01f)] public float scale = 1f;
        [Tooltip("발에서 머리 위 표시까지(m)")]
        [Min(0f)] public float height = 2f;
        [Tooltip("걷는 동작과 서 있는 동작의 이름. 서 있는 동작이 없으면 걷다가 그 자세로 멈춘다")]
        public string walk = "Walk";
        public string stand = "";
        [Tooltip("앉은 자리에서 몸을 이만큼 올린다(m). 앉는 동작이 없어서, 큰 손님은 내려서 다리를 테이블에 가리고 작은 손님은 벤치 위로 올린다")]
        public float sitHeight;   // TODO(임시): 앉는 동작이 생기면 지운다
        [Tooltip("옷의 색. 여러 개면 손님마다 돌아가며 입는다. 비우면 그대로")]
        public Color[] clothes = Array.Empty<Color>();
        [Tooltip("이 손님에게서는 감출 부품의 이름")]
        public string[] without = Array.Empty<string>();
    }

    // 걸어 다니는 손님 하나. 머리 위의 표시(GuestSignView)가 읽는다
    public class Walker
    {
        internal Transform Body;
        internal Animator Moves;
        internal Look Look;
        internal readonly Queue<Vector3> Path = new Queue<Vector3>();
        internal Quaternion Facing;   // 앉았을 때 보는 쪽
        internal bool Walking;

        public LunchGuest Guest { get; internal set; }
        public bool IsLeaving { get; internal set; }
        public bool IsHappy => Guest.IsServed;   // 먹고 떠나나, 지쳐서 떠나나
        public Vector3 Head => Body.position + Vector3.up * Look.height;
    }

    [SerializeField] private LunchRun run;
    [SerializeField] private GuestSeats seats;
    [Tooltip("겉모습. 맞는 id가 없으면 맨 앞의 것")]
    [SerializeField] private List<Look> looks = new List<Look>();   // TODO(임시): 있는 캐릭터를 빌려 쓴다. 손님 모델이 정해지면 바꾼다

    [Header("문에서 통로까지, 통로에서 문까지 (앞에서부터 차례로 지난다). 통로에서 자리까지는 GuestSeats에 있다")]
    [SerializeField] private Transform[] wayIn = Array.Empty<Transform>();
    [SerializeField] private Transform[] wayOut = Array.Empty<Transform>();

    [Header("빠르기")]
    [SerializeField, Min(0.1f)] private float walkSpeed = 4.5f;     // TODO(임시)
    [Tooltip("지쳐서 떠날 때")]
    [SerializeField, Min(0.1f)] private float angrySpeed = 6f;      // TODO(임시)
    [SerializeField, Min(1f)] private float turnSpeed = 600f;       // TODO(임시)

    private readonly List<Walker> walkers = new List<Walker>();
    private MaterialPropertyBlock paint;
    private int dressed;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public IReadOnlyList<Walker> Walkers => walkers;

    private void Awake() => paint = new MaterialPropertyBlock();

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
            if (Walk(walker))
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
        GameObject body = Instantiate(look.prefab, wayIn[0].position, wayIn[0].rotation, transform);
        body.transform.localScale *= look.scale;
        var walker = new Walker
        {
            Guest = guest, Look = look, Facing = seat.sit.rotation, Body = body.transform,
            Moves = body.GetComponentInChildren<Animator>()
        };
        if (walker.Moves != null)
            walker.Moves.applyRootMotion = false;
        Dress(walker);
        foreach (Transform point in wayIn.Skip(1).Concat(seat.way))
            walker.Path.Enqueue(point.position);
        walker.Path.Enqueue(seat.sit.position + Vector3.up * look.sitHeight);
        walkers.Add(walker);
    }

    private void Dress(Walker walker)
    {
        foreach (Renderer part in walker.Body.GetComponentsInChildren<Renderer>())
            if (Array.IndexOf(walker.Look.without, part.name) >= 0)
                part.enabled = false;
        Color[] clothes = walker.Look.clothes;
        if (clothes.Length == 0)
            return;
        paint.SetColor(BaseColorId, clothes[dressed++ % clothes.Length]);
        foreach (Renderer part in walker.Body.GetComponentsInChildren<Renderer>())
            if (part.name.StartsWith("Cloth_"))
                part.SetPropertyBlock(paint);
    }

    // 길을 따라 한 걸음. 나가는 길의 끝에 닿았으면 거짓
    private bool Walk(Walker walker)
    {
        float left = (walker.IsLeaving && !walker.IsHappy ? angrySpeed : walkSpeed) * Time.deltaTime;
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
            if (way.magnitude <= step)
                walker.Path.Dequeue();
        }
        SetWalking(walker, walker.Path.Count > 0);
        walker.Body.rotation = Quaternion.RotateTowards(walker.Body.rotation, facing, turnSpeed * Time.deltaTime);
        return !walker.IsLeaving || walker.Path.Count > 0;
    }

    private static void SetWalking(Walker walker, bool on)
    {
        if (walker.Moves == null || walker.Walking == on)
            return;
        walker.Walking = on;
        if (on || walker.Look.stand != "")
            walker.Moves.CrossFadeInFixedTime(on ? walker.Look.walk : walker.Look.stand, 0.15f);
        walker.Moves.speed = on || walker.Look.stand != "" ? 1f : 0f;
    }

    private void Leave(Walker walker)
    {
        walker.IsLeaving = true;
        walker.Path.Clear();
        foreach (Transform point in seats.Of(walker.Guest).way.Reverse().Concat(wayOut))
            walker.Path.Enqueue(point.position);
    }
}
