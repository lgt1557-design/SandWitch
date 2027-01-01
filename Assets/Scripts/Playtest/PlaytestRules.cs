using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 고를 수 있는 칸 수 하나(통 9개, 12개 …): 구역마다 몇 개의 통에 무엇을 담는지, 무슨 메뉴가 나오는지. (기획서 3.3)
// 통은 칸이 열리는 순서(Q W E A S D Z X C R F V T G B)대로 담긴다. Last Keys를 적으면 마지막 통들만 그 키에 놓인다.
[Serializable]
public class PlaytestLevel
{
    [SerializeField] private string displayName = "통 9개";
    [SerializeField] private List<IngredientData> meatBins = new List<IngredientData>();
    [SerializeField] private List<IngredientData> vegetableBins = new List<IngredientData>();
    [Tooltip("통 목록의 뒤에서부터 이만큼이 이번에 새로 열린 칸. 연습하도록 더 자주 나온다. 튜토리얼(9칸)은 0")]
    [SerializeField, Min(0)] private int newBins = 3;
    [Tooltip("마지막 통들을 놓을 키. 비우면 열리는 순서대로. 끝없는 배고픔의 오른손 라운드는 L ; '. 채운 칸 묶음은 끝없는 배고픔에서만 쓰고, 칸 수 고르기에는 나오지 않는다")]
    [SerializeField] private Key[] lastKeys = Array.Empty<Key>();
    [Tooltip("마녀 소화력의 배수. 칸이 많을수록 치는 속도가 느려지므로 낮춘다")]
    [SerializeField, Min(0.01f)] private float digestRate = 1f;   // TODO(임시): 12칸을 1로 두고, 기록의 키당 시간 비율로 정한 값
    [Tooltip("이 칸 수에서 나오는 메뉴. 열린 통의 재료로만 만든다")]
    [SerializeField] private List<SandwichRecipe> menu = new List<SandwichRecipe>();

    public string DisplayName => displayName;
    public float DigestRate => digestRate;
    public IReadOnlyList<IngredientData> MeatBins => meatBins;
    public IReadOnlyList<IngredientData> VegetableBins => vegetableBins;
    public IReadOnlyList<SandwichRecipe> Menu => menu;
    public IEnumerable<IngredientData> NewItems =>
        meatBins.Skip(meatBins.Count - newBins).Concat(vegetableBins.Skip(vegetableBins.Count - newBins));
    public int BinCount => Mathf.Max(meatBins.Count, vegetableBins.Count);
    public bool HasOwnKeys => lastKeys.Length > 0;
    // 통 목록의 순서대로, 통마다의 키
    public IReadOnlyList<Key> Keys => TypingKeyLayout.OpenOrder(BinCount - lastKeys.Length).Concat(lastKeys).ToList();
}

// 라운드 하나의 규칙. 목표(마녀의 게이지 채우기)는 모든 라운드가 같고, 라운드마다 더해지는 어려움만 다르다. (스테이지 기획서 3장)
[Serializable]
public class PlaytestRound
{
    [Tooltip("Backspace로 재료 하나를 지울 때마다 마녀의 게이지에서 깎는 점수. 0이면 벌칙 없음")]
    [SerializeField, Min(0)] private int backspacePenalty;

    [Tooltip("마녀 소화력의 배수. 어려움이 더해질수록 치는 속도가 느려지므로 낮춘다 (점점 배가 찬다)")]
    [SerializeField, Min(0.01f)] private float digestRate = 1f;
    [Tooltip("조리대마다 벌레가 와서 주문서를 가릴 확률 (0~1). 0이면 벌레가 없는 라운드")]
    [SerializeField, Range(0f, 1f)] private float bugChance;             // TODO(임시)
    [Tooltip("토끼와 거북이 경주를 하는가. 켜면 게이지 100%와 제한 시간 대신 토끼 샌드위치를 먹어야 깬다")]
    [SerializeField] private bool race;
    [Tooltip("토끼와 거북이가 조리대에 앉아 마녀가 남긴 샌드위치를 얻어먹는가. 끄면 마녀가 남긴 것을 조리대 아래로 떨어뜨린다")]
    [SerializeField] private bool guests;

