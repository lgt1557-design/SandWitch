using System.Collections.Generic;
using System.Linq;

// 재료 키를 눌렀을 때의 결과. 알림 문구를 고르는 데 쓴다.
public enum AddResult
{
    Added,        // 넣었다
    EmptyBin,     // 그 칸에 배치된 재료가 없다
    OutOfStock,   // 통에 남은 재료가 없다 → "재료가 부족합니다."
    NotReserved   // 아직 작업 자리에 올라오지 않은 샌드위치
}

// 재료 하나를 넣은 기록. Backspace로 되돌릴 때 "어디서 꺼냈는지" 알아야 제자리로 돌려줄 수 있다.
//  - 예약분에서 꺼냄 → 예약분으로 돌려줌
//  - 예약을 넘어 통에서 직접 꺼냄 → 통으로 돌려줌
public readonly struct PlacedIngredient
{
    public IngredientBin Bin { get; }
    public IngredientData Ingredient { get; }   // 넣던 순간의 재료
    public bool FromReservation { get; }

    public PlacedIngredient(IngredientBin bin, bool fromReservation)
    {
        Bin = bin;
        Ingredient = bin.Ingredient;
        FromReservation = fromReservation;
    }

    // 통에서 꺼내지 않고 저절로 채워진 재료. Bin은 null
    public PlacedIngredient(IngredientData gift)
    {
        Bin = null;
        Ingredient = gift;
        FromReservation = false;
    }
}

// 제조 라인을 따라 흘러가는 샌드위치 한 개. 일반 C# 클래스.
// 빵은 주문대로 자동으로 놓인다 (기획서 4.1). 고르지 않는다.
//
// 재료 예약(선차감, 기획서 4.3): 사람이 샌드위치를 맡는 순간 "그 구역 재료만" 예약한다.
//  - 예약한 양은 통에서 바로 뺀다. 남은 예약분은 이 샌드위치가 기억한다. (통은 예약량을 모른다)
//  - 구역을 확정하거나, 자리를 떠난 채 시간이 지나 취소되면 남은 예약분을 통에 돌려준다.
// 시간(Time.time)을 직접 읽지 않는다. 그래서 Unity 없이도 검사하기 쉽다.
public class Sandwich
{
    private readonly Dictionary<IngredientBin, int> reservedLeft = new Dictionary<IngredientBin, int>();
    private readonly List<PlacedIngredient> floating = new List<PlacedIngredient>();
    private readonly Dictionary<IngredientData, int> confirmed = new Dictionary<IngredientData, int>();
    private readonly Dictionary<ZoneType, string> makers = new Dictionary<ZoneType, string>();
    private readonly HashSet<string> wrongGroups = new HashSet<string>();
    private readonly List<IngredientData> stacked = new List<IngredientData>();

    public SandwichOrder Order { get; private set; }
    public SandwichRecipe Recipe => Order.Recipe;
    public BreadData Bread => Recipe.Bread;
    public IngredientZone ReservedZone { get; private set; }   // 지금 맡은 구역. 아무도 안 맡았으면 null
    public IReadOnlyList<PlacedIngredient> Floating => floating;
    public IReadOnlyDictionary<IngredientData, int> Confirmed => confirmed;
    public IReadOnlyDictionary<ZoneType, string> Makers => makers;   // 구역마다 확정한 사람 (리뷰용, 기획서 4.4)
    public IReadOnlyCollection<string> WrongGroups => wrongGroups;   // 작업서 판정에서 틀린 묶음(Meat 등). 순서가 틀린 것은 재료 수만으로는 모르므로 판정(SandwichJudge)이 함께 본다
    public IReadOnlyList<IngredientData> Stacked => stacked;   // 확정된 재료를 누른 순서대로 (순서가 있는 주문은 이 순서로 쌓인다)
    public bool IsBurnt { get; private set; }   // 화덕에서 보존 시간을 넘겼다. 그래도 팔고, 리뷰에서 별이 깎인다 (4.3)

    public void MarkBurnt() => IsBurnt = true;

    public Sandwich(SandwichOrder order)
    {
        Order = order;
    }

