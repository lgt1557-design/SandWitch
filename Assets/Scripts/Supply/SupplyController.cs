using System;
using System.Collections.Generic;
using UnityEngine;

// 발주 담당: 마감 때 발주서를 펴고, 다음 날 아침 들어온 물건을 제자리에 넣는다. (기획서 4.5 재료 공급 흐름)
// 재고는 창고(StockRoom)와 조리대 통(PrepTable)이 갖는다. 돈은 DayController가 낸다.
public class SupplyController : MonoBehaviour
{
    [SerializeField] private SupplyRules rules;
    [SerializeField] private PrepController prep;
    [SerializeField] private PrepTable prepTable;
    [SerializeField] private KitchenStock stock;

    private SupplyOrder arriving;   // 발주를 마치고 다음 날 아침을 기다리는 물건

    public SupplyRules Rules => rules;
    public SupplyOrder Order { get; private set; }   // 지금 적는 발주서. 발주 시간이 아니면 null

    // 발주 완료(또는 발주 없음)를 눌렀다. 값은 발주 비용.
    public event Action<int> Confirmed;

    private void Start()
    {
        foreach (SupplyItem item in rules.items)
            if (item.bread != null)
                prep.Stock.AddBread(item.bread, rules.startingBread);
    }

    public void Open() => Order = new SupplyOrder(rules.storageLimit - UsedSpace());

    public void Confirm()
    {
        if (Order == null)
            return;
        arriving = Order;
        Order = null;
        Confirmed?.Invoke(arriving.TotalCost);
    }

    // 다음 날 아침: 발주한 물건이 들어온다.
    public void Deliver()
    {
        if (arriving == null)
            return;

        foreach (KeyValuePair<SupplyItem, int> pair in arriving.Counts)
        {
            SupplyItem item = pair.Key;
            if (item.bread != null)
                prep.Stock.AddBread(item.bread, pair.Value * rules.bundleSize);
            else if (!item.IsSide)
                prep.Stock.AddRaw(item.ingredient, pair.Value);   // 손질하지 않는 재료는 PrepController가 백업으로 옮긴다
            else if (prepTable.GetZone(ZoneType.Packaging).TryGetBinOf(item.ingredient, out IngredientBin bin))
                bin.Return(pair.Value * rules.bundleSize);
            else
                Debug.LogError($"[발주] {item.Name} 통이 포장 구역에 없어 넣지 못했습니다.", this);
        }
        arriving = null;
    }

    // 재고 화면의 양 (장·개). 손질 전과 후를 합친다.
    public int UnitsOf(SupplyItem item) =>
        item.bread != null ? prep.Stock.BreadOf(item.bread) : stock.TotalOf(item.ingredient);

    private int UsedSpace()
    {
        int used = 0;
        foreach (SupplyItem item in rules.items)
            used += item.IsBundle
                ? Mathf.CeilToInt((float)UnitsOf(item) / rules.bundleSize)
                : prep.Stock.RawOf(item.ingredient);
        return used;
    }
}