    public int BackspacePenalty => backspacePenalty;
    public float DigestRate => digestRate;
    public float BugChance => bugChance;
    public bool Bugs => bugChance > 0f;
    public bool Race => race;
    public bool Guests => guests;

    public PlaytestRound(int backspacePenalty, float digestRate, float bugChance = 0f, bool race = false, bool guests = false)
    {
        this.backspacePenalty = backspacePenalty;
        this.digestRate = digestRate;
        this.bugChance = bugChance;
        this.race = race;
        this.guests = guests;
    }
}

// 조리대 플레이테스트 빌드의 규칙표 (기획서 3.3). 게임 중에 안 바뀐다. 수치는 모두 임시이고 Inspector에서 바꾼다.
[CreateAssetMenu(fileName = "PlaytestRules", menuName = "Sandwich/Playtest Rules")]
public class PlaytestRules : ScriptableObject
{
    [Header("이어지는 진행: 튜토리얼 → 스테이지")]
    [Tooltip("튜토리얼의 칸 수 (아래 Levels의 번호)")]
    [SerializeField, Min(0)] private int tutorialLevel = 0;
    [Tooltip("튜토리얼의 주문 난이도 단계를 나오는 순서대로. 개수가 곧 주문 수이고, 다 만들면 스테이지로 간다. 0 기본 · 2 섞인 순서 · 3 추가 재료")]
    [SerializeField] private int[] tutorialStages = { 0, 0, 0, 0, 0, 3, 3, 2, 2, 2 };
    [Tooltip("1스테이지(숲)의 칸 수 (아래 Levels의 번호)")]
    [SerializeField, Min(0)] private int stageLevel = 1;

    [Header("진행")]
    [Tooltip("고른 칸 수로 하는 라운드들. 개수가 곧 라운드 수")]
    [SerializeField] private List<PlaytestRound> rounds = new List<PlaytestRound>
    {
        // TODO(임시): 소화력 배수. 1라운드는 처음 하는 라운드라 쉽게(2026-12-23 플레이 테스트), 2라운드는 개발자 기록(1라운드보다 6% 느림)으로, 3라운드는 어림으로 정했다
        new PlaytestRound(0, 0.8f),
        new PlaytestRound(20, 0.95f, guests: true),   // TODO(임시): 틀린 채로 둘 때의 손해(보통 45점쯤)보다 작게
        new PlaytestRound(20, 0.85f, bugChance: 0.6f, guests: true),
        new PlaytestRound(20, 1f, bugChance: 0.3f, race: true)
    };
    [Tooltip("주문 난이도 0·1·2·3·4단계를 몇 개씩 섞어서 한 묶음으로 내는가. 다 내면 다시 섞어서 이어 낸다")]
    [SerializeField] private int[] ordersByStage = { 2, 0, 3, 1, 4 };   // TODO(임시): 기록이 쌓이면 다시 정한다
    [Tooltip("라운드의 처음 이만큼은 0단계(기본 주문)로 손을 푼다. 나머지는 섞는다")]
    [SerializeField, Min(0)] private int warmupOrders = 2;
    [Tooltip("주문 난이도 3·4단계의 수치 (게임데이터 3.5)")]
    [SerializeField] private OrderStageNumbers stageNumbers = new OrderStageNumbers();
    [Tooltip("키 연습 규칙: 새 칸의 몫, 골고루, 멀리 뛰지 않기")]
    [SerializeField] private KeyPlanNumbers keyPlan = new KeyPlanNumbers();
    [Tooltip("고를 수 있는 칸 수들. 칸 수 고르기 화면에 이 순서로 나온다")]
    [SerializeField] private List<PlaytestLevel> levels = new List<PlaytestLevel>();

    [Header("3라운드: 주문서를 가리는 벌레")]
    [SerializeField] private TicketBugNumbers bug = new TicketBugNumbers();

