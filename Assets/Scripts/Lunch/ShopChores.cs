using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 영업 중에 가게에서 E로 하는 잔일: 조리 직원의 뒤나 옆에서 누르면 만들기와 재료 준비를 바꾼다. (Docs/제출전_작업.md 1장)
// 문, 도마, 바의 샌드위치(Waiter)와 겹치면 그쪽이 먼저다. 안내 글은 ShopChoresView가 보여 준다.
[DefaultExecutionOrder(-5)]   // Waiter보다 먼저 본다: 뒤에 보면 같은 E로 샌드위치를 들고 직원의 일까지 바꾼다
public class ShopChores : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private PlayerMover player;
    [SerializeField] private Waiter waiter;
    [SerializeField] private VillageTrip trip;
    [Tooltip("주인공의 도마 하나. 나머지는 여기서 찾는다. 도마 앞에서 E는 재료 키다")]
    [SerializeField] private CuttingBoard board;
    [SerializeField] private StaffCook[] cooks = Array.Empty<StaffCook>();
    [Tooltip("조리 직원에게 이만큼 다가오면 일을 바꿀 수 있다(m)")]
    [SerializeField, Min(0.1f)] private float cookReach = 1.7f;   // TODO(임시)

    public StaffCook CookHere { get; private set; }   // 지금 E로 일을 바꿀 수 있는 조리 직원. 없으면 null

    private bool IsFree => Time.timeScale > 0f && run.IsOpen && !run.AtCounter && !run.HandsBusy && !player.Held && !trip.IsOut && trip.DoorHere == null
                        && waiter.HintSpot == null && (board == null || board.Here == null);

    private void Update()
    {
        bool free = IsFree;
        CookHere = free ? cooks.Where(IsBeside).OrderBy(cook => player.DistanceTo(cook.Feet)).FirstOrDefault() : null;
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            return;
        if (CookHere != null)
            CookHere.SwitchDuty();
    }

    // 바 너머에서는 아니다: 샌드위치를 들려고 누른 E가 직원의 일을 바꾸지 않게
    private bool IsBeside(StaffCook cook) =>
        cook.IsAtWork && player.DistanceTo(cook.Feet) <= cookReach && Vector3.Dot(player.transform.position - cook.Feet, cook.transform.forward) <= 0f;
}
