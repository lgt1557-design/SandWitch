// Enter 한 번마다 띄우는 즉각 피드백 (기획서 4.2). 낮의 제조·포장·손질이 함께 쓴다. 밤 전투는 쓰지 않는다.
public enum TypingVerdict
{
    Great,   // 실수 없이 정확
    Good,    // 고쳐서 정확
    Bad,     // 한 종류가 틀림
    Miss     // 두 종류 이상 틀림
}

// 화면에 띄우는 등급. Great를 이어 가면 Perfect, Marvelous로 오른다. (구현 중 결정 2026-12-22)
public enum TypingGrade
{
    Miss,
    Bad,
    Good,
    Great,
    Perfect,
    Marvelous
}

// 작업마다 판정하는 방법이 다르다. (기획서 4.2)
public enum VerdictRule
{
    Mistakes,    // 포장·손질: 정확 + 실수 0회 = Great, 정확 + 실수 있음 = Good, 틀린 채로 = Bad
    LostGroups   // 제조(고기·야채): 틀린 줄 묶음(= 잃은 별) 0개 + 실수 0회 Great, 0개 + 실수 있음 Good, 1개 Bad, 2개 이상 Miss (구현 중 결정 2026-12-22)
}

public static class TypingVerdictRule
{
    // exact: 작업서와 정확히 같은가 / mistakes: 고친 횟수(Backspace) + 막힌 틀린 키 횟수(손질)
    public static TypingVerdict Judge(bool exact, int mistakes)
    {
        if (!exact)
            return TypingVerdict.Bad;
        return mistakes == 0 ? TypingVerdict.Great : TypingVerdict.Good;
    }

    // lostGroups: 틀린 줄 묶음 수. 제조에서는 그 구역에서 잃은 별 수와 같다.
    // mistakes: Backspace 횟수 + 닫힌·빈 칸을 누른 횟수
    public static TypingVerdict ByLostGroups(int lostGroups, int mistakes) => lostGroups switch
    {
        0 => mistakes == 0 ? TypingVerdict.Great : TypingVerdict.Good,
        1 => TypingVerdict.Bad,
        _ => TypingVerdict.Miss
    };

    // greatStreak: 이번 것까지 이어진 Great 수. 끊길 때까지 오른 등급이 이어진다.
    public static TypingGrade GradeOf(TypingVerdict verdict, int greatStreak, int perfectStreak, int marvelousStreak) => verdict switch
    {
        TypingVerdict.Great when greatStreak >= marvelousStreak => TypingGrade.Marvelous,
        TypingVerdict.Great when greatStreak >= perfectStreak => TypingGrade.Perfect,
        TypingVerdict.Great => TypingGrade.Great,
        TypingVerdict.Good => TypingGrade.Good,
        TypingVerdict.Bad => TypingGrade.Bad,
        _ => TypingGrade.Miss
    };
}

// 누른 재료 키의 결과. Blocked: 틀렸지만 방패가 막아서 없던 일이 됐다
public enum KeyResult
{
    Right,
    Wrong,
    Blocked
}

// 연속 Great(콤보)와 Great 횟수. 일일 목표(4.15)가 읽는다.
public class ComboCounter
{
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }
    public int GreatCount { get; private set; }

    public void Reset()
    {
        Combo = 0;
        BestCombo = 0;
        GreatCount = 0;
    }

    // 확정하기 전에 이미 Great가 될 수 없게 됐다.
    public void Break() => Combo = 0;

    public void Record(TypingVerdict verdict)
    {
        if (verdict == TypingVerdict.Great)
        {
            GreatCount++;
            Combo++;
            if (Combo > BestCombo)
                BestCombo = Combo;
        }
        else
        {
            Combo = 0;
        }
    }
}
