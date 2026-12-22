using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public enum PlaytestState
{
    Thanks,        // 감사 인사만 뜬 화면
    Intro,         // 조작법 한 문장과 그림
    Settings,      // 음악·조리대 스킨 고르기
    ChooseBins,    // 칸 수 고르기. 고르면 바로 시작
    Playing,
    RoundResult,   // 라운드가 끝남. Enter로 다음 라운드
    Finished       // 마지막 라운드까지 끝남. Enter로 칸 수 고르기
}

// 조리대 플레이테스트 한 판의 진행 (기획서 3.3). 순수 타이핑 모드: 주문서가 하나씩 나오고 고기 → 야채만 한다.
// 칸 수(통 9·12·15·18·21·24·27개)를 고르고, 그 칸 수로 RoundsPerGame번 한다. (구현 중 결정 2026-12-22)
// 라운드마다 주문 난이도 단계를 규칙표(OrdersByStage)의 개수대로 섞어서 안내 없이 이어서 낸다.
// 칸 수 고르기 말고는 모두 Enter로 넘긴다. 조리대에서 나갈 수 없다: 매장(ShopController) 없이 작업 화면 카메라가 가만히 있고 통이 뒤집혀 고기 ↔ 야채가 바뀐다.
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
    private readonly List<int> stageOrder = new List<int>();   // 이 라운드 주문들의 난이도 단계 (섞은 순서)
    // 칸 수(rules.Levels의 번호)마다: 몇 판째인가, 3라운드 합계의 최고점
    private readonly Dictionary<int, int> attempts = new Dictionary<int, int>();
    private readonly Dictionary<int, int> bestTotals = new Dictionary<int, int>();
    private readonly List<int> roundScores = new List<int>();   // 이번 판에서 끝낸 라운드들의 점수
    private int stateFrame;   // 상태가 바뀐 프레임. 라운드를 끝낸 바로 그 Enter로 다음 화면을 넘기지 않으려고
    private InputAction pauseAction;   // Esc: 게임 중 설정창 열고 닫기
    private ZoneType? shownZone;   // 지금 보이는 조리대

    public PlaytestRules Rules => rules;
    public PlaytestState State { get; private set; } = PlaytestState.Thanks;
    public bool IsPaused { get; private set; }    // 게임 중 설정창이 떠 있다. 시간과 타이핑이 멈춘다
    public int LevelIndex { get; private set; }   // 고른 칸 수 (rules.Levels의 번호)
    public int RoundIndex { get; private set; }   // 0부터
    public PlaytestLevel Level => rules.Levels[LevelIndex];
    public int Stage => stageOrder[OrderInRound];
    public int OrderInRound { get; private set; }   // 0부터
    public int RoundScore { get; private set; }
    public int LastZoneScore { get; private set; }
    public IReadOnlyList<int> RoundScores => roundScores;
    public int TotalScore => roundScores.Sum();
    public IReadOnlyList<PlaytestRecord> Records => records;
    public int AttemptOf(int levelIndex) => attempts.TryGetValue(levelIndex, out int n) ? n : 0;
    public int BestTotalOf(int levelIndex) => bestTotals.TryGetValue(levelIndex, out int s) ? s : 0;

    public event Action Changed;   // 화면이 다시 그린다

    private void Start()
    {
        zoneFile = new PlaytestFile("zones", PlaytestRecord.CsvHeader);
        keyFile = new PlaytestFile("keys", PlaytestKeyLog.CsvHeader);
        controller.KeyJudged += OnKeyJudged;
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
            controller.KeyJudged -= OnKeyJudged;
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
        if (State == PlaytestState.Playing)
            pace.Tick(Time.deltaTime);   // 설정창이 떠 있으면 시간이 멈춰 있다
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
        ClearCounter(LevelIndex);
        SetState(PlaytestState.ChooseBins);
    }

    // 게임 끄기. 웹(itch.io)에서는 스스로 창을 닫을 수 없어서 첫 화면으로 간다.
    public void Quit()
    {
        SetPaused(false);
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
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

    // 칸 수를 고르면 그 칸 수로 첫 라운드를 바로 시작한다.
    public void ChooseBins(int levelIndex)
    {
        if (State != PlaytestState.ChooseBins)
            return;
        LevelIndex = levelIndex;
        attempts[levelIndex] = AttemptOf(levelIndex) + 1;
        roundScores.Clear();
        PlanKeys();
        StartRound(0);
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
            case PlaytestState.Finished:
                SetState(PlaytestState.ChooseBins);
                break;
            case PlaytestState.RoundResult:
                StartRound(RoundIndex + 1);
                break;
        }
    }

    // 라운드를 준비하고 바로 첫 주문을 낸다.
    private void StartRound(int index)
    {
        RoundIndex = index;
        ClearCounter(LevelIndex);
        ShuffleStages();
        OrderInRound = 0;
        RoundScore = 0;
        LastZoneScore = 0;
        pace.StartRound();
        if (TypingMeter.Active != null)
            TypingMeter.Active.Clear();   // 앞 라운드의 타수가 섞이지 않게
        SetState(PlaytestState.Playing);
        controller.EnterZone(ZoneType.Meat);
        AddOrder();
    }

    // 만들던 것을 통에 돌려준 뒤 줄을 비우고, 이 칸 수의 통을 놓고 고기 조리대를 본다.
    private void ClearCounter(int index)
    {
        LevelIndex = index;
        controller.LeaveZone();   // 하는 중에 다시 시작할 수도 있다(Retry)
        controller.StartNewDay();
        line.StartNewDay();
        prepTable.ApplyLayout(ZoneType.Meat, Level.MeatBins);
        prepTable.ApplyLayout(ZoneType.Vegetable, Level.VegetableBins);
        ShowCounter(ZoneType.Meat);
    }

    // 단계마다 정해진 개수를 넣고 무작위로 섞는다. 처음 WarmupOrders개는 0단계로 손을 푼다.
    private void ShuffleStages()
    {
        stageOrder.Clear();
        // 0단계가 맨 앞이므로, 섞기 전에 앞에서 떼어 낸 만큼이 몸풀기 주문이다.
        List<int> stages = rules.OrdersByStage.SelectMany((count, stage) => Enumerable.Repeat(stage, count)).ToList();
        int warmup = Mathf.Min(rules.WarmupOrders, rules.OrdersByStage[0]);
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
        line.TryAddOrder(recipe, Array.Empty<IngredientData>(), null, out _, shape);
        Changed?.Invoke();
    }

    private IEnumerable<IngredientData> OpenIngredients(ZoneType zone) =>
        zone == ZoneType.Meat ? Level.MeatBins : Level.VegetableBins;

    private void OnKeyJudged(Key key, bool right)
    {
        if (State != PlaytestState.Playing)
            return;
        string expected = "";
        WorkSession session = controller.CurrentStation.Session;
        if (!right && session != null && session.Order.InOrder
            && session.ExpectedNext() is IngredientData item && keyOf.TryGetValue(item, out Key wanted))
            expected = wanted.ToString();
        string context = string.Join(",", RoundIndex + 1, Level.BinCount, AttemptOf(LevelIndex), keyPlan != null ? 1 : 0,
                                     Stage, OrderInRound + 1, controller.CurrentZone);
        keyLog.AddKey(context, key, newKeys.Contains(key), right, expected, Time.time);
    }

    private void OnBackspace()
    {
        if (State == PlaytestState.Playing)
            keyLog.AddBackspace(Time.time);
    }

    private void OnZoneSubmitted(ZoneWork work)
    {
        if (State != PlaytestState.Playing)
            return;

        LastZoneScore = rules.ScoreOf(work, controller.LastGrade);
        RoundScore += LastZoneScore;
        pace.Add(LastZoneScore);

        TypingMeter meter = TypingMeter.Active;
        var record = new PlaytestRecord(RoundIndex + 1, Level.BinCount, AttemptOf(LevelIndex), keyPlan != null, Stage, OrderInRound + 1,
                                        work, controller.LastGrade, controller.Combo.Combo,
                                        meter != null ? meter.KeysPerMinute : -1f, meter != null ? meter.Accuracy : -1f,
                                        LastZoneScore, pace.Average, pace.Stage);
        records.Add(record);
        Debug.Log($"[플레이테스트] {record.ToCsv()}");
        zoneFile.Append(new[] { record.ToCsv() });
        keyFile.Append(keyLog.TakeLines());
        keyLog.StartZone(Time.time);
        Changed?.Invoke();
    }

    // 야채 구역까지 확정하면 샌드위치 하나가 끝난다.
    private void OnSandwichCompleted(SandwichResult result)
    {
        if (State != PlaytestState.Playing)
            return;

        if (OrderInRound + 1 >= rules.OrdersPerRound)
        {
            EndRound();
            return;
        }
        OrderInRound++;
        AddOrder();
    }

    private void EndRound()
    {
        controller.LeaveZone();
        roundScores.Add(RoundScore);
        Debug.Log($"[플레이테스트] {Level.DisplayName} 라운드 {RoundIndex + 1}/{rules.RoundsPerGame} 끝: {RoundScore}점");

        if (RoundIndex + 1 < rules.RoundsPerGame)
        {
            SetState(PlaytestState.RoundResult);
            return;
        }
        bestTotals[LevelIndex] = Mathf.Max(BestTotalOf(LevelIndex), TotalScore);
        SetState(PlaytestState.Finished);
    }

    private void SetState(PlaytestState state)
    {
        State = state;
        stateFrame = Time.frameCount;
        if (state == PlaytestState.ChooseBins || state == PlaytestState.Thanks)
            pace.Reset();   // 새 판은 평소 가게와 보통 빠르기부터
        if (TypingMeter.Active != null)
            TypingMeter.Active.Paused = state != PlaytestState.Playing;   // 화면을 읽는 동안은 타수를 재지 않는다
        Changed?.Invoke();
    }
}
