using System;
using System.Collections.Generic;
using UnityEngine;

// 플레이테스트 레벨 하나: 구역마다 몇 개의 통에 무엇을 담는지, 무슨 메뉴가 나오는지. (기획서 3.3)
// 통은 칸이 열리는 순서(Q W E A S D Z X C R F V T G B)대로 담긴다.
[Serializable]
public class PlaytestLevel
{
    [SerializeField] private string displayName = "통 6개";
    [SerializeField] private List<IngredientData> meatBins = new List<IngredientData>();
    [SerializeField] private List<IngredientData> vegetableBins = new List<IngredientData>();
    [Tooltip("이 레벨에서 나오는 메뉴. 열린 통의 재료로만 만든다")]
    [SerializeField] private List<SandwichRecipe> menu = new List<SandwichRecipe>();
    [Tooltip("TODO(임시): 통과 점수. 사용자 점수의 80%로 정한다. 0이면 기준 없이 항상 통과(사용자가 자기 점수를 재는 동안)")]
    [SerializeField, Min(0)] private int passScore;

    public string DisplayName => displayName;
    public IReadOnlyList<IngredientData> MeatBins => meatBins;
    public IReadOnlyList<IngredientData> VegetableBins => vegetableBins;
    public IReadOnlyList<SandwichRecipe> Menu => menu;
    public int PassScore => passScore;
    public int BinCount => Mathf.Max(meatBins.Count, vegetableBins.Count);
}

// 조리대 플레이테스트 빌드의 규칙표 (기획서 3.3). 게임 중에 안 바뀐다. 수치는 모두 임시이고 Inspector에서 바꾼다.
[CreateAssetMenu(fileName = "PlaytestRules", menuName = "Sandwich/Playtest Rules")]
public class PlaytestRules : ScriptableObject
{
    [Header("진행")]
    [Tooltip("TODO(임시): 단계마다 주문 수")]
    [SerializeField, Min(1)] private int ordersPerStage = 3;
    [Tooltip("마지막 주문 난이도 단계. 1~4단계를 만들기 전까지는 0")]
    [SerializeField, Range(0, 4)] private int lastStage;
    [Tooltip("주문 난이도 3·4단계의 수치 (게임데이터 3.5)")]
    [SerializeField] private OrderStageNumbers stageNumbers = new OrderStageNumbers();
    [SerializeField] private List<PlaytestLevel> levels = new List<PlaytestLevel>();

    [Header("점수 (구역 확정마다): 키 수 × 키 점수 × 판정 배수 × 속도 배수")]
    [SerializeField, Min(0)] private int pointsPerKey = 10;
    [SerializeField, Min(0f)] private float perfectRate = 1f;
    [SerializeField, Min(0f)] private float goodRate = 0.5f;
    [SerializeField, Min(0f)] private float badRate = 0.2f;
    [Tooltip("TODO(임시): 키 1개당 기준 시간(초). 기준 시간 ÷ 걸린 시간 = 속도 배수")]
    [SerializeField, Min(0.01f)] private float secondsPerKey = 0.6f;
    [SerializeField, Min(0f)] private float minSpeedRate = 0.5f;
    [SerializeField, Min(0f)] private float maxSpeedRate = 2f;

    [Header("안내 글 (영어, itch.io)")]
    [SerializeField, TextArea(3, 8)] private string thanksText =
        "<b>Thank you for playtesting!</b>\n\nYour play helps us design the levels of SandWitch.";
    [SerializeField, TextArea(6, 16)] private string introText =
        "<b>SandWitch: Sandwich Counter</b>\n\nRun a sandwich shop by typing.\n\n" +
        "<b>How to play</b>\n" +
        "Read the order ticket at the top.\n" +
        "Press the key shown on a bin to add that ingredient. One press = one piece.\n" +
        "<b>Backspace</b>  undo the last ingredient\n" +
        "<b>Enter</b>  finish this counter (Meat counter, then Vegetable counter)\n\n" +
        "Get every ingredient right for <b>Perfect</b>. Fixing mistakes with Backspace is fine.\n" +
        "Faster sandwiches score more.";
    [Tooltip("단계마다 바뀌는 것 (0~4단계, 기획서 4.3)")]
    [SerializeField, TextArea(2, 4)] private string[] stageNotes =
    {
        "<b>Stage 0 · Recipe</b>\nAdd everything on the ticket, in any order.",
        "<b>Stage 1 · Order matters</b>\nFill the rows from top to bottom.",
        "<b>Stage 2 · Mixed order</b>\nFollow the ticket one ingredient at a time.",
        "<b>Stage 3 · Extras</b>\nSome orders add ingredients that are not in the usual recipe.",
        "<b>Stage 4 · Special</b>\nA free-style sandwich: any ingredients, any amounts."
    };

    public string ThanksText => thanksText;
    public string IntroText => introText;
    public string StageNote(int stage) => stage >= 0 && stage < stageNotes.Length ? stageNotes[stage] : "";

    public int OrdersPerStage => ordersPerStage;
    public int LastStage => lastStage;
    public OrderStageNumbers StageNumbers => stageNumbers;
    public IReadOnlyList<PlaytestLevel> Levels => levels;

    public float SpeedRateOf(ZoneWork work)
    {
        float standard = Mathf.Max(1, work.RequiredKeys) * secondsPerKey;
        return Mathf.Clamp(standard / Mathf.Max(0.01f, work.Seconds), minSpeedRate, maxSpeedRate);
    }

    public int ScoreOf(ZoneWork work)
    {
        float verdictRate = work.Verdict switch
        {
            TypingVerdict.Perfect => perfectRate,
            TypingVerdict.Good => goodRate,
            _ => badRate
        };
        return Mathf.RoundToInt(work.RequiredKeys * pointsPerKey * verdictRate * SpeedRateOf(work));
    }
}