    // 이 구역에서 넣어야 할 재료와 양.
    public Dictionary<IngredientData, int> RequiredIn(ZoneType zone) =>
        Order.BuildRequiredAmounts()
              .Where(pair => pair.Key.Zone == zone)
              .ToDictionary(pair => pair.Key, pair => pair.Value);

    // 이 구역 재료가 통에 모두 충분한가. 부족하면 이유. 아무것도 빼지 않는다.
    public bool CanReserve(IngredientZone zone, out string failReason) => TryFindNeeds(zone, out _, out failReason);

    // 이 구역에서 만들기에 통에 모자란 재료들.
    public IEnumerable<IngredientData> MissingIn(IngredientZone zone) =>
        RequiredIn(zone.Type)
            .Where(pair => !zone.TryGetBinOf(pair.Key, out IngredientBin bin) || !bin.Has(pair.Value))
            .Select(pair => pair.Key);

    private bool TryFindNeeds(IngredientZone zone, out Dictionary<IngredientBin, int> needs, out string failReason)
    {
        failReason = null;
        needs = new Dictionary<IngredientBin, int>();
        foreach (KeyValuePair<IngredientData, int> pair in RequiredIn(zone.Type))
        {
            if (Order.Shape.IsGift(pair.Key))
                continue;   // 통이 없다. PlaceGifts가 채운다
            if (!zone.TryGetBinOf(pair.Key, out IngredientBin bin))
            {
                failReason = $"{pair.Key.DisplayName} 통이 조리대에 없습니다.";
                return false;
            }
            if (!bin.Has(pair.Value))
            {
                failReason = $"재료가 부족합니다. ({pair.Key.DisplayName} 필요 {pair.Value}, 통에 {bin.Remaining})";
                return false;
            }
            needs[bin] = pair.Value;
        }
        return true;
    }

    // 구역 하나의 재료를 예약한다. 하나라도 부족하면 아무것도 빼지 않고 실패한다.
    public bool TryReserve(IngredientZone zone, out string failReason)
    {
        failReason = null;
        if (ReservedZone != null)
            return ReservedZone == zone;
        if (!TryFindNeeds(zone, out Dictionary<IngredientBin, int> needs, out failReason))
            return false;

        foreach (KeyValuePair<IngredientBin, int> pair in needs)
        {
            pair.Key.TryTake(pair.Value);
            reservedLeft[pair.Key] = pair.Value;
        }

        ReservedZone = zone;
        return true;
    }

    // 맡은 구역에 저절로 채워지는 재료를 놓고, 놓은 것을 하나씩 돌려준다.
    public List<IngredientData> PlaceGifts()
    {
        var placed = new List<IngredientData>();
        foreach (IngredientData gift in Order.Shape.Gifts)
            if (ReservedZone != null && gift.Zone == ReservedZone.Type)
                placed.AddRange(Enumerable.Repeat(gift, Order.AmountOf(gift)));
        foreach (IngredientData gift in placed)
            floating.Add(new PlacedIngredient(gift));
        return placed;
    }

    // 재료 키 한 번 = 한 장. 예약분이 있으면 예약분에서, 없으면 통에서 직접 꺼낸다.
    public AddResult TryAdd(IngredientBin bin)
    {
        if (ReservedZone == null)
            return AddResult.NotReserved;
        if (!bin.HasIngredient)
            return AddResult.EmptyBin;

        if (reservedLeft.TryGetValue(bin, out int left) && left > 0)
        {
            reservedLeft[bin] = left - 1;
            floating.Add(new PlacedIngredient(bin, fromReservation: true));
            return AddResult.Added;
        }

        // 예약보다 더 넣거나 주문에 없는 재료 → 통에서 직접 꺼낸다. 판정에서 틀린 것으로 본다.
        if (bin.TryTake(1))
        {
            floating.Add(new PlacedIngredient(bin, fromReservation: false));
            return AddResult.Added;
        }

        return AddResult.OutOfStock;
    }

