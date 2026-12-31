using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 서빙하는 손: 조리대에서 나와 바 가까이에서 E를 누르면 만들어 둔 샌드위치를 한 번에 들고, 그 손님의 테이블에 다가가면 저절로 내려놓는다.
// 저절로 들지 않는다: 썰러 가거나 마을에 갈 때 들고 가면 직원이 그것을 나르지 못한다. 조리대에 선 동안 E는 재료 키다.
// 조리대로 돌아오면 들고 있던 것을 도로 올려놓는다.
public class Waiter : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private GuestSeats seats;
    [SerializeField] private PlayerMover player;
    [Tooltip("테이블에 이만큼 다가가면 내려놓는다(m)")]
    [SerializeField, Min(0.1f)] private float reach = 2.1f;     // TODO(임시)

    [Tooltip("바 테이블. 어느 쪽에서 다가가도 만들어 둔 샌드위치를 들 수 있다")]
    [SerializeField] private Collider bar;
    [Tooltip("바의 가장자리에 이만큼 다가가면 E로 들 수 있다(m)")]
    [SerializeField, Min(0.1f)] private float barReach = 1.6f;  // TODO(임시): 조리대에서 옆으로 막 나온 자리(1.21m)에서도 들 수 있게

    [Tooltip("든 자세")]
    [SerializeField] private CarryPose pose;

    private readonly List<LunchGuest> carried = new List<LunchGuest>();

    public IReadOnlyList<LunchGuest> Carried => carried;   // 들고 있는 샌드위치의 손님. 오래 기다린 손님부터

    public int CarryLimit => Mathf.Max(1, Mathf.RoundToInt(run.SkillOf(ShopSkill.Carry)));   // 지금 한 번에 드는 개수. 하나에서 시작해 스킬로 셋까지 는다: 왼손, 오른손, 머리

    // "E를 눌러 들기"를 띄울 자리. 지금 들 수 없으면 null
    public Transform HintSpot => run.IsOpen && !run.AtCounter && !player.Held && carried.Count < CarryLimit && run.Guests.OnBar.Any() && IsNearBar() ? player.transform : null;

    private void Update()
    {
        Carry();
        pose.Count = carried.Count;
    }

    private void Carry()
    {
        if (run.AtCounter || !run.IsOpen)
        {
            foreach (LunchGuest guest in carried)
                run.Guests.PutBack(guest);
            carried.Clear();
            return;
        }
        if (HintSpot != null && Time.timeScale > 0f && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            foreach (LunchGuest guest in run.Guests.OnBar.Take(CarryLimit - carried.Count).ToList())
            {
                run.Guests.PickUp(guest);
                carried.Add(guest);
            }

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
