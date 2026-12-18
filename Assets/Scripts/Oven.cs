using System.Collections.Generic;

// 오븐 안의 샌드위치 하나와 들어간 뒤 지난 시간.
public class OvenSlot
{
    public Sandwich Sandwich { get; }
    public float Elapsed { get; private set; }

    public OvenSlot(Sandwich sandwich)
    {
        Sandwich = sandwich;
    }

    public void Advance(float seconds) => Elapsed += seconds;
}

// 자동 오븐 (기획서 4.3 오븐). 수치 3개: 용량, 굽는 시간, 보존 가능 시간.
//  - 굽는 시간이 지나면 다음 대기열(야채 구역)로 넘긴다.
//  - 다음 대기열이 꽉 차 있으면 오븐 안에서 기다린다("빵이 타는 중!").
//  - 보존 가능 시간을 넘기면 탄다. 버리지 않고 자리가 날 때까지 기다렸다가 그대로 넘긴다. 리뷰에서 별이 깎인다.
//    (구현 중 결정 2026-12-18. 기존: 타면 버림·손실)
// 나중에 포장 기계도 같은 구조로 만든다.
public class Oven
{
    private readonly List<OvenSlot> slots = new List<OvenSlot>();

    public int Capacity { get; private set; }
    public float BakeSeconds { get; private set; }
    public float HoldSeconds { get; private set; }
    public IReadOnlyList<OvenSlot> Slots => slots;
    public bool IsFull => slots.Count >= Capacity;

    public Oven(int capacity, float bakeSeconds, float holdSeconds)
    {
        Capacity = capacity;
        BakeSeconds = bakeSeconds;
        HoldSeconds = holdSeconds;
    }

    public bool TryPut(Sandwich sandwich)
    {
        if (IsFull)
            return false;
        slots.Add(new OvenSlot(sandwich));
        return true;
    }

    public void Clear() => slots.Clear();

    public bool IsBaked(OvenSlot slot) => slot.Elapsed >= BakeSeconds;

    // 다 구웠는데 못 나가고 있을 때 남은 보존 시간.
    public float HoldLeft(OvenSlot slot) => BakeSeconds + HoldSeconds - slot.Elapsed;

    // 시간을 흘려보낸다. 다 구운 것은 next로 넘기고, 이번에 막 탄 것은 burned에 담는다(오븐에 그대로 남는다).
    public void Tick(float deltaSeconds, SandwichQueue next, List<Sandwich> burned)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            OvenSlot slot = slots[i];
            slot.Advance(deltaSeconds);
            if (!IsBaked(slot))
                continue;

            if (next.TryEnqueue(slot.Sandwich))
            {
                slots.RemoveAt(i--);
            }
            else if (HoldLeft(slot) <= 0f && !slot.Sandwich.IsBurnt)
            {
                slot.Sandwich.MarkBurnt();
                burned.Add(slot.Sandwich);
            }
        }
    }
}
