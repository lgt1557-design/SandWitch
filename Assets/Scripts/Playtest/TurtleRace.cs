using System;
using UnityEngine;

// 숲 4라운드의 차례 (스테이지 기획서 3장 "토끼와 거북이"). 장면에서는 주문과 소화를 멈추고 경주장 말고는 어둡게 한다.
public enum RacePhase
{
    Running,     // 경주. 마녀가 자는 동안 앞선 동물이 샌드위치를 먹는다
    HareWon,     // 장면: 토끼가 이겼다
    TurtleWon,   // 장면: 거북이가 이겼다
    Won,         // 장면까지 끝났다: 클리어
    Lost         // 장면까지 끝났다: 패배
}

// 샌드위치에 넣는 마녀의 약초. 하나만 넣거나 안 넣는다.
public enum Herb
{
    None,
    Sleepy,   // 진정제: 마녀는 소화가 느려지고, 동물은 잠든다
    Zippy     // 각성제: 마녀는 소화가 빨라지고, 동물은 깨어나 빨라진다
}

// 경주의 수치. 게임 중에 안 바뀐다. 규칙표(PlaytestRules)에 둔다.
// 지금 값의 뜻: 아무도 안 먹으면 토끼가 3분 7초쯤에 이긴다. 초당 24점인 사람이 약초를 거의 맞게 고르면 3분쯤에 거북이가 이긴다.
[Serializable]
public class TurtleRaceNumbers
{
    [SerializeField, Min(1)] private int laps = 7;
    [Tooltip("1초에 도는 바퀴 수")]
    [SerializeField, Min(0f)] private float hareSpeed = 0.0375f;      // TODO(임시)
    [SerializeField, Min(0f)] private float turtleSpeed = 0.0268f;    // TODO(임시)
    [Tooltip("진정제: 샌드위치 100점마다 자는 시간(초)")]
    [SerializeField, Min(0f)] private float sleepSeconds = 10f;       // TODO(임시)
    [Tooltip("각성제: 샌드위치 100점마다 더 가는 거리(바퀴)")]
    [SerializeField, Min(0f)] private float boostLaps = 0.35f;        // TODO(임시)
    [Tooltip("각성제를 먹고 달리는 동안 빨라지는 만큼 (바퀴/초)")]
    [SerializeField, Min(0.01f)] private float boostSpeed = 0.233f;   // TODO(임시)
    [Tooltip("깨기 전에 뒤척이며 머리 위 방울로 남은 초를 세는 시간(초)")]
    [SerializeField, Min(0f)] private float warnSeconds = 5f;         // TODO(임시)

    [Header("뒤처진 쪽 돕기: 실력에 따라 차이가 너무 벌어지지 않게")]
    [Tooltip("토끼가 한 바퀴 뒤질 때마다 빨라지는 비율 (0.6 = 60%)")]
    [SerializeField, Min(0f)] private float hareCatchUp = 0.6f;       // TODO(임시)
    [Tooltip("토끼가 빨라지는 한도")]
    [SerializeField, Min(0f)] private float hareCatchUpMax = 1.2f;    // TODO(임시)
    [Tooltip("거북이가 한 바퀴 뒤질 때마다 빨라지는 비율")]
    [SerializeField, Min(0f)] private float turtleCatchUp = 0.3f;     // TODO(임시)
    [Tooltip("거북이가 빨라지는 한도")]
    [SerializeField, Min(0f)] private float turtleCatchUpMax = 0.6f;  // TODO(임시)
    [Tooltip("자던 토끼가 이만큼(바퀴) 뒤지면 깬다")]
    [SerializeField, Min(0f)] private float hareWakeGap = 1f;         // TODO(임시)

    [Header("장면")]
    [SerializeField, Min(0f)] private float endSeconds = 4f;          // TODO(임시)
    [Tooltip("장면이 시작되고 이만큼은 Enter로 넘기지 못한다(초). 치던 Enter가 장면을 넘기지 않게")]
    [SerializeField, Min(0f)] private float skipAfterSeconds = 1f;    // TODO(임시)
    [Tooltip("장면의 마지막 이만큼(초) 동안 화면이 다시 밝아진다")]
    [SerializeField, Min(0f)] private float closeSeconds = 0.5f;      // TODO(임시)

    // 토끼의 빠르기만 다른 사본. 원래 것은 그대로다 (영주의 성)
    public TurtleRaceNumbers WithHareSpeed(float speed)
    {
        var copy = (TurtleRaceNumbers)MemberwiseClone();
        copy.hareSpeed = speed;
        return copy;
    }

    public int Laps => laps;
    public float HareSpeed => hareSpeed;
    public float TurtleSpeed => turtleSpeed;
    public float SleepSeconds => sleepSeconds;
    public float BoostLaps => boostLaps;
    public float BoostSpeed => boostSpeed;
    public float WarnSeconds => warnSeconds;
    public float HareWakeGap => hareWakeGap;
    // 이만큼(바퀴) 뒤졌을 때의 빠르기 배수. 앞서거나 나란하면 1
    public float HarePace(float behind) => 1f + Mathf.Clamp(behind * hareCatchUp, 0f, hareCatchUpMax);
    public float TurtlePace(float behind) => 1f + Mathf.Clamp(behind * turtleCatchUp, 0f, turtleCatchUpMax);
    public float EndSeconds => endSeconds;
    public float SkipAfterSeconds => skipAfterSeconds;
    public float CloseSeconds => closeSeconds;
}

