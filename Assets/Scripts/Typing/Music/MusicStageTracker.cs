// 최근 실력 값(타수, 플레이테스트는 초당 점수)을 보고 지금 단계를 정한다. 일반 C# 클래스(게임 중에 바뀌는 값). (기획서 4.16)
// 한 번에 한 단계씩만 움직이고, 멈칫할 때마다 출렁이지 않게 올라갈 때와 내려갈 때 버티는 시간을 따로 둔다.
public class MusicStageTracker
{
    private readonly MusicStageRules rules;
    private float upTime;
    private float downTime;

    // 0 = 보통. 기준(thresholds)을 하나 넘을 때마다 1씩 오른다
    public int Stage { get; private set; }

    public MusicStageTracker(MusicStageRules rules)
    {
        this.rules = rules;
    }

    public void Update(float value, float deltaTime)
    {
        bool canGoUp = Stage < rules.thresholds.Length && value >= rules.thresholds[Stage];
        upTime = canGoUp ? upTime + deltaTime : 0f;

        bool canGoDown = Stage > 0 && value < rules.thresholds[Stage - 1] - rules.downMargin;
        downTime = canGoDown ? downTime + deltaTime : 0f;

        if (canGoUp && upTime >= rules.upHoldSeconds)
            Move(+1);
        else if (canGoDown && downTime >= rules.downHoldSeconds)
            Move(-1);
    }

    public void Reset()
    {
        Stage = 0;
        upTime = downTime = 0f;
    }

    private void Move(int direction)
    {
        Stage += direction;
        upTime = downTime = 0f;
    }
}
