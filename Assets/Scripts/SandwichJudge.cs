using System.Collections.Generic;
using UnityEngine;

// 완성된 샌드위치를 주문서와 비교해 점수를 매긴다.
// static class: 기억할 정보 없이 "입력 → 결과"만 계산하는 도구라 객체를 만들 필요가 없다.
// 사용법: SandwichResult result = SandwichJudge.Judge(sandwich, Time.time);
public static class SandwichJudge
{
    // ===== [임시 수치] 기획서 7. 미정 항목 2번(정확도 점수 계산)이 정해지면 여기만 바꾼다 =====
    public const float MaxScore = 5f;
    public const float PenaltyPerWrongUnit = 1f;   // 빠지거나 더 들어간 재료 1장당 감점
    public const float WrongBreadPenalty = 1f;     // 빵을 잘못 골랐을 때 감점

    // ===== 기획서 v0.21 =====
    public const float RefundThreshold = 2f;       // 정확도가 이 점수 이하면 환불

    public static SandwichResult Judge(Sandwich sandwich, float finishTime)
    {
        Dictionary<IngredientData, int> required = sandwich.Recipe.BuildRequiredAmounts();
        IReadOnlyDictionary<IngredientData, int> actual = sandwich.Confirmed;

        // 비교할 재료 목록 = 주문서 재료 + 실제로 넣은 재료 (주문에 없는 재료도 잡아내기 위해)
        // HashSet: 중복 없는 모음. UnionWith로 두 목록을 합쳐도 같은 재료는 한 번만 들어간다.
        var allIngredients = new HashSet<IngredientData>(required.Keys);
        allIngredients.UnionWith(actual.Keys);

        var diffs = new List<IngredientDiff>();
        int wrongUnits = 0;

        foreach (IngredientData ingredient in allIngredients)
        {
            required.TryGetValue(ingredient, out int requiredAmount);   // 주문에 없으면 0
            actual.TryGetValue(ingredient, out int actualAmount);       // 안 넣었으면 0

            var diff = new IngredientDiff(ingredient, requiredAmount, actualAmount);
            diffs.Add(diff);
            wrongUnits += diff.Missing + diff.Extra;
        }

        bool breadCorrect = sandwich.Bread == sandwich.Recipe.Bread;

        float accuracy = MaxScore
                         - wrongUnits * PenaltyPerWrongUnit
                         - (breadCorrect ? 0f : WrongBreadPenalty);
        accuracy = Mathf.Clamp(accuracy, 0f, MaxScore);   // 0 ~ 5 사이로 자르기

        return new SandwichResult(
            breadCorrect,
            diffs,
            accuracy,
            isRefund: accuracy <= RefundThreshold,
            elapsedSeconds: finishTime - sandwich.StartTime);
    }
}
