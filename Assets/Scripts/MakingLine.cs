using System;
using System.Collections.Generic;
using UnityEngine;

// 제조 라인 전체: [고기 구역 대기열] → [오븐] → [야채 구역 대기열] → [포장 대기열] → 완성·판정. (기획서 4.3 제조 라인)
// 대기열과 오븐을 갖고, 시간을 흘려 오븐을 돌리고, 완성된 샌드위치를 판정한다.
// 누가 만드는지(플레이어, 직원)는 모른다. 만드는 쪽은 작업 자리(MakingStation)로 대기열에서 꺼내 간다.
public class MakingLine : MonoBehaviour
{
    [SerializeField] private MakingRules rules;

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
            Debug.LogWarning($"[제조 라인] #{burned.Order.Number} 빵이 탔습니다 (손실)");
            SandwichBurned?.Invoke(burned);
        }
    }

    // 키오스크 주문: 고기 구역 대기열에 새 주문을 넣는다. 꽉 찼으면 false.
    public bool TryAddOrder(SandwichRecipe recipe, IReadOnlyList<IngredientData> sides)
    {
        if (MeatQueue.IsFull)
            return false;
        return MeatQueue.TryEnqueue(new Sandwich(new SandwichOrder(nextOrderNumber++, recipe, sides, rules.Packing, Time.time)));
    }

    // 지금 구역의 대기열. 확정한 샌드위치를 받을 다음 칸이 꽉 찼는지 판단할 때도 쓴다.
    public SandwichQueue QueueOf(ZoneType zone) => zone switch
    {
        ZoneType.Meat => MeatQueue,
        ZoneType.Vegetable => VegetableQueue,
        _ => PackagingQueue
    };

    // 이 구역에서 Enter로 내보낼 수 있는가. 안 되면 이유 (기획서 4.3 대기열 한도와 막힘)
    public bool CanSendOn(ZoneType zone, out string blockedReason)
    {
        blockedReason = null;
        if (zone == ZoneType.Meat && Oven.IsFull)
        {
            blockedReason = "대기열 포화 상태 (오븐이 꽉 찼어요)";
            return false;
        }
        if (zone == ZoneType.Vegetable && PackagingQueue.IsFull)
        {
            blockedReason = "포장 대기열이 포화 상태예요!";
            return false;
        }
        return true;
    }

    // 확정된 샌드위치를 다음 칸으로 보낸다. 고기 구역 → 오븐, 야채 구역 → 포장, 포장 → 완성·판정.
    public void SendOn(ZoneType zone, Sandwich sandwich)
    {
        if (zone == ZoneType.Meat)
        {
            Oven.TryPut(sandwich);
            return;
        }
        if (zone == ZoneType.Vegetable)
        {
            PackagingQueue.TryEnqueue(sandwich);
            return;
        }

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
            TryAddOrder(testMenu[UnityEngine.Random.Range(0, testMenu.Count)], testSides.Pick());
        }
    }
}
