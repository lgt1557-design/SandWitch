using System.Collections.Generic;

// 구역 하나의 대기열. 한도에는 작업 자리에서 만드는 중인 샌드위치도 포함한다. (기획서 4.3 대기열 한도)
// 만드는 중인 샌드위치는 확정(Enter)할 때까지 대기열에 남아 있다.
public class SandwichQueue
{
    private readonly List<Sandwich> items = new List<Sandwich>();

    public string Name { get; }
    public int Limit { get; private set; }
    public IReadOnlyList<Sandwich> Items => items;
    public int Count => items.Count;
    public bool IsFull => items.Count >= Limit;

    public SandwichQueue(string name, int limit)
    {
        Name = name;
        Limit = limit;
    }

    public bool TryEnqueue(Sandwich sandwich)
    {
        if (IsFull)
            return false;
        items.Add(sandwich);
        return true;
    }

    public bool Remove(Sandwich sandwich) => items.Remove(sandwich);

    public void Clear() => items.Clear();

    // 아직 아무도 맡지 않은 샌드위치의 수. 직원이 어디가 바쁜지 볼 때 쓴다.
    public int UnclaimedCount
    {
        get
        {
            int count = 0;
            foreach (Sandwich sandwich in items)
                if (sandwich.ReservedZone == null)
                    count++;
            return count;
        }
    }

    // 아직 아무도 맡지 않은 맨 앞 샌드위치. 없으면 null. (같은 구역에 작업 자리가 여럿이어도 각자 다른 것을 맡는다)
    public Sandwich FirstUnclaimed()
    {
        foreach (Sandwich sandwich in items)
            if (sandwich.ReservedZone == null)
                return sandwich;
        return null;
    }
}
