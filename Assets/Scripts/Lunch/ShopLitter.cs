using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// 가게 바닥의 쓰레기: 먹고 간 자리의 둘레에 가끔 떨어지고, 남아 있는 만큼 팁이 조금 깎인다. 영업이 끝나면 모두 없어진다. (Docs/제출전_작업.md 1장)
// 어디에 있고 누가 치우러 가는지만 안다. 치우는 것은 서빙 직원(StaffServer)과 주인공(ShopChores)이 한다. 충돌체가 없어서 아무도 막지 않는다.
[DefaultExecutionOrder(12)]   // LunchRun(10)이 떠난 손님을 뺀 뒤에 본다
public class ShopLitter : MonoBehaviour
{
    // 떨어져 있는 것 하나
    public class Piece
    {
        internal GameObject Body;
        internal StaffServer Cleaner;                 // 치우러 가는 직원. 없으면 null
        public Vector3 At { get; internal set; }
        public Vector3 Stand { get; internal set; }   // 직원이 치우려고 서는 곳. 탁자 사이의 줄이다
    }

    [SerializeField] private LunchRun run;
    [SerializeField] private GuestSeats seats;
    [Tooltip("탁자의 어느 쪽 사이가 다닐 수 있는 줄인지 묻는다. 아무나 하나면 된다")]
    [SerializeField] private StaffServer guide;
    [Tooltip("쓰레기의 모양들. 꺼 둔 채로 두고 베껴 쓴다")]
    [SerializeField] private GameObject[] shapes = Array.Empty<GameObject>();   // TODO(임시): 기본 도형

    [Header("얼마나 떨어지나")]
    [Tooltip("먹고 간 손님 한 명이 흘리고 갈 확률. 붐비는 시간과 한가한 시간")]
    [SerializeField, Range(0f, 1f)] private float busyChance = 0.3f;    // TODO(임시)
    [SerializeField, Range(0f, 1f)] private float quietChance = 0.6f;   // TODO(임시)
    [Tooltip("바닥에 이만큼까지만 놓인다")]
    [SerializeField, Min(0)] private int limit = 8;                     // TODO(임시)
    [Tooltip("탁자 사이의 줄에서 옆(x)으로, 접시에서 앞뒤(z)로 흩어지는 만큼(m)")]
    [SerializeField] private Vector2 scatter = new Vector2(0.45f, 1.2f);   // TODO(임시)

    [Header("팁")]
    [Tooltip("하나마다 팁의 비율에서 빼는 만큼과 모두 합쳐서 빼는 한도")]
    [SerializeField, Min(0f)] private float tipLoss = 0.02f;            // TODO(임시)
    [SerializeField, Min(0f)] private float tipLossLimit = 0.1f;        // TODO(임시)

    private readonly List<Piece> pieces = new List<Piece>();
    private readonly HashSet<LunchGuest> eaters = new HashSet<LunchGuest>();   // 앉아서 받은 손님. 가게에서 나가면 흘리고 갈 수 있다

    public IReadOnlyList<Piece> Pieces => pieces;
    public bool Has(Piece piece) => pieces.Contains(piece);

    public event Action<Vector3> Swept;   // 하나를 치웠다. 그 자리

    private void Update()
    {
        if (!run.IsOpen)
        {
            Clear();
            return;
        }
        foreach (LunchGuest gone in eaters.Where(guest => !run.Guests.Here.Contains(guest)).ToList())
        {
            eaters.Remove(gone);
            if (pieces.Count < limit && shapes.Length > 0 && Random.value < (run.IsBusy ? busyChance : quietChance))
                Drop(gone.Table);
        }
        foreach (LunchGuest guest in run.Guests.Here)
            if (guest.IsServed && !guest.IsTakeout)
                eaters.Add(guest);
    }

    private void Drop(int table)
    {
        float lane = guide.LaneOf(table), floor = guide.transform.position.y;
        float z = seats.At(table).dish.position.z + Random.Range(-scatter.y, scatter.y);
        var piece = new Piece { At = new Vector3(lane + Random.Range(-scatter.x, scatter.x), floor, z), Stand = new Vector3(lane, floor, z) };
        piece.Body = Instantiate(shapes[Random.Range(0, shapes.Length)], piece.At, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
        piece.Body.SetActive(true);
        pieces.Add(piece);
        TellTips();
    }

    // 치우러 갈 것 가운데 가장 가까운 것을 맡긴다. 다른 직원이 가는 것은 뺀다. 없으면 null
    public Piece ClaimFor(StaffServer cleaner)
    {
        Piece nearest = pieces.Where(piece => piece.Cleaner == null).OrderBy(piece => (piece.Stand - cleaner.Feet).sqrMagnitude).FirstOrDefault();
        if (nearest != null)
            nearest.Cleaner = cleaner;
        return nearest;
    }

    // 가다가 그만두었다. 다른 직원이 치울 수 있다
    public void Release(Piece piece) => piece.Cleaner = null;

    public void Clean(Piece piece)
    {
        if (!pieces.Remove(piece))
            return;
        Destroy(piece.Body);
        TellTips();
        Swept?.Invoke(piece.At);
    }

    private void Clear()
    {
        eaters.Clear();
        if (pieces.Count == 0)
            return;
        foreach (Piece piece in pieces)
            Destroy(piece.Body);
        pieces.Clear();
        TellTips();
    }

    private void TellTips() => run.LitterTipLoss = Mathf.Min(tipLossLimit, pieces.Count * tipLoss);
}
