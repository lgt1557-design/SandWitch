using System;
using System.Collections.Generic;
using UnityEngine;

// 제조 라인 전체: [고기 구역 대기열] → [오븐] → [야채 구역 대기열] → [포장 대기열] → 완성·판정. (기획서 4.3 제조 라인)
// 대기열과 오븐을 갖고, 시간을 흘려 오븐을 돌리고, 완성된 샌드위치를 판정한다.
// 누가 만드는지(플레이어, 직원)는 모른다. 만드는 쪽은 작업 자리(MakingStation)로 대기열에서 꺼내 간다.
public class MakingLine : MonoBehaviour
{
    [SerializeField] private MakingRules rules;
    [Tooltip("플레이테스트(기획서 3.3) 순수 타이핑 모드: 오븐 없이 고기 구역에서 바로 야채 구역으로 보낸다")]
    [SerializeField] private bool skipOven;

    [Header("TODO(임시): MakingTest 씬의 테스트 주문. 비워 두면 주문은 밖(DayController)에서만 들어온다")]
    [SerializeField] private List<SandwichRecipe> testMenu = new List<SandwichRecipe>();
    [SerializeField] private SideMenu testSides;
    [Tooltip("고기 구역 대기열을 항상 이 수만큼 채워 둔다 (구현 중 결정 2026-12-14)")]
    [SerializeField, Min(0)] private int testKeepOrders = 5;

    private readonly List<Sandwich> burnedThisFrame = new List<Sandwich>();
    private int nextOrderNumber = 1;

    public MakingRules Rules => rules;
    public SandwichQueue MeatQueue { get; private set; }
    public Oven Oven { get; private set; }
    public SandwichQueue VegetableQueue { get; private set; }
    public SandwichQueue PackagingQueue { get; private set; }
    public SandwichResult LastResult { get; private set; }
    public int BurnedCount { get; private set; }

    public event Action<SandwichResult> SandwichCompleted;
    public event Action<Sandwich> SandwichBurned;

    private void Awake()
    {
        MeatQueue = new SandwichQueue("고기 구역", rules.MeatQueueLimit);
        Oven = new Oven(rules.OvenCapacity, rules.BakeSeconds, rules.HoldSeconds);
        VegetableQueue = new SandwichQueue("야채 구역", rules.VegetableQueueLimit);
        PackagingQueue = new SandwichQueue("포장 구역", rules.PackagingQueueLimit);
    }

    private void Update()
    {
        FillTestOrders();

        burnedThisFrame.Clear();
        Oven.Tick(Time.deltaTime, VegetableQueue, burnedThisFrame);
        foreach (Sandwich burned in burnedThisFrame)
        {
            BurnedCount++;
            Debug.LogWarning($"[제조 라인] #{burned.Order.Number} 빵이 탔습니다 (그대로 팔고 별이 깎임)");
            SandwichBurned?.Invoke(burned);
        }
    }

    // 새 날: 줄과 오븐을 비우고 주문 번호를 1번부터 센다.
    public void StartNewDay()
    {
        MeatQueue.Clear();
        Oven.Clear();
        VegetableQueue.Clear();
        PackagingQueue.Clear();
        nextOrderNumber = 1;
        BurnedCount = 0;
        LastResult = null;
    }

    // 키오스크 주문: 고기 구역 대기열에 새 주문을 넣는다. 꽉 찼으면 false.
    // soldOutWishes: 손님이 원했지만 품절이라 못 받은 것. shape: 주문 난이도 단계(없으면 0단계, 레시피대로).
    public bool TryAddOrder(SandwichRecipe recipe, IReadOnlyList<IngredientData> sides, IReadOnlyList<string> soldOutWishes,
                            out int orderNumber, OrderShape shape = null)
    {
        orderNumber = 0;
        if (MeatQueue.IsFull)
            return false;
        orderNumber = nextOrderNumber++;
        return MeatQueue.TryEnqueue(new Sandwich(new SandwichOrder(orderNumber, recipe, sides, Time.time, soldOutWishes, shape)));
    }

