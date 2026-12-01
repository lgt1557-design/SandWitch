using System;
using System.Collections.Generic;

// 재료 하나의 비교 결과. 예: 햄 필요 4, 넣음 5 → 1장 더 넣음
public readonly struct IngredientDiff
{
    public IngredientData Ingredient { get; }
    public int Required { get; }   // 주문서에 적힌 양 (주문에 없는 재료면 0)
    public int Actual { get; }     // 실제로 넣은 양

    public int Missing => Math.Max(0, Required - Actual);   // 덜 넣은 장 수
    public int Extra => Math.Max(0, Actual - Required);     // 더 넣은 장 수 (주문에 없는 재료 포함)
    public bool IsCorrect => Required == Actual;

    public IngredientDiff(IngredientData ingredient, int required, int actual)
    {
        Ingredient = ingredient;
        Required = required;
        Actual = actual;
    }
}

// 샌드위치 한 개의 판정 결과. 만들고 나면 바뀌지 않으므로 전부 { get; }.
public class SandwichResult
{
    public bool BreadCorrect { get; }
    public IReadOnlyList<IngredientDiff> Diffs { get; }
    public float AccuracyScore { get; }    // 정확도 점수 (0 ~ 5)
    public bool IsRefund { get; }          // 환불 여부 (기획서 v0.21: 정확도 2점 이하)
    public float ElapsedSeconds { get; }   // 걸린 시간. 속도 점수 계산은 기획 미정이라 시간만 기록

    public SandwichResult(bool breadCorrect, IReadOnlyList<IngredientDiff> diffs,
                          float accuracyScore, bool isRefund, float elapsedSeconds)
    {
        BreadCorrect = breadCorrect;
        Diffs = diffs;
        AccuracyScore = accuracyScore;
        IsRefund = isRefund;
        ElapsedSeconds = elapsedSeconds;
    }

    // override ToString: Debug.Log(result) 했을 때 보기 좋게 한 줄로 출력된다.
    // :F1 = 소수점 첫째 자리까지
    public override string ToString()
    {
        return $"[판정] 정확도 {AccuracyScore:F1}/{SandwichJudge.MaxScore} | 빵 {(BreadCorrect ? "O" : "X")} | " +
               $"{ElapsedSeconds:F1}초 | {(IsRefund ? "환불" : "통과")}";
    }
}
