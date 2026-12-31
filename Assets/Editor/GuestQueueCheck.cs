using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 손님 줄(GuestQueue)의 규칙이 기획대로인지 확인한다 (메뉴 Sandwich > 손님 줄 검사). 게임 중에는 쓰이지 않는다.
// 일행, 포장 줄, 주문을 맡고 놓기, 조리 직원이 고르는 주문과 정확함을 화면 없이 시간을 빨리 보내며 본다. 조리 직원의 몸(StaffCook)은 씬이 있어야 움직여서 Play로 본다.
public static class GuestQueueCheck
{
    [MenuItem("Sandwich/손님 줄 검사")]
    private static void Check()
    {
        var rules = AssetDatabase.LoadAssetAtPath<LunchRules>("Assets/_Project/Data/Lunch/LunchRules.asset");
        OpenGoods open = rules.GoodsAt(0);
        var stock = new LunchStock();
        foreach (IngredientData item in rules.Level.MeatBins.Concat(rules.Level.VegetableBins))
            stock.Add(item, 1, 1000000);
        int count = 0, failed = 0;
        void Expect(bool right, string rule)
        {
            count++;
            if (right)
                return;
            failed++;
            Debug.LogError($"[손님 줄 검사] 틀림: {rule}");
        }

        CheckTakeout(rules, stock, open, Expect);
        CheckLine(rules, stock, open, Expect);
        CheckPairs(rules, stock, open, Expect);
        CheckTogether(rules, stock, open, Expect);
        CheckClaims(rules, stock, open, Expect);
        Debug.Log($"[손님 줄 검사] 틀림 {failed}개 (본 것 {count}개)");
    }

    // 시간을 빨리 보낸다. takeoutSeconds: 포장 손님이 오는 간격. 주지 않으면 한가할 때만 온다
    private static void Pass(GuestQueue queue, float seconds, bool atCounter, float takeoutSeconds = float.PositiveInfinity)
    {
        const float Step = 0.1f;
        for (float t = 0f; t < seconds; t += Step)
            queue.Tick(Step, atCounter, takeoutSeconds);
    }

    // 걸어오던 손님이 모두 자리에 앉거나 바 앞에 닿는다. 게임에서는 LunchGuestsView가 알린다
    private static void ArriveAll(GuestQueue queue)
    {
        foreach (LunchGuest guest in queue.Here.ToList())
            queue.Arrive(guest);
    }

    private static int Takeouts(GuestQueue queue) => queue.Here.Count(guest => guest.IsTakeout);

    // 조리대에 섰는데 만들 것이 없으면 포장 손님이 간격을 기다리지 않고 온다. 자리를 차지하지 않고, 값이 싸다
    private static void CheckTakeout(LunchRules rules, LunchStock stock, OpenGoods open, System.Action<bool, string> expect)
    {
        var queue = new GuestQueue(rules, 1);
        queue.OpenDoor(stock, open.Orders, open, rules.TakeoutAfter);
        ArriveAll(queue);
        Pass(queue, rules.TakeoutAfter + 1f, true);
        expect(queue.Here.Count == 1 && Takeouts(queue) == 0, "만들 주문이 있으면 한가하다고 포장 손님이 오지 않는다");
        LunchGuest seated = queue.Unclaimed;
        queue.Finish(seated, 1f);
        queue.Serve(seated);
        Pass(queue, rules.TakeoutAfter + 1f, false);
        expect(Takeouts(queue) == 0, "조리대에 없으면 한가하다고 포장 손님이 오지 않는다");
        Pass(queue, 0.1f, true);
        expect(Takeouts(queue) == 1, "만들 주문이 없었으면 조리대에 섰을 때 포장 손님이 온다");
        Pass(queue, rules.TakeoutAfter + 1f, true, 1f);
        expect(Takeouts(queue) == 1, "줄이 한 자리면 포장 손님은 한 명이다");
        expect(queue.Unclaimed == null, "포장 손님은 바 앞에 닿기 전에는 주문하지 않는다");
        ArriveAll(queue);
        LunchGuest takeout = queue.Unclaimed;
        expect(takeout != null && takeout.IsTakeout, "포장 손님은 바 앞에 닿으면 주문한다");
        if (takeout == null)
            return;
        int full = LunchLedger.Tidy((float)SandwichOrder.PriceOf(takeout.Recipe, takeout.Order) / rules.PriceUnit);
        expect(Mathf.Abs(takeout.Price - full * rules.TakeoutRate) <= 1f, "포장은 값이 싸다");
        Pass(queue, rules.EatSeconds + rules.ArriveSeconds, true);
        expect(queue.Here.Count(guest => !guest.IsTakeout) == 1 && !queue.Here.Contains(seated), "포장 손님이 있어도 빈자리에 손님이 앉는다");
        queue.CloseDoor();
        foreach (LunchGuest guest in queue.Here.ToList())
            queue.Leave(guest);
        Pass(queue, rules.TakeoutAfter + 1f, true, 1f);
        expect(queue.Here.Count == 0, "문을 닫으면 포장 손님도 오지 않는다");
    }

