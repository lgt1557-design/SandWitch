using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public enum PlaytestState
{
    Thanks,        // 감사 인사만 뜬 화면
    Intro,         // 조작법 한 문장과 그림
    Settings,      // 음악·조리대 스킨 고르기
    ChooseBins,    // 칸 수 고르기
    ChooseRound,   // 라운드 고르기. 고르면 바로 시작
    Playing,
    RoundResult,   // 라운드가 끝남. Enter로 다음 라운드
    Finished       // 마지막 라운드까지 깼거나 졌다. 깼으면 Enter로 칸 수 고르기, 졌으면 그 라운드를 다시
}

// 조리대 플레이테스트 한 판의 진행 (기획서 3.3). 순수 타이핑 모드: 주문서가 하나씩 나오고 고기 → 야채만 한다.
// 칸 수(통 9·12·15·18·21·24·27개)를 고르고, 그 칸 수로 규칙표의 라운드(Rounds)를 고른 것부터 차례로 한다. 지면 그 라운드부터 다시 한다.
// 주문은 규칙표(OrdersByStage)의 개수대로 난이도를 섞어서 끝없이 낸다. 샌드위치를 먹여 마녀의 게이지(WitchHunger)를 가득 채우면 라운드를 깬다. (2026-12-23)
// 칸 수와 라운드 고르기 말고는 모두 Enter로 넘긴다. 조리대에서 나갈 수 없다: 매장(ShopController) 없이 작업 화면 카메라가 가만히 있고 통이 뒤집혀 고기 ↔ 야채가 바뀐다.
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

    [Tooltip("잘 칠수록 스킨의 풍경으로 바뀌는 뒷배경")]
    [SerializeField] private SkinSceneryView scenery;
    [Tooltip("확인용: 0 이상이면 점수와 상관없이 이 단계. -1이면 초당 점수를 따른다")]
    [SerializeField] private int forcePaceStage = -1;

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
    // (칸 수의 번호, 라운드)마다: 몇 판째인가, 가장 빨리 깬 시간(초)
    private readonly Dictionary<(int level, int round), int> attempts = new Dictionary<(int level, int round), int>();
    private readonly Dictionary<(int level, int round), float> bestTimes = new Dictionary<(int level, int round), float>();
    private int stateFrame;   // 상태가 바뀐 프레임. 라운드를 끝낸 바로 그 Enter로 다음 화면을 넘기지 않으려고
    private int roundKeys;       // 이 라운드에서 확정한 조리대들에 맞게 넣은 키 수와 걸린 시간
    private float roundSeconds;
    private int roundPressed, roundWrong, roundBackspaces, roundLostStars, roundBugs, roundChased;   // 기록용. 확정하지 않은 조리대의 키도 센다 (별은 확정한 것만)
    private float stateTime;
    private Sandwich lastSandwich;   // 마지막으로 확정한 조리대의 샌드위치. 완성되면 이것으로 점수를 낸다
    private int sandwichKeys;        // 그 샌드위치에 맞게 넣은 키 수 (두 조리대의 합)
    private InputAction pauseAction;   // Esc: 게임 중 설정창 열고 닫기
    private ZoneType? shownZone;   // 지금 보이는 조리대
    private RacePhase racePhase;   // 마지막으로 조리대를 맞춘 이야기의 차례
    private bool startedAfterRace;   // 이 판은 경주를 건너뛰고 시작했다

    public PlaytestRules Rules => rules;
    public PlaytestState State { get; private set; } = PlaytestState.Thanks;
    public bool IsPaused { get; private set; }    // 게임 중 설정창이 떠 있다. 시간과 타이핑이 멈춘다
    public int LevelIndex { get; private set; }   // 고른 칸 수 (rules.Levels의 번호)
    public int RoundIndex { get; private set; }   // 0부터
    public PlaytestLevel Level => rules.Levels[LevelIndex];
    private int Stage => stageOrder[stageIndex];     // 다음에 낼 보통 주문의 난이도 단계
    private int stageIndex;                          // stageOrder의 몇 번째인가
    public int OrderNumber { get; private set; }     // 이 라운드에서 낸 주문 수 = 지금 주문의 번호 (1부터). 토끼·가루 샌드위치도 센다
    public int RoundScore { get; private set; }
    public WitchHunger Witch { get; private set; }   // 지금 라운드의 마녀. 시작 전에는 null
    public int SandwichesFed { get; private set; }   // 이 라운드에서 먹인 샌드위치 수
    // 이 라운드에서 키 하나에 걸린 평균 시간(초). 맞게 넣은 키만 세므로 틀리면 느려진다. 확정한 조리대만 센다. 난이도(소화력)를 맞추는 기준. 아직 없으면 0
    public float SecondsPerKey => roundKeys > 0 ? roundSeconds / roundKeys : 0f;
    public int LastScore { get; private set; }       // 마지막 샌드위치의 점수와 별
    public int LastStars { get; private set; }
    public bool Cleared => Witch != null && Witch.Result == FeedResult.Full;
    public int BackspacePenalties { get; private set; }   // 이 라운드에서 Backspace 벌칙을 받은 횟수
    public const Key SendKey = Key.RightBracket;     // 4라운드: 다음 샌드위치를 마녀에게 줄지 경주에 줄지 바꾼다
    public TurtleRace Race { get; private set; }     // 토끼와 거북이. 경주가 없는 라운드면 null
    public bool RaceWon { get; private set; }        // 경주를 이겼다. 그 뒤에 지면 경주는 다시 하지 않는다 (구현 중 결정 2026-12-23)
    public const Key ThrowKey = Key.Slash;           // 도끼를 연못에 던진다
    public const Key TakeKey = Key.Semicolon;        // 산신령의 도끼를 받는다
    public const Key RefuseKey = Key.Quote;          // 거절한다
    public bool ToRace { get; private set; }         // 다음 샌드위치가 경주로 간다. 다시 누를 때까지 유지된다
    public TicketBug Bug { get; private set; }   // 지금 조리대의 주문서에 붙은 벌레. 벌레가 없는 라운드면 null
    public PlaytestRound Round => rules.Rounds[RoundIndex];
    public PlaytestRound NextRound => RoundIndex + 1 < rules.Rounds.Count ? rules.Rounds[RoundIndex + 1] : null;
    public IReadOnlyList<PlaytestRecord> Records => records;
    public int Attempt => attempts.TryGetValue((LevelIndex, RoundIndex), out int n) ? n : 0;   // 지금 칸 수의 지금 라운드에 몇 번째 도전인가
    public float BestTime => bestTimes.TryGetValue((LevelIndex, RoundIndex), out float s) ? s : float.MaxValue;   // 아직 못 깼으면 MaxValue

    public event Action Changed;   // 화면이 다시 그린다

    private void Start()
    {
        zoneFile = new PlaytestFile("zones", PlaytestRecord.CsvHeader);
        keyFile = new PlaytestFile("keys", PlaytestKeyLog.CsvHeader);
        roundFile = new PlaytestFile("rounds", "round,bins,attempt,result,seconds,fullness,sandwiches,score,keysPerSecond,keys,wrong,backspace,lostStars,digest,penalty,bugs,chased,toTurtle,toHare,afterRace,took");
        controller.ClaimKey = key => ChaseBug(key) || PlayStory(key);
        controller.KeyJudged += OnKeyJudged;
        controller.IngredientUndone += OnIngredientUndone;
        typingInput.BackspacePressed += OnBackspace;
        controller.ZoneSubmitted += OnZoneSubmitted;
        line.SandwichCompleted += OnSandwichCompleted;
        typingInput.EnterPressed += OnEnter;
        typingInput.enabled = true;   // 매장이 없으므로 처음부터 켠다. 화면이 떠 있는 동안 재료 키는 조리하는 손이 무시한다

        // 시작하자마자 조리대 작업 화면 (구현 중 결정 2026-12-21). 첫 번째 칸 수의 통을 미리 놓아 둔다.
        prepTable.ApplyLayout(ZoneType.Meat, rules.Levels[0].MeatBins);
        prepTable.ApplyLayout(ZoneType.Vegetable, rules.Levels[0].VegetableBins);
        ShowCounter(ZoneType.Meat);
        if (music != null)
        {
            if (startTrack != null)
                music.StartWith(startTrack);
            music.SetPlaying(true);
        }
        SetState(PlaytestState.Thanks);
    }

    private void Awake()
    {
        pace = new ScorePace(rules.PaceStages, rules.PaceWindowSeconds, rules.PaceMinSeconds);
        pauseAction = new InputAction("PlaytestPause", InputActionType.Button, "<Keyboard>/escape");
        pauseAction.performed += _ => SetPaused(!IsPaused);
    }

    private void OnEnable() => pauseAction.Enable();
    private void OnDisable() => pauseAction.Disable();

    private void OnDestroy()
    {
        pauseAction.Dispose();
        if (IsPaused)
            Time.timeScale = 1f;
        if (controller != null)
        {
            controller.ClaimKey = null;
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
        }
    }

    // 조리하는 손이 고기 ↔ 야채를 넘어가면 통이 뒤집혀 그 조리대로 바뀐다.
    private void Update()
    {
        if (controller.IsInZone)
            ShowCounter(controller.CurrentZone);
        if (State == PlaytestState.Playing && Race != null)
            FollowRace();
        if (State == PlaytestState.Playing && !InScene)
        {
            pace.Tick(Time.deltaTime);   // 설정창이 떠 있으면 시간이 멈춰 있다
            Witch.Tick(Time.deltaTime);
            UpdateBug();
        }
        if (State == PlaytestState.Playing && Witch.Result != FeedResult.None)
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
            shopCamera.ShowZone(counter);   // 두 조리대가 겹쳐 있어 처음 한 번만 움직인다
        if (counterFlip != null)
            counterFlip.Show(zone);
    }

    // 게임 중 설정창. 시간이 멈춰서 구역 시간(점수)과 타수 시계도 함께 멈춘다. 음악은 고르며 들을 수 있게 계속 나온다.
    public void SetPaused(bool on)
    {
        if (on == IsPaused || (on && State != PlaytestState.Playing))
            return;
        IsPaused = on;
        Time.timeScale = on ? 0f : 1f;
        typingInput.enabled = !on;
        Changed?.Invoke();
    }

    // 하던 판을 그만두고 칸 수부터 다시 고른다. (구현 중 결정 2026-12-22)
    public void Retry()
    {
        if (State != PlaytestState.Playing)
            return;
        SetPaused(false);
        RecordQuit();
        ClearCounter(LevelIndex);
        SetState(PlaytestState.ChooseBins);
    }

    // 게임 끄기. 웹(itch.io)에서는 스스로 창을 닫을 수 없어서 첫 화면으로 간다.
    public void Quit()
    {
        SetPaused(false);
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            RecordQuit();
            ReturnToFirstScreen();
            return;
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ReturnToFirstScreen()
    {
        ClearCounter(0);
        SetState(PlaytestState.Thanks);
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
        RaceWon = false;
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
        List<Key> open = TypingKeyLayout.OpenOrder(Level.BinCount);
        foreach (IReadOnlyList<IngredientData> bins in new[] { Level.MeatBins, Level.VegetableBins })
            for (int i = 0; i < bins.Count; i++)
                keyOf[bins[i]] = open[i];
        foreach (IngredientData item in Level.NewItems)
            newKeys.Add(keyOf[item]);
        keyPlan = null;
        if (!rules.KeyPlan.On || keyPlans.TryGetValue(LevelIndex, out keyPlan))
            return;
        keyPlan = new KeyPlan(rules.KeyPlan, new Dictionary<IngredientData, Key>(keyOf), Level.NewItems);
        keyPlans[LevelIndex] = keyPlan;
    }

    // 다음 화면으로. Enter나 화면의 버튼(설정창 Start)이 부른다.
    public void Continue() => OnEnter();

    private void OnEnter()
    {
        if (Time.frameCount == stateFrame)
            return;

        switch (State)
        {
            case PlaytestState.Thanks:
                SetState(PlaytestState.Intro);
                break;
            case PlaytestState.Intro:
                SetState(PlaytestState.Settings);
                break;
            case PlaytestState.Settings:
                SetState(PlaytestState.ChooseBins);
                break;
            case PlaytestState.Playing when InScene && !IsPaused:
                Race.SkipScene();   // 다음 Update가 이어서 한다
                break;
            case PlaytestState.Finished when ResultShown:
                if (Cleared)
                    SetState(PlaytestState.ChooseBins);
                else
                {
                    pace.Reset();
                    StartRound(RoundIndex);   // 졌으면 그 라운드를 바로 다시
                }
                break;
            case PlaytestState.RoundResult when ResultShown:
                StartRound(RoundIndex + 1);
                break;
        }
    }

    // 시간이 다 됐을 때 치고 있던 Enter로 결과를 못 보고 넘어가지 않게 잠깐 기다린다.
    private bool ResultShown => Time.time - stateTime >= rules.ResultHoldSeconds;

    // 라운드를 준비하고 바로 첫 주문을 낸다.
    private void StartRound(int index)
    {
        RoundIndex = index;
        ClearCounter(LevelIndex);
        stageOrder.Clear();
        AddStages(rules.WarmupOrders);
        stageIndex = OrderNumber = 0;
        RoundScore = 0;
        SandwichesFed = LastScore = LastStars = BackspacePenalties = 0;
        attempts[(LevelIndex, RoundIndex)] = Attempt + 1;
        roundKeys = 0;
        roundSeconds = 0f;
        roundPressed = roundWrong = roundBackspaces = roundLostStars = roundBugs = roundChased = 0;
        Bug = null;
        startedAfterRace = Round.Race && RaceWon;
        Race = Round.Race ? new TurtleRace(rules.Race, RaceWon) : null;
        racePhase = Race != null ? Race.Phase : RacePhase.Entrance;
        ToRace = false;
        Witch = new WitchHunger(rules.Witch, DigestRate, endless: Round.Race);
        pace.StartRound();
        if (TypingMeter.Active != null)
            TypingMeter.Active.Clear();   // 앞 라운드의 타수가 섞이지 않게
        SetState(PlaytestState.Playing);
        controller.EnterZone(ZoneType.Meat);
        if (InScene)
        {
            controller.LeaveZone();   // 장면이 끝나면 다시 들어온다. 한 번 들어갔다 나와야 처음에 떠 있는 회색 키 격자가 꺼진다
            return;
        }
        AddOrder();
    }

    // ---------- 4라운드: 토끼와 거북이 ----------

    private bool InScene => Race != null && Race.InScene;   // 장면에서는 주문과 소화가 멈춘다

    // 이야기를 흘리고, 차례가 바뀌면 조리대를 열거나 닫는다.
    private void FollowRace()
    {
        Race.Tick(Time.deltaTime);
        if (Race.Phase == racePhase)
        {
            if (racePhase == RacePhase.LastSandwich && controller.CurrentZone == ZoneType.Meat && Race.PhaseSeconds >= rules.Race.RabbitSeconds / 2f)
                controller.SubmitUnjudged();   // 고기 조리대가 끝나고 야채 조리대로 넘어간다
            return;
        }
        racePhase = Race.Phase;
        PauseMeter();
        switch (racePhase)
        {
            case RacePhase.Running:
            case RacePhase.Axe:
                controller.EnterZone(ZoneType.Meat);
                AddOrder();
                break;
            case RacePhase.HareWon:
            case RacePhase.TurtleWon:
                RaceWon = racePhase == RacePhase.TurtleWon;
                ToRace = false;
                ClearCounter(LevelIndex);   // 만들던 주문은 치운다
                break;
            case RacePhase.Revenge:
                ClearCounter(LevelIndex);
                break;
            case RacePhase.Dust:
                ClearCounter(LevelIndex);
                controller.EnterZone(ZoneType.Meat);
                AddDustOrder(Race.Taken.Value);
                break;
            case RacePhase.Feast:
                if (controller.CurrentZone == ZoneType.Meat)
                    controller.SubmitUnjudged();   // 화면이 끊겨 절반을 건너뛰었을 때
                controller.SubmitUnjudged();       // 완성되면 마녀가 먹는다 (OnSandwichCompleted)
                controller.LeaveZone();
                break;
            case RacePhase.Poisoned:
                controller.LeaveZone();   // 날아가는 샌드위치는 그대로 둔다
                break;
            case RacePhase.LastSandwich:
                controller.HandsOff = true;   // 다음 ClearCounter까지
                controller.EnterZone(ZoneType.Meat);
                AddRabbitOrder();
                break;
            case RacePhase.Won:
                Witch.End(FeedResult.Full);
                EndRound();
                break;
            case RacePhase.Lost:
                Witch.End(Race.Taken != null ? FeedResult.Dust : FeedResult.HareWon);
                EndRound();
                break;
        }
    }

    // 토끼 샌드위치는 재료가 모두 저절로 채워진다. 플레이어는 보기만 한다. (구현 중 결정 2026-12-23)
    private void AddRabbitOrder() =>
        AddGiftOrder(new[] { rules.Race.Rabbit }, rules.Race.RabbitAmount, rules.Race.RabbitTitle, replaceMeat: true, allGifts: true);

    // 산신령의 도끼가 가루가 되어 샌드위치에 들어왔다. 이것을 마녀가 먹으면 진다.
    private void AddDustOrder(AxeOffer taken)
    {
        string title = taken switch { AxeOffer.Gold => "Golden Sandwich", AxeOffer.Silver => "Silver Sandwich", _ => "Metal Sandwich" };
        AddGiftOrder(rules.Race.DustsOf(taken), rules.Race.DustAmount, title, replaceMeat: false, allGifts: false);
    }

    private void AddGiftOrder(IReadOnlyList<IngredientData> gifts, int amount, string title, bool replaceMeat, bool allGifts)
    {
        SandwichRecipe picked = Level.Menu[UnityEngine.Random.Range(0, Level.Menu.Count)];
        keyLog.StartZone(Time.time);
        OrderNumber++;
        line.TryAddOrder(picked, Array.Empty<IngredientData>(), null, out _, OrderShape.WithGifts(picked, gifts, amount, title, replaceMeat, allGifts));
        Changed?.Invoke();
    }

    // 4라운드의 이야기 키. 경주 중 ] 는 다음 샌드위치가 갈 곳을 바꾸고, 그 뒤에는 / 로 도끼를 던지고 ; 와 ' 로 대답한다.
    // 이 라운드에서는 언제 눌러도 틀린 키로 치지 않는다.
    private bool PlayStory(Key key)
    {
        if (Race == null || (key != SendKey && key != ThrowKey && key != TakeKey && key != RefuseKey))
            return false;
        if (key == SendKey)
            ToRace ^= Race.Phase == RacePhase.Running;
        else if (key == ThrowKey)
            Race.ThrowAxe();
        else
            Race.Answer(take: key == TakeKey);
        return true;
    }

    // 만들던 것을 통에 돌려준 뒤 줄을 비우고, 이 칸 수의 통을 놓고 고기 조리대를 본다.
    private void ClearCounter(int index)
    {
        LevelIndex = index;
        controller.HandsOff = false;
        controller.LeaveZone();   // 하는 중에 다시 시작할 수도 있다(Retry)
        controller.StartNewDay();
        line.StartNewDay();
        prepTable.ApplyLayout(ZoneType.Meat, Level.MeatBins);
        prepTable.ApplyLayout(ZoneType.Vegetable, Level.VegetableBins);
        ShowCounter(ZoneType.Meat);
    }

    // 단계마다 정해진 개수를 섞어서 뒤에 붙인다. 앞의 warmupOrders개는 0단계로 손을 푼다.
    private void AddStages(int warmupOrders)
    {
        // 0단계가 맨 앞이므로, 섞기 전에 앞에서 떼어 낸 만큼이 몸풀기 주문이다.
        List<int> stages = rules.OrdersByStage.SelectMany((count, stage) => Enumerable.Repeat(stage, count)).ToList();
        int warmup = Mathf.Min(warmupOrders, rules.OrdersByStage[0]);
        stageOrder.AddRange(stages.Take(warmup));
        stageOrder.AddRange(stages.Skip(warmup).OrderBy(_ => UnityEngine.Random.value));
    }

    private void AddOrder()
    {
        // 주문 난이도 단계(기획서 4.3)는 고기·야채 구역 모두에 같이 적용한다 (구현 중 결정 2026-12-21).
        SandwichRecipe recipe = keyPlan != null ? keyPlan.PickRecipe(Level.Menu)
                                                : Level.Menu[UnityEngine.Random.Range(0, Level.Menu.Count)];
        OrderShape shape = OrderShape.Make(Stage, recipe, OpenIngredients, rules.StageNumbers, keyPlan);
        keyLog.StartZone(Time.time);
        OrderNumber++;
        line.TryAddOrder(recipe, Array.Empty<IngredientData>(), null, out _, shape);
        Changed?.Invoke();
    }

    private IEnumerable<IngredientData> OpenIngredients(ZoneType zone) =>
        zone == ZoneType.Meat ? Level.MeatBins : Level.VegetableBins;

    private void OnKeyJudged(Key key, bool right)
    {
        if (State != PlaytestState.Playing)
            return;
        roundPressed++;
        if (!right)
            roundWrong++;
        string expected = "";
        WorkSession session = controller.CurrentStation.Session;
        if (!right && session != null && session.Order.InOrder
            && session.ExpectedNext() is IngredientData item && keyOf.TryGetValue(item, out Key wanted))
            expected = wanted.ToString();
        string context = string.Join(",", RoundIndex + 1, Level.BinCount, Attempt, keyPlan != null ? 1 : 0,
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
        if (Round.BackspacePenalty == 0)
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
        int points = rules.ZonePointsOf(work);
        pace.Add(points);

        TypingMeter meter = TypingMeter.Active;
        var record = new PlaytestRecord(RoundIndex + 1, Level.BinCount, Attempt, keyPlan != null, work.Sandwich.Order.Shape.Stage, OrderNumber,
                                        work, controller.LastGrade, controller.Combo.Combo,
                                        meter != null ? meter.KeysPerMinute : -1f, meter != null ? meter.Accuracy : -1f,
                                        points, pace.Average, pace.Stage, Witch.Fullness,
                                        Bug == null ? BugCase.None : Bug.Case, Bug != null && Bug.Chased);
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

        if (Race != null && Race.Phase == RacePhase.Feast)
        {
            // 저절로 만든 토끼 샌드위치: 점수 없이 게이지가 가득 찬다. 차오르는 장면이 끝나면 클리어
            SandwichesFed++;
            Witch.FillUp();
            return;
        }
        LastStars = rules.StarsOf(lastSandwich);
        LastScore = rules.ScoreOf(lastSandwich, sandwichKeys);
        RoundScore += LastScore;
        if (Race != null && racePhase == RacePhase.Dust)
        {
            Race.EatDust();   // 잘 만들었든 못 만들었든 마녀가 먹는다
            return;
        }
        if (ToRace)
            Race.Feed(LastScore);
        else
        {
            SandwichesFed++;
            Witch.Feed(LastScore);
        }
        if (Witch.Result != FeedResult.None)
        {
            EndRound();
            return;
        }
        stageIndex++;
        if (stageIndex >= stageOrder.Count)
            AddStages(0);
        AddOrder();
    }

    private float DigestRate => Level.DigestRate * Round.DigestRate;

    // 조리대를 새로 맡을 때마다 벌레를 새로 뽑는다.
    private void UpdateBug()
    {
        WorkSession session = Round.Bugs && controller.IsInZone ? controller.CurrentStation.Session : null;
        if (session == null)
        {
            Bug = null;
            return;
        }
        if (Bug == null || Bug.Session != session)
        {
            Bug = new TicketBug(rules.Bug, session, keyOnly: session.Order.InOrder && Stage == 2);
            if (Bug.Appeared)
                roundBugs++;
            return;
        }
        bool before = Bug.Appeared;
        Bug.Tick();
        if (Bug.Appeared && !before)
            roundBugs++;
    }

    // 벌레가 나오는 라운드에서 [ 는 내쫓는 키다. 벌레가 없을 때 눌러도 틀린 키로 치지 않는다.
    private bool ChaseBug(Key key)
    {
        if (key != TicketBug.ChaseKey || State != PlaytestState.Playing || !Round.Bugs)
            return false;
        if (Bug != null && Bug.Visible)
        {
            Bug.Chase();
            roundChased++;
        }
        return true;
    }

    // 라운드 기록 한 줄: 어느 칸 수·라운드에서, 얼마나 빠른 사람이, 어떤 난이도 수치로, 이겼나 졌나. 승률과 밸런스를 계산하는 원본이다.
    private void RecordRound(string result)
    {
        static string F(float value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
        string digest = string.Join("/", rules.Witch.DigestPerSecond.Select(d => F(d * DigestRate, "F1")));
        string row = string.Join(",", RoundIndex + 1, Level.BinCount, Attempt, result,
                                 F(Witch.Elapsed, "F1"), F(Witch.Fullness, "F2"), SandwichesFed, RoundScore,
                                 F(roundSeconds > 0f ? roundKeys / roundSeconds : 0f, "F2"),
                                 roundPressed, roundWrong, roundBackspaces, roundLostStars, digest, Round.BackspacePenalty, roundBugs, roundChased,
                                 Race != null ? Race.Turtle.Eaten : 0, Race != null ? Race.Hare.Eaten : 0,
                                 startedAfterRace ? 1 : 0, Race?.Taken?.ToString() ?? "");
        roundFile.Append(new[] { row });
        Debug.Log($"[플레이테스트] 라운드 끝: {row}");
    }

    // 하던 라운드를 그만뒀다. 이것을 안 남기면 승률이 실제보다 높게 나온다.
    private void RecordQuit()
    {
        if (State == PlaytestState.Playing)
            RecordRound("Quit");
    }

    private void OnApplicationQuit() => RecordQuit();

    private void EndRound()
    {
        controller.LeaveZone();
        RecordRound(Witch.Result.ToString());

        if (Cleared && !startedAfterRace)   // 경주를 건너뛴 판은 짧아서 견주지 않는다
            bestTimes[(LevelIndex, RoundIndex)] = Mathf.Min(BestTime, Witch.Elapsed);
        SetState(Cleared && NextRound != null ? PlaytestState.RoundResult : PlaytestState.Finished);
    }

    private void SetState(PlaytestState state)
    {
        State = state;
        if (state != PlaytestState.Playing)
        {
            Bug = null;
            Race = null;
            ToRace = false;
        }
        stateFrame = Time.frameCount;
        stateTime = Time.time;
        if (state == PlaytestState.ChooseBins || state == PlaytestState.Thanks)
            pace.Reset();   // 새 판은 평소 가게와 보통 빠르기부터
        PauseMeter();
        Changed?.Invoke();
    }

    // 화면을 읽거나 장면을 보는 동안은 타수를 재지 않는다.
    private void PauseMeter()
    {
        if (TypingMeter.Active != null)
            TypingMeter.Active.Paused = State != PlaytestState.Playing || InScene;
    }
}
