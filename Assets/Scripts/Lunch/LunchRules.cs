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
    [Tooltip("문을 열어 두는 시간(초). 끝나면 새 손님은 안 오고, 앉은 손님까지만 받는다")]
    [SerializeField, Min(1f)] private float openSeconds = 180f;
    [Tooltip("메뉴와 재료에 적힌 값(원) 얼마가 게임의 돈 1인가 (게임데이터 8장 F1)")]
    [SerializeField, Min(1)] private int priceUnit = 10;
    [Tooltip("팁의 최대 비율. 남은 인내심에 비례한다: 인내심이 절반 남았으면 이것의 절반")]
    [SerializeField, Range(0f, 1f)] private float maxTip = 0.5f;   // TODO(임시)

    [Header("손님")]
    [Tooltip("가게에 한 번에 있을 수 있는 손님. 매장의 자리(GuestSeats)보다 많으면 자리만큼만 온다")]
    [SerializeField, Min(1)] private int maxGuests = 6;            // TODO(임시)
    [Tooltip("자리가 있을 때 다음 손님이 올 때까지(초). 문을 연 직후와 닫을 무렵. 그 사이는 고르게 빨라진다")]
    [SerializeField, Min(0f)] private float arriveSeconds = 6f;    // TODO(임시): 사용자가 이대로 시작하자고 함(2026-12-29)
    [SerializeField, Min(0f)] private float arriveSecondsLate = 3f; // TODO(임시): 위와 같음
    [Tooltip("들어온 때부터 떠날 때까지(초). 모두 같아서 늘 먼저 온 손님이 가장 급하다. 샌드위치가 만들어지면 떠나지 않고 팁만 준다")]
    [SerializeField, Min(1f)] private float patienceSeconds = 40f; // TODO(임시): 줄을 서던 때는 22초였다. 서빙이 들어가 늘림(2026-12-29)
    [Tooltip("받은 뒤 먹고 일어날 때까지(초)")]
    [SerializeField, Min(0.1f)] private float eatSeconds = 8f;     // TODO(임시): 위와 같음
    [Tooltip("인내심이 이만큼 아래로 남으면 급하다고 보여 준다")]
    [SerializeField, Range(0f, 1f)] private float urgentPatience = 0.35f;  // TODO(임시)
    [Tooltip("손님이 떠난 바로 뒤, 치던 손이 다음 주문에 없는 키를 눌러도 흘려보내는 시간(초)")]
    [SerializeField, Min(0f)] private float forgiveSeconds = 0.6f; // TODO(임시)
    [Tooltip("주문의 종류마다 찾아오는 손님. 맡은 손님이 없는 종류는 아래의 기본 손님이 온다")]
    [SerializeField] private List<OrderGuest> guests = new List<OrderGuest>();
    [SerializeField] private OrderGuest regular = new OrderGuest("regular", 0f);

    [Header("재료 준비")]
    [Tooltip("덩어리 하나를 써는 시간(초). 그동안 주인공은 다른 일을 못 한다")]
    [SerializeField, Min(0.1f)] private float sliceSeconds = 4f;    // TODO(임시)
    [Tooltip("덩어리 하나에서 나오는 장 수")]
    [SerializeField, Min(1)] private int slicesPerChunk = 30;       // TODO(임시)
    [Tooltip("썬 것이 이만큼 이하이면 모자라다고 보여 주고, Space가 함께 썬다")]
    [SerializeField, Min(0)] private int lowSlices = 20;            // TODO(임시)
    [Tooltip("덩어리의 값: 거기서 나온 재료를 모두 팔았을 때의 값에 대한 비율")]
    [SerializeField, Range(0f, 1f)] private float chunkPriceRate = 1f / 3f;   // TODO(임시)
    [Tooltip("첫날 재료마다 가지고 있는 덩어리와 썬 것. 합쳐서 하루치가 되게")]
    [SerializeField, Min(0)] private int firstChunks = 1;           // TODO(임시)
    [SerializeField, Min(0)] private int firstSlices = 30;          // TODO(임시)
    [Tooltip("만들 수 있는 주문이 하나도 없을 때 나가는 물과 빵의 값")]
    [SerializeField, Min(0)] private int breadPrice = 100;          // TODO(임시)

    public PlaytestRules Kitchen => kitchen;
    public EndlessRound Orders => orders;
    public PlaytestLevel Level => kitchen.Levels[orders.Bins];
    public float OpenSeconds => openSeconds;
    public int PriceUnit => priceUnit;
    public float MaxTip => maxTip;
    public int MaxGuests => maxGuests;
    public float ArriveSecondsAt(float dayPart) => Mathf.Lerp(arriveSeconds, arriveSecondsLate, dayPart);
    public float PatienceSeconds => patienceSeconds;
    public float EatSeconds => eatSeconds;
    public float UrgentPatience => urgentPatience;
    public float ForgiveSeconds => forgiveSeconds;
    public float SliceSeconds => sliceSeconds;
    public int SlicesPerChunk => slicesPerChunk;
    public int LowSlices => lowSlices;
    public int FirstChunks => firstChunks;
    public int FirstSlices => firstSlices;
    public int BreadPrice => breadPrice;
    public int ChunkPriceOf(IngredientData item) => LunchLedger.Tidy((float)item.Price * slicesPerChunk * chunkPriceRate / priceUnit);
    public OrderGuest Regular => regular;
    public OrderGuest GuestFor(int stage) => guests.Find(guest => guest.Orders(stage)) ?? regular;
}