    // 예약보다 더 넣어 떠 있는 양. Enter 전이라 Backspace로 통에 돌아갈 수 있다.
    public int FloatingExtraOf(IngredientData ingredient) =>
        floating.Count(placed => !placed.FromReservation && placed.Ingredient == ingredient);

    // 기다리는 동안 떨어진 사이드를 주문에서 뺀다. (기획서 4.3 품절)
    public void DropSoldOutSide(IngredientData side) => Order = Order.WithoutSide(side);

    // Backspace: 떠 있는 재료 중 마지막 하나를 꺼낸 곳으로 되돌린다.
    public bool Undo()
    {
        if (floating.Count == 0)
            return false;

        PlacedIngredient last = floating[floating.Count - 1];
        floating.RemoveAt(floating.Count - 1);

        if (last.FromReservation)
            reservedLeft[last.Bin] += 1;
        else if (last.Bin != null)
            last.Bin.Return(1);
        return true;
    }

    // Enter: 떠 있는 재료를 빵 위에 쌓고, 안 쓴 예약분을 통에 돌려준다. 이후로는 되돌릴 수 없다.
    public void ConfirmZone(string maker, IEnumerable<string> wrongInZone)
    {
        makers[ReservedZone.Type] = maker;
        wrongGroups.UnionWith(wrongInZone);
        foreach (PlacedIngredient placed in floating)
        {
            stacked.Add(placed.Ingredient);
            confirmed.TryGetValue(placed.Ingredient, out int count);
            confirmed[placed.Ingredient] = count + 1;
        }
        floating.Clear();
        ReturnReservation();
    }

    // 자리를 떠난 지 오래되어 취소: 떠 있는 재료와 예약분을 모두 통에 돌려준다. (기획서 4.3 만들다 만 샌드위치)
    public void CancelZone()
    {
        while (Undo()) { }
        ReturnReservation();
    }

    private void ReturnReservation()
    {
        foreach (KeyValuePair<IngredientBin, int> pair in reservedLeft)
            pair.Key.Return(pair.Value);
        reservedLeft.Clear();
        ReservedZone = null;
    }

    // 주문서에 쓰는 메뉴 이름. 4단계 스페셜은 메뉴 이름 대신 Special (게임데이터 3.5).
    public string MenuName => Order.Shape.Title != null ? Order.Shape.Title : Order.Shape.IsSpecial ? "Special" : Recipe.DisplayName;

    // 이 구역의 작업서. 주문서에는 그 단계에 필요한 줄만 보인다 (고기 구역: Meat·Cheese).
    public WorkOrder BuildWorkOrder(ZoneType zone)
    {
        var groups = System.Enum.GetValues(typeof(IngredientCategory))
                                .Cast<IngredientCategory>()
                                .Where(category => IngredientData.ZoneOf(category) == zone)
                                .Select(category => category.ToString());

        bool ordered = Order.Shape.InOrder && zone != ZoneType.Packaging;   // 포장(사이드)은 단계와 상관없이 순서 자유
        IEnumerable<WorkOrderLine> lines = ordered
            ? Runs(Order.Shape.Sequence.Where(item => item.Zone == zone))
            : RequiredIn(zone).Select(pair => Line(pair.Key, pair.Value));

        return new WorkOrder($"#{Order.Number} {MenuName}", groups, lines,
                             footer: $"{Order.Price:N0}원", inOrder: ordered);
    }

    private static WorkOrderLine Line(IngredientData item, int amount) =>
        new WorkOrderLine(item.Category.ToString(), item, item.DisplayName, amount);

    // 순서가 있는 주문(1·2단계): 같은 재료가 이어지는 만큼을 한 줄로. 예: 햄 햄 치즈 햄 → 햄×2, 치즈×1, 햄×1
    private static IEnumerable<WorkOrderLine> Runs(IEnumerable<IngredientData> sequence)
    {
        IngredientData current = null;
        int count = 0;
        foreach (IngredientData item in sequence)
        {
            if (item != current && count > 0)
            {
                yield return Line(current, count);
                count = 0;
            }
            current = item;
            count++;
        }
        if (count > 0)
            yield return Line(current, count);
    }
}
