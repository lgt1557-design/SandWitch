// Enter 한 번마다 띄우는 즉각 피드백 (기획서 4.2). 낮의 제조·포장·손질이 함께 쓴다. 밤 전투는 쓰지 않는다.
public enum TypingVerdict
{
    Perfect,   // 틀린 것 없이 정확하게 (Backspace 0회, 손질은 틀린 키 0회)
    Good,      // 틀렸지만 고쳐서 정확하게
    Bad        // 틀린 채로 확정
}

public static class TypingVerdictRule
{
    // exact: 작업서와 정확히 같은가 / mistakes: 고친 횟수(Backspace) + 막힌 틀린 키 횟수(손질)
    public static TypingVerdict Judge(bool exact, int mistakes)
    {
        if (!exact)
            return TypingVerdict.Bad;
        return mistakes == 0 ? TypingVerdict.Perfect : TypingVerdict.Good;
    }
}

// 연속 Perfect(콤보)와 Perfect 횟수. 일일 목표(4.15)가 읽는다.
public class ComboCounter
{
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }
    public int PerfectCount { get; private set; }

    public void Reset()
    {
        Combo = 0;
        BestCombo = 0;
        PerfectCount = 0;
    }

    public void Record(TypingVerdict verdict)
    {
        if (verdict == TypingVerdict.Perfect)
        {
            PerfectCount++;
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
