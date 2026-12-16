using System.Collections.Generic;
using UnityEngine;

// 재고를 세는 사람: 손질된 재료가 새 주문에 쓸 만큼 남아 있는지 계산한다. (기획서 4.3 품절)
// 재료를 갖지 않는다. 조리대 통, 백업 냉장고, 밖에 나온 통(직원이 든 것까지), 받은 주문을 읽기만 한다.
public class KitchenStock : MonoBehaviour
{
    [SerializeField] private PrepTable prepTable;
    [SerializeField] private PrepController prep;
    [SerializeField] private BinCarrier carrier;
    [SerializeField] private MakingLine line;
    [SerializeField] private StaffManager staff;

    private readonly Dictionary<IngredientData, int> left = new Dictionary<IngredientData, int>();   // FindShortages가 나눠 주고 남은 양

    // 새 주문에 쓸 수 있는 양 = 손질된 재료 전부 - 이미 받은 주문에 쓸 양. 손질 전 재료는 세지 않는다.
    public int FreeOf(IngredientData ingredient) =>
        PreparedOf(ingredient) - line.PledgedOf(ingredient);

    public bool CanMake(SandwichRecipe recipe)
    {
        if (!HasBread(recipe.Bread))
            return false;
        foreach (KeyValuePair<IngredientData, int> pair in recipe.BuildRequiredAmounts())
            if (FreeOf(pair.Key) < pair.Value)
                return false;
        return true;
    }

    public bool HasBread(BreadData bread) => prep.Stock.BreadOf(bread) >= 1;

    // 빵은 주문을 받을 때 하나 빠진다. 굽기 전에 취소되면 돌아온다. (기획서 4.3 빵)
    public void TakeBread(SandwichRecipe recipe) => prep.Stock.TakeBread(recipe.Bread);
    public void ReturnBread(SandwichRecipe recipe) => prep.Stock.AddBread(recipe.Bread, 1);

    // 사이드 하나를 팔 수 있는가.
    public bool HasSpare(IngredientData ingredient) => FreeOf(ingredient) >= 1;

    // 받은 주문 중 재료가 떨어져 끝낼 수 없는 것을 찾는다. 완성에 가까운 주문부터 재료를 나눠 준다.
    //  - hopeless: 만들 수 없는 주문
    //  - sideless: 샌드위치는 만들 수 있지만 사이드가 떨어진 주문
    // 줄에서 기다리는 주문만 고른다. 도마 위나 오븐 안의 것은 다음 줄에 섰을 때 고른다. 그래서 작업이 중간에 끊기지 않는다.
    public void FindShortages(List<Sandwich> hopeless, List<(Sandwich sandwich, IngredientData side)> sideless)
    {
        left.Clear();
        for (ZoneType at = ZoneType.Packaging; at >= ZoneType.Meat; at--)
        {
            foreach (Sandwich sandwich in line.QueueOf(at).Items)
                Allot(sandwich, at, sandwich.ReservedZone == null, hopeless, sideless);
            if (at == ZoneType.Vegetable)
                foreach (OvenSlot slot in line.Oven.Slots)
                    Allot(slot.Sandwich, at, false, hopeless, sideless);
        }
    }

    // 샌드위치 하나가 앞으로 쓸 재료를 남은 양에서 떼어 준다. 모자라면 떼지 않고 목록에 적는다.
    private void Allot(Sandwich sandwich, ZoneType at, bool waiting, List<Sandwich> hopeless,
                       List<(Sandwich, IngredientData)> sideless)
    {
        foreach (KeyValuePair<IngredientData, int> need in sandwich.Order.Required)
        {
            if (need.Key.Category == IngredientCategory.Side || !StillNeeds(sandwich, at, need.Key) || LeftOf(need.Key) >= need.Value)
                continue;
            if (waiting)
                hopeless.Add(sandwich);
            return;
        }

        foreach (KeyValuePair<IngredientData, int> need in sandwich.Order.Required)
        {
            if (!StillNeeds(sandwich, at, need.Key))
                continue;
            if (LeftOf(need.Key) >= need.Value)
                left[need.Key] -= need.Value;
            else if (waiting)
                sideless.Add((sandwich, need.Key));
        }
    }

    private static bool StillNeeds(Sandwich sandwich, ZoneType at, IngredientData ingredient) =>
        ingredient.Zone >= at &&
        (sandwich.ReservedZone == null || sandwich.ReservedZone.Type != ingredient.Zone);

    private int LeftOf(IngredientData ingredient)
    {
        if (!left.TryGetValue(ingredient, out int amount))
            left[ingredient] = amount = MostPossibleOf(ingredient);
        return amount;
    }

    // 앞으로 쓸 수 있는 가장 많은 양. 손질 전 재료와 Enter 전에 더 넣은 재료까지 센다.
    // 백업 냉장고에 자리가 날 방법이 없으면 손질 전 재료는 세지 않는다. 세면 만들 수 없는 주문을 끝없이 기다린다.
    private int MostPossibleOf(IngredientData ingredient)
    {
        int raw = InHands(ingredient) + (CanStoreMore() ? prep.Stock.RawOf(ingredient) : 0);
        int total = PreparedOf(ingredient) + raw * ingredient.UnitsPerBin;
        foreach (Sandwich sandwich in line.QueueOf(ingredient.Zone).Items)
            total += sandwich.FloatingExtraOf(ingredient);
        return total;
    }

    // 백업 냉장고에 빈자리가 있거나, 통을 조리대로 옮겨 자리를 만들 수 있는가.
    private bool CanStoreMore() =>
        prep.FreeBackupSpace > 0 || prep.Stock.TakenCount > 0 ||
        carrier.FindLowBins().Exists(bin => prep.Stock.BackupOf(bin.Ingredient) > 0);

    // 가게에 있는 전부 (재고 화면용). 손질 전 재료는 통 하나의 양으로 센다.
    public int TotalOf(IngredientData ingredient) =>
        PreparedOf(ingredient) + (prep.Stock.RawOf(ingredient) + InHands(ingredient)) * ingredient.UnitsPerBin;

    // 창고에서 꺼내 손질하려는 재료 (플레이어가 가져온 것 + 직원이 손질하는 것).
    private int InHands(IngredientData ingredient) => prep.CountInTray(ingredient) + staff.PreppingCountOf(ingredient);

    // 손질된 재료 전부: 조리대 통 + 백업 냉장고 + 밖에 나온 통.
    private int PreparedOf(IngredientData ingredient)
    {
        int onTable = prepTable.GetZone(ingredient.Zone).TryGetBinOf(ingredient, out IngredientBin bin) ? bin.Remaining : 0;
        return onTable + prep.Stock.BackupUnitsOf(ingredient) + carrier.UnitsOutside(ingredient) + staff.CarriedUnitsOf(ingredient);
    }
}
