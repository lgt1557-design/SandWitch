using System;
using System.Linq;

// 강도단 먹이기의 규칙이 정한 대로인지 본다. Unity의 것을 쓰지 않아서 Unity 밖의 모의실험에서도 그대로 돌린다. 메뉴는 BanditSetup에 있다.
public static class BanditFeastCheck
{
    public static void Run(BanditNumbers numbers, Action<bool, string> expect)
    {
        expect(numbers.Minions == 8 && numbers.SandwichesEach == 2 && numbers.TimeLimit == 150f, "부하 여덟, 하나에 두 개씩, 150초다");
        expect(numbers.BackOrder.OrderBy(place => place).SequenceEqual(Enumerable.Range(0, numbers.BackOrder.Count)), "뒷줄의 차례에 모든 자리가 한 번씩 있다");

        var feast = new BanditFeast(numbers);
        float before = feast.BossFullness;
        feast.Feed(1f);
        float fed = feast.FullnessAt(1);
        feast.Tick(1f);
        expect(feast.BossFullness < before && feast.FullnessAt(1) == fed && fed > 0f, "대장만 소화하고 부하의 게이지는 내려가지 않는다");

        int first = feast.MinionAt(1), swaps = 0;
        BanditFeast.Swap last = default;
        feast.Swapped += swap => { swaps++; last = swap; };
        int left = feast.Left;
        feast.Feed(1f);
        expect(swaps == 1 && last.Out == first && last.Seat == 1 && feast.MinionAt(1) == last.In && feast.MinionBehind(last.BackPlace) == first, "배부른 부하는 뒤의 부하와 자리를 바꾼다");
        expect(feast.Selected == 1 && feast.FullnessAt(1) == 0f && feast.Left == left - 1, "고른 자리는 그대로이고, 새로 앉은 부하는 배고프다");

        feast.Select(-1);
        expect(feast.Selected == BanditFeast.Boss, "[는 왼쪽이고 맨 왼쪽은 대장이다");
        feast.Feed(1f);
        for (int i = 0; i < 10; i++)
            feast.Feed(1f);
        expect(feast.BossFullness == 1f && feast.Result == FeastResult.None, "부하가 남아 있으면 대장이 가득 차도 끝나지 않는다");

        FillMinions(feast);
        expect(feast.Left == 0 && swaps == numbers.BackOrder.Count && feast.Result == FeastResult.None, "모두 한 번씩만 바뀌어 배부르고, 대장이 남았다");
        feast.Tick(1f);
        while (feast.Selected != BanditFeast.Boss)
            feast.Select(-1);
        for (int i = 0; i < 10 && feast.Result == FeastResult.None; i++)
            feast.Feed(1f);
        expect(feast.Result == FeastResult.Won, "마지막에 대장까지 채우면 이긴다");

        var hungry = new BanditFeast(numbers);
        for (float passed = 0f; passed < numbers.TimeLimit && hungry.Result == FeastResult.None; passed += 0.1f)
            hungry.Tick(0.1f);
        expect(hungry.Result == FeastResult.Starved, "대장을 돌보지 않으면 시간이 다 되기 전에 바닥나서 진다");
        int count = hungry.Sandwiches;
        hungry.Feed(1f);
        expect(hungry.Sandwiches == count, "끝난 판에는 먹이지 못한다");

        var late = new BanditFeast(numbers);
        late.Select(-1);
        for (float passed = 0f; passed < numbers.TimeLimit + 1f && late.Result == FeastResult.None; passed += 1f)
        {
            late.Feed(1f);
            late.Tick(1f);
        }
        expect(late.Result == FeastResult.TimeUp, "시간 안에 부하를 채우지 못하면 진다");

        var sloppy = new BanditFeast(numbers);
        sloppy.Feed(0f);
        expect(sloppy.FullnessAt(1) == 0f, "모두 틀린 샌드위치로는 차지 않는다");
    }

    private static void FillMinions(BanditFeast feast)
    {
        for (int tries = 0; tries < 1000 && feast.Left > 0; tries++)
        {
            if (feast.Selected != BanditFeast.Boss && !feast.IsFull(feast.MinionAt(feast.Selected)))
                feast.Feed(1f);
            else
                feast.Select(1);
        }
    }
}