    [Header("4라운드: 토끼와 거북이")]
    [SerializeField] private TurtleRaceNumbers race = new TurtleRaceNumbers();

    [Header("마녀 먹이기 (모든 라운드)")]
    [SerializeField] private WitchHungerNumbers witch = new WitchHungerNumbers();
    [Tooltip("라운드가 끝난 뒤 이만큼은 Enter를 받지 않는다(초). 치던 Enter가 결과 화면을 넘기지 않게")]
    [SerializeField, Min(0f)] private float resultHoldSeconds = 1f;   // TODO(임시)
    [Tooltip("이기는 샌드위치가 마녀의 입에 닿은 뒤 이만큼 씹고 나서 라운드가 끝난다(초). 그때 환호한다")]
    [SerializeField, Min(0f)] private float lastChewSeconds = 1.04f;   // TODO(임시): 마지막 한 입 뒤 삼키고 손을 내릴 때까지 (WitchMeal)
    [Tooltip("1라운드를 깨면 방이 숲으로 걷히는 모습이 보이게 결과 판을 이만큼 늦게 띄운다(초)")]
    [SerializeField, Min(0f)] private float placeTurnSeconds = 1.2f;   // TODO(임시)

    [Header("끝없는 배고픔 (시험용 모드)")]
    [SerializeField] private EndlessRules endless;
    [Tooltip("아슬아슬 한 판: 익숙한 칸에서 게이지가 낮은 채로 빠르게 치는 짧은 판. 같은 규칙표를 수치만 다르게 쓴다")]
    [SerializeField] private EndlessRules sprint;

    [Header("마녀와의 대화")]
    [Tooltip("튜토리얼 뒤에 어지러워하다 쓰러지는 시간(초)")]
    [SerializeField, Min(0.1f)] private float faintSeconds = 5f;   // TODO(임시)
    [Tooltip("첫 대화에서 눈을 떠 마녀를 보고 놀라 물러서는 시간(초)")]
    [SerializeField, Min(0.1f)] private float wakeSeconds = 3.4f;   // TODO(임시)
    [Tooltip("벌레들을 소개한 대화가 끝난 뒤, 벌레들이 모자에서 날아가는 것을 보는 시간(초). Enter나 Tab으로 넘길 수 있다")]
    [SerializeField, Min(0f)] private float bugsLeaveSeconds = 0.8f;   // TODO(임시)
    [Tooltip("마녀가 속삭인 뒤, 토끼와 거북이가 충격받은 얼굴을 보는 시간(초). Enter나 Tab으로 넘길 수 있다")]
    [SerializeField, Min(0f)] private float shockSeconds = 2.2f;       // TODO(임시)
    [Tooltip("영주가 뛰어올랐다가 바닥에 쿵 떨어질 때까지(초). 구스토의 점프 동작이 닿는 때와 같다. Enter로 넘길 수 있다")]
    [SerializeField, Min(0.1f)] private float quakeSeconds = 1.43f;    // TODO(임시)
    [Tooltip("대사가 1초에 나오는 글자 수")]
    [SerializeField, Min(1f)] private float talkLettersPerSecond = 30f;   // TODO(임시)

    [Header("샌드위치 점수: 맞게 넣은 키 수 × 키 점수 × 난이도 배수 × 별(4개 중 남은 것)")]
    [SerializeField, Min(0)] private int pointsPerKey = 10;
    [Tooltip("주문 난이도 0~8단계마다의 배수 (5 그림 · 6 연타 · 7 Shift · 8 양손). 플레이 기록에서 키 하나에 걸린 시간의 비율")]
    [SerializeField] private float[] difficultyRates = { 1f, 1f, 1.4f, 1.1f, 1f, 1f, 1f, 1.5f, 1.4f };   // TODO(임시): 6·7은 2026-12-29 기록으로 초당 점수를 다른 주문과 맞췄다. 1과 8은 기록이 없다(8은 섞인 순서와 같게)

