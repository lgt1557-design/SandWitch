using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum PlaytestState
{
    Title,         // 제목 화면 (TitleView). 켜면 여기부터
    Thanks,        // 마지막 대화까지 끝난 뒤의 감사 인사. Enter로 제목 화면
    Settings,      // 제목 화면에서 연 설정창
    Saves,         // 제목 화면에서 연 세이브 고르기 (ShopSlotsView)
    Episodes,      // 제목 화면에서 연 에피소드 고르기 (EpisodesView)
    Naming,        // 튜토리얼 앞: 주인공의 이름 적기
    ChooseBins,    // 확인용(chooseFreely): 칸 수 고르기
    ChooseRound,   // 확인용: 라운드 고르기. 고르면 바로 시작
    Playing,
    Fainting,      // 튜토리얼을 마친 주인공이 어지러워하다 쓰러지는 장면 (FaintScene)
    Talking,       // 마녀와 주인공의 대화 (Talk)
    RoundResult,   // 튜토리얼이나 라운드가 끝남. Enter로 다음 라운드
    Finished       // 마지막 라운드까지 깼거나 졌다. 깼으면 Enter로 마지막 대화와 감사 인사, 졌으면 그 라운드를 다시
}

// 지금 알려 줄 것. 보여 주는 일은 PlaytestGuideView가 한다. (시안 1-A)
public enum PlaytestGuide
{
    None,
    // 처음 나올 때 한 번: 시계와 손을 멈추고, Enter를 누르면 이어서 한다
    Basics,    // 첫 주문: 주문서와 통 읽는 법
    Steps,     // 난이도 1단계 주문서 (번호 순서)
    Mixed,     // 2단계 (섞인 순서)
    Extra,     // 3단계 (추가 재료)
    Special,   // 4단계 (메뉴에 없는 샌드위치)
    NewBins,   // 1라운드 시작 전: 통이 늘었다
    Gauge,     //   마녀의 게이지
    Penalty,   // 2라운드 시작 전: Backspace를 누르면 게이지가 깎인다
    Bugs,      // 3라운드 첫 주문: 주문서를 가리는 벌레를 내쫓는 키
    HerbBins,  // 4라운드 경주 시작 전, 네 장: 약초 소스가 든 통이 늘었다
    Race,      //   거북이를 이기게 한다
    Nap,       //   마녀를 재우면 앞선 동물이 먹는다
    Herbs,     //   약초 두 가지
    // 튜토리얼에서 그 키를 누를 때가 됐을 때: 멈추지 않고, 누르면 사라진다
    Finish,    // 첫 주문의 조리대를 다 채웠다: Enter
    Fix        // 처음 틀렸다: Backspace
}

// 라운드가 끝나고 결과 판이 뜨기 전에 마녀에게 먹히는 장면의 주인공. 보여 주는 일은 EatenScene이 한다
public enum EatenVictim
{
    None,
    Player,   // 졌다
    Hare      // 4라운드에서 거북이가 이겼다
}

// 조리대 플레이테스트 한 판의 진행 (기획서 3.3). 순수 타이핑 모드: 주문서가 하나씩 나오고 고기 → 야채만 한다.
// 튜토리얼(9칸, 마녀 없이 주문만 정해진 수) → 1스테이지(12칸)의 라운드(규칙표의 Rounds)를 차례로 한다. 지면 그 라운드부터 다시 한다. (2026-12-24)
// 1라운드 앞과 라운드를 이긴 뒤마다 마녀와 대화한다(WitchTalk). 지고 다시 할 때는 하지 않는다. (2026-12-26)
// 어디까지 왔는지 저장해서, 껐다 켜면 그 라운드부터 이어 한다. 에디터에서 Choose Freely를 켜면 전처럼 칸 수와 라운드를 고른다.
// 주문은 규칙표(OrdersByStage)의 개수대로 난이도를 섞어서 끝없이 낸다. 샌드위치를 먹여 마녀의 게이지(WitchHunger)를 가득 채우면 라운드를 깬다. (2026-12-23)
// 설정과 고르기 말고는 모두 Enter로 넘긴다. 조리대에서 나갈 수 없다: 매장(ShopController) 없이 작업 화면 카메라가 가만히 있고 통이 뒤집혀 고기 ↔ 야채가 바뀐다.
// 제조 자체(입력·재고·판정)는 MakingController·MakingLine이 하고, 여기서는 진행·점수·기록만 맡는다.
public class PlaytestRun : MonoBehaviour
{
    [SerializeField] private PlaytestRules rules;
    [SerializeField] private PrepTable prepTable;
    [SerializeField] private MakingLine line;
    [SerializeField] private MakingController controller;
    [SerializeField] private TypingInput typingInput;

    [Header("조리대 화면")]
    [SerializeField] private ShopCamera shopCamera;
    [SerializeField] private ShopZone meatCounter;
    [SerializeField] private ShopZone vegetableCounter;
    [Tooltip("같은 자리에 겹친 두 조리대를 통을 뒤집어 바꾼다")]
    [SerializeField] private CounterFlip counterFlip;
    [Tooltip("실시간 음악. 첫 화면부터 계속 튼다")]
    [SerializeField] private TypingMusic music;
    [Tooltip("켤 때마다 이 곡으로 시작한다. 비우면 마지막에 고른 곡")]
    [SerializeField] private MusicTrack startTrack;
    [Tooltip("제목 화면의 에피소드 고르기. 비어 있으면 그 버튼이 없다 (메뉴 Sandwich > 에피소드 고르기를 씬에 넣기)")]
    [SerializeField] private EpisodeRules episodes;

    [Tooltip("잘 칠수록 스킨의 풍경으로 바뀌는 뒷배경")]
    [SerializeField] private SkinSceneryView scenery;
    [Tooltip("확인용: 0 이상이면 점수와 상관없이 이 단계. -1이면 초당 점수를 따른다")]
    [SerializeField] private int forcePaceStage = -1;
    [Tooltip("확인용: 칸 수와 라운드를 골라서 한다. 에디터에서만 듣고, 빌드는 언제나 튜토리얼부터 이어진다")]
    [SerializeField] private bool chooseFreely;
    [Tooltip("제목 화면의 시작과 이어 하기가 여는 가게 씬. 비우면 예전처럼 숲 스테이지를 시작한다. Choose Freely를 켰을 때도 숲이다")]
    [SerializeField] private string shopScene = "Lunch";

    [Header("영주의 별장과 축제")]
    [Tooltip("돌아가기 전에 화면이 까매지는 시간(초)")]
    [SerializeField, Min(0f)] private float villaFadeSeconds = 0.8f;   // TODO(임시)

    private const string ProgressKey = "PlaytestProgress";   // 이어 할 라운드 번호 (1부터). 없으면 튜토리얼부터

    private const string OpeningKey = "PlaytestOpening";     // 첫 대화를 이미 봤으면 1

    private VillaVisit visit;    // 가게에서 떠나왔으면(별장, 축제) 그 쪽지. 숲이면 null
    private WitchHungerNumbers villaWitch;   // 별장의 게이지 수치. 별장이 아니면 null
    private bool leavingVisit;
    private ScorePace pace;   // 최근 초당 점수와 단계. 음악과 풍경이 같이 따른다
    private KeyPlan keyPlan;  // 이 칸 수의 키 연습 계획. 규칙을 끄면 null (완전 무작위)
    private readonly Dictionary<int, KeyPlan> keyPlans = new Dictionary<int, KeyPlan>();   // 칸 수마다. 다시 해도 이어서 센다
    private readonly Dictionary<IngredientData, Key> keyOf = new Dictionary<IngredientData, Key>();   // 이 칸 수에서 재료마다의 키
    private readonly HashSet<Key> newKeys = new HashSet<Key>();   // 이번에 새로 열린 칸의 키
    private readonly PlaytestKeyLog keyLog = new PlaytestKeyLog();
    private PlaytestFile zoneFile;
    private PlaytestFile keyFile;
    private readonly List<PlaytestRecord> records = new List<PlaytestRecord>();
    private PlaytestFile roundFile;
    private readonly List<int> stageOrder = new List<int>();   // 이 라운드 주문들의 난이도 단계 (섞은 순서). 다 내면 뒤에 더 붙인다
    // (칸 수의 번호, 라운드 번호)마다: 몇 판째인가, 가장 빨리 깬 시간(초)
    private readonly Dictionary<(int level, int round), int> attempts = new Dictionary<(int level, int round), int>();
    private readonly Dictionary<(int level, int round), float> bestTimes = new Dictionary<(int level, int round), float>();
    private int stateFrame;   // 상태가 바뀐 프레임. 라운드를 끝낸 바로 그 Enter로 다음 화면을 넘기지 않으려고
    private int roundKeys;       // 이 라운드에서 확정한 조리대들에 맞게 넣은 키 수와 걸린 시간
    private float roundSeconds;
    private int roundPressed, roundWrong, roundBackspaces, roundLostStars, roundBugs, roundChased;   // 기록용. 확정하지 않은 조리대의 키도 센다 (별은 확정한 것만)
    private float stateTime;
    private readonly Queue<PlaytestGuide> lessons = new Queue<PlaytestGuide>();         // 지금 보여 주는 안내와 그다음 안내들. 비었으면 게임이 흐른다
    private readonly HashSet<PlaytestGuide> learned = new HashSet<PlaytestGuide>();   // 이미 본 안내. 다시 해도 또 나오지 않는다
    private float lessonTime;      // 지금 안내가 뜬 시각
    private bool lessonRead;       // Enter를 눌렀다. 같은 Enter가 조리하는 손에도 가므로 다음 Update에서 이어 한다
    private float tutorialSeconds;   // 튜토리얼을 시작하고 지난 시간. 라운드의 시간은 마녀가 잰다
    private Sandwich lastSandwich;   // 마지막으로 확정한 조리대의 샌드위치. 완성되면 이것으로 점수를 낸다
    private int sandwichKeys;        // 그 샌드위치에 맞게 넣은 키 수 (두 조리대의 합)
    private bool openingSeen;          // 첫 대화를 이미 봤다. 처음부터 시작하면 다시 본다
    private Action afterTalk;          // 대화가 끝나면 이어서 할 일
    private InputAction skipTalkAction;   // Tab: 대화 전체 건너뛰기
    private InputAction pauseAction;   // Esc: 게임 중 설정창 열고 닫기
    private InputAction chaseAction;   // Space: 벌레 내쫓기. 재료 키판에 없는 키라 따로 받는다
    private ZoneType? shownZone;   // 지금 보이는 조리대
    private RacePhase racePhase;   // 마지막으로 조리대를 맞춘 경주의 차례
    private readonly int[] roundHerbs = new int[3];   // 기록용: 마녀가 먹은 약초의 수 (Herb의 순서)
    private int roundNaps;                            // 기록용: 마녀가 잠든 횟수
    private PlaytestFile endlessFile;
    private readonly RoundOrders roundOrders = new RoundOrders();   // 끝없는 배고픔의 그림·연타·Shift 주문을 만든다
    private int endlessTries;             // 기록용: 켠 뒤로 끝없는 배고픔을 몇 판째 하나
    private InputAction[] giftActions;    // 1 · 2 · 3: 선물 고르기
    private float lastBiteUntil;   // 이기는 샌드위치를 다 먹기를 이때까지 기다린다. 마지막 한 입 뒤에는 다 삼키는 때

