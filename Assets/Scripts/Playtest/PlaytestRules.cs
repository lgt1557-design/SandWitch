using System;
using System.Collections.Generic;
using UnityEngine;

// 고를 수 있는 칸 수 하나(통 9개, 15개 …): 구역마다 몇 개의 통에 무엇을 담는지, 무슨 메뉴가 나오는지. (기획서 3.3)
// 통은 칸이 열리는 순서(Q W E A S D Z X C R F V T G B)대로 담긴다.
[Serializable]
public class PlaytestLevel
{
    [SerializeField] private string displayName = "통 9개";
    [SerializeField] private List<IngredientData> meatBins = new List<IngredientData>();
    [SerializeField] private List<IngredientData> vegetableBins = new List<IngredientData>();
    [Tooltip("이 칸 수에서 나오는 메뉴. 열린 통의 재료로만 만든다")]
    [SerializeField] private List<SandwichRecipe> menu = new List<SandwichRecipe>();

    public string DisplayName => displayName;
    public IReadOnlyList<IngredientData> MeatBins => meatBins;
    public IReadOnlyList<IngredientData> VegetableBins => vegetableBins;
    public IReadOnlyList<SandwichRecipe> Menu => menu;
    public int BinCount => Mathf.Max(meatBins.Count, vegetableBins.Count);
}

// 조리대 플레이테스트 빌드의 규칙표 (기획서 3.3). 게임 중에 안 바뀐다. 수치는 모두 임시이고 Inspector에서 바꾼다.
[CreateAssetMenu(fileName = "PlaytestRules", menuName = "Sandwich/Playtest Rules")]
public class PlaytestRules : ScriptableObject
{
    [Header("진행")]
    [Tooltip("고른 칸 수로 몇 라운드를 하는가")]
    [SerializeField, Min(1)] private int roundsPerGame = 3;
    [Tooltip("라운드마다 주문 난이도 0~4단계를 이만큼씩 섞어서 낸다. 2면 주문 10개")]
    [SerializeField, Min(1)] private int ordersPerStage = 2;
    [Tooltip("주문 난이도 3·4단계의 수치 (게임데이터 3.5)")]
    [SerializeField] private OrderStageNumbers stageNumbers = new OrderStageNumbers();
    [Tooltip("고를 수 있는 칸 수들. 칸 수 고르기 화면에 이 순서로 나온다")]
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

    [Header("초당 점수: 음악 빠르기와 스킨 풍경의 단계를 정한다")]
    [Tooltip("단계 기준(점/초)과 단계마다의 음악 빠르기")]
    [SerializeField] private MusicStageRules paceStages;
    [Tooltip("최근 이만큼의 평균(초). 짧으면 출렁이고 길면 늦게 바뀐다")]
    [SerializeField, Min(1f)] private float paceWindowSeconds = 25f;   // TODO(임시)
    [Tooltip("라운드를 시작하고 이만큼은 단계를 안 바꾼다(초)")]
    [SerializeField, Min(1f)] private float paceMinSeconds = 10f;      // TODO(임시)

    [Header("안내 글 (영어, itch.io)")]
    [SerializeField, TextArea(3, 8)] private string thanksText =
        "<b>Thank you for playtesting!</b>\n\nYour play helps us design the levels of SandWitch.";
    [SerializeField, TextArea(2, 6)] private string introText =
        "Read the ticket, press the matching ingredients,\nand confirm with <b>Enter</b>!";

    public string ThanksText => thanksText;
    public string IntroText => introText;

    public int RoundsPerGame => roundsPerGame;
    public int OrdersPerStage => ordersPerStage;
    public int OrdersPerRound => ordersPerStage * (OrderShape.SpecialStage + 1);
    public OrderStageNumbers StageNumbers => stageNumbers;
    public IReadOnlyList<PlaytestLevel> Levels => levels;

    public MusicStageRules PaceStages => paceStages;
    public float PaceWindowSeconds => paceWindowSeconds;
    public float PaceMinSeconds => paceMinSeconds;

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
