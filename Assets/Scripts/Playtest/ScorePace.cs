using System.Collections.Generic;
using UnityEngine;

// 최근 몇 초 동안의 초당 점수와, 그것으로 정한 단계 하나. 일반 C# 클래스(게임 중에 바뀌는 값). (기획서 4.16)
// 음악 빠르기와 스킨 풍경이 이 단계를 같이 쓴다. 그래서 둘이 함께 바뀐다.
// 단계는 구역을 확정한 순간에만 한 단계씩 움직인다: 치는 도중에 화면이 크게 바뀌면 눈을 뺏기므로.
public class ScorePace
{
    private readonly MusicStageRules rules;
    private readonly MusicStageTracker tracker;
    private readonly float windowSeconds;
    private readonly float minSeconds;
    private readonly Queue<(float time, int score)> recent = new Queue<(float, int)>();
    private float clock;        // 이 라운드에서 타이핑한 시간
    private float lastSubmit;
    private int recentScore;

    public int Stage => tracker.Stage;

    // 최근 초당 점수. 라운드를 막 시작했을 때 한 번의 점수로 튀지 않게 minSeconds보다 짧게 나누지 않는다.
    public float Average => recentScore / Mathf.Clamp(clock, minSeconds, windowSeconds);

    // 다음 단계까지 얼마나 왔나 (0~1). 가장 높은 단계에서는 1
    public float Progress
    {
        get
        {
            if (Stage >= rules.thresholds.Length)
                return 1f;
            float from = Stage > 0 ? rules.thresholds[Stage - 1] : 0f;
            return Mathf.InverseLerp(from, rules.thresholds[Stage], Average);
        }
    }

    public ScorePace(MusicStageRules rules, float windowSeconds, float minSeconds)
    {
        this.rules = rules;
        this.minSeconds = Mathf.Max(1f, minSeconds);
        this.windowSeconds = Mathf.Max(this.minSeconds, windowSeconds);
        tracker = new MusicStageTracker(rules);
    }

    public void Tick(float deltaTime)
    {
        clock += deltaTime;
        while (recent.Count > 0 && clock - recent.Peek().time > windowSeconds)
            recentScore -= recent.Dequeue().score;
    }

    // 구역 하나를 확정했다.
    public void Add(int score)
    {
        recent.Enqueue((clock, score));
        recentScore += score;
        float sinceLast = clock - lastSubmit;
        lastSubmit = clock;
        if (clock >= minSeconds)
            tracker.Update(Average, sinceLast);
    }

    // 새 라운드: 점수는 새로 재고 단계는 이어 간다.
    public void StartRound()
    {
        recent.Clear();
        recentScore = 0;
        clock = lastSubmit = 0f;
    }

    // 새 판: 단계도 처음부터.
    public void Reset()
    {
        StartRound();
        tracker.Reset();
    }
}
