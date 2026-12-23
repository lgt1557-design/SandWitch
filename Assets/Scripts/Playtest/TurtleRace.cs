using System;
using System.Collections.Generic;
using UnityEngine;

// 숲 4라운드의 차례 (스테이지 기획서 3장 "토끼와 거북이"). 장면에서는 주문과 소화를 멈추고 화면을 확대한다.
public enum RacePhase
{
    Entrance,       // 장면: 토끼와 거북이가 나타난다
    Running,        // 경주. 샌드위치를 마녀나 경주에 준다
    HareWon,        // 장면: 토끼가 이겼다
    TurtleWon,      // 장면: 거북이가 이겼다
    Beating,        // 장면: 토끼가 거북이를 팬다. 여기부터 지면 경주를 다시 하지 않고 이 장면부터 한다
    Axe,            // 연못가의 도끼를 / 로 던진다. 주문과 소화는 계속된다
    Spirit,         // 산신령이 도끼를 하나씩 묻는다. 주문과 소화는 계속되고, 대답할 시간은 제한이 없다
    Dust,           // 도끼를 받았다: 쇳가루가 들어간 샌드위치를 만든다. 마녀가 먹으면 패배
    Poisoned,       // 장면: 마녀가 가루를 먹었다
    Revenge,        // 장면: 모두 거절했다. 안대를 쓴 거북이가 토끼를 이긴다
    LastSandwich,   // 장면: 토끼 샌드위치가 저절로 만들어진다
    Feast,          // 장면: 마녀가 토끼 샌드위치를 먹고 게이지가 가득 찬다
    Won,            // 그 장면까지 끝났다: 클리어
    Lost            // 진 장면(HareWon, Poisoned)까지 끝났다: 패배
}

// 산신령이 내미는 도끼. 묻는 순서대로.
public enum AxeOffer
{
    Gold,
    Silver,
    All    // "정직하구나, 셋 다 가져라" 함정
}

// 경주의 수치. 게임 중에 안 바뀐다. 규칙표(PlaytestRules)에 둔다.
// 지금 값의 뜻: 아무도 안 먹으면 토끼가 87초쯤에 이기고, 거북이는 200점짜리 샌드위치 4개쯤을 먹어야 이긴다.
[Serializable]
public class TurtleRaceNumbers
{
    [SerializeField, Min(1)] private int laps = 3;
    [Tooltip("1초에 도는 바퀴 수")]
    [SerializeField, Min(0f)] private float hareSpeed = 0.077f;       // TODO(임시)
    [SerializeField, Min(0f)] private float turtleSpeed = 0.0125f;    // TODO(임시)
    [Tooltip("토끼가 깨어 있는 시간과 자는 시간(초). 자는 시간은 샌드위치 하나를 만들 시간보다 길게")]
    [SerializeField, Min(0.1f)] private float hareAwakeSeconds = 9f;  // TODO(임시)
    [SerializeField, Min(0.1f)] private float hareSleepSeconds = 12f; // TODO(임시)
    [Tooltip("자기 전에 하품하는 시간, 깨기 전에 뒤척이는 시간(초)")]
    [SerializeField, Min(0f)] private float warnSeconds = 2f;         // TODO(임시)
    [Tooltip("샌드위치 100점마다 더 가는 거리(바퀴)")]
    [SerializeField, Min(0f)] private float turtleBoost = 0.24f;      // TODO(임시)
    [SerializeField, Min(0f)] private float hareBoost = 0.12f;        // TODO(임시)
    [Tooltip("먹고 나서 달리는 동안 빨라지는 만큼 (바퀴/초)")]
    [SerializeField, Min(0.01f)] private float boostSpeed = 0.1f;     // TODO(임시)

    [Header("장면")]
    [SerializeField, Min(0f)] private float entranceSeconds = 8f;     // TODO(임시)
    [SerializeField, Min(0f)] private float endSeconds = 4f;          // TODO(임시)
    [Tooltip("장면이 시작되고 이만큼은 Enter로 넘기지 못한다(초). 치던 Enter가 장면을 넘기지 않게")]
    [SerializeField, Min(0f)] private float skipAfterSeconds = 1f;    // TODO(임시)

    [Tooltip("장면의 마지막 이만큼(초) 동안 화면이 제자리로 돌아간다. 주문이 시작될 때 연못이 주문서를 가리지 않게")]
    [SerializeField, Min(0f)] private float closeSeconds = 0.5f;      // TODO(임시)

    [SerializeField, Min(0f)] private float beatingSeconds = 4f;      // TODO(임시)
    [SerializeField, Min(0f)] private float revengeSeconds = 7f;      // TODO(임시)
    [SerializeField, Min(0f)] private float poisonedSeconds = 3f;     // TODO(임시)
    [SerializeField, Min(0f)] private float feastSeconds = 3f;        // TODO(임시)

