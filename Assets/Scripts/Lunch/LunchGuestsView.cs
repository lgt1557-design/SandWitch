using System;
using System.Collections.Generic;
using UnityEngine;

// 매장의 손님들: 문으로 걸어 들어와 조리대 앞에 줄을 서고, 받거나 지치면 걸어 나간다.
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
        [Tooltip("걷는 동작과 서 있는 동작의 이름. 서 있는 동작이 없으면 걷다가 그 자세로 멈춘다")]
        public string walk = "Walk";
        public string stand = "";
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
        internal int Spot;
        internal bool Walking;

        public LunchGuest Guest { get; internal set; }
        public bool IsLeaving { get; internal set; }
        public bool IsHappy { get; internal set; }   // 받고 떠나나, 지쳐서 떠나나
        public Vector3 Head => Body.position + Vector3.up * HeadHeight;
        internal float HeadHeight;
    }

    [SerializeField] private LunchRun run;
    [Tooltip("겉모습. 맞는 id가 없으면 맨 앞의 것")]
    [SerializeField] private List<Look> looks = new List<Look>();   // TODO(임시): 있는 캐릭터를 빌려 쓴다. 손님 모델이 정해지면 바꾼다
    [Tooltip("머리 위 표시를 띄우는 높이(m)")]
    [SerializeField, Min(0f)] private float headHeight = 2f;        // TODO(임시)

    [Header("길 (앞에서부터 차례로 지난다)")]
    [SerializeField] private Transform[] wayIn = Array.Empty<Transform>();
    [Tooltip("줄을 서는 자리. 맨 앞부터. 선 손님은 이 자리의 앞쪽을 본다")]
    [SerializeField] private Transform[] spots = Array.Empty<Transform>();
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

    private void Start()
    {
        run.Served += OnServed;
        run.GaveUp += OnGaveUp;
    }

    private void OnDestroy()
    {
        if (run == null)
            return;
        run.Served -= OnServed;
        run.GaveUp -= OnGaveUp;
    }

    private void Update()
    {
        IReadOnlyList<LunchGuest> waiting = run.Guests.Waiting;
        for (int i = 0; i < waiting.Count; i++)
        {
            Walker walker = Find(waiting[i]) ?? Enter(waiting[i], i);
            if (walker.Spot == i)
                continue;
            walker.Spot = i;
            if (walker.Path.Count <= 1)   // 아직 문에서 오는 중이면 마지막 자리만 바꾼다
                walker.Path.Clear();
            else
                DropLast(walker.Path);
            walker.Path.Enqueue(SpotAt(i).position);
        }
        for (int i = walkers.Count - 1; i >= 0; i--)
            if (!Walk(walkers[i]))
            {
                Destroy(walkers[i].Body.gameObject);
                walkers.RemoveAt(i);
            }
    }

    private Walker Find(LunchGuest guest) => walkers.Find(walker => walker.Guest == guest);

    private Transform SpotAt(int index) => spots[Mathf.Min(index, spots.Length - 1)];

    private Walker Enter(LunchGuest guest, int spot)
    {
        Look look = looks.Find(each => each.id == guest.Who.Id) ?? looks[0];
        GameObject body = Instantiate(look.prefab, wayIn[0].position, wayIn[0].rotation, transform);
        body.transform.localScale *= look.scale;
        var walker = new Walker
        {
            Guest = guest, Look = look, Spot = spot, Body = body.transform,
            Moves = body.GetComponentInChildren<Animator>(), HeadHeight = headHeight
        };
        if (walker.Moves != null)
            walker.Moves.applyRootMotion = false;
        Dress(walker);
        for (int i = 1; i < wayIn.Length; i++)
            walker.Path.Enqueue(wayIn[i].position);
        walker.Path.Enqueue(SpotAt(spot).position);
        walkers.Add(walker);
        return walker;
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
        Quaternion facing = SpotAt(walker.Spot).rotation;
        while (left > 0f && walker.Path.Count > 0)
        {
            Vector3 way = walker.Path.Peek() - walker.Body.position;
            if (way != Vector3.zero)
                facing = Quaternion.LookRotation(way);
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

    private void OnServed(LunchGuest guest) => Leave(guest, true);
    private void OnGaveUp(LunchGuest guest) => Leave(guest, false);

    private void Leave(LunchGuest guest, bool happy)
    {
        Walker walker = Find(guest) ?? Enter(guest, 0);   // 방금 온 손님이라 아직 그리지 않았으면 여기서 세운다
        walker.IsLeaving = true;
        walker.IsHappy = happy;
        walker.Path.Clear();
        foreach (Transform point in wayOut)
            walker.Path.Enqueue(point.position);
    }

    private static void DropLast(Queue<Vector3> path)
    {
        int keep = path.Count - 1;
        for (int i = 0; i <= keep; i++)
        {
            Vector3 point = path.Dequeue();
            if (i < keep)
                path.Enqueue(point);
        }
    }
}