    // 포장 손님은 내 손과 상관없이 정해진 간격으로 와서 줄을 서고, 앞사람이 떠나면 당겨 선다
    private static void CheckLine(LunchRules rules, LunchStock stock, OpenGoods open, System.Action<bool, string> expect)
    {
        const int Length = 3;
        const float Every = 4f;
        var queue = new GuestQueue(rules, 1, false, Length);
        IEnumerable<int> Places() => queue.Here.Where(guest => guest.IsTakeout).Select(guest => guest.LinePlace);
        queue.OpenDoor(stock, open.Orders, open, rules.TakeoutAfter);
        ArriveAll(queue);   // 앉은 손님의 주문이 남아 있어서 나는 한가하지 않다
        Pass(queue, Every + 1f, false, Every);
        expect(Takeouts(queue) == 1, "만들 주문이 있고 조리대에 없어도 간격마다 포장 손님이 온다");
        Pass(queue, Every * Length * 2f, false, Every);
        expect(Places().SequenceEqual(Enumerable.Range(0, Length)), "줄은 정해진 수까지만 서고 자리가 겹치지 않는다");
        ArriveAll(queue);
        List<LunchGuest> line = queue.Here.Where(guest => guest.IsTakeout).ToList();
        if (line.Count == 0)
            return;
        Pass(queue, 1f, false);
        expect(line.All(guest => guest.Patience < 1f), "줄을 선 손님은 저마다 인내심이 닳는다");
        queue.Leave(line[0]);
        expect(line.Skip(1).Select(guest => guest.LinePlace).SequenceEqual(Enumerable.Range(0, Length - 1)), "앞사람이 떠나면 줄을 당긴다");
        Pass(queue, Every + 1f, false, Every);
        expect(Places().SequenceEqual(Enumerable.Range(0, Length)), "줄에 자리가 나면 다음 손님이 맨 뒤에 선다");
        queue.Finish(line[1], 1f);
        queue.Serve(line[1]);
        Pass(queue, rules.PickUpSeconds + 0.3f, false);
        expect(!queue.Here.Contains(line[1]) && line[2].LinePlace == 0, "맨 앞 손님이 받아 가면 줄을 당긴다");
        for (int left = Takeouts(queue); left > 0; left--)
        {
            expect(Places().SequenceEqual(Enumerable.Range(0, left)), $"줄에 {left}명이 남아도 빈 곳 없이 선다");
            queue.Leave(queue.Here.First(guest => guest.IsTakeout));
        }

        queue = new GuestQueue(rules, 1, false, Length);
        queue.OpenDoor(stock, open.Orders, open, 0f);
        Pass(queue, Every * Length, true, Every);
        expect(Takeouts(queue) == 0, "포장 손님을 끄면 오지 않는다");
        expect(rules.TakeoutSeconds(true, true) < rules.TakeoutSeconds(false, true), "붐비는 시간에는 포장 손님이 더 자주 온다");
        expect(rules.TakeoutSeconds(false, true) <= rules.TakeoutSeconds(false, false), "조리 직원이 없는 날에는 포장 손님이 더 드물게 온다");
        expect(rules.IsBusyAt(12 * 60) && rules.IsBusyAt(18 * 60) && !rules.IsBusyAt(15 * 60), "점심과 저녁이 붐빈다");
    }

    // 한 테이블에 함께 온 일행은 마주 앉고, 둘 다 앉으면 한꺼번에 주문하고, 둘 다 일어나야 다음 일행이 온다
    private static void CheckPairs(LunchRules rules, LunchStock stock, OpenGoods open, System.Action<bool, string> expect)
    {
        const int Times = 200;
        List<GuestQueue> shops = Enumerable.Range(0, Times).Select(_ =>
        {
            var shop = new GuestQueue(rules, 1, true);
            shop.OpenDoor(stock, open.Orders, open, 0f);
            return shop;
        }).ToList();
        expect(shops.All(shop => shop.Here.Count <= 2), "일행은 많아야 둘이다");
        expect(Mathf.Abs((float)shops.Count(shop => shop.Here.Count == 2) / Times - rules.PairChance) < 0.15f, "정한 확률만큼 둘이 온다");
        GuestQueue queue = shops.Find(shop => shop.Here.Count == 2);
        if (queue == null)
            return;   // 둘이 올 확률이 0이다
        LunchGuest one = queue.Here[0], other = queue.Here[1];
        expect(one.Table == other.Table && one.IsAcross != other.IsAcross, "일행은 같은 테이블에 마주 앉는다");
        queue.Arrive(one);
        Pass(queue, 1f, true);
        expect(queue.Waiting.Count == 0 && one.Patience == 1f, "한 사람만 앉았으면 주문하지 않고 인내심도 닳지 않는다");
        queue.Arrive(other);
        expect(queue.Waiting.Count == 2, "둘 다 앉으면 한꺼번에 주문한다");
        queue.Leave(one);
        Pass(queue, rules.ArriveSeconds + 1f, true);
        expect(queue.Here.Count == 1 && queue.Here[0] == other, "한 사람이 남아 있으면 다음 일행이 앉지 않는다");
        queue.Leave(other);
        Pass(queue, rules.ArriveSeconds + 1f, true);
        expect(queue.Here.Count > 0, "둘 다 일어나면 다음 일행이 온다");
    }