    [Header("산신령")]
    [Tooltip("도끼를 던지고 산신령이 올라와 물을 때까지(초)")]
    [SerializeField, Min(0f)] private float riseSeconds = 1.6f;       // TODO(임시)
    [Tooltip("대답한 뒤 다음 질문까지(초). 두 번 눌린 키가 다음 질문에 대답하지 않게")]
    [SerializeField, Min(0f)] private float nextQuestionSeconds = 0.6f;   // TODO(임시)
    [Tooltip("금가루, 은가루, 쇳가루 순서. 금도끼는 금가루, 은도끼는 은가루, 셋 다 받으면 모두 들어간다")]
    [SerializeField] private IngredientData[] dusts = new IngredientData[0];
    [SerializeField, Min(1)] private int dustAmount = 2;              // TODO(임시)

    [Header("토끼 샌드위치")]
    [Tooltip("통이 없는 특별한 재료. 주문서에 저절로 채워진다")]
    [SerializeField] private IngredientData rabbit;
    [SerializeField, Min(1)] private int rabbitAmount = 3;            // TODO(임시)
    [SerializeField] private string rabbitTitle = "Rabbit Sandwich";
    [Tooltip("저절로 만들어지는 시간(초). 절반은 고기 조리대, 절반은 야채 조리대")]
    [SerializeField, Min(0.1f)] private float rabbitSeconds = 2f;     // TODO(임시)

    public int Laps => laps;
    public float HareSpeed => hareSpeed;
    public float TurtleSpeed => turtleSpeed;
    public float HareAwakeSeconds => hareAwakeSeconds;
    public float HareSleepSeconds => hareSleepSeconds;
    public float WarnSeconds => warnSeconds;
    public float TurtleBoost => turtleBoost;
    public float HareBoost => hareBoost;
    public float BoostSpeed => boostSpeed;
    public float EntranceSeconds => entranceSeconds;
    public float EndSeconds => endSeconds;
    public float BeatingSeconds => beatingSeconds;
    public float RevengeSeconds => revengeSeconds;
    public float PoisonedSeconds => poisonedSeconds;
    public float FeastSeconds => feastSeconds;
    public float RiseSeconds => riseSeconds;
    public float NextQuestionSeconds => nextQuestionSeconds;
    public int DustAmount => dustAmount;
    public IReadOnlyList<IngredientData> DustsOf(AxeOffer offer) => offer == AxeOffer.All ? dusts : new[] { dusts[(int)offer] };
    public float SkipAfterSeconds => skipAfterSeconds;
    public float CloseSeconds => closeSeconds;
    public IngredientData Rabbit => rabbit;
    public int RabbitAmount => rabbitAmount;
    public string RabbitTitle => rabbitTitle;
    public float RabbitSeconds => rabbitSeconds;
}

// 경주하는 동물 하나: 얼마나 왔나, 먹고 더 달릴 거리가 얼마나 남았나.
public class Racer
{
    private float boostLeft;   // 바퀴

    public float Progress { get; private set; }   // 달린 바퀴 수
    public int Eaten { get; private set; }
    public bool Boosting => boostLeft > 0f;

    public void Eat(float distance)
    {
        Eaten++;
        boostLeft += distance;
    }

    public void Run(float speed, float boostSpeed, float deltaTime)
    {
        float boost = Mathf.Min(boostLeft, boostSpeed * deltaTime);
        boostLeft -= boost;
        Progress += speed * deltaTime + boost;
    }
}

// 토끼와 거북이 이야기의 진행. 일반 C# 클래스(게임 중에 바뀌는 값).
// 마녀·주문·점수는 모른다. 시간을 흘리고(Tick) 샌드위치를 먹이는(Feed) 일은 PlaytestRun이 한다.
public class TurtleRace
{
    private readonly TurtleRaceNumbers numbers;
    private float phaseSeconds;   // 이 차례가 시작되고 지난 시간
    private float napSeconds;     // 깨어 있거나 잔 시간
    private float waitSeconds;    // 산신령이 다음 질문을 할 때까지 남은 시간

    public RacePhase Phase { get; private set; }
    public float PhaseSeconds => phaseSeconds;
    // 장면: 주문과 소화가 멈춘다
    public bool InScene => SceneSeconds > 0f;
    // 화면을 연못으로 확대한다. 샌드위치가 만들어지고 마녀가 먹는 장면은 조리대와 마녀가 보여야 해서 확대하지 않는다
    public bool Zoomed => InScene && Phase != RacePhase.Poisoned && Phase != RacePhase.LastSandwich && Phase != RacePhase.Feast && !(SceneEnding && Phase != RacePhase.TurtleWon);   // 거북이가 이긴 장면은 화풀이로 이어진다
    private bool SceneEnding => InScene && phaseSeconds >= SceneSeconds - numbers.CloseSeconds;
    public float CloseSeconds => numbers.CloseSeconds;
    public bool CanSkip => InScene && !SceneEnding && phaseSeconds >= numbers.SkipAfterSeconds;
    public Racer Hare { get; } = new Racer();
    public Racer Turtle { get; } = new Racer();
    public bool HareAsleep { get; private set; }
    // 하품(깨어 있을 때)이나 뒤척임(잘 때): 곧 바뀐다
    public bool HareAboutToChange => Phase == RacePhase.Running && NapLength - napSeconds <= numbers.WarnSeconds;
    public int Laps => numbers.Laps;

