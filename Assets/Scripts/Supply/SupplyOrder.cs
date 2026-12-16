using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 발주서 한 장: 품목마다 몇 단위를 주문하는지. 창고의 빈 칸보다 많이 적을 수 없다. (기획서 4.5, 4.13)
// 돈은 모자라도 된다. 재고와 화면은 모른다.
public class SupplyOrder
{
    private readonly Dictionary<SupplyItem, int> counts = new Dictionary<SupplyItem, int>();
    private readonly int freeSpace;

    public IReadOnlyDictionary<SupplyItem, int> Counts => counts;
    public int TotalCount => counts.Values.Sum();
    public int TotalCost => counts.Sum(pair => pair.Key.cost * pair.Value);
    public int SpaceLeft => freeSpace - TotalCount;   // 1단위 = 1칸

    public SupplyOrder(int freeSpace)
    {
        this.freeSpace = Mathf.Max(0, freeSpace);
    }

    public int CountOf(SupplyItem item) => counts.TryGetValue(item, out int count) ? count : 0;

    // 수량을 적는다. 빈 칸이 모자라면 넣을 수 있는 만큼만 적고 false.
    public bool TrySet(SupplyItem item, int count)
    {
        int most = CountOf(item) + SpaceLeft;
        counts[item] = Mathf.Clamp(count, 0, most);
        return count <= most;
    }
}
