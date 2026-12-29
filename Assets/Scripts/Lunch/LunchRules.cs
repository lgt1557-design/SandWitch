using System.Collections.Generic;
using UnityEngine;

// 점심 영업의 규칙표. 게임 중에 안 바뀐다. (Docs/가게_초안.md)
[CreateAssetMenu(menuName = "SandWitch/Lunch Rules")]
public class LunchRules : ScriptableObject
{
    [Tooltip("통에 놓을 재료, 메뉴, 주문의 수치는 스테이지 방식에서 쓰던 표를 그대로 읽는다")]
    [SerializeField] private PlaytestRules kitchen;
    [Tooltip("주문의 종류를 몇 개씩 섞어서 내는가와 그림들. 칸 수(bins)도 여기서 정한다")]
    [SerializeField] private EndlessRound orders;

    [Header("영업과 돈")]
    [Tooltip("문을 열어 두는 시간(초). 끝나면 새 손님은 안 오고, 줄을 선 손님까지만 받는다")]
    [SerializeField, Min(1f)] private float openSeconds = 180f;
    [Tooltip("메뉴와 재료에 적힌 값(원) 얼마가 게임의 돈 1인가 (게임데이터 8장 F1)")]
    [SerializeField, Min(1)] private int priceUnit = 10;
    [Tooltip("팁의 최대 비율. 남은 인내심에 비례한다: 인내심이 절반 남았으면 이것의 절반")]
    [SerializeField, Range(0f, 1f)] private float maxTip = 0.5f;   // TODO(임시)

    [Header("손님")]
    [Tooltip("가게에 한 번에 있을 수 있는 손님")]
    [SerializeField, Min(1)] private int maxGuests = 3;            // TODO(임시)
    [Tooltip("자리가 있을 때 다음 손님이 올 때까지(초)")]
    [SerializeField, Min(0f)] private float arriveSeconds = 1.5f;  // TODO(임시)
    [Tooltip("줄을 선 때부터 떠날 때까지(초). 모두 같아서 늘 맨 앞 손님이 가장 급하다")]
    [SerializeField, Min(1f)] private float patienceSeconds = 22f; // 사용자가 해 보고 정함(2026-12-29). 샌드위치 하나에 6초인 사용자가 세 번째로 받을 때 1/4쯤 남는다
    [Tooltip("인내심이 이만큼 아래로 남으면 급하다고 보여 준다")]
    [SerializeField, Range(0f, 1f)] private float urgentPatience = 0.35f;  // TODO(임시)
    [Tooltip("손님이 떠난 바로 뒤, 치던 손이 다음 주문에 없는 키를 눌러도 흘려보내는 시간(초)")]
    [SerializeField, Min(0f)] private float forgiveSeconds = 0.6f; // TODO(임시)
    [Tooltip("주문의 종류마다 찾아오는 손님. 맡은 손님이 없는 종류는 아래의 기본 손님이 온다")]
    [SerializeField] private List<OrderGuest> guests = new List<OrderGuest>();
    [SerializeField] private OrderGuest regular = new OrderGuest("regular", 0f);

    public PlaytestRules Kitchen => kitchen;
    public EndlessRound Orders => orders;
    public PlaytestLevel Level => kitchen.Levels[orders.Bins];
    public float OpenSeconds => openSeconds;
    public int PriceUnit => priceUnit;
    public float MaxTip => maxTip;
    public int MaxGuests => maxGuests;
    public float ArriveSeconds => arriveSeconds;
    public float PatienceSeconds => patienceSeconds;
    public float UrgentPatience => urgentPatience;
    public float ForgiveSeconds => forgiveSeconds;
    public OrderGuest GuestFor(int stage) => guests.Find(guest => guest.Orders(stage)) ?? regular;
}