// 경주하는 동물 하나: 얼마나 왔나, 얼마나 더 자나, 먹고 더 달릴 거리가 얼마나 남았나.
public class Racer
{
    private readonly TurtleRaceNumbers numbers;
    private readonly float speed;
    private float sleepLeft;   // 초
    private float boostLeft;   // 바퀴

    public float Progress { get; private set; }   // 달린 바퀴 수
    public int Eaten { get; private set; }
    public float SleepLeft => sleepLeft;
    public bool Asleep => sleepLeft > 0f;
    public bool AboutToWake => Asleep && sleepLeft <= numbers.WarnSeconds;
    public bool Boosting => !Asleep && boostLeft > 0f;

    public Racer(TurtleRaceNumbers numbers, float speed)
    {
        this.numbers = numbers;
        this.speed = speed;
    }

    // 점수가 높은 샌드위치일수록 오래 자거나 멀리 달린다. 약초가 없거나 0점이면(빈 샌드위치에 약초만 넣은 것) 먹기만 한다.
    public void Eat(int score, Herb herb)
    {
        Eaten++;
        if (score <= 0)
            return;
        float strength = score / 100f;
        if (herb == Herb.Sleepy)
        {
            sleepLeft += strength * numbers.SleepSeconds;
            boostLeft = 0f;
        }
        else if (herb == Herb.Zippy)
        {
            sleepLeft = 0f;
            boostLeft += strength * numbers.BoostLaps;
        }
    }

    public void Wake() => sleepLeft = 0f;

    // pace: 원래 빠르기의 몇 배로 달리나. 각성제로 더 가는 거리에는 곱하지 않는다
    public void Run(float deltaTime, float pace)
    {
        if (Asleep)
        {
            sleepLeft -= deltaTime;
            return;
        }
        float boost = Mathf.Min(boostLeft, numbers.BoostSpeed * deltaTime);
        boostLeft -= boost;
        Progress += speed * pace * deltaTime + boost;
    }
}

// 토끼와 거북이 경주의 진행. 일반 C# 클래스(게임 중에 바뀌는 값).
// 마녀·주문·점수는 모른다. 시간을 흘리고(Tick) 샌드위치를 먹이는(Feed) 일은 PlaytestRun이 한다.
public class TurtleRace
{
    private readonly TurtleRaceNumbers numbers;

    public RacePhase Phase { get; private set; } = RacePhase.Running;
    public float PhaseSeconds { get; private set; }   // 이 차례가 시작되고 지난 시간
    // 장면: 주문과 소화가 멈춘다
    public bool InScene => SceneSeconds > 0f;
    public bool Spotlit => InScene && !SceneEnding;    // 경주장 말고는 어둡게 한다
    private bool SceneEnding => InScene && PhaseSeconds >= SceneSeconds - numbers.CloseSeconds;
    public float CloseSeconds => numbers.CloseSeconds;
    public bool CanSkip => InScene && !SceneEnding && PhaseSeconds >= numbers.SkipAfterSeconds;
    public int Laps => numbers.Laps;
    public bool HareIsFaster => numbers.HareSpeed > numbers.TurtleSpeed;   // 약초 없이 나란히 달릴 때
    public Racer Hare { get; }
    public Racer Turtle { get; }
    // 앞선 동물. 샌드위치는 완성한 순간 앞선 쪽이 먹는다. 나란하면 토끼
    public Racer Leader => Turtle.Progress > Hare.Progress ? Turtle : Hare;

    // 장면의 길이. 장면이 아니면 0
    private float SceneSeconds => Phase switch
    {
        RacePhase.HareWon or RacePhase.TurtleWon => numbers.EndSeconds,
        _ => 0f
    };

    public TurtleRace(TurtleRaceNumbers numbers)
    {
        this.numbers = numbers;
        Hare = new Racer(numbers, numbers.HareSpeed);
        Turtle = new Racer(numbers, numbers.TurtleSpeed);
    }

    public void Tick(float deltaTime)
    {
        PhaseSeconds += deltaTime;
        if (Phase == RacePhase.Running)
            Run(deltaTime);
        else if (InScene && PhaseSeconds >= SceneSeconds)
            StartPhase(Phase == RacePhase.TurtleWon ? RacePhase.Won : RacePhase.Lost);
    }

    // Enter로 장면을 넘긴다. 화면이 밝아지는 동안만 남긴다.
    public void SkipScene()
    {
        if (CanSkip)
            PhaseSeconds = SceneSeconds - numbers.CloseSeconds;
    }

    public void Feed(int score, Herb herb)
    {
        if (Phase == RacePhase.Running)
            Leader.Eat(score, herb);
    }

    private void Run(float deltaTime)
    {
        // 뒤처진 쪽이 힘을 낸다. 많이 뒤진 토끼는 자다가도 깬다
        float hareBehind = Turtle.Progress - Hare.Progress;
        if (hareBehind > numbers.HareWakeGap)
            Hare.Wake();
        Hare.Run(deltaTime, numbers.HarePace(hareBehind));
        Turtle.Run(deltaTime, numbers.TurtlePace(-hareBehind));
        if (Leader.Progress >= numbers.Laps)
            StartPhase(Leader == Turtle ? RacePhase.TurtleWon : RacePhase.HareWon);
    }

    private void StartPhase(RacePhase phase)
    {
        Phase = phase;
        PhaseSeconds = 0f;
    }
}
