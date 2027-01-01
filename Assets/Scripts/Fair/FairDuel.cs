using System;

public enum FairResult
{
    None,   // 아직 겨루는 중
    Won,
    Lost
}

// 축제의 점수 대결 한 판: 내 점수, 상대 요리사의 점수, 남은 시간, 승패. (Docs/공모전_스토리.md)
// 상대는 내 평균 초당 점수보다 정한 만큼 빠르게 벌고, 점수는 샌드위치를 하나 끝낼 때마다 끊어서 오른다.
// 화면과 입력은 모른다. Unity의 것을 쓰지 않아서 Unity 밖의 모의실험에서도 그대로 돌린다.
public class FairDuel
{
    private readonly FairNumbers numbers;
    private readonly double rivalTotal;   // 상대가 시간 안에 모두 버는 점수
    private readonly float each;          // 상대가 샌드위치 하나에 쓰는 시간(초)

    public int MyScore { get; private set; }
    public int RivalScore { get; private set; }
    public int RivalMade { get; private set; }         // 상대가 끝낸 샌드위치 수
    public int RivalSandwiches { get; }                // 상대가 시간 안에 끝내는 샌드위치 수
    public float RivalSeconds => each;                 // 상대가 샌드위치 하나에 쓰는 시간(초)
    public float Elapsed { get; private set; }
    public FairResult Result { get; private set; }
    public float TimeLeft => Math.Max(0f, numbers.TimeLimit - Elapsed);
    public float RivalPoints => (float)(rivalTotal / RivalSandwiches);   // 상대의 샌드위치 하나의 점수

    // 지금 만드는 샌드위치가 된 만큼 (0~1). 마지막 것까지 끝냈으면 0
    public float RivalProgress => RivalMade >= RivalSandwiches ? 0f : Clamp(Elapsed / each + 0.5f - RivalMade, 0f, 1f);

    // 막대가 밀린 정도. 1이면 내가 끝까지 밀었고, -1이면 상대가 끝까지 밀었다
    public float Push => Clamp((MyScore - RivalScore) / (RivalPoints * numbers.PushSandwiches), -1f, 1f);

    // myPace: 축제에 들어갈 때 잰 내 평균 초당 점수. 기록이 모자라면 0이고, 그러면 정해 둔 값을 쓴다
    public FairDuel(FairNumbers numbers, float myPace)
    {
        this.numbers = numbers;
        rivalTotal = (double)(myPace > 0f ? myPace : numbers.DefaultPace) * numbers.RivalRate * numbers.TimeLimit;
        RivalSandwiches = Math.Max(1, (int)Math.Round(numbers.TimeLimit / numbers.SandwichSeconds));
        each = numbers.TimeLimit / RivalSandwiches;
    }

    // 내 샌드위치 하나가 끝났다. 시간이 다 된 뒤의 것은 세지 않는다
    public void Add(int points)
    {
        if (Result == FairResult.None)
            MyScore += points;
    }

    // 시간이 간다. 상대는 하나를 반쯤 만든 채로 시작해서, 마지막 것을 끝나기 조금 전에 끝낸다: 종이 울리는 바로 그때 뒤집히지 않게.
    // 끝까지 가면 상대의 점수는 꼭 정한 비율이 된다. 같은 점수면 내가 이긴다. TODO(임시): 같은 점수
    public void Tick(float seconds)
    {
        if (Result != FairResult.None)
            return;
        Elapsed = Math.Min(numbers.TimeLimit, Elapsed + seconds);
        RivalMade = Math.Min(RivalSandwiches, (int)(Elapsed / each + 0.5f));
        RivalScore = (int)Math.Round(rivalTotal * RivalMade / RivalSandwiches);
        if (Elapsed >= numbers.TimeLimit)
            End(MyScore >= RivalScore ? FairResult.Won : FairResult.Lost);
    }

    // 시험 메뉴가 바로 끝낼 때도 쓴다
    public void End(FairResult result)
    {
        if (Result == FairResult.None)
            Result = result;
    }

    private static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
}