    // 아직 아무도 맡지 않은 주문을 줄에서 뺀다 (재료가 떨어져 취소).
    public void CancelOrder(Sandwich sandwich)
    {
        MeatQueue.Remove(sandwich);
        VegetableQueue.Remove(sandwich);
        PackagingQueue.Remove(sandwich);
    }

    // 이미 받은 주문을 모두 끝내려면 앞으로 통에서 더 꺼내야 하는 양. (품절 계산용)
    // 지나온 구역의 재료와 지금 예약해 둔 재료는 통에서 이미 빠졌으므로 세지 않는다.
    public int PledgedOf(IngredientData ingredient)
    {
        int total = 0;
        for (ZoneType at = ZoneType.Meat; at <= ingredient.Zone; at++)   // ZoneType은 라인 순서대로다
            foreach (Sandwich sandwich in QueueOf(at).Items)
                if (sandwich.ReservedZone == null || sandwich.ReservedZone.Type != ingredient.Zone)
                    total += sandwich.Order.AmountOf(ingredient);

        if (ingredient.Zone != ZoneType.Meat)
            foreach (OvenSlot slot in Oven.Slots)
                total += slot.Sandwich.Order.AmountOf(ingredient);
        return total;
    }

    // 지금 구역의 대기열. 확정한 샌드위치를 받을 다음 칸이 꽉 찼는지 판단할 때도 쓴다.
    public SandwichQueue QueueOf(ZoneType zone) => zone switch
    {
        ZoneType.Meat => MeatQueue,
        ZoneType.Vegetable => VegetableQueue,
        _ => PackagingQueue
    };

    // 이 구역에서 Enter로 내보낼 수 있는가. 안 되면 이유 (기획서 4.3 대기열 한도와 막힘)
    public bool CanSendOn(ZoneType zone, Sandwich sandwich, out string blockedReason)
    {
        blockedReason = null;
        if (zone == ZoneType.Meat && !skipOven && Oven.IsFull)
        {
            blockedReason = "대기열 포화 상태 (오븐이 꽉 찼어요)";
            return false;
        }
        if (zone == ZoneType.Vegetable && NeedsPackaging(sandwich) && PackagingQueue.IsFull)
        {
            blockedReason = "포장 대기열이 포화 상태예요!";
            return false;
        }
        return true;
    }

    // 싸고 담는 일은 자동이다. 사이드가 없으면 포장 구역에서 할 일이 없으므로 들르지 않는다. (기획서 4.3 포장)
    private static bool NeedsPackaging(Sandwich sandwich) => sandwich.Order.Sides.Count > 0;

    // 포장을 기다리는 동안 사이드가 품절로 모두 빠진 주문은 더 할 일이 없으므로 바로 완성한다.
    public void FinishIfNothingToPack(Sandwich sandwich)
    {
        if (!NeedsPackaging(sandwich) && PackagingQueue.Remove(sandwich))
            Complete(sandwich);
    }

    // 확정된 샌드위치를 다음 칸으로 보낸다. 고기 구역 → 오븐, 야채 구역 → 포장(사이드가 없으면 바로 완성), 포장 → 완성·판정.
    public void SendOn(ZoneType zone, Sandwich sandwich)
    {
        if (zone == ZoneType.Meat)
        {
            if (skipOven)
                VegetableQueue.TryEnqueue(sandwich);
            else
                Oven.TryPut(sandwich);
            return;
        }
        if (zone == ZoneType.Vegetable && NeedsPackaging(sandwich))
        {
            PackagingQueue.TryEnqueue(sandwich);
            return;
        }

        Complete(sandwich);
    }

    private void Complete(Sandwich sandwich)
    {
        LastResult = SandwichJudge.Judge(sandwich, Time.time, rules);
        Debug.Log(LastResult);
        SandwichCompleted?.Invoke(LastResult);
    }

    private void FillTestOrders()
    {
        if (testMenu.Count == 0)
            return;

        while (MeatQueue.Count < testKeepOrders && !MeatQueue.IsFull)
        {
            TryAddOrder(testMenu[UnityEngine.Random.Range(0, testMenu.Count)], testSides.Pick(), null, out _);
        }
    }
}
