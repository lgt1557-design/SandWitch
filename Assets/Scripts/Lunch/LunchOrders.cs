using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 다음 손님이 누구이고 무엇을 시킬지 정한다. 종류마다 정해진 개수를 섞어 한 묶음으로 내고, 다 쓰면 다시 섞는다.
// 평판으로 열린 종류와 메뉴만 낸다 (OpenGoods).
// 손님은 가게에 있는 재료로만 시키고, 주문이 들어올 때 그만큼 맡아 둔다. 그래서 만들다가 재료가 떨어지는 일은 없다.
// 뽑은 종류를 만들 수 없으면 다른 종류로, 아무것도 만들 수 없으면 물과 빵으로 바꾼다.
public class LunchOrders
{
    private const int Tries = 12;   // 더하는 재료와 개수가 무작위라서, 한 종류를 이만큼 만들어 보고 안 되면 넘어간다

    private readonly LunchRules rules;
    private readonly LunchStock stock;
    private readonly List<int> kinds;   // 지금 들어오는 종류
    private readonly RoundOrders special = new RoundOrders();
    private readonly Dictionary<IngredientData, Key> keyOf = new Dictionary<IngredientData, Key>();
    private OpenGoods open;
    private KeyPlan keyPlan;   // 모든 키가 골고루 나오게 고른다. 꺼 두었으면 null
    private readonly Queue<int> stages = new Queue<int>();

    public float ExtraPatience { get; set; }   // 플레이어의 스킬이 인내심에 더하는 초
    public float ExtraTakeoutPrice { get; set; }   // 플레이어의 스킬이 포장 값에 더하는 비율

    public LunchOrders(LunchRules rules, LunchStock stock, IEnumerable<ShopStep> orders, OpenGoods open)
    {
        kinds = orders.Select(order => order.Stage).Where(kind => rules.Orders.OrdersByStage[kind] > 0).ToList();
        this.rules = rules;
        this.stock = stock;
        SetOpen(open);
    }

    // 문을 열 때와, 영업 중에 새 메뉴가 열렸을 때
    public void SetOpen(OpenGoods open)
    {
        this.open = open;
        keyOf.Clear();
        PlaytestLevel level = rules.Level;
        foreach (IReadOnlyList<IngredientData> bins in new[] { level.MeatBins, level.VegetableBins })
            for (int i = 0; i < bins.Count; i++)
                if (open.Has(bins[i]))
                    keyOf[bins[i]] = level.Keys[i];
        if (rules.Kitchen.KeyPlan.On)
            keyPlan = new KeyPlan(rules.Kitchen.KeyPlan, keyOf, open.Fresh);
    }

    // table: 이 손님이 앉을 테이블. isAcross: 일행의 맞은편 자리다. eatSeconds: 먹는 시간. 일행끼리 비슷해야 해서 GuestQueue가 정한다
    public LunchGuest Next(int table) => Next(table, false, rules.PickEatSeconds());
    public LunchGuest Next(int table, bool isAcross, float eatSeconds) =>
        TryNext(table, isAcross, 1f, eatSeconds) ?? new LunchGuest(rules.Regular, table, isAcross, null, null, rules.BreadPrice, rules.PatienceSeconds + ExtraPatience, eatSeconds);

    // 포장 손님. 있는 재료로 만들 것이 없으면 null
    public LunchGuest NextTakeout() => TryNext(-1, false, rules.TakeoutRate * (1f + ExtraTakeoutPrice), rules.PickUpSeconds);

    private LunchGuest TryNext(int table, bool isAcross, float priceRate, float eatSeconds)
    {
        if (stages.Count == 0)
            foreach (int kind in kinds.SelectMany(kind => Enumerable.Repeat(kind, rules.Orders.OrdersByStage[kind])).OrderBy(_ => Random.value))
                stages.Enqueue(kind);
        int wanted = stages.Dequeue();
        IEnumerable<int> others = kinds.Where(kind => kind != wanted).OrderBy(_ => Random.value);

        foreach (int stage in others.Prepend(wanted))
        {
            if (!TryMake(stage, out SandwichRecipe recipe, out OrderShape order))
                continue;
            stock.Hold(order.Amounts);
            int price = LunchLedger.Tidy((float)SandwichOrder.PriceOf(recipe, order) / rules.PriceUnit * priceRate);
            return new LunchGuest(rules.GuestFor(stage), table, isAcross, recipe, order, price, rules.PatienceSeconds + ExtraPatience, eatSeconds);
        }
        return null;
    }

    // 있는 재료로 이 종류의 주문을 만들어 본다.
    private bool TryMake(int stage, out SandwichRecipe recipe, out OrderShape order)
    {
        recipe = null;
        order = null;
        Dictionary<IngredientData, Key> stocked = keyOf.Where(pair => stock.FreeOf(pair.Key) > 0).ToDictionary(pair => pair.Key, pair => pair.Value);
        // 레시피에 매이지 않는 종류(스페셜과 라운드 주문)는 메뉴의 재료가 없어도 된다. 메뉴는 이름으로만 쓴다
        bool free = stage >= OrderShape.SpecialStage;
        List<SandwichRecipe> menu = free ? open.Menus.ToList() : open.Menus.Where(each => stock.CanMake(each.BuildRequiredAmounts())).ToList();
        if (menu.Count == 0 || (free && !HasBothZones(stocked)) || (stage == OrderShape.PictureStage && !HasPicture(stocked)))
            return false;

        for (int i = 0; i < Tries; i++)
        {
            recipe = keyPlan != null ? keyPlan.PickRecipe(menu) : menu[Random.Range(0, menu.Count)];
            order = stage > OrderShape.SpecialStage
                ? special.Make(stage, rules.Orders, stocked, keyPlan)
                : OrderShape.Make(stage, recipe, zone => stocked.Keys.Where(item => item.Zone == zone), rules.Kitchen.StageNumbers, keyPlan);
            if (stock.CanMake(order.Amounts))
                return true;
            keyPlan?.TakeBack(order.Amounts);
        }
        return false;
    }

    // 연타처럼 재료 몇 종류가 꼭 있어야 하는 주문이 초라해지지 않게, 조리대마다 메뉴 하나쯤의 종류는 있어야 한다
    private static bool HasBothZones(Dictionary<IngredientData, Key> open) =>
        OrderShape.MakingZones.All(zone => open.Keys.Count(item => item.Zone == zone) >= 4);

    private bool HasPicture(Dictionary<IngredientData, Key> open) =>
        OrderShape.MakingZones.All(zone =>
        {
            HashSet<Key> keys = open.Where(pair => pair.Key.Zone == zone).Select(pair => pair.Value).ToHashSet();
            return rules.Orders.Pictures.Any(picture => picture.Keys.All(keys.Contains));
        });
}