    // 함께 온 두 사람이 앉아서 주문까지 한 가게. 새 손님은 오지 않는다. 둘이 올 확률이 0이면 null
    private static GuestQueue SeatedPair(LunchRules rules, LunchStock stock, OpenGoods open)
    {
        const int Tries = 200;
        for (int i = 0; i < Tries; i++)
        {
            var queue = new GuestQueue(rules, 1, true);
            queue.OpenDoor(stock, open.Orders, open, 0f);
            queue.CloseDoor();
            if (queue.Here.Count < 2)
                continue;
            ArriveAll(queue);
            return queue;
        }
        return null;
    }

    // 일행은 둘 다 먹은 뒤 같이 일어난다. 한 사람이 지쳐 떠났으면 남은 사람은 제 것을 받아먹고 혼자 일어난다
    private static void CheckTogether(LunchRules rules, LunchStock stock, OpenGoods open, System.Action<bool, string> expect)
    {
        const float Step = 0.1f;
        GuestQueue queue = SeatedPair(rules, stock, open);
        expect(queue != null || rules.PairChance == 0f, "둘이 온 일행이 있다");
        if (queue == null)
            return;
        LunchGuest one = queue.Here[0], other = queue.Here[1];
        queue.Finish(one, 1f);
        queue.Serve(one);
        Pass(queue, rules.EatSeconds + 1f, false);
        expect(one.IsFull && queue.Here.Contains(one), "먼저 먹은 사람은 일행을 앉아서 기다린다");
        queue.Finish(other, 1f);
        queue.Serve(other);
        bool together = true;
        for (float t = 0f; t < rules.EatSeconds + 1f; t += Step)
        {
            queue.Tick(Step, false);
            together &= queue.Here.Contains(one) == queue.Here.Contains(other);
        }
        expect(together && queue.Here.Count == 0, "일행은 둘 다 먹으면 같은 때에 일어난다");

        queue = SeatedPair(rules, stock, open);
        if (queue == null)
            return;
        one = queue.Here[0];
        other = queue.Here[1];
        queue.Leave(one);
        expect(queue.Waiting.SequenceEqual(new[] { other }), "한 사람이 떠나도 남은 사람의 주문은 그대로다");
        queue.Finish(other, 1f);
        expect(queue.OnBar.SequenceEqual(new[] { other }), "남은 사람의 샌드위치가 바에 오른다");
        queue.Serve(other);
        expect(other.IsServed && queue.Ready.Count == 0, "한 사람이 떠나도 남은 사람은 받는다");
        Pass(queue, rules.EatSeconds + 1f, false);
        expect(queue.Here.Count == 0, "혼자 남은 사람은 다 먹으면 일어난다");
    }

