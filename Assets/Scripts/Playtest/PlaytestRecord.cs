using System.Globalization;

// 플레이테스트 기록 한 줄 = 구역 확정 하나 (기획서 3.3). 레벨디자인에 쓰는 원본 기록이다.
// 3단계(기록 전송)에서 이 줄을 그대로 구글 시트로 보낸다.
public class PlaytestRecord
{
    public int Level { get; }        // 1부터
    public int BinCount { get; }
    public int Attempt { get; }      // 이 레벨의 몇 번째 도전인가 (1부터)
    public int Stage { get; }        // 주문 난이도 단계 0~4
    public int OrderInStage { get; } // 1부터
    public ZoneType Zone { get; }
    public string Recipe { get; }
    public int RequiredKeys { get; }
    public int PressedKeys { get; }
    public int WrongKeys { get; }
    public int Backspaces { get; }
    public int LostStars { get; }
    public TypingVerdict Verdict { get; }
    public float Seconds { get; }
    public float KeysPerMinute { get; }   // 확정 순간의 최근 타수. 측정기가 없으면 -1
    public float Accuracy { get; }        // 0~1. 측정기가 없으면 -1
    public int Score { get; }

    public PlaytestRecord(int level, int binCount, int attempt, int stage, int orderInStage,
                          ZoneWork work, float keysPerMinute, float accuracy, int score)
    {
        Level = level;
        BinCount = binCount;
        Attempt = attempt;
        Stage = stage;
        OrderInStage = orderInStage;
        Zone = work.Zone;
        Recipe = work.Sandwich.Recipe.DisplayName;
        RequiredKeys = work.RequiredKeys;
        PressedKeys = work.PressedKeys;
        WrongKeys = work.WrongKeys;
        Backspaces = work.Backspaces;
        LostStars = work.LostGroups;
        Verdict = work.Verdict;
        Seconds = work.Seconds;
        KeysPerMinute = keysPerMinute;
        Accuracy = accuracy;
        Score = score;
    }

    public const string CsvHeader =
        "level,bins,attempt,stage,order,zone,recipe,required,pressed,wrong,backspace,lostStars,verdict,seconds,kpm,accuracy,score";

    public string ToCsv() => string.Join(",",
        Level, BinCount, Attempt, Stage, OrderInStage, Zone, Recipe, RequiredKeys, PressedKeys, WrongKeys, Backspaces,
        LostStars, Verdict, Seconds.ToString("F2", CultureInfo.InvariantCulture),
        KeysPerMinute.ToString("F0", CultureInfo.InvariantCulture),
        Accuracy.ToString("F2", CultureInfo.InvariantCulture), Score);
}
