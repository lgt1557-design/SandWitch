using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 다음 손님이 누구이고 무엇을 시킬지 정한다. 종류마다 정해진 개수를 섞어 한 묶음으로 내고, 다 쓰면 다시 섞는다.
public class LunchOrders
{
    private readonly LunchRules rules;
    private readonly RoundOrders special = new RoundOrders();
    private readonly Dictionary<IngredientData, Key> keyOf = new Dictionary<IngredientData, Key>();
    private readonly KeyPlan keyPlan;   // 모든 키가 골고루 나오게 고른다. 꺼 두었으면 null
    private readonly Queue<int> stages = new Queue<int>();

    public LunchOrders(LunchRules rules)
    {
        this.rules = rules;
        PlaytestLevel level = rules.Level;
        foreach (IReadOnlyList<IngredientData> bins in new[] { level.MeatBins, level.VegetableBins })
            for (int i = 0; i < bins.Count; i++)
                keyOf[bins[i]] = level.Keys[i];
        if (rules.Kitchen.KeyPlan.On)
            keyPlan = new KeyPlan(rules.Kitchen.KeyPlan, keyOf, level.NewItems);
    }

    // seat: 이 손님이 앉을 자리
    public LunchGuest Next(int seat)
    {
        if (stages.Count == 0)
            foreach (int kind in rules.Orders.OrdersByStage.SelectMany((count, kind) => Enumerable.Repeat(kind, count)).OrderBy(_ => Random.value))
                stages.Enqueue(kind);
        int stage = stages.Dequeue();

        PlaytestLevel level = rules.Level;
        SandwichRecipe recipe = keyPlan != null ? keyPlan.PickRecipe(level.Menu) : level.Menu[Random.Range(0, level.Menu.Count)];
        OrderShape order = stage > OrderShape.SpecialStage
            ? special.Make(stage, rules.Orders, keyOf, keyPlan)
            : OrderShape.Make(stage, recipe, zone => zone == ZoneType.Meat ? level.MeatBins : level.VegetableBins, rules.Kitchen.StageNumbers, keyPlan);
        int price = LunchLedger.Tidy((float)SandwichOrder.PriceOf(recipe, order) / rules.PriceUnit);
        return new LunchGuest(rules.GuestFor(stage), seat, recipe, order, price, rules.PatienceSeconds, rules.EatSeconds);
    }
}