    // 주문은 맨 앞 손님의 것이 아니라 맡은 손님의 것이다. 직원이 맨 앞 손님을 맡아도 나는 둘째 손님의 것을 만든다
    private static void CheckClaims(LunchRules rules, LunchStock stock, OpenGoods open, System.Action<bool, string> expect)
    {
        var two = new GuestQueue(rules, 2);
        two.OpenDoor(stock, open.Orders, open, 0f);
        expect(two.Here.Count == 1 && two.Unclaimed == null, "앉기 전에는 주문하지 않는다");
        Pass(two, 1f, true);
        ArriveAll(two);
        LunchGuest first = two.Unclaimed;
        expect(first != null && first.Patience == 1f && two.Mine == null, "앉으면 주문하고, 아직 아무도 맡지 않았고, 걸어오는 동안 인내심이 닳지 않았다");
        two.Claim(first, OrderMaker.Staff);
        expect(two.Unclaimed == null && two.Mine == null, "직원이 맡은 주문은 내 것도, 남은 것도 아니다");
        Pass(two, rules.ArriveSeconds + 1f, true);
        ArriveAll(two);
        LunchGuest second = two.Unclaimed;
        expect(second != null && second != first, "직원이 맨 앞 손님을 맡으면 둘째 손님의 주문이 남는다");
        two.Claim(second, OrderMaker.Me);
        expect(two.Mine == second && two.Unclaimed == null, "내가 맡은 손님은 둘째 손님이다");
        two.PutDown(second);
        expect(two.Mine == null && two.Unclaimed == second, "놓은 주문은 다시 아무도 맡지 않은 것이 된다");
        expect(two.NextForCook(true) == second, "내가 놓은 주문은 조리 직원이 맡을 수 있다");
        two.Claim(second, OrderMaker.Staff);
        expect(two.Unclaimed == null && two.NextForCook(true) == null, "모두 맡았으면 남은 주문이 없다");
        two.PutDown(second);
        two.Claim(second, OrderMaker.Me);
        two.Finish(second, 1f);
        expect(two.Mine == null && two.Ready.Contains(second) && !first.IsMade && two.Waiting.Contains(first), "내가 다 만들면 내 손님만 끝난다");
        Pass(two, rules.PatienceSeconds, true);
        expect(!first.IsFedUp, "직원이 만들고 있는 손님은 지쳐 떠나지 않는다");
        two.PutDown(first);
        expect(first.IsFedUp && two.Unclaimed == first, "직원이 놓으면 기다린 만큼 지쳐 있다");
        two.Claim(first, OrderMaker.Me);
        expect(two.Mine == first && two.NextForCook(false) == null, "직원이 놓은 주문은 내가 맡을 수 있다");
        two.Finish(first, 1f);
        expect(!first.IsFedUp, "다 만든 뒤에는 지쳐 떠나지 않는다");

        // 둘째 손님만 지쳐도 떠난다. 맨 앞 손님은 직원이 만들고 있다
        two = new GuestQueue(rules, 2);
        two.OpenDoor(stock, open.Orders, open, 0f);
        ArriveAll(two);
        first = two.Unclaimed;
        two.Claim(first, OrderMaker.Staff);
        Pass(two, rules.ArriveSeconds + 1f, true);
        ArriveAll(two);
        second = two.Unclaimed;
        Pass(two, rules.PatienceSeconds, true);
        expect(two.Waiting.Where(guest => guest.IsFedUp).SequenceEqual(new[] { second }), "직원이 맨 앞 손님을 맡아도 둘째 손님은 지친다");
        two.Leave(second);
        expect(two.Here.Contains(first) && !two.Here.Contains(second), "지친 손님만 떠난다");

        // 자리가 하나라 직원이 맡은 주문뿐이다
        var one = new GuestQueue(rules, 1);
        one.OpenDoor(stock, open.Orders, open, rules.TakeoutAfter);
        ArriveAll(one);
        one.Claim(one.Unclaimed, OrderMaker.Staff);
        Pass(one, rules.TakeoutAfter + 1f, true);
        ArriveAll(one);
        LunchGuest takeout = one.Unclaimed;
        expect(takeout != null && takeout.IsTakeout, "직원이 만드는 주문만 있으면 나는 한가해서 포장 손님이 온다");
        expect(one.NextForCook(true) == null && one.NextForCook(false) == takeout, "포장 주문은 내가 조리대에 없을 때만 조리 직원이 맡는다");
        one.Finish(one.Waiting.First(guest => !guest.IsTakeout), 1f);
        one.Serve(one.Ready[0]);
        Pass(one, rules.EatSeconds + rules.ArriveSeconds + 1f, true);
        ArriveAll(one);
        LunchGuest seated = one.Waiting.FirstOrDefault(guest => !guest.IsTakeout);
        expect(seated != null && one.Unclaimed == takeout && one.NextForCook(true) == seated, "포장이 먼저 와 있어도 조리 직원은 앉은 손님의 주문을 맡는다");
        CheckAccuracy(takeout.Order, expect);
    }

    // 조리 직원은 재료의 종류마다 정확함만큼 맞히고, 틀리면 재료 하나가 다르다
    private static void CheckAccuracy(OrderShape order, System.Action<bool, string> expect)
    {
        const int Times = 5000;
        const float HitRate = 0.8f;
        int total = order.Amounts.Values.Sum(), kinds = order.Amounts.Keys.Select(item => item.Category).Distinct().Count();
        expect(StaffCook.RightOf(order.Amounts, 1f) == 1f, "늘 맞히면 주문대로다");
        expect(Mathf.Approximately(StaffCook.RightOf(order.Amounts, 0f), (float)Mathf.Max(0, total - kinds) / total), "늘 틀리면 종류마다 재료 하나가 다르다");
        float wrong = Enumerable.Range(0, Times).Average(_ => (1f - StaffCook.RightOf(order.Amounts, HitRate)) * total);
        expect(Mathf.Abs(wrong - kinds * (1f - HitRate)) < 0.1f, "정확함만큼 맞힌다");
    }
}
