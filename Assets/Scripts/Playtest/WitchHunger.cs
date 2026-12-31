using System;
using System.Collections.Generic;
using UnityEngine;

public enum FeedResult
{
    None,      // 아직 먹이는 중
    Full,      // 가득 찼다: 이김
    Starved,   // 0이 됐다: 짐
    TimeUp,    // 시간 안에 못 채웠다: 짐
    HareWon    // 4라운드: 토끼가 경주를 이겼다: 짐
}

// 마녀 먹이기 1라운드의 수치. 게임 중에 안 바뀐다. 규칙표(PlaytestRules)에 둔다. (스테이지 기획서 3장)
[Serializable]
public class WitchHungerNumbers
{
    [Tooltip("게이지를 0에서 100%까지 채우는 데 드는 점수")]
    [SerializeField, Min(1f)] private float fullPoints = 1125f;            // TODO(임시)
    [Tooltip("시작할 때의 게이지 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float startFullness = 0.5f;
    [Tooltip("제한 시간(초)")]
    [SerializeField, Min(1f)] private float timeLimit = 90f;
    [Tooltip("소화력이 바뀌는 게이지 (0~1): 이만큼 차면 한 단계 세진다")]
    [SerializeField] private float[] digestSteps = { 0.5f, 0.75f };
    [Tooltip("단계마다의 소화력(초당 점수). 칸 수마다의 배수(PlaytestLevel)를 곱한다")]
    [SerializeField] private float[] digestPerSecond = { 16f, 22f, 27f };   // TODO(임시): 개발자가 2번, 처음 하는 사람이 3번쯤에 깨도록 계산한 값

    [Header("4라운드: 배부르면 잔다")]
    [Tooltip("배부른 마녀가 자는 시간(초). 자고 나면 시작할 때의 게이지가 된다")]
    [SerializeField, Min(0.1f)] private float sleepSeconds = 30f;   // TODO(임시)
    [Tooltip("깨기 이만큼 전부터 머리 위 방울과 약초 쪽지에서 남은 초를 센다")]
    [SerializeField, Min(0f)] private float wakeWarnSeconds = 5f;   // TODO(임시)
    [Tooltip("약초를 먹고 다음 샌드위치를 먹을 때까지의 소화력 배수")]
    [SerializeField, Min(0f)] private float sleepyDigest = 0.3f;    // TODO(임시)
    [SerializeField, Min(0f)] private float zippyDigest = 1.5f;     // TODO(임시)

    public float SleepSeconds => sleepSeconds;
    public float WakeWarnSeconds => wakeWarnSeconds;
    public float DigestOf(Herb herb) => herb == Herb.Sleepy ? sleepyDigest : herb == Herb.Zippy ? zippyDigest : 1f;
    public float FullPoints => fullPoints;
    public float StartFullness => startFullness;
    public float TimeLimit => timeLimit;
    public float[] DigestSteps => digestSteps;
    public IReadOnlyList<float> DigestPerSecond => digestPerSecond;

    // 제한 시간만 다른 사본. 원래 것은 그대로다 (영주의 성)
    public WitchHungerNumbers WithTimeLimit(float seconds)
    {
        var copy = (WitchHungerNumbers)MemberwiseClone();
        copy.timeLimit = seconds;
        return copy;
    }

    public int StepOf(float fullness)
    {
        int step = 0;
        while (step < digestSteps.Length && step < digestPerSecond.Length - 1 && fullness >= digestSteps[step])
            step++;
        return step;
    }

    public float DigestAt(float fullness) => digestPerSecond[StepOf(fullness)];
}

// 마녀의 만족 게이지와 남은 시간. 일반 C# 클래스(게임 중에 바뀌는 값).
// 먹이면(Feed) 오르고, 시간이 흐르면(Tick) 소화해서 내려간다. 많이 찰수록 빨리 소화한다.
public class WitchHunger
{
    private readonly WitchHungerNumbers numbers;
    private readonly bool sleeps;
    private float points;

    public float DigestRate { get; set; }   // 소화력 배수. 라운드에서는 그대로이고, 끝없는 배고픔에서는 시간이 갈수록 오른다
    public bool Endless { get; }   // 가득 차도 이기지 않고, 제한 시간이 없다. 4라운드에서는 가득 차면 잠들고, 끝없는 배고픔에서는 가득 찬 채로 이어진다
    public float SleepLeft { get; private set; }   // 깰 때까지 남은 시간(초)
    public bool Asleep => SleepLeft > 0f;
    public bool AboutToWake => Asleep && SleepLeft <= numbers.WakeWarnSeconds;
    public Herb Effect { get; private set; }       // 마지막으로 먹은 약초. 다음 샌드위치를 먹을 때까지 간다

    public float Fullness => Mathf.Clamp01(points / numbers.FullPoints);
    public float Peak { get; private set; }        // 이 라운드에서 가장 높이 오른 게이지 (0~1). 장소가 숲으로 바뀌는 기준이라 내려가지 않는다
    public float Elapsed { get; private set; }
    public float TimeLeft => Mathf.Max(0f, numbers.TimeLimit - Elapsed);
    public int DigestStep => numbers.StepOf(Fullness);
    public FeedResult Result { get; private set; } = FeedResult.None;

    public WitchHunger(WitchHungerNumbers numbers, float digestRate, bool endless = false, bool sleeps = false)
    {
        Endless = endless;
        this.numbers = numbers;
        this.sleeps = sleeps;
        DigestRate = digestRate;
        points = numbers.FullPoints * numbers.StartFullness;
        Peak = Fullness;
    }

    public void Tick(float deltaTime)
    {
        if (Result != FeedResult.None)
            return;
        Elapsed += deltaTime;
        if (Asleep)
        {
            // 자는 동안 게이지가 시작할 때의 양까지 천천히 내려간다. 얼마나 더 자는지가 보인다
            SleepLeft = Mathf.Max(0f, SleepLeft - deltaTime);
            points = numbers.FullPoints * Mathf.Lerp(numbers.StartFullness, 1f, SleepLeft / numbers.SleepSeconds);
            return;
        }
        points -= numbers.DigestAt(Fullness) * numbers.DigestOf(Effect) * DigestRate * deltaTime;
        if (points <= 0f)
            Result = FeedResult.Starved;
        else if (!Endless && TimeLeft <= 0f)
            Result = FeedResult.TimeUp;
    }

    public float Room => numbers.FullPoints - points;   // 가득 찰 때까지 남은 점수

    // 샌드위치가 아닌 것으로 게이지만 오른다 (끝없는 배고픔의 선물).
    public void Gain(int amount)
    {
        if (Result == FeedResult.None)
            points = Mathf.Min(numbers.FullPoints, points + amount);
    }

    // 벌칙: 게이지가 바로 깎인다 (2라운드부터의 Backspace). 자는 동안에는 안 깎인다.
    public void Lose(int amount)
    {
        if (Result != FeedResult.None || Asleep)
            return;
        points -= amount;
        if (points <= 0f)
            Result = FeedResult.Starved;
    }

    // 이 점수를 먹이면 가득 차서 이기는가. 4라운드는 가득 차도 이기지 않는다.
    public bool Fills(int score) => !Endless && Result == FeedResult.None && points + score >= numbers.FullPoints;

    public void Feed(int score, Herb herb = Herb.None)
    {
        if (Result != FeedResult.None || Asleep)
            return;
        points += score;
        Peak = Mathf.Max(Peak, Fullness);
        Effect = score > 0 ? herb : Herb.None;   // 빈 샌드위치에 약초만 넣어 먹이지 못하게
        if (points < numbers.FullPoints)
            return;
        points = numbers.FullPoints;
        if (!Endless)
        {
            Result = FeedResult.Full;
            return;
        }
        if (!sleeps)
            return;
        SleepLeft = numbers.SleepSeconds;
        Effect = Herb.None;
    }

    // 게이지가 아닌 이유로 끝난다 (4라운드: 경주가 끝났다).
    public void End(FeedResult result)
    {
        if (Result == FeedResult.None)
            Result = result;
    }
}