    [Header("초당 점수: 음악 빠르기와 스킨 풍경의 단계를 정한다")]
    [Tooltip("단계 기준(점/초)과 단계마다의 음악 빠르기")]
    [SerializeField] private MusicStageRules paceStages;
    [Tooltip("최근 이만큼의 평균(초). 짧으면 출렁이고 길면 늦게 바뀐다")]
    [SerializeField, Min(1f)] private float paceWindowSeconds = 25f;   // TODO(임시)
    [Tooltip("라운드를 시작하고 이만큼은 단계를 안 바꾼다(초)")]
    [SerializeField, Min(1f)] private float paceMinSeconds = 10f;      // TODO(임시)

    public int TutorialLevel => tutorialLevel;
    public IReadOnlyList<int> TutorialStages => tutorialStages;
    public int StageLevel => stageLevel;
    public IReadOnlyList<PlaytestRound> Rounds => rounds;
    public IReadOnlyList<int> OrdersByStage => ordersByStage;
    public int WarmupOrders => warmupOrders;
    public WitchHungerNumbers Witch => witch;
    public EndlessRules Endless => endless;
    public EndlessRules Sprint => sprint;
    public TicketBugNumbers Bug => bug;
    public TurtleRaceNumbers Race => race;
    public float ResultHoldSeconds => resultHoldSeconds;
    public float PlaceTurnSeconds => placeTurnSeconds;
    public float LastChewSeconds => lastChewSeconds;
    public float FaintSeconds => faintSeconds;
    public float WakeSeconds => wakeSeconds;
    public float BugsLeaveSeconds => bugsLeaveSeconds;
    public float ShockSeconds => shockSeconds;
    public float QuakeSeconds => quakeSeconds;
    public float TalkLettersPerSecond => talkLettersPerSecond;
    public const float DeliveryLimitSeconds = 8f;   // 보낸 샌드위치를 다 먹었다는 알림이 이만큼 안 오면 먹은 것으로 친다. 보통 5초쯤 걸린다
    public OrderStageNumbers StageNumbers => stageNumbers;
    public KeyPlanNumbers KeyPlan => keyPlan;
    public IReadOnlyList<PlaytestLevel> Levels => levels;

    public MusicStageRules PaceStages => paceStages;
    public float PaceWindowSeconds => paceWindowSeconds;
    public float PaceMinSeconds => paceMinSeconds;

    public const int MaxStars = 4;              // 고기·치즈·야채·소스
    private const int StarsPerZone = 2;         // 조리대 하나에 두 종류

    // 다 만든 샌드위치의 별. 한 종류 틀릴 때마다 하나씩 잃는다.
    // 주문에 있는 종류를 모두 틀렸으면 0: 빈 채로 Enter만 눌러도, 주문에 없는 종류의 별로 점수를 얻는 것을 막는다.
    public int StarsOf(Sandwich sandwich)
    {
        bool anyRight = sandwich.Order.Shape.Amounts.Keys.Any(item => !sandwich.WrongGroups.Contains(item.Category.ToString()));
        return anyRight ? Mathf.Max(0, MaxStars - sandwich.WrongGroups.Count) : 0;
    }

    // rightKeys: 두 조리대에서 맞게 넣은 키 수. 주문의 키 수로 세면 조리대 하나를 비우고 Enter만 눌러도 점수를 절반이나 받는다. (구현 중 결정 2026-12-23)
    public int ScoreOf(Sandwich sandwich, int rightKeys) =>
        Points(rightKeys, sandwich, (float)StarsOf(sandwich) / MaxStars);

    // 조리대 하나를 확정할 때의 몫. 음악·풍경의 단계(ScorePace)와 기록에만 쓴다: 샌드위치마다 재면 띄엄띄엄 출렁이므로.
    public int ZonePointsOf(ZoneWork work) =>
        Points(work.RightKeys, work.Sandwich, 1f - (float)work.LostGroups / StarsPerZone);

    private int Points(int keys, Sandwich sandwich, float rate) =>
        Mathf.RoundToInt(keys * pointsPerKey * difficultyRates[sandwich.Order.Shape.Stage] * rate);
}