    public PlaytestRules Rules => rules;
    public PlaytestState State { get; private set; } = PlaytestState.Title;
    public bool AtTitle => State is PlaytestState.Title or PlaytestState.Thanks or PlaytestState.Settings or PlaytestState.Saves or PlaytestState.Episodes;   // 뒤에 제목 화면의 장면(숲과 마녀)이 보인다
    public bool IsPaused { get; private set; }    // 게임 중 설정창이 떠 있다. 시간과 타이핑이 멈춘다
    public int LevelIndex { get; private set; }   // 고른 칸 수 (rules.Levels의 번호)
    public int RoundIndex { get; private set; }   // 0부터
    public bool InTutorial { get; private set; }  // 만드는 법만 익힌다: 마녀·시간 제한·벌칙이 없다 (RoundIndex는 0)
    public const int EndlessNumber = 100;   // 끝없는 배고픔의 기록에 쓰는 번호: 100 + 레벨
    public int RoundNumber => Endless != null ? EndlessNumber + Endless.Level : InTutorial ? 0 : RoundIndex + 1;   // 기록에 쓰는 번호. 튜토리얼은 0
    public bool IsAway => visit != null;    // 가게에서 떠나왔다: 제목 화면, 튜토리얼, 이어 하기가 없고, 지면 그 라운드를 다시 하고, 다 이기면 가게로 돌아간다
    public bool InVilla => IsAway && !visit.IsFair;   // 그 가운데 영주의 별장이다
    public bool InFair => IsAway && visit.IsFair;     // 그 가운데 축제다: 마녀와 게이지 없이 상대 요리사와 점수를 겨룬다 (Duel)
    public bool FreeChoice => Application.isEditor && chooseFreely && !IsAway;
    public int SavedRound => FreeChoice ? 0 : Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey, 0), 0, rules.Rounds.Count);   // 이어 할 라운드 번호. 0이면 튜토리얼부터
    public bool OpensShop => !FreeChoice && shopScene != "";                    // 제목 화면이 가게로 이어지나 (공모전은 가게 방식)
    public IReadOnlyList<Episode> Episodes => episodes != null && OpensShop ? episodes.Episodes : Array.Empty<Episode>();   // 제목 화면에서 바로 골라 할 수 있는 것
    public int EpisodeIndex { get; private set; }   // 에피소드 고르기에서 지금 고른 것
    public bool CanContinue => OpensShop ? ShopSlots.AnySaved : SavedRound > 0;
    public PlaytestLevel Level => rules.Levels[LevelIndex];
    private int Stage => stageOrder[stageIndex];     // 다음에 낼 보통 주문의 난이도 단계
    private int stageIndex;                          // stageOrder의 몇 번째인가
    public int OrderNumber { get; private set; }     // 이 라운드에서 낸 주문 수 = 지금 주문의 번호 (1부터)
    public int RoundScore { get; private set; }
    public WitchHunger Witch { get; private set; }   // 지금 라운드의 마녀. 시작 전과 튜토리얼과 축제에서는 null
    public FairDuel Duel { get; private set; }       // 축제의 점수 대결. 축제가 아니면 null
    public int SandwichesFed { get; private set; }   // 이 라운드에서 먹인 샌드위치 수
    // 이 라운드에서 키 하나에 걸린 평균 시간(초). 맞게 넣은 키만 세므로 틀리면 느려진다. 확정한 조리대만 센다. 난이도(소화력)를 맞추는 기준. 아직 없으면 0
    public float SecondsPerKey => roundKeys > 0 ? roundSeconds / roundKeys : 0f;
    public int LastScore { get; private set; }       // 마지막 샌드위치의 점수와 별
    public int LastStars { get; private set; }
    public bool Cleared => InTutorial ? Served >= rules.TutorialStages.Count : Duel != null ? Duel.Result == FairResult.Won : Witch != null && Witch.Result == FeedResult.Full;
    private float Elapsed => InTutorial ? tutorialSeconds : Duel != null ? Duel.Elapsed : Witch.Elapsed;
    public int BackspacePenalties { get; private set; }   // 이 라운드에서 Backspace 벌칙을 받은 횟수
    public const Key SleepyKey = Key.LeftBracket;    // 4라운드: 진정제
    public const Key ZippyKey = Key.RightBracket;    // 4라운드: 각성제
    public TurtleRace Race { get; private set; }     // 토끼와 거북이. 경주가 없는 라운드면 null
    public Herb Herb { get; private set; }           // 켜 둔 약초. 바꿀 때까지 만드는 샌드위치마다 계속 들어간다. 경주가 없는 라운드면 None
    public bool LastToRace { get; private set; }     // 마지막 샌드위치를 경주하는 동물이 먹었다
    public bool LastBite { get; private set; }       // 이기는 샌드위치를 보냈다. 승리는 정해졌고, 마녀가 다 먹으면 라운드가 끝난다. 그동안 시간과 소화가 멈춘다
    public int Served { get; private set; }          // 이 라운드에서 완성한 샌드위치 수 (누가 먹었든)
    public TicketBug Bug { get; private set; }   // 지금 조리대의 주문서에 붙은 벌레. 벌레가 없는 라운드면 null
    public WitchTalk Talk { get; private set; }   // 지금 하는 대화. 대화하는 화면(Talking)이 아니면 null
    public EndlessRun Endless { get; private set; }   // 끝없는 배고픔의 경험치와 선물. 스토리 모드와 제목 화면이면 null
    public OrderGuest Guest { get; private set; }       // 끝없는 배고픔: 지금 주문을 한 손님. 주문이 없는 사이에는 null
    public OrderGuest LastGuest { get; private set; }   // 마지막에 완성한 샌드위치를 주문한 손님
    public WitchHungerNumbers WitchNumbers => villaWitch ?? Endless?.Rules.OwnWitch ?? rules.Witch;   // 지금 모드의 게이지 수치
    public IReadOnlyList<PlaytestRound> Rounds => InVilla ? visit.Rules.Rounds : InFair ? visit.Fair.Rounds : rules.Rounds;   // 차례로 할 라운드들
    public bool Choosing => Endless != null && Endless.Choosing;   // 선물을 고르는 중. 시간과 타이핑이 멈춘다
    public bool Announcing { get; private set; }     // 끝없는 배고픔: 새 라운드의 이름과 쓸 키를 알리는 중. 시간과 타이핑이 멈춘다
    private float announceUntil;
    private int announceFrame;
    private readonly HashSet<Key> readyKeys = new HashSet<Key>();   // 손을 올리는 라운드: 알리는 동안 누른 키
    public bool IsReady(Key key) => readyKeys.Contains(key);
    // 깨면 장소가 바뀌는 라운드 (RoundIndex와 같은 번호). 숲은 1라운드, 성은 경주 바로 앞 라운드
    public int PlaceTurnRound => IsAway ? -1 : 0;   // 별장은 대화하는 동안 무너지고, 축제는 바뀌지 않는다 (StagePlace)
    public bool StartsInForest => Endless != null || RoundIndex > 0;   // 방이 숲으로 바뀌는 것은 스토리의 1라운드뿐이다
    public static bool EndlessOpen => Application.isEditor || Debug.isDebugBuild;   // TODO(임시): 시험용이라 공모전 빌드에는 보이지 않는다
    public PlaytestRound Round => Endless != null ? Endless.Stage.Rule : Rounds[RoundIndex];
    public PlaytestRound NextRound => InTutorial ? Rounds[0] : RoundIndex + 1 < Rounds.Count ? Rounds[RoundIndex + 1] : null;
    public IReadOnlyList<PlaytestRecord> Records => records;
    public int Attempt => Endless != null ? endlessTries : attempts.TryGetValue((LevelIndex, RoundNumber), out int n) ? n : 0;   // 지금 칸 수의 지금 라운드에 몇 번째 도전인가
    public float BestTime => bestTimes.TryGetValue((LevelIndex, RoundNumber), out float s) ? s : float.MaxValue;   // 아직 못 깼으면 MaxValue

    // 지금 화면에 띄울 안내
    public PlaytestGuide Guide =>
        State != PlaytestState.Playing || IsPaused ? PlaytestGuide.None : lessons.Count > 0 ? lessons.Peek() : InTutorial ? KeyHint() : PlaytestGuide.None;

    public IReadOnlyCollection<Key> NewKeys => newKeys;
    public float LessonSeconds => Time.time - lessonTime;   // 지금 안내가 뜬 뒤 지난 시간. 화면마다의 시범이 처음부터 시작하게

    public event Action Changed;   // 화면이 다시 그린다
    public event Action<Herb> HerbPressed;   // 경주하는 동안 약초 키를 눌렀다. 이미 켜 둔 것을 다시 눌러도 알린다

    private void Start()
    {
        string place = InVilla ? "_villa" : InFair ? "_fair" : "";   // 숲의 승률과 섞이지 않게 파일을 따로 쓴다
        zoneFile = new PlaytestFile("zones" + place, PlaytestRecord.CsvHeader);
        keyFile = new PlaytestFile("keys" + place, PlaytestKeyLog.CsvHeader);
        roundFile = new PlaytestFile("rounds" + place, InFair ? "bins,attempt,result,seconds,myScore,rivalScore,rivalRate,myPace,sandwiches,keysPerSecond,keys,wrong,backspace,lostStars" : "round,bins,attempt,result,seconds,fullness,sandwiches,score,keysPerSecond,keys,wrong,backspace,lostStars,digest,penalty,bugs,chased,toTurtle,toHare,naps,plain,sleepy,zippy");
        endlessFile = new PlaytestFile("endless", "try,result,seconds,level,bins,sandwiches,score,keysPerSecond,keys,wrong,backspace,lostStars,shieldsBroken,gifts,rounds,mode");
        controller.ClaimKey = PickHerb;
        controller.BlockMistake = BlockMistake;
        controller.KeyJudged += OnKeyJudged;
        controller.IngredientUndone += OnIngredientUndone;
        typingInput.BackspacePressed += OnBackspace;
        controller.ZoneSubmitted += OnZoneSubmitted;
        line.SandwichCompleted += OnSandwichCompleted;
        typingInput.EnterPressed += OnEnter;
        typingInput.KeyPressed += OnKeyPressed;
        openingSeen = PlayerPrefs.GetInt(OpeningKey, 0) > 0;
        typingInput.enabled = true;   // 매장이 없으므로 처음부터 켠다. 화면이 떠 있는 동안 재료 키는 조리하는 손이 무시한다

        // 시작하자마자 조리대 작업 화면 (구현 중 결정 2026-12-21). 첫 번째 칸 수의 통을 미리 놓아 둔다.
        FillBins();
        ShowCounter(ZoneType.Meat);
        if (music != null && startTrack != null)
            music.StartWith(startTrack);
        if (!IsAway)   // 별장과 축제는 첫 Update가 시작한다: 다른 화면들의 Start가 모두 끝난 뒤라야 한다
        {
            bool back = EpisodePlay.IsOn;   // 에피소드를 하다가 왔으면 고르던 화면으로
            EpisodeIndex = back ? Mathf.Max(0, Episodes.ToList().FindIndex(each => each.Tale == EpisodePlay.Now.Tale)) : 0;
            EpisodePlay.End();
            SetState(back && Episodes.Count > 0 ? PlaytestState.Episodes : PlaytestState.Title);
        }
    }

    private void Awake()
    {
        if (VillaVisit.IsUnderway)
        {
            visit = VillaVisit.Now;
            villaWitch = InVilla ? rules.Witch.WithTimeLimit(visit.Rules.TimeLimit) : null;
            LevelIndex = visit.Bins;   // 첫 화면부터 가게의 통
        }
        else
            VillaVisit.Discard();   // 시작 화면이다. 남은 쪽지는 버린다
        pace = new ScorePace(rules.PaceStages, rules.PaceWindowSeconds, rules.PaceMinSeconds);
        pauseAction = new InputAction("PlaytestPause", InputActionType.Button, "<Keyboard>/escape");
        pauseAction.performed += _ =>
        {
            if (State is PlaytestState.Settings or PlaytestState.Saves)
                Continue();   // 제목 화면으로
            else if (State == PlaytestState.Episodes && !leavingVisit)
                SetState(PlaytestState.Title);
            else if (State == PlaytestState.Finished && Endless != null)
                LeaveGame(PlaytestState.Title);
            else
                SetPaused(!IsPaused);
        };
        chaseAction = new InputAction("PlaytestChaseBug", InputActionType.Button, TypingKeyLayout.BindingPath(TicketBug.ChaseKey));
        chaseAction.performed += _ => ChaseBug();
        skipTalkAction = new InputAction("PlaytestSkipTalk", InputActionType.Button, "<Keyboard>/tab");
        skipTalkAction.performed += _ =>
        {
            if (Keyboard.current == null || !Keyboard.current.altKey.isPressed)   // Alt+Tab으로 다른 창에 가는 것은 건너뛰기가 아니다
                EndTalk();
        };
        giftActions = new InputAction[EndlessRun.OfferCount];
        for (int i = 0; i < giftActions.Length; i++)
        {
            int index = i;
            giftActions[i] = new InputAction($"PlaytestGift{i + 1}", InputActionType.Button, $"<Keyboard>/{i + 1}");
            giftActions[i].AddBinding($"<Keyboard>/numpad{i + 1}");
            giftActions[i].performed += _ => PickGift(index);
        }
    }

    private void OnEnable()
    {
        pauseAction.Enable();
        chaseAction.Enable();
        skipTalkAction.Enable();
        foreach (InputAction action in giftActions)
            action.Enable();
    }

    private void OnDisable()
    {
        pauseAction.Disable();
        chaseAction.Disable();
        skipTalkAction.Disable();
        foreach (InputAction action in giftActions)
            action.Disable();
    }

    private void OnDestroy()
    {
        pauseAction.Dispose();
        chaseAction.Dispose();
        skipTalkAction.Dispose();
        foreach (InputAction action in giftActions)
            action.Dispose();
        if (IsPaused)
            Time.timeScale = 1f;
        if (controller != null)
        {
            controller.ClaimKey = null;
            controller.BlockMistake = null;
            controller.KeyJudged -= OnKeyJudged;
            controller.IngredientUndone -= OnIngredientUndone;
            controller.ZoneSubmitted -= OnZoneSubmitted;
        }
        if (line != null)
            line.SandwichCompleted -= OnSandwichCompleted;
        if (typingInput != null)
        {
            typingInput.BackspacePressed -= OnBackspace;
            typingInput.EnterPressed -= OnEnter;
            typingInput.KeyPressed -= OnKeyPressed;
        }
    }

    // 조리하는 손이 고기 ↔ 야채를 넘어가면 통이 뒤집혀 그 조리대로 바뀐다.
    private void Update()
    {
        if (IsAway && State == PlaytestState.Title)
            StartVisit();
        if (controller.IsInZone)
            ShowCounter(controller.CurrentZone);
        if (lessonRead)
            FinishLesson();
        if (Announcing && Time.time >= announceUntil)
            FinishAnnounce();
        if (State == PlaytestState.Playing && Race != null && lessons.Count == 0)
            FollowRace();
        if (State == PlaytestState.Fainting && StateSeconds >= rules.FaintSeconds)
            StartStage(0);
        Talk?.Tick(Time.deltaTime, rules.TalkLettersPerSecond);
        if (Talk != null && Talk.Parted)
            EndTalk();
        if (Working)
        {
            pace.Tick(Time.deltaTime);   // 설정창이 떠 있으면 시간이 멈춰 있다
            if (InTutorial)
                tutorialSeconds += Time.deltaTime;
            else if (Duel != null)
                Duel.Tick(Time.deltaTime);
            else
            {
                if (Endless != null)
                {
                    Endless.Tick(Time.deltaTime);
                    Witch.DigestRate = DigestRate;
                }
                Witch.Tick(Time.deltaTime);
            }
            UpdateBug();
        }
        if (LastBite)
            FollowLastBite();
        else if (State == PlaytestState.Playing && (Witch != null && Witch.Result != FeedResult.None || Duel != null && Duel.Result != FairResult.None))
            EndRound();
        ShowPace();
    }

    private void ShowPace()
    {
        bool forced = forcePaceStage >= 0;
        int stage = forced ? forcePaceStage : pace.Stage;
        if (music != null)
            music.FollowStage(stage);
        if (scenery != null)
            scenery.Show(stage, forced ? 0f : pace.Progress);
    }

    private void ShowCounter(ZoneType zone)
    {
        if (shownZone == zone)
            return;
        shownZone = zone;
        ShopZone counter = zone == ZoneType.Vegetable ? vegetableCounter : meatCounter;
        if (shopCamera != null && counter != null)
            shopCamera.StandAt(counter);   // 두 조리대가 겹쳐 있어 카메라는 늘 같은 자리다
        if (counterFlip != null)
            counterFlip.Show(zone);
    }

    // 게임 중 설정창. 시간이 멈춰서 구역 시간(점수)과 타수 시계도 함께 멈춘다. 음악은 고르며 들을 수 있게 계속 나온다.
    public void SetPaused(bool on)
    {
        if (on == IsPaused || (on && (State != PlaytestState.Playing || LastBite)))   // 이미 이긴 판을 다시 하기로 잃지 않게
            return;
        IsPaused = on;
        Time.timeScale = on ? 0f : 1f;
        typingInput.enabled = !on;
        Changed?.Invoke();
    }

    // 하던 판을 그만두고 그 라운드(튜토리얼이면 튜토리얼)를 처음부터 다시 한다. 골라서 하는 중이면 칸 수부터 다시 고른다.
    public void Retry()
    {
        if (State != PlaytestState.Playing)
            return;
        SetPaused(false);
        RecordQuit();
        if (Endless != null)
        {
            StartMode(Endless.Rules);
            return;
        }
        if (FreeChoice)
        {
            ClearCounter(LevelIndex);
            SetState(PlaytestState.ChooseBins);
            return;
        }
        pace.Reset();
        StartRound(RoundIndex, InTutorial);
    }

    // 게임 끄기. 웹(itch.io)에서는 스스로 창을 닫을 수 없어서 제목 화면으로 간다.
    public static bool CanClose => Application.platform != RuntimePlatform.WebGLPlayer;

    public void Quit()
    {
        SetPaused(false);
        if (!CanClose || IsAway && EpisodePlay.IsOn)   // 에피소드는 그만두면 고르던 화면으로
        {
            RecordQuit();
            if (IsAway)
            {
                VillaVisit.Discard();   // 떠나온 장면이 나오기 전 저녁으로 돌아간다. 씬을 새로 열어 제목 화면부터
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                return;
            }
            LeaveGame(PlaytestState.Title);
            return;
        }
        CloseGame();
    }

    // 프로그램을 끝낸다. 가게의 일시정지(ShopPause)도 쓴다.
    public static void CloseGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LeaveGame(PlaytestState to)
    {
        ClearCounter(0);
        InTutorial = false;
        if (Endless != null)
            learned.Clear();   // 끝없는 배고픔이 모두 본 것으로 해 둔 안내. 스토리를 시작할 때 다시 정한다
        Endless = null;
        Witch = null;
        SetState(to);
    }

    // 제목 화면의 Start: 가게를 연다. 숲이면 하던 라운드부터, 없으면 이름을 적고 튜토리얼부터.
    private void StartGame()
    {
        if (FreeChoice)
            SetState(PlaytestState.ChooseBins);
        else if (OpensShop)
            OpenShop(ShopSlots.ToContinue);
        else if (SavedRound > 0)
        {
            // 이어 하는 사람은 앞에서 본 안내를 건너뛴다. 이어 할 라운드부터 그 뒤에 처음 나오는 것은 남긴다.
            learned.UnionWith((PlaytestGuide[])Enum.GetValues(typeof(PlaytestGuide)));
            if (SavedRound == 1)
                learned.Remove(PlaytestGuide.Special);
            for (int round = SavedRound; round <= rules.Rounds.Count; round++)
                learned.ExceptWith(RoundLessons(round));
            StartStage(SavedRound - 1);
        }
        else
            SetState(PlaytestState.Naming);
    }

    public void OpenSettings()
    {
        if (State == PlaytestState.Title)
            SetState(PlaytestState.Settings);
    }

    public void OpenSaves()
    {
        if (State == PlaytestState.Title && OpensShop)
            SetState(PlaytestState.Saves);
    }

    public void OpenEpisodes()
    {
        if (State == PlaytestState.Title && Episodes.Count > 0)
            SetState(PlaytestState.Episodes);
    }

    public void PickEpisode(int index)
    {
        if (State != PlaytestState.Episodes || leavingVisit || index == EpisodeIndex)
            return;
        EpisodeIndex = index;
        Changed?.Invoke();
    }

    // 고른 에피소드를 시작한다. 가게 씬이 그 이야기 장면부터 보여 주고, 아무것도 저장하지 않는다 (ShopDay).
    private void StartEpisode()
    {
        VillaVisit.Discard();
        EpisodePlay.Begin(Episodes[EpisodeIndex]);
        leavingVisit = true;
        SceneCurtain.Go(shopScene, villaFadeSeconds);
    }

    // 이 세이브 칸으로 가게 씬을 연다. 빈 칸이면 새 가게다.
    public void OpenShop(int slot)
    {
        VillaVisit.Discard();
        EpisodePlay.End();
        ShopSlots.Choose(slot);
        SceneManager.LoadScene(shopScene);
    }

    // 숲의 New Game (가게는 세이브 고르기의 빈 칸이 이 일을 한다): 다른 사람이 이어서 하거나 처음부터 하고 싶을 때.
    public void NewGame()
    {
        if (State == PlaytestState.Title && !FreeChoice)
            SetState(PlaytestState.Naming);
    }

    // 이름을 적었다 (PlaytestNameField). 비워도 된다.
    public void StartNamed(string playerName)
    {
        if (State != PlaytestState.Naming)
            return;
        PlayerName.Save(playerName);
        StartTutorial();
    }

    private void StartTutorial()
    {
        learned.Clear();
        openingSeen = false;
        PlayerPrefs.DeleteKey(OpeningKey);
        LevelIndex = rules.TutorialLevel;
        PlanKeys();
        StartRound(0, tutorial: true);
    }

    private void StartStage(int roundIndex)
    {
        LevelIndex = IsAway ? visit.Bins : rules.StageLevel;   // 떠나온 곳의 키는 가게와 같다
        PlanKeys();
        StartRound(roundIndex);
    }

    // 별장이나 축제에 도착했다. 첫 대화를 하고 1라운드다. 주문서 읽는 법처럼 가게에서 배운 것은 빼고, 나머지는 숲처럼 알려 준다.
    private void StartVisit()
    {
        foreach (PlaytestGuide guide in Enum.GetValues(typeof(PlaytestGuide)))
            if (visit.Known.Contains(guide.ToString()))
                learned.Add(guide);
        openingSeen = false;   // 숲에서 첫 대화를 본 컴퓨터에서도 떠나온 곳의 첫 대화는 나오게
        StartStage(0);
    }

    // 별장이고 영주의 글(이름 앞에 villa.가 붙은 것)이 따로 있으면 그것을, 아니면 숲의 글을 쓴다
    public string TextOf(string key, params object[] values)
    {
        string lords = "villa." + key;
        return GameText.Get(InVilla && GameText.Has(lords) ? lords : key, values);
    }

    // 별장이나 축제에서 가게로 돌아간다. 다 이긴 것은 라운드가 끝날 때 쪽지에 적었고, 나머지는 가게(ShopDay)가 한다.
    private void LeaveVisit()
    {
        if (leavingVisit)
            return;
        leavingVisit = true;
        SceneCurtain.Go(EpisodePlay.IsOn ? SceneManager.GetActiveScene().name : shopScene, villaFadeSeconds);   // 에피소드만 골라 했으면 고르던 화면으로
    }

    // 칸 수를 고르면 라운드를 고르러 간다.
    public void ChooseBins(int levelIndex)
    {
        if (State != PlaytestState.ChooseBins)
            return;
        LevelIndex = levelIndex;
        SetState(PlaytestState.ChooseRound);
    }

    // 고른 라운드부터 바로 시작한다. 앞 라운드를 깨지 않아도 고를 수 있다: 플레이테스트에서 원하는 라운드만 해 보려고 (구현 중 결정 2026-12-23)
    public void ChooseRound(int roundIndex)
    {
        if (State != PlaytestState.ChooseRound)
            return;
        PlanKeys();
        openingSeen = false;   // 확인용: 1라운드를 고르면 첫 대화부터
        StartRound(roundIndex);
    }

    public void BackToBins()
    {
        if (State == PlaytestState.ChooseRound)
            SetState(PlaytestState.ChooseBins);
    }

    // 고른 칸 수의 키 연습 계획. 한 판이 짧아서, 같은 칸 수를 다시 하면 앞 판에서 덜 나온 키부터 이어서 낸다.
    private void PlanKeys()
    {
        keyOf.Clear();
        newKeys.Clear();
        IReadOnlyList<Key> open = Level.Keys;
        foreach (IReadOnlyList<IngredientData> bins in new[] { Level.MeatBins, Level.VegetableBins })
            for (int i = 0; i < bins.Count; i++)
                if (IsOpen(bins[i]))
                    keyOf[bins[i]] = open[i];
        List<IngredientData> newItems = Level.NewItems.Where(IsOpen).ToList();
        foreach (IngredientData item in newItems)
            newKeys.Add(keyOf[item]);
        keyPlan = null;
        if (!rules.KeyPlan.On || keyPlans.TryGetValue(LevelIndex, out keyPlan))
            return;
        keyPlan = new KeyPlan(rules.KeyPlan, new Dictionary<IngredientData, Key>(keyOf), newItems);
        keyPlans[LevelIndex] = keyPlan;
    }

    // 다음 화면으로. Enter나 화면의 버튼(제목 화면의 Start, 설정창의 Back)이 부른다.
    public void Continue() => OnEnter();

    private void OnEnter()
    {
        if (Time.frameCount == stateFrame || leavingVisit)
            return;

        switch (State)
        {
            case PlaytestState.Title:
                StartGame();
                break;
            case PlaytestState.Episodes:
                StartEpisode();
                break;
            case PlaytestState.Thanks when StateSeconds >= rules.ResultHoldSeconds:   // 대화를 빠르게 넘기던 Enter로 못 보고 지나가지 않게
            case PlaytestState.Settings:
            case PlaytestState.Saves:
                SetState(PlaytestState.Title);
                break;
            case PlaytestState.Playing when lessons.Count > 0:
                // 앞 주문을 끝낸 Enter나 치던 손으로 안내를 못 보고 넘어가지 않게 잠깐 기다린다
                lessonRead = !IsPaused && LessonSeconds >= rules.ResultHoldSeconds;
                break;
            case PlaytestState.Playing when Announcing:
                PlaceFinger(Key.Enter);
                break;
            case PlaytestState.Playing when InScene && !IsPaused:
                Race.SkipScene();   // 다음 Update가 이어서 한다
                break;
            case PlaytestState.Fainting when StateSeconds >= rules.ResultHoldSeconds:
                StartStage(0);
                break;
            case PlaytestState.Talking:
                if (!Talk.Next())
                    EndTalk();
                break;
            case PlaytestState.Finished when ResultShown:
                if (Endless != null)
                    StartMode(Endless.Rules);
                else if (Cleared)
                    StartTalk(InFair ? "win" : $"win{RoundNumber}", IsAway ? LeaveVisit : FreeChoice ? () => SetState(PlaytestState.ChooseBins) : () => LeaveGame(PlaytestState.Thanks));
                else if (IsAway)
                    StartTalk("lose", RetryRound);
                else
                    RetryRound();
                break;
            case PlaytestState.RoundResult when ResultShown:
                if (InTutorial)
                    SetState(PlaytestState.Fainting);
                else
                    StartTalk($"win{RoundNumber}", () => StartRound(RoundIndex + 1));
                break;
        }
    }

    // 졌으면 그 라운드를 바로 다시
    private void RetryRound()
    {
        pace.Reset();
        StartRound(RoundIndex);
    }

    // ---------- 마녀와의 대화 ----------

    // 번역표에 이 장면의 대사가 없으면 바로 next를 한다. 별장과 축제의 대사는 이야기 장면(TaleLine)과 같은 모양으로 적혀 있다
    private void StartTalk(string scene, Action next)
    {
        string start = InVilla ? $"story.villa_{scene}." : InFair ? $"story.fair_{scene}." : $"talk.{scene}.";
        var talk = new WitchTalk(start, rules.WakeSeconds, rules.BugsLeaveSeconds, rules.ShockSeconds, InFair ? FairQuakeSeconds : rules.QuakeSeconds);
        if (talk.IsEmpty)
        {
            next();
            return;
        }
        Talk = talk;
        afterTalk = next;
        SetState(PlaytestState.Talking);
    }

    private const float FairQuakeSeconds = 0.01f;   // 축제의 영주는 뛰어오르지 않는다: 말을 시작하자마자 화면만 흔들린다

    private void EndTalk()
    {
        if (State != PlaytestState.Talking || Time.frameCount == stateFrame || leavingVisit)
            return;
        WitchTalk ended = Talk;
        Action next = afterTalk;
        Talk = null;
        afterTalk = null;
        next();
        if (leavingVisit)
            Talk = ended;   // 막이 다 내려올 때까지 마지막 줄의 화면 그대로 둔다. 치우면 까만 화면이 잠깐 밝아진다
    }

    private void FinishOpening()
    {
        openingSeen = true;
        if (!FreeChoice && !IsAway)
        {
            PlayerPrefs.SetInt(OpeningKey, 1);
            PlayerPrefs.Save();
        }
        BeginRound();
    }

    // 시간이 다 됐을 때 치고 있던 Enter로 결과를 못 보고 넘어가지 않게 잠깐 기다린다.
    private bool ResultShown => StateSeconds >= ResultDelay + rules.ResultHoldSeconds;

    // 결과 판보다 먼저 보여 줄 것: 졌거나 토끼를 이겼으면 먹히는 장면, 장소가 바뀌는 라운드를 깼으면 방이 숲으로 걷히는 모습
    private float ResultDelay => Eaten != EatenVictim.None ? EatenTimeline.SecondsOf(hareFirst: Eaten == EatenVictim.Hare)
                               : !InTutorial && RoundIndex == PlaceTurnRound && Cleared ? rules.PlaceTurnSeconds : 0f;
    public EatenVictim Eaten => InTutorial || IsAway || State is not (PlaytestState.RoundResult or PlaytestState.Finished) ? EatenVictim.None
                              : !Cleared ? EatenVictim.Player : Round.Race ? EatenVictim.Hare : EatenVictim.None;
    // 마녀가 배불리 먹고 환호하는 중이다. 마지막 한 입부터 대화까지 마녀 앞에서 이어서 보여 준다 (WitchTalkView)
    public bool WitchFull => !InTutorial && Witch != null && Cleared && Eaten == EatenVictim.None && State is PlaytestState.RoundResult or PlaytestState.Finished;
    public float StateSeconds => Time.time - stateTime;
    public bool ResultReady => StateSeconds >= ResultDelay;   // 결과 판을 띄울 때가 됐다

    // 라운드를 준비하고 바로 첫 주문을 낸다. 1라운드 앞에서는 마녀와 처음 만나는 대화부터, 이름을 막 적었으면 주인공의 혼잣말부터 한다.
    private void StartRound(int index, bool tutorial = false)
    {
        RoundIndex = index;
        InTutorial = tutorial;
        SaveProgress(RoundNumber);
        ClearCounter(LevelIndex);
        stageOrder.Clear();
        if (tutorial)
            stageOrder.AddRange(rules.TutorialStages);
        else
            AddStages(rules.WarmupOrders);
        stageIndex = OrderNumber = 0;
        RoundScore = 0;
        SandwichesFed = Served = LastScore = LastStars = BackspacePenalties = 0;
        attempts[(LevelIndex, RoundNumber)] = Attempt + 1;
        roundKeys = 0;
        roundSeconds = tutorialSeconds = 0f;
        roundPressed = roundWrong = roundBackspaces = roundLostStars = roundBugs = roundChased = 0;
        Bug = null;
        Race = !tutorial && Round.Race ? new TurtleRace(rules.Race) : null;
        racePhase = RacePhase.Running;
        Herb = Race != null ? Herb.Sleepy : Herb.None;   // 마녀부터 재워야 하므로 켜 둔 채로 시작한다
        LastToRace = LastBite = false;
        Array.Clear(roundHerbs, 0, roundHerbs.Length);
        roundNaps = 0;
        Witch = null;   // DigestRate가 앞 판의 지난 시간을 읽지 않게
        Duel = InFair ? new FairDuel(visit.Fair.Numbers, visit.Pace) : null;
        Witch = tutorial || InFair ? null : new WitchHunger(WitchNumbers, DigestRate, endless: Round.Race || Endless != null, sleeps: Round.Race);
        pace.StartRound();
        if (TypingMeter.Active != null)
            TypingMeter.Active.Clear();   // 앞 라운드의 타수가 섞이지 않게
        if (Endless != null)
            BeginRound();
        else if (!tutorial && index == 0 && !openingSeen)
            StartTalk("open", FinishOpening);
        else if (State == PlaytestState.Naming)
            StartTalk("start", BeginRound);
        else
            BeginRound();
    }

    private void BeginRound()
    {
        SetState(PlaytestState.Playing);
        controller.EnterZone(ZoneType.Meat);
        if (Endless != null)
            EnterRound(rules.WarmupOrders);
        else
            BeginOrders();
    }

    // 라운드 안내가 있으면 첫 주문은 안내가 끝난 뒤에 나온다. 벌레는 주문서가 있어야 보여 줄 수 있어 첫 주문 뒤에 알려 준다.
    private void BeginOrders()
    {
        foreach (PlaytestGuide lesson in RoundLessons(RoundNumber))
            if (lesson != PlaytestGuide.Bugs && (lesson != PlaytestGuide.NewBins || newKeys.Count > 0))
                Teach(lesson);
        if (lessons.Count == 0)
            AddOrder();
    }

    // ---------- 안내 ----------

    // 라운드를 시작할 때 차례로 알려 줄 것: 앞 라운드들에는 없다가 이 라운드에서 처음 더해지는 규칙. 번호가 아니라 규칙표를 보므로 라운드를 빼거나 순서를 바꿔도 맞는다.
    private IEnumerable<PlaytestGuide> RoundLessons(int roundNumber)
    {
        if (roundNumber == 0 || Endless != null || InFair)
            yield break;   // 튜토리얼과 끝없는 배고픔. 축제는 게이지가 없고, 첫 대화가 규칙을 알려 준다
        PlaytestRound round = Rounds[roundNumber - 1];
        bool isNew(Func<PlaytestRound, bool> has) => has(round) && !Rounds.Take(roundNumber - 1).Any(has);
        if (roundNumber == 1)
        {
            yield return PlaytestGuide.NewBins;
            yield return PlaytestGuide.Gauge;
        }
        if (isNew(r => r.BackspacePenalty > 0))
            yield return PlaytestGuide.Penalty;
        if (isNew(r => r.Race))
        {
            yield return PlaytestGuide.HerbBins;
            yield return PlaytestGuide.Race;
            yield return PlaytestGuide.Nap;
            yield return PlaytestGuide.Herbs;
        }
        if (isNew(r => r.Bugs))
            yield return PlaytestGuide.Bugs;
    }

    // 이 라운드에서 아직 안 본 이 안내가 나올 것인가
    public bool WillTeach(PlaytestGuide lesson) => !learned.Contains(lesson) && RoundLessons(RoundNumber).Contains(lesson);

    // 처음 보는 것이면 게임을 멈추고 알려 준다. 라운드를 골라서 하는 확인용에서는 라운드 안내만 띄운다.
    private void Teach(PlaytestGuide lesson)
    {
        if (learned.Contains(lesson) || (FreeChoice && !RoundLessons(RoundNumber).Contains(lesson)))
            return;
        lessons.Enqueue(lesson);
        lessonTime = Time.time;
        controller.HandsOff = true;
        PauseMeter();
    }

    private void FinishLesson()
    {
        lessonRead = false;
        if (lessons.Count == 0)
            return;
        PlaytestGuide read = lessons.Dequeue();
        learned.Add(read);
        lessonTime = Time.time;
        if (lessons.Count > 0)
            return;
        // 안내는 주문을 시작할 때만 뜬다. 읽은 시간이 기록과 빠르기에 섞이지 않게 여기서부터 잰다.
        controller.HandsOff = false;
        controller.CurrentStation.RestartClock(Time.time);
        keyLog.StartZone(Time.time);
        PauseMeter();
        if (OrderNumber == 0)
            AddOrder();
    }

    private void ClearLessons()
    {
        lessons.Clear();
        lessonRead = false;
        Announcing = false;
        controller.HandsOff = false;
        controller.WaitsForFirstKey = false;
        controller.ThickOpen = false;
    }

    // 이 주문(난이도 단계)의 방법을 알려 주는 안내
    public static PlaytestGuide LessonOf(int stage) => stage switch
    {
        1 => PlaytestGuide.Steps,
        2 => PlaytestGuide.Mixed,
        3 => PlaytestGuide.Extra,
        OrderShape.SpecialStage => PlaytestGuide.Special,
        _ => PlaytestGuide.Basics
    };

    // 튜토리얼: Enter와 Backspace는 눌러야 하는 바로 그때 알려 준다.
    private PlaytestGuide KeyHint()
    {
        WorkSession session = controller.IsInZone ? controller.CurrentStation.Session : null;
        if (session == null)
            return PlaytestGuide.None;
        if (OrderNumber == 1 && session.IsExact)
            return PlaytestGuide.Finish;
        return roundBackspaces == 0 && session.LastIsWrong ? PlaytestGuide.Fix : PlaytestGuide.None;
    }

    // 여기부터 이어 할 수 있게 적어 둔다. 0이면 지운다 (튜토리얼부터).
    private void SaveProgress(int roundNumber)
    {
        if (FreeChoice || Endless != null || IsAway)
            return;
        if (roundNumber > 0)
            PlayerPrefs.SetInt(ProgressKey, roundNumber);
        else
            PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.Save();
    }

    // ---------- 끝없는 배고픔 (시험용) ----------

    // 제목 화면의 버튼, 지고 난 뒤의 Enter, 설정창의 다시 하기. 언제나 처음부터다. 스토리의 이어 하기는 건드리지 않는다.
    public void StartEndless() => StartMode(rules.Endless);
    public void StartSprint() => StartMode(rules.Sprint);

    private void StartMode(EndlessRules mode)
    {
        if (State != PlaytestState.Title && Endless == null)
            return;
        // 안내는 띄우지 않는다: 스토리를 해 본 사람이 하고, 새 어려움은 선물 화면에 적힌다. 스토리로 돌아가면 StartGame이 다시 정한다
        learned.UnionWith((PlaytestGuide[])Enum.GetValues(typeof(PlaytestGuide)));
        pace.Reset();
        Endless = new EndlessRun(mode);
        endlessTries++;
        LevelIndex = Endless.Round.Bins;
        PlanKeys();
        StartRound(0);
    }

    // 경험치가 찼다: 손을 멈추고 선물을 내민다. 마녀는 그동안 받은 샌드위치를 마저 먹는다.
    private bool OfferGift()
    {
        if (Endless == null)
            return false;
        while (Endless.TryLevelUp())
        {
            if (!Endless.Choosing)
                continue;   // 줄 선물이 남지 않았다
            controller.LeaveZone();
            Bug = null;
            giftTime = Time.time;
            PauseMeter();
            Changed?.Invoke();
            return true;
        }
        return false;
    }

    // 샌드위치 하나를 끝냈다(선물까지 골랐다). 라운드의 시간이 다 됐으면 라운드를 바꾸고, 아니면 다음 주문.
    private void Proceed()
    {
        if (Endless == null || !Endless.RoundOver)
        {
            NextOrder();
            return;
        }
        Endless.NextRound();
        EnterRound(0);
    }

    // 끝없는 배고픔의 새 라운드: 라운드가 정하는 것(칸, 주문의 종류, Shift)을 여기서 한 번에 바꾸고, 이름과 쓸 키를 알린다. 첫 주문은 알림이 끝나면 나온다.
    // 만들던 샌드위치가 없을 때만 부른다. 게이지·콤보·레벨·선물은 이어진다.
    private void EnterRound(int warmupOrders)
    {
        OpenBins();
        controller.ThickOpen = Endless.Round.HasThick;
        stageOrder.Clear();   // 앞 라운드의 주문이 남으면 이 라운드에 없는 그림을 찾게 된다
        AddStages(warmupOrders);
        stageIndex = -1;
        Announcing = true;
        announceFrame = Time.frameCount;
        readyKeys.Clear();
        announceUntil = Endless.Round.HandKeys.Count > 0 ? float.PositiveInfinity : Time.time + Endless.Rules.AnnounceSeconds;
        controller.HandsOff = true;
        PauseMeter();
        Changed?.Invoke();
    }

    private void OnKeyPressed(Key key)
    {
        if (Announcing)
            PlaceFinger(key);
    }

    // 손을 올리는 라운드: 정해진 키를 한 번씩 다 눌러야 시작한다. 앞 샌드위치를 보낸 Enter는 세지 않는다.
    private void PlaceFinger(Key key)
    {
        if (IsPaused || Time.frameCount == announceFrame || !Endless.Round.HandKeys.Contains(key) || !readyKeys.Add(key))
            return;
        controller.Knock(key);
        if (readyKeys.Count == Endless.Round.HandKeys.Count)
            announceUntil = Time.time + Endless.Rules.ReadySeconds;
        Changed?.Invoke();
    }

    private void FinishAnnounce()
    {
        Announcing = false;
        controller.HandsOff = false;
        controller.WaitsForFirstKey = true;
        PauseMeter();
        NextOrder();
    }

    private const float GiftHoldSeconds = 0.5f;   // 치던 손이 잘못 고르지 않게
    private float giftTime;

    public void PickGift(int index)
    {
        if (!Choosing || State != PlaytestState.Playing || IsPaused || Time.time - giftTime < GiftHoldSeconds || !Endless.Pick(index))
            return;
        if (OfferGift())
            return;   // 한 번에 두 레벨이 올랐다
        controller.EnterZone(ZoneType.Meat);
        Proceed();
        PauseMeter();
    }

    // 라운드에 맞게 통을 바꾼다. 만들던 샌드위치가 없을 때만 부른다. 콤보는 이어진다.
    private void OpenBins()
    {
        if (LevelIndex == Endless.Round.Bins)
            return;
        LevelIndex = Endless.Round.Bins;
        PlanKeys();
        FillBins();
    }

    private void FillBins()
    {
        IReadOnlyList<Key> keys = Level.Keys;
        foreach ((ZoneType zone, IReadOnlyList<IngredientData> bins) in new[] { (ZoneType.Meat, Level.MeatBins), (ZoneType.Vegetable, Level.VegetableBins) })
        {
            List<int> open = Enumerable.Range(0, bins.Count).Where(i => IsOpen(bins[i])).ToList();   // 닫힌 재료의 칸은 비우고, 나머지는 제 키에 둔다
            prepTable.ApplyLayout(zone, open.Select(i => bins[i]).ToList(), open.Select(i => keys[i]).ToList());
        }
    }

    private bool BlockMistake(Key key)
    {
        if (Endless == null || State != PlaytestState.Playing || !Endless.BlockMistake(out int gauge))
            return false;
        Witch.Gain(gauge);
        Changed?.Invoke();
        return true;
    }

    // ---------- 4라운드: 토끼와 거북이 ----------

    private bool InScene => Race != null && Race.InScene;   // 장면에서는 주문과 소화가 멈춘다

    // 경주를 흘리고, 승부가 나면 조리대를 닫는다.
    private void FollowRace()
    {
        Race.Tick(Time.deltaTime);
        if (Race.Phase == racePhase)
            return;
        racePhase = Race.Phase;
        PauseMeter();
        switch (racePhase)
        {
            case RacePhase.HareWon:
            case RacePhase.TurtleWon:
                ClearCounter(LevelIndex);   // 만들던 주문은 치운다
                Bug = null;   // 장면에서는 벌레를 새로 살피지 않는다. 여기서 치우지 않으면 주문서 없이 떠 있다
                break;
            case RacePhase.Won:
            case RacePhase.Lost:
                Witch.End(racePhase == RacePhase.Won ? FeedResult.Full : FeedResult.HareWon);
                EndRound();
                break;
        }
    }

    // 4라운드의 약초 키. 경주하는 동안 둘 중 하나는 늘 켜져 있어 샌드위치마다 들어간다. 키를 누르면 그 약초로 바뀌고, 켜 둔 것을 다시 눌러도 그대로다. 이 라운드에서는 언제 눌러도 틀린 키로 치지 않는다.
    private bool PickHerb(Key key)
    {
        if (Race == null || (key != SleepyKey && key != ZippyKey))
            return false;
        if (Race.Phase == RacePhase.Running)
        {
            Herb = key == SleepyKey ? Herb.Sleepy : Herb.Zippy;
            HerbPressed?.Invoke(Herb);
        }
        return true;
    }

    // 마녀가 자면 앞선 동물이, 깨어 있으면 마녀가 먹는다. 약초는 켜 둔 채로 남는다. (사용자, 2026-12-24)
    private void Serve()
    {
        Served++;
        if (InTutorial || InFair)
            return;   // 먹을 이가 없다. 만들기만 한다
        LastToRace = Witch.Asleep;
        if (LastToRace)
        {
            Race.Feed(LastScore, Herb);
            return;
        }
        SandwichesFed++;
        if (Race != null)
            roundHerbs[(int)Herb]++;
        if (Witch.Fills(LastScore))
        {
            // 게이지는 마녀가 마지막 한 입을 먹는 순간 가득 찬다 (사용자, 2026-12-26)
            LastBite = true;
            lastBiteUntil = Time.time + PlaytestRules.DeliveryLimitSeconds;
            return;
        }
        Witch.Feed(LastScore, Herb);
        if (Witch.Asleep)
            roundNaps++;
    }

    // 마녀가 이기는 샌드위치의 마지막 한 입을 베어 물었다 (TurtleRaceView가 알려 준다). 다른 때 불러도 아무 일도 없다.
    public void EatLastBite()
    {
        if (!LastBite || Witch.Result != FeedResult.None)
            return;
        Witch.Feed(LastScore, Herb);
        lastBiteUntil = Time.time + rules.LastChewSeconds;
    }

    private void FollowLastBite()
    {
        if (Time.time < lastBiteUntil)
            return;
        if (Witch.Result == FeedResult.None)
            EatLastBite();
        else
            EndRound();
    }

    // 만들던 것을 통에 돌려준 뒤 줄을 비우고, 이 칸 수의 통을 놓고 고기 조리대를 본다.
    private void ClearCounter(int index)
    {
        LevelIndex = index;
        Guest = LastGuest = null;
        ClearLessons();
        controller.LeaveZone();   // 하는 중에 다시 시작할 수도 있다(Retry)
        controller.StartNewDay();
        line.StartNewDay();
        FillBins();
        ShowCounter(ZoneType.Meat);
    }

    // 단계마다 정해진 개수를 섞어서 뒤에 붙인다. 앞의 warmupOrders개는 0단계로 손을 푼다.
    private void AddStages(int warmupOrders)
    {
        // 0단계가 맨 앞이므로, 섞기 전에 앞에서 떼어 낸 만큼이 몸풀기 주문이다.
        IReadOnlyList<int> ordersByStage = Endless != null ? Endless.Round.OrdersByStage : rules.OrdersByStage;
        if (IsAway)   // 가게에서 열린 주문만. 기본(0)은 처음부터 열려 있다
            ordersByStage = ordersByStage.Select((count, stage) => visit.Goods.Orders.Any(order => order.Stage == stage) ? count : 0).ToList();
        List<int> stages = ordersByStage.SelectMany((count, stage) => Enumerable.Repeat(stage, count)).ToList();
        int warmup = Mathf.Min(warmupOrders, ordersByStage[0]);
        stageOrder.AddRange(stages.Take(warmup));
        stageOrder.AddRange(stages.Skip(warmup).OrderBy(_ => UnityEngine.Random.value));
    }

    private void AddOrder()
    {
        // 주문 난이도 단계(기획서 4.3)는 고기·야채 구역 모두에 같이 적용한다 (구현 중 결정 2026-12-21).
        SandwichRecipe recipe = keyPlan != null ? keyPlan.PickRecipe(Menu)
                                                : Menu[UnityEngine.Random.Range(0, Menu.Count)];
        OrderShape shape = Stage > OrderShape.SpecialStage ? roundOrders.Make(Stage, Endless.Round, keyOf, keyPlan)
                                                           : OrderShape.Make(Stage, recipe, OpenIngredients, rules.StageNumbers, keyPlan);
        keyLog.StartZone(Time.time);
        Endless?.StartSandwich();
        Guest = Endless != null ? Endless.Rules.GuestFor(shape.Stage) : null;
        OrderNumber++;
        line.TryAddOrder(recipe, Array.Empty<IngredientData>(), null, out _, shape);
        Teach(LessonOf(shape.Stage));
        if (WillTeach(PlaytestGuide.Bugs))
            Teach(PlaytestGuide.Bugs);
        Changed?.Invoke();
    }

    private IEnumerable<IngredientData> OpenIngredients(ZoneType zone) =>
        (zone == ZoneType.Meat ? Level.MeatBins : Level.VegetableBins).Where(IsOpen);

    // 별장과 축제에서는 떠나는 날 가게에서 열려 있던 것만 쓴다
    private bool IsOpen(IngredientData item) => visit == null || visit.Goods.Has(item);
    private IReadOnlyList<SandwichRecipe> Menu => visit != null ? visit.Goods.Menus : Level.Menu;

    private void OnKeyJudged(Key key, KeyResult result)
    {
        bool right = result == KeyResult.Right;   // 방패가 막은 키도 틀린 키로 기록한다
        if (State != PlaytestState.Playing)
            return;
        roundPressed++;
        if (!right)
            roundWrong++;
        string expected = "";
        WorkSession session = controller.CurrentStation.Session;
        if (!right && session != null)
        {
            if (session.Order.InOrder && session.ExpectedNext() is IngredientData item && keyOf.TryGetValue(item, out Key wanted) && wanted != key)
                expected = wanted.ToString();
            else if (session.LastMissedShift && session.Entries[^1].Key == key)
                expected = session.Entries[^1].Thick ? "NoShift" : "Shift";   // 키는 맞았고 Shift만 틀렸다
        }
        string context = string.Join(",", RoundNumber, Level.BinCount, Attempt, keyPlan != null ? 1 : 0,
                                     controller.CurrentStation.Current?.Order.Shape.Stage ?? Stage, OrderNumber, controller.CurrentZone);
        keyLog.AddKey(context, key, newKeys.Contains(key), right, expected, Time.time);
    }

    private void OnBackspace()
    {
        if (State == PlaytestState.Playing)
            keyLog.AddBackspace(Time.time);
    }

    // 2라운드부터: 지운 만큼 마녀의 게이지가 바로 깎인다. 입력은 막지 않는다. 0이 됐으면 다음 Update가 라운드를 끝낸다.
    private void OnIngredientUndone()
    {
        if (State != PlaytestState.Playing)
            return;
        roundBackspaces++;
        Endless?.Erase();
        if (InTutorial || Round.BackspacePenalty == 0 || Witch.Asleep)
            return;
        BackspacePenalties++;
        Witch.Lose(Round.BackspacePenalty);
    }

    private void OnZoneSubmitted(ZoneWork work)
    {
        if (State != PlaytestState.Playing)
            return;

        if (lastSandwich != work.Sandwich)
            sandwichKeys = 0;
        lastSandwich = work.Sandwich;
        sandwichKeys += work.RightKeys;
        roundKeys += work.RightKeys;
        roundSeconds += work.Seconds;
        roundLostStars += work.LostGroups;
        int points = Mathf.RoundToInt(rules.ZonePointsOf(work) * (Endless != null ? Endless.Round.ScoreRate : 1f));
        pace.Add(points);
        if (Endless != null && work.Verdict == TypingVerdict.Great)
            Endless.CountCombo(controller.Combo.Combo);

        TypingMeter meter = TypingMeter.Active;
        var record = new PlaytestRecord(RoundNumber, Level.BinCount, Attempt, keyPlan != null, work.Sandwich.Order.Shape.Stage, OrderNumber,
                                        work, controller.LastGrade, controller.Combo.Combo,
                                        meter != null ? meter.KeysPerMinute : -1f, meter != null ? meter.Accuracy : -1f,
                                        points, pace.Average, pace.Stage, Witch != null ? Witch.Fullness : 0f,
                                        Bug == null ? BugCase.None : Bug.Case, Bug != null && Bug.Chased,
                                        Endless != null ? Endless.Round.Id : "");
        records.Add(record);
        Debug.Log($"[플레이테스트] {record.ToCsv()}");
        zoneFile.Append(new[] { record.ToCsv() });
        keyFile.Append(keyLog.TakeLines());
        keyLog.StartZone(Time.time);
        Changed?.Invoke();
    }

    // 야채 구역까지 확정하면 샌드위치 하나가 끝난다. 바로 마녀가 먹는다.
    private void OnSandwichCompleted(SandwichResult result)
    {
        if (State != PlaytestState.Playing)
            return;

        LastStars = rules.StarsOf(lastSandwich);
        LastScore = rules.ScoreOf(lastSandwich, sandwichKeys);
        if (Endless != null)
        {
            LastScore = Endless.ScoreOf(LastScore, LastStars, controller.Combo.Combo, Witch.Fullness);
            Endless.Earn(LastScore + Mathf.Max(0f, LastScore - Witch.Room));   // 게이지에서 넘친 점수도 버리지 않는다
        }
        RoundScore += LastScore;
        Duel?.Add(LastScore);
        LastGuest = Guest;
        Guest = null;
        Serve();
        if (LastBite)
        {
            // 새 주문 없이, 날아가는 샌드위치를 지켜본다
            controller.LeaveZone();
            Bug = null;
            PauseMeter();
            Changed?.Invoke();
            return;
        }
        if (InTutorial ? Cleared : Witch != null && Witch.Result != FeedResult.None)
        {
            EndRound();
            return;
        }
        if (!OfferGift())
            Proceed();
    }

    private void NextOrder()
    {
        stageIndex++;
        if (stageIndex >= stageOrder.Count)
            AddStages(0);
        AddOrder();
    }

    private float DigestRate => Level.DigestRate * (Endless != null ? Endless.DigestRate(Witch != null ? Witch.Elapsed : 0f) : Round.DigestRate);

    // 조리대를 새로 맡을 때마다 벌레를 새로 뽑는다.
    private void UpdateBug()
    {
        // 끝없는 배고픔에서는 벌레를 데려오는 손님이 왔을 때만 온다
        float chance = Endless != null ? Guest?.BugChance ?? 0f : Round.BugChance;
        WorkSession session = !InTutorial && chance > 0f && controller.IsInZone ? controller.CurrentStation.Session : null;
        if (session == null)
        {
            Bug = null;
            return;
        }
        if (Bug == null || Bug.Session != session)
        {
            // 끝없는 배고픔에서는 키만 가린다. 개수를 가리면 답을 알 수 없어 추측하게 된다 (끝없는_배고픔_초안)
            Bug = new TicketBug(rules.Bug, session, chance, keyOnly: Endless != null || (session.Order.InOrder && Stage == 2));
            if (Bug.Appeared)
                roundBugs++;
            return;
        }
        bool before = Bug.Appeared;
        Bug.Tick();
        if (Bug.Appeared && !before)
            roundBugs++;
    }

    // 벌레가 없을 때 눌러도 아무 일도 없다. 설정창이나 안내가 떠 있는 동안에는 받지 않는다.
    private void ChaseBug()
    {
        if (State != PlaytestState.Playing || IsPaused || lessons.Count > 0 || Bug == null || !Bug.Visible)
            return;
        Bug.Chase();
        roundChased++;
    }

    // 라운드 기록 한 줄: 어느 칸 수·라운드에서, 얼마나 빠른 사람이, 어떤 난이도 수치로, 이겼나 졌나. 승률과 밸런스를 계산하는 원본이다.
    private void RecordRound(string result)
    {
        static string F(float value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
        if (Endless != null)
        {
            // 스토리의 승률과 섞이지 않게 파일을 따로 쓴다
            string line = string.Join(",", Attempt, result, F(Elapsed, "F1"), Endless.Level, Level.BinCount, SandwichesFed, RoundScore,
                                      F(roundSeconds > 0f ? roundKeys / roundSeconds : 0f, "F2"), roundPressed, roundWrong, roundBackspaces, roundLostStars,
                                      Endless.ShieldsBroken, Endless, Endless.RoundCount, Endless.Rules.Id);
            endlessFile.Append(new[] { line });
            Debug.Log($"[플레이테스트] 끝없는 배고픔 끝: {line}");
            return;
        }
        if (Duel != null)
        {
            string line = string.Join(",", Level.BinCount, Attempt, result, F(Elapsed, "F1"), Duel.MyScore, Duel.RivalScore, F(visit.Fair.Numbers.RivalRate, "F2"), F(visit.Pace, "F1"), Served,
                                      F(roundSeconds > 0f ? roundKeys / roundSeconds : 0f, "F2"), roundPressed, roundWrong, roundBackspaces, roundLostStars);
            roundFile.Append(new[] { line });
            Debug.Log($"[플레이테스트] 축제 대결 끝: {line}");
            return;
        }
        string digest = string.Join("/", WitchNumbers.DigestPerSecond.Select(d => F(InTutorial ? 0f : d * DigestRate, "F1")));
        string row = string.Join(",", RoundNumber, Level.BinCount, Attempt, result,
                                 F(Elapsed, "F1"), F(InTutorial ? 0f : Witch.Fullness, "F2"), InTutorial ? Served : SandwichesFed, RoundScore,
                                 F(roundSeconds > 0f ? roundKeys / roundSeconds : 0f, "F2"),
                                 roundPressed, roundWrong, roundBackspaces, roundLostStars, digest, InTutorial ? 0 : Round.BackspacePenalty, roundBugs, roundChased,
                                 Race != null ? Race.Turtle.Eaten : 0, Race != null ? Race.Hare.Eaten : 0,
                                 roundNaps, string.Join(",", roundHerbs));
        roundFile.Append(new[] { row });
        Debug.Log($"[플레이테스트] 라운드 끝: {row}");
    }

    // 하던 라운드를 그만뒀다. 이것을 안 남기면 승률이 실제보다 높게 나온다.
    private void RecordQuit()
    {
        if (State == PlaytestState.Playing)
            RecordRound("Quit");
    }

    private void OnApplicationQuit()
    {
        if (LastBite)
        {
            // 이미 이겼다: 그만둔 판이 아니라 이긴 판으로 남긴다
            EatLastBite();
            EndRound();
            return;
        }
        RecordQuit();
    }

    private void EndRound()
    {
        controller.LeaveZone();
        LastBite = false;
        RecordRound(InTutorial ? "Done" : Duel != null ? Duel.Result.ToString() : Witch.Result.ToString());
        if (IsAway && Cleared && NextRound == null)
            visit.Win();

        if (Cleared)
        {
            bestTimes[(LevelIndex, RoundNumber)] = Mathf.Min(BestTime, Elapsed);
            // 결과 화면에서 꺼도 깬 라운드를 다시 하지 않게. 다 깼으면 처음부터
            SaveProgress(NextRound != null ? RoundNumber + 1 : 0);
        }
        SetState(Cleared && NextRound != null ? PlaytestState.RoundResult : PlaytestState.Finished);
    }

    private void SetState(PlaytestState state)
    {
        State = state;
        if (state != PlaytestState.Playing)
        {
            Bug = null;
            Race = null;
            Herb = Herb.None;
        }
        typingInput.enabled = state != PlaytestState.Naming;   // 이름을 적는 동안 타이핑 소리와 타수에 섞이지 않게
        stateFrame = Time.frameCount;
        stateTime = Time.time;
        if (state is PlaytestState.ChooseBins or PlaytestState.Title or PlaytestState.Thanks)
            pace.Reset();   // 새 판은 평소 가게와 보통 빠르기부터
        PauseMeter();
        if (music != null)
            music.SetPlaying(MusicOn, state == PlaytestState.Fainting ? rules.FaintSeconds : TalkHush);
        Changed?.Invoke();
    }

    // 노래는 라운드를 시작할 때 처음부터 나오고, 대화가 시작되면 끊긴다(사용자, 2026-12-26). 제목 화면에서는 나오고, 설정창에서도 고르며 들어야 해서 이어진다.
    private const float TalkHush = 0.3f;
    private bool MusicOn => State is not (PlaytestState.Thanks or PlaytestState.Naming or PlaytestState.Fainting or PlaytestState.Talking);

    // 지금 만들고 있나. 화면이나 안내를 읽거나 장면을 보는 동안은 아니다. 시간·소화·벌레와 타수 재기는 이때만 흐른다.
    private bool Working => State == PlaytestState.Playing && !InScene && !LastBite && !Choosing && !Announcing && lessons.Count == 0;

    private void PauseMeter()
    {
        if (TypingMeter.Active != null)
            TypingMeter.Active.Paused = !Working;
    }
}