    public bool RaceOver => Phase >= RacePhase.Beating && Phase != RacePhase.Lost;   // 거북이가 이긴 뒤의 이야기
    public AxeOffer Offer { get; private set; }     // 지금 묻는 도끼
    public bool Asking => Phase == RacePhase.Spirit && waitSeconds <= 0f;   // 대답을 기다린다
    public AxeOffer? Taken { get; private set; }    // 받은 도끼. 안 받았으면 null

    // 장면의 길이. 장면이 아니면 0
    private float SceneSeconds => Phase switch
    {
        RacePhase.Entrance => numbers.EntranceSeconds,
        RacePhase.HareWon or RacePhase.TurtleWon => numbers.EndSeconds,
        RacePhase.Beating => numbers.BeatingSeconds,
        RacePhase.Poisoned => numbers.PoisonedSeconds,
        RacePhase.Revenge => numbers.RevengeSeconds,
        RacePhase.LastSandwich => numbers.RabbitSeconds,
        RacePhase.Feast => numbers.FeastSeconds,
        _ => 0f
    };
    private float NapLength => HareAsleep ? numbers.HareSleepSeconds : numbers.HareAwakeSeconds;

    // raceWon: 앞 판에서 경주를 이겼으니 그 뒤부터 한다
    public TurtleRace(TurtleRaceNumbers numbers, bool raceWon)
    {
        this.numbers = numbers;
        Phase = raceWon ? RacePhase.Beating : RacePhase.Entrance;
    }

    public void Tick(float deltaTime)
    {
        phaseSeconds += deltaTime;
        waitSeconds -= deltaTime;
        if (Phase == RacePhase.Running)
            Run(deltaTime);
        else if (InScene && phaseSeconds >= SceneSeconds)
            EndScene();
    }

    // Enter로 장면을 넘긴다. 화면이 제자리로 돌아가는 동안만 남긴다.
    public void SkipScene()
    {
        if (CanSkip)
            phaseSeconds = SceneSeconds - numbers.CloseSeconds;
    }

    // 샌드위치를 경주에 준다. 토끼가 자고 있을 때만 거북이가 먹는다.
    public void Feed(int score)
    {
        if (Phase != RacePhase.Running)
            return;
        if (HareAsleep)
            Turtle.Eat(score / 100f * numbers.TurtleBoost);
        else
            Hare.Eat(score / 100f * numbers.HareBoost);
    }

    // 도끼를 연못에 던진다.
    public void ThrowAxe()
    {
        if (Phase != RacePhase.Axe)
            return;
        StartPhase(RacePhase.Spirit);
        waitSeconds = numbers.RiseSeconds;
    }

    // 산신령에게 대답한다. 하나라도 받으면 가루 샌드위치, 셋 다 거절하면 거북이의 복수.
    public void Answer(bool take)
    {
        if (!Asking)
            return;
        if (take)
        {
            Taken = Offer;
            StartPhase(RacePhase.Dust);
        }
        else if (Offer == AxeOffer.All)
            StartPhase(RacePhase.Revenge);
        else
        {
            Offer++;
            waitSeconds = numbers.NextQuestionSeconds;
        }
    }

    // 마녀가 가루 샌드위치를 먹었다.
    public void EatDust()
    {
        if (Phase == RacePhase.Dust)
            StartPhase(RacePhase.Poisoned);
    }

    private void Run(float deltaTime)
    {
        napSeconds += deltaTime;
        if (napSeconds >= NapLength)
        {
            napSeconds = 0f;
            HareAsleep = !HareAsleep;
        }
        if (!HareAsleep)
            Hare.Run(numbers.HareSpeed, numbers.BoostSpeed, deltaTime);
        Turtle.Run(numbers.TurtleSpeed, numbers.BoostSpeed, deltaTime);

        if (Turtle.Progress >= numbers.Laps && Turtle.Progress >= Hare.Progress)
            StartPhase(RacePhase.TurtleWon);
        else if (Hare.Progress >= numbers.Laps)
            StartPhase(RacePhase.HareWon);
    }

    private void EndScene() => StartPhase(Phase switch
    {
        RacePhase.Entrance => RacePhase.Running,
        RacePhase.TurtleWon => RacePhase.Beating,
        RacePhase.Beating => RacePhase.Axe,
        RacePhase.Revenge => RacePhase.LastSandwich,
        RacePhase.LastSandwich => RacePhase.Feast,
        RacePhase.Feast => RacePhase.Won,
        _ => RacePhase.Lost
    });

    private void StartPhase(RacePhase phase)
    {
        Phase = phase;
        phaseSeconds = 0f;
        HareAsleep &= phase == RacePhase.TurtleWon;   // 거북이가 이기는 순간까지는 자고 있을 수 있다
    }
}
