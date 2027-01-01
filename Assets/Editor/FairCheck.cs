using System;

// 축제 대결의 규칙이 정한 대로인지 본다. Unity의 것을 쓰지 않아서 Unity 밖의 모의실험에서도 그대로 돌린다. 메뉴는 FairSetup에 있다.
public static class FairCheck
{
    private const float MyPace = 30f;

    public static void Run(FairNumbers numbers, Action<bool, string> expect)
    {
        expect(numbers.TimeLimit == 90f && numbers.RivalRate == 1.05f, "90초이고, 상대는 내 평균의 105%다");

        var duel = new FairDuel(numbers, MyPace);
        float total = MyPace * numbers.RivalRate * numbers.TimeLimit;
        int before = 0, rises = 0;
        bool evenly = true, halfway = duel.RivalProgress == 0.5f;
        while (duel.Result == FairResult.None && rises < 1000)
        {
            duel.Tick(0.05f);
            if (duel.RivalScore == before)
                continue;
            rises++;
            evenly &= Math.Abs(duel.RivalScore - before - duel.RivalPoints) <= 1f && duel.RivalMade == rises;
            if (rises == duel.RivalSandwiches)
                expect(duel.TimeLeft > 0.5f, "상대의 마지막 샌드위치는 시간이 다 되기 조금 전에 끝난다");
            before = duel.RivalScore;
        }
        expect(halfway && evenly && rises == duel.RivalSandwiches, "상대의 점수는 샌드위치 하나씩 끊어서, 같은 만큼 오른다");
        expect(Math.Abs(duel.RivalScore - total) <= 1f, "끝나면 상대의 점수는 꼭 내 평균의 105%다");
        expect(duel.Result == FairResult.Lost && duel.TimeLeft == 0f && duel.Push == -1f, "만들지 않으면 진다");
        duel.Add(99999);
        duel.End(FairResult.Won);
        expect(duel.MyScore == 0 && duel.Result == FairResult.Lost, "끝난 뒤에는 점수도 승패도 바뀌지 않는다");

        int rival = duel.RivalScore;
        expect(Played(numbers, rival - 1) == FairResult.Lost && Played(numbers, rival + 1) == FairResult.Won, "점수가 높은 쪽이 이긴다");
        expect(Played(numbers, rival) == FairResult.Won, "점수가 같으면 내가 이긴다");

        var again = new FairDuel(numbers, MyPace);
        again.Tick(numbers.TimeLimit);
        expect(again.RivalScore == rival, "다시 도전해도 상대의 빠르기는 같다");

        var fresh = new FairDuel(numbers, MyPace);
        fresh.Add((int)Math.Round(fresh.RivalPoints));
        expect(Math.Abs(fresh.Push - 1f / numbers.PushSandwiches) < 0.01f, "샌드위치 하나를 앞서면 막대가 그만큼 밀린다");

        var stranger = new FairDuel(numbers, 0f);
        expect(Math.Abs(stranger.RivalPoints * stranger.RivalSandwiches - numbers.DefaultPace * numbers.RivalRate * numbers.TimeLimit) < 1f, "기록이 없으면 정해 둔 평균을 쓴다");

        CheckRecord(numbers, expect);
    }

    private static FairResult Played(FairNumbers numbers, int points)
    {
        var duel = new FairDuel(numbers, MyPace);
        duel.Add(points);
        duel.Tick(numbers.TimeLimit);
        return duel.Result;
    }

    private static void CheckRecord(FairNumbers numbers, Action<bool, string> expect)
    {
        var record = new PaceRecord();
        expect(record.Average(numbers.MinRecordSeconds) == 0f && record.Average(0f) == 0f, "새 가게에는 평균이 없다");
        record.Add(3000f, 100f, 600f);
        expect(record.Average(120f) == 0f && Math.Abs(record.Average(100f) - 30f) < 0.01f, "모자란 기록은 평균으로 치지 않는다");
        for (int i = 0; i < 200; i++)
            record.Add(400f, 20f, 600f);
        expect(record.Seconds <= 600.01f && Math.Abs(record.Average(120f) - 20f) < 0.1f, "옛 기록은 옅어져 요즘의 평균에 가까워진다");
        expect(new PaceRecord(float.NaN, 10f).Seconds == 0f && new PaceRecord(-1f, 10f).Seconds == 0f && new PaceRecord(10f, float.NaN).Points == 0f, "깨진 기록은 없는 것으로 친다");
    }
}
