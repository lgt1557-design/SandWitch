using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 서빙하는 손: 조리대에서 걸어 나갈 때와 바에 다가갈 때 만들어 둔 샌드위치를 들고, 그 손님의 테이블에 다가가면 내려놓는다. 따로 누르는 키는 없다.
// 조리대로 돌아오면 들고 있던 것을 도로 올려놓는다.
public class Waiter : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private GuestSeats seats;
    [SerializeField] private PlayerMover player;
    [Tooltip("한 번에 드는 개수. 왼손, 오른손, 머리에 하나씩")]
    [SerializeField, Min(1)] private int carryLimit = 3;         // 사용자가 정함(2026-12-29)
    [Tooltip("테이블에 이만큼 다가가면 내려놓는다(m)")]
    [SerializeField, Min(0.1f)] private float reach = 2.1f;     // TODO(임시)

    [Tooltip("바 테이블. 손님 쪽에서 다가가도 만들어 둔 샌드위치를 집는다")]
    [SerializeField] private Collider bar;
    [Tooltip("바의 가장자리에 이만큼 다가가면 집는다(m)")]
    [SerializeField, Min(0.1f)] private float barReach = 1.2f;  // TODO(임시)

    private readonly List<LunchGuest> carried = new List<LunchGuest>();
    private bool wasAtCounter;

    public IReadOnlyList<LunchGuest> Carried => carried;   // 들고 있는 샌드위치의 손님. 오래 기다린 손님부터

    private void Update()
    {
        if (run.AtCounter || !run.IsOpen)
        {
            wasAtCounter = run.AtCounter;
            foreach (LunchGuest guest in carried)
                run.Guests.PutBack(guest);
            carried.Clear();
            return;
        }
        if (wasAtCounter || IsNearBar())
            foreach (LunchGuest guest in run.Guests.OnBar.Take(carryLimit - carried.Count).ToList())
            {
                run.Guests.PickUp(guest);
                carried.Add(guest);
            }
        wasAtCounter = false;

        for (int i = carried.Count - 1; i >= 0; i--)
        {
            LunchGuest guest = carried[i];
            if (player.DistanceTo(seats.Of(guest).dish.position) > reach)
                continue;
            carried.RemoveAt(i);
            run.Serve(guest);
        }
    }

    private bool IsNearBar()
    {
        Vector3 at = player.transform.position;
        return bar != null && Vector3.ProjectOnPlane(bar.ClosestPoint(at) - at, Vector3.up).magnitude <= barReach;
    }
}
