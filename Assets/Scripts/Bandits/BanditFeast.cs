using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum FeastResult { None, Won, Starved, TimeUp }

// 강도단 먹이기의 수치. 게임 중에 안 바뀐다. BanditRules에 둔다. 처음 값은 시안(Docs/UI/강도단먹이기_정한안_시안.html)의 것이고, 대장의 소화와 한 입은 모의실험을 보고 더 쉽게 했다.
[Serializable]
public class BanditNumbers
{
    [Tooltip("제한 시간(초)")]
    [SerializeField, Min(1f)] private float timeLimit = 150f;             // 사용자가 정함(2027-01-01)
    [Tooltip("부하 하나가 배부르려면 먹어야 하는 샌드위치")]
    [SerializeField, Min(1)] private int sandwichesEach = 2;              // 사용자가 정함(2027-01-01)
    [Tooltip("한꺼번에 앉는 부하")]
    [SerializeField, Min(1)] private int seats = 3;                       // [제안]. 사용자가 아직 정하지 않음
    [Tooltip("뒤에 서 있는 부하가 교대하러 나오는 차례 (뒷줄의 왼쪽부터 0). 개수가 곧 뒤에 선 부하의 수다")]
    [SerializeField] private int[] backOrder = { 1, 3, 0, 4, 2 };         // 부하 여덟은 사용자가 정함. 차례는 TODO(임시)
    [Tooltip("켜면 오른쪽 끝에서 ]를 눌렀을 때 대장으로 돌아간다")]
    [SerializeField] private bool wraps = true;                           // TODO(임시)

