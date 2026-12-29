using System.Globalization;

// 플레이테스트 기록 한 줄 = 구역 확정 하나 (기획서 3.3). 레벨디자인에 쓰는 원본 기록이다.
// 3단계(기록 전송)에서 이 줄을 그대로 구글 시트로 보낸다.
public class PlaytestRecord
{
    public int Round { get; }        // 이 판의 몇 번째 라운드인가 (1부터)
    public int BinCount { get; }
    public int Attempt { get; }      // 이 칸 수로 몇 번째 판인가 (1부터)
    public bool Practice { get; }    // 키 연습 규칙(KeyPlan)을 켰나
    public int Stage { get; }        // 주문 난이도 단계 0~4
    public int OrderInRound { get; } // 이 라운드의 몇 번째 주문인가 (1부터)
    public ZoneType Zone { get; }
    public string Recipe { get; }
    public int RequiredKeys { get; }
    public int PressedKeys { get; }
    public int WrongKeys { get; }
    public int Backspaces { get; }
    public int LostStars { get; }
    public TypingVerdict Verdict { get; }
    public TypingGrade Grade { get; }     // 화면에 뜬 등급 (연속 Great 반영)
    public int Streak { get; }            // 이번까지 이어진 Great 수
    public float Seconds { get; }
    public float KeysPerMinute { get; }   // 확정 순간의 최근 타수. 측정기가 없으면 -1
    public float Accuracy { get; }        // 0~1. 측정기가 없으면 -1
    public int Score { get; }             // 이 조리대의 몫 (샌드위치 점수와 다르다)
    public float Pace { get; }            // 확정 순간의 최근 초당 점수
    public int PaceStage { get; }         // 그때의 음악·풍경 단계
    public float Fullness { get; }        // 그때의 만족 게이지 0~1 (이 샌드위치를 먹이기 전)
    public BugCase Bug { get; }           // 이 조리대에서 뽑힌 벌레. 없는 라운드면 None
    public bool Chased { get; }           // 내쫓았나
    public string EndlessRound { get; }   // 끝없는 배고픔의 어느 라운드인가. 스토리면 빈칸

    public PlaytestRecord(int round, int binCount, int attempt, bool practice, int stage, int orderInRound,
                          ZoneWork work, TypingGrade grade, int streak, float keysPerMinute, float accuracy, int score, float pace, int paceStage, float fullness,
                          BugCase bug, bool chased, string endlessRound)
    {
        EndlessRound = endlessRound;
        Round = round;
        BinCount = binCount;
        Attempt = attempt;
        Practice = practice;
        Stage = stage;
        OrderInRound = orderInRound;
        Zone = work.Zone;
        Recipe = NameOf(work.Sandwich.Order, work.Zone);
        RequiredKeys = work.RequiredKeys;
        PressedKeys = work.PressedKeys;
        WrongKeys = work.WrongKeys;
        Backspaces = work.Backspaces;
        LostStars = work.LostGroups;
        Verdict = work.Verdict;
        Grade = grade;
        Streak = streak;
        Seconds = work.Seconds;
        KeysPerMinute = keysPerMinute;
        Accuracy = accuracy;
        Score = score;
        Pace = pace;
        PaceStage = paceStage;
        Fullness = fullness;
        Bug = bug;
        Chased = chased;
    }

    // 라운드 주문(그림·연타·Shift·양손)은 레시피와 상관없이 만들어지므로 그 주문의 이름을 적는다
    private static string NameOf(SandwichOrder order, ZoneType zone) => order.Shape.Stage switch
    {
        OrderShape.PictureStage => $"Picture {order.Shape.PictureIn(zone).DisplayName}",
        OrderShape.BurstStage => "Burst",
        OrderShape.ThickStage => "Thick",
        OrderShape.DuoStage => "Duo",
        _ => order.Recipe.DisplayName
    };

    public const string CsvHeader =
        "round,bins,attempt,practice,stage,order,zone,recipe,required,pressed,wrong,backspace,lostStars,verdict,seconds,kpm,accuracy,score,pace,paceStage,grade,streak,fullness,bug,chased,endlessRound";

    public string ToCsv() => string.Join(",",
        Round, BinCount, Attempt, Practice ? 1 : 0, Stage, OrderInRound, Zone, Recipe, RequiredKeys, PressedKeys, WrongKeys, Backspaces,
        LostStars, Verdict, Seconds.ToString("F2", CultureInfo.InvariantCulture),
        KeysPerMinute.ToString("F0", CultureInfo.InvariantCulture),
        Accuracy.ToString("F2", CultureInfo.InvariantCulture), Score,
        Pace.ToString("F1", CultureInfo.InvariantCulture), PaceStage, Grade, Streak,
        Fullness.ToString("F2", CultureInfo.InvariantCulture), Bug, Chased ? 1 : 0, EndlessRound);
}
