using System;
using System.Collections.Generic;
using UnityEngine;

// 성에서 받는 돈 (브론즈)
[Serializable]
public class CastlePay
{
    [Tooltip("네 라운드를 다 이기면: 최근에 장사한 사흘 가운데 가장 많이 번 날의 몇 배를 받나")]
    [SerializeField, Min(0f)] private float winRate = 1.5f;                 // 사용자가 정함(2026-12-31)
    [Tooltip("한 번이라도 지면: 먹인 수와 상관없이 받는 푼돈 (브론즈)")]
    [SerializeField, Min(0)] private int consolation = 5 * Coins.Silver;    // TODO(임시)

    // bestDay: 가장 많이 번 날에 번 돈. 아주 적게 번 가게도 이기면 푼돈보다 적게 받지는 않는다
    public int For(bool won, int bestDay) => won ? Mathf.Max(consolation, Mathf.RoundToInt(bestDay * winRate)) : consolation;
}

// 하인이 언제 오나
[Serializable]
public class CastleSchedule
{
    [Tooltip("하인이 처음 오는 저녁 (며칠째)")]
    [SerializeField, Min(1)] private int firstDay = 2;            // TODO(임시): 이야기와_에피소드_제안.md의 제안
    [Tooltip("처음 성공하기 전에 거절하면 며칠 뒤에 다시 오나")]
    [SerializeField, Min(1)] private int daysAfterRefusal = 1;    // 사용자가 정함(2026-12-31)
    [Tooltip("처음 성공하기 전에 지면, 성에 다녀온 날부터 며칠 뒤 저녁에 다시 오나. 아래의 피하는 요일이면 다음 날로 미룬다")]
    [SerializeField, Min(1)] private int daysAfterLoss = 2;       // 사용자가 정함(2026-12-31)
    [Tooltip("한 번 성공한 뒤에는 하인이 왔던 날부터 며칠 뒤에 다시 오나. 거절하거나 져도 같다")]
    [SerializeField, Min(1)] private int daysBetween = 7;         // 사용자가 정함(2026-12-31). 거절했을 때도 같은 것은 TODO(임시)
    [Tooltip("한 번 성공한 뒤와, 처음 성공하기 전에 졌을 때 이 요일을 피해 온다. 걸리면 다음 날로 미룬다. 처음 성공하기 전에 거절했을 때는 피하지 않는다. 마르타가 오는 날이다")]
    [SerializeField] private Weekday avoid = Weekday.Monday | Weekday.Thursday;   // 사용자가 정함(2026-12-31)

    public int FirstDay => firstDay;
    public int DaysAfterRefusal => daysAfterRefusal;
    public int DaysAfterLoss => daysAfterLoss;
    public int DaysBetween => daysBetween;
    public bool Avoids(Weekday day) => (avoid & day) != 0;
}

// 성의 어려움 한 벌. 숲의 규칙표(PlaytestRules)에서 여기 적힌 것만 바꿔 쓴다. (Docs/성_난이도_제안.md 1장)
[Serializable]
public class CastleHardness
{
    [Tooltip("1~3라운드의 제한 시간(초)")]
    [SerializeField, Min(1f)] private float timeLimit = 90f;
    [Tooltip("4라운드의 토끼가 1초에 도는 바퀴 수")]
    [SerializeField, Min(0f)] private float hareSpeed = 0.0375f;
    [SerializeField] private List<PlaytestRound> rounds = new List<PlaytestRound>();

    public float TimeLimit => timeLimit;
    public float HareSpeed => hareSpeed;
    public IReadOnlyList<PlaytestRound> Rounds => rounds;

    public CastleHardness(float timeLimit, float hareSpeed, params PlaytestRound[] rounds)
    {
        this.timeLimit = timeLimit;
        this.hareSpeed = hareSpeed;
        this.rounds.AddRange(rounds);
    }
}

// 영주의 성에 다녀오는 일의 수치. 게임 중에 안 바뀐다. 가게(ShopDay)가 가지고 있다가 떠날 때 쪽지(CastleVisit)에 담아 성으로 보낸다.
[CreateAssetMenu(fileName = "CastleRules", menuName = "Sandwich/Castle Rules")]
public class CastleRules : ScriptableObject
{
    [SerializeField] private CastlePay pay = new CastlePay();
    [SerializeField] private CastleSchedule schedule = new CastleSchedule();
    [Tooltip("성에서 돌아오는 시각 (0시부터 지난 분). 더 늦게 떠났으면 떠난 시각 그대로다")]
    [SerializeField, Range(VillageDay.Start, VillageDay.End - 1)] private int returnMinute = 18 * 60;   // TODO(임시)
    [Tooltip("첫 방문과, 지난번에 졌을 때의 어려움")]
    [SerializeField] private CastleHardness gentle = NewGentle();
    [Tooltip("지난번에 이겼을 때의 어려움")]
    [SerializeField] private CastleHardness normal = NewNormal();

    public CastlePay Pay => pay;
    public CastleSchedule Schedule => schedule;
    public int ReturnMinute => returnMinute;
    public CastleHardness HardnessAfter(bool wonLast) => wonLast ? normal : gentle;

    // TODO(임시): 모의계산으로 정한 값 (사용자, 2026-12-31). 해 보고 바꾼다
    public static CastleHardness NewGentle() => new CastleHardness(120f, 0.022f,
        new PlaytestRound(0, 0.3f),
        new PlaytestRound(10, 0.3f, guests: true),
        new PlaytestRound(10, 0.2f, bugChance: 0.3f, guests: true),
        new PlaytestRound(10, 0.3f, race: true));

    public static CastleHardness NewNormal() => new CastleHardness(90f, 0.034f,
        new PlaytestRound(0, 0.6f),
        new PlaytestRound(20, 0.6f, guests: true),
        new PlaytestRound(20, 0.5f, bugChance: 0.6f, guests: true),
        new PlaytestRound(20, 0.7f, bugChance: 0.3f, race: true));
}