    [Header("대장의 게이지 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float bossStart = 0.6f;       // TODO(임시)
    [Tooltip("1초에 소화하는 만큼")]
    [SerializeField, Min(0f)] private float bossDigest = 0.005f;          // 사용자가 정함(2027-01-01): 시안의 0.0085는 초당 2.8타도 절반을 졌다
    [Tooltip("샌드위치 하나에 차는 만큼")]
    [SerializeField, Min(0.01f)] private float bossBite = 0.35f;          // 사용자가 정함(2027-01-01)
    [Tooltip("부하를 모두 채운 뒤에 샌드위치 하나에 차는 만큼")]
    [SerializeField, Min(0.01f)] private float bossLastBite = 0.35f;      // 사용자가 정함(2027-01-01)
    [Tooltip("이보다 낮으면 위급하다고 보여 준다")]
    [SerializeField, Range(0f, 1f)] private float bossDanger = 0.25f;     // TODO(임시)

    [Header("샌드위치")]
    [Tooltip("주문대로 만든 비율이 이 이상이면 온전한 하나로 친다. 모자라면 그 비율만큼만 찬다")]
    [SerializeField, Range(0f, 1f)] private float goodEnough = 0.8f;      // TODO(임시)

    public float TimeLimit => timeLimit;
    public int SandwichesEach => sandwichesEach;
    public int Seats => seats;
    public IReadOnlyList<int> BackOrder => backOrder;
    public int Minions => seats + backOrder.Length;
    public bool Wraps => wraps;
    public float BossStart => bossStart;
    public float BossDigest => bossDigest;
    public float BossBite => bossBite;
    public float BossLastBite => bossLastBite;
    public float BossDanger => bossDanger;

    // right: 주문대로 만든 비율(0~1). 샌드위치 몇 개로 치나
    public float WorthOf(float right) => right >= goodEnough ? 1f : Mathf.Clamp01(right);
}

// 강도단 먹이기 한 판의 규칙. 일반 C# 클래스(게임 중에 바뀌는 값)이고 화면과 입력을 모른다. (Docs/공모전_스토리.md 2장)
// 대장만 소화한다: 게이지가 저절로 내려가고, 바닥나면 진다. 부하는 채운 만큼 그대로 있고, 배부르면 뒤에 선 배고픈 부하와 바로 바뀐다.
// 부하를 모두 채운 다음 대장까지 가득 채우면 이긴다. 그전에는 대장이 가득 차도 끝나지 않는다.
// 자리는 왼쪽부터 0이 대장, 1부터 앉은 부하다. 고른 자리는 사람이 바뀌어도 그대로다.
public class BanditFeast
{
    // 자리 하나에서 부하가 바뀌었다
    public readonly struct Swap
    {
        public int Seat { get; }       // 1부터
        public int Out { get; }        // 배부른 부하의 번호 (0부터)
        public int In { get; }
        public int BackPlace { get; }  // 뒷줄의 몇 번째 자리에서 나왔나. 배부른 부하가 그리로 간다

        public Swap(int seat, int outgoing, int incoming, int backPlace)
        {
            Seat = seat;
            Out = outgoing;
            In = incoming;
            BackPlace = backPlace;
        }
    }

    public const int Boss = 0;              // 대장의 자리
    private const float Full = 0.999f;      // 나누어 더한 값이 1에 조금 모자라도 배부른 것이다

    private readonly BanditNumbers numbers;
    private readonly float[] fed;           // 부하마다 배부른 정도(0~1)
    private readonly int[] seated;          // 자리마다 앉은 부하
    private readonly int[] back;            // 뒷줄의 자리마다 선 부하

    public float BossFullness { get; private set; }
    public float Elapsed { get; private set; }
    public float TimeLeft => Mathf.Max(0f, numbers.TimeLimit - Elapsed);
    public FeastResult Result { get; private set; }
    public int Selected { get; private set; } = 1;   // 지금 먹일 자리. 부하부터 시작한다
    public int SeatCount => numbers.Seats + 1;       // 대장까지
    public int Sandwiches { get; private set; }      // 먹인 수
    public int Left => fed.Count(each => each < Full);   // 아직 배고픈 부하의 수
    public bool BossInDanger => BossFullness < numbers.BossDanger;

    public event Action<int> Fed;            // 이 자리가 한 입 먹었다. 배불러서 바뀌기 전에 알린다
    public event Action<Swap> Swapped;

    public BanditFeast(BanditNumbers numbers)
    {
        this.numbers = numbers;
        BossFullness = numbers.BossStart;
        fed = new float[numbers.Minions];
        seated = Enumerable.Range(0, numbers.Seats).ToArray();
        back = Enumerable.Range(numbers.Seats, numbers.BackOrder.Count).ToArray();
    }

    public int MinionAt(int seat) => seated[seat - 1];
    public int MinionBehind(int place) => back[place];
    public bool IsFull(int minion) => fed[minion] >= Full;
    public float FullnessAt(int seat) => seat == Boss ? BossFullness : Mathf.Clamp01(fed[MinionAt(seat)]);

    public void Tick(float deltaTime)
    {
        if (Result != FeastResult.None)
            return;
        Elapsed += deltaTime;
        BossFullness = Mathf.Max(0f, BossFullness - numbers.BossDigest * deltaTime);
        if (BossFullness <= 0f)
            Result = FeastResult.Starved;
        else if (TimeLeft <= 0f)
            Result = FeastResult.TimeUp;
    }

    // 규칙이 아닌 까닭으로 끝낸다 (에디터의 시험 메뉴)
    public void End(FeastResult result)
    {
        if (Result == FeastResult.None)
            Result = result;
    }

    // 먹일 자리를 옮긴다. step: 왼쪽 -1, 오른쪽 1
    public void Select(int step)
    {
        int next = Selected + step;
        Selected = numbers.Wraps ? (next % SeatCount + SeatCount) % SeatCount : Mathf.Clamp(next, 0, SeatCount - 1);
    }

    // 다 만든 샌드위치를 고른 자리에 준다. right: 주문대로 만든 비율(0~1)
    public void Feed(float right)
    {
        if (Result != FeastResult.None)
            return;
        Sandwiches++;
        float worth = numbers.WorthOf(right);
        if (Selected == Boss)
            BossFullness = Mathf.Min(1f, BossFullness + worth * (Left == 0 ? numbers.BossLastBite : numbers.BossBite));
        else
            fed[MinionAt(Selected)] += worth / numbers.SandwichesEach;
        Fed?.Invoke(Selected);
        if (Selected == Boss)
        {
            if (Left == 0 && BossFullness >= Full)
                Result = FeastResult.Won;
        }
        else if (IsFull(MinionAt(Selected)))
            CallNext(Selected);
    }

    // 뒤에 배고픈 부하가 남아 있으면 바꿔 앉힌다. 없으면 배부른 채로 앉아 있는다
    private void CallNext(int seat)
    {
        foreach (int place in numbers.BackOrder)
        {
            int next = back[place];
            if (IsFull(next))
                continue;
            int done = seated[seat - 1];
            seated[seat - 1] = next;
            back[place] = done;
            Swapped?.Invoke(new Swap(seat, done, next, place));
            return;
        }
    }
}
