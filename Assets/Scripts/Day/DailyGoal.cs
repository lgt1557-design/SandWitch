using System;
using UnityEngine;

// 일일 목표가 세는 것. (기획서 4.15)
public enum DailyGoalKind
{
    Stars,     // 오늘 받은 별의 합
    Money,     // 번 돈 (판매 + 팁 - 환불·탄 빵)
    FullStars  // 별을 모두(6점) 받은 손님 수
}

// 일일 목표 하나: 무엇을 얼마나. DayRules 에셋에서 정한다.
// 진행은 저장하지 않는다. 장부(DayLedger)에서 읽어 물어볼 때마다 계산한다.
[Serializable]
public class DailyGoal
{
    public DailyGoalKind kind;
    [Min(1)] public int target = 1;

    public int ProgressOf(DayLedger ledger) => kind switch
    {
        DailyGoalKind.Stars => ledger.TotalStars,
        DailyGoalKind.Money => ledger.Earned,
        DailyGoalKind.FullStars => ledger.FullStarCount,
        _ => throw new ArgumentOutOfRangeException()
    };

    // 예: "별 23/40개"
    public string Describe(int progress) => kind switch
    {
        DailyGoalKind.Stars => $"별 {progress}/{target}개",
        DailyGoalKind.Money => $"금액 {progress:N0}/{target:N0}원",
        DailyGoalKind.FullStars => $"별 {SandwichResult.MaxStars}점 리뷰 {progress}/{target}개",
        _ => throw new ArgumentOutOfRangeException()
    };
}
