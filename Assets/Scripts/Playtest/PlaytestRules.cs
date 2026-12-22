using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 고를 수 있는 칸 수 하나(통 9개, 12개 …): 구역마다 몇 개의 통에 무엇을 담는지, 무슨 메뉴가 나오는지. (기획서 3.3)
// 통은 칸이 열리는 순서(Q W E A S D Z X C R F V T G B)대로 담긴다.
[Serializable]
public class PlaytestLevel
{
    [SerializeField] private string displayName = "통 9개";
    [SerializeField] private List<IngredientData> meatBins = new List<IngredientData>();
    [SerializeField] private List<IngredientData> vegetableBins = new List<IngredientData>();
    [Tooltip("통 목록의 뒤에서부터 이만큼이 이번에 새로 열린 칸. 연습하도록 더 자주 나온다. 튜토리얼(9칸)은 0")]
    [SerializeField, Min(0)] private int newBins = 3;
    [Tooltip("이 칸 수에서 나오는 메뉴. 열린 통의 재료로만 만든다")]
    [SerializeField] private List<SandwichRecipe> menu = new List<SandwichRecipe>();

    public string DisplayName => displayName;
    public IReadOnlyList<IngredientData> MeatBins => meatBins;
    public IReadOnlyList<IngredientData> VegetableBins => vegetableBins;
    public IReadOnlyList<SandwichRecipe> Menu => menu;
    public IEnumerable<IngredientData> NewItems =>
        meatBins.Skip(meatBins.Count - newBins).Concat(vegetableBins.Skip(vegetableBins.Count - newBins));
    public int BinCount => Mathf.Max(meatBins.Count, vegetableBins.Count);
}

// 조리대 플레이테스트 빌드의 규칙표 (기획서 3.3). 게임 중에 안 바뀐다. 수치는 모두 임시이고 Inspector에서 바꾼다.
[CreateAssetMenu(fileName = "PlaytestRules", menuName = "Sandwich/Playtest Rules")]
public class PlaytestRules : ScriptableObject
{
    [Header("진행")]
    [Tooltip("고른 칸 수로 몇 라운드를 하는가")]
    [SerializeField, Min(1)] private int roundsPerGame = 1;
    [Tooltip("라운드마다 주문 난이도 0·1·2·3·4단계를 몇 개씩 내는가. 합이 라운드의 주문 수")]
    [SerializeField] private int[] ordersByStage = { 2, 0, 3, 1, 4 };   // TODO(임시): 기록이 쌓이면 다시 정한다
    [Tooltip("라운드의 처음 이만큼은 0단계(기본 주문)로 손을 푼다. 나머지는 섞는다")]
    [SerializeField, Min(0)] private int warmupOrders = 2;
    [Tooltip("주문 난이도 3·4단계의 수치 (게임데이터 3.5)")]
    [SerializeField] private OrderStageNumbers stageNumbers = new OrderStageNumbers();
    [Tooltip("키 연습 규칙: 새 칸의 몫, 골고루, 멀리 뛰지 않기")]
    [SerializeField] private KeyPlanNumbers keyPlan = new KeyPlanNumbers();
    [Tooltip("고를 수 있는 칸 수들. 칸 수 고르기 화면에 이 순서로 나온다")]
    [SerializeField] private List<PlaytestLevel> levels = new List<PlaytestLevel>();

    [Header("점수 (구역 확정마다): 키 수 × 키 점수 × 판정 배수 × 속도 배수")]
    [SerializeField, Min(0)] private int pointsPerKey = 10;
    // TODO(임시): 등급이 늘기 전과 점수가 같게 둔 값. 연속 보너스와 Backspace 감점은 아직 없다
    [SerializeField, Min(0f)] private float marvelousRate = 1f;
    [SerializeField, Min(0f)] private float perfectRate = 1f;
    [SerializeField, Min(0f)] private float greatRate = 1f;
    [SerializeField, Min(0f)] private float goodRate = 1f;
    [SerializeField, Min(0f)] private float badRate = 0.5f;
    [SerializeField, Min(0f)] private float missRate = 0.2f;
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
    public IReadOnlyList<int> OrdersByStage => ordersByStage;
    public int WarmupOrders => warmupOrders;
    public int OrdersPerRound => ordersByStage.Sum();
    public OrderStageNumbers StageNumbers => stageNumbers;
    public KeyPlanNumbers KeyPlan => keyPlan;
    public IReadOnlyList<PlaytestLevel> Levels => levels;

    public MusicStageRules PaceStages => paceStages;
    public float PaceWindowSeconds => paceWindowSeconds;
    public float PaceMinSeconds => paceMinSeconds;

    public float SpeedRateOf(ZoneWork work)
    {
        float standard = Mathf.Max(1, work.RequiredKeys) * secondsPerKey;
        return Mathf.Clamp(standard / Mathf.Max(0.01f, work.Seconds), minSpeedRate, maxSpeedRate);
    }

    public int ScoreOf(ZoneWork work, TypingGrade grade)
    {
        float gradeRate = grade switch
        {
            TypingGrade.Marvelous => marvelousRate,
            TypingGrade.Perfect => perfectRate,
            TypingGrade.Great => greatRate,
            TypingGrade.Good => goodRate,
            TypingGrade.Bad => badRate,
            _ => missRate
        };
        return Mathf.RoundToInt(work.RequiredKeys * pointsPerKey * gradeRate * SpeedRateOf(work));
    }
}
