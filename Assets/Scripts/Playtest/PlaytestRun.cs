using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public enum PlaytestState
{
    Thanks,        // 감사 인사만 뜬 화면
    Intro,         // 게임 소개와 조작법
    Notice,        // 레벨·단계를 시작하기 전 안내 (새로 열린 칸, 그 단계에서 바뀌는 것)
    Playing,
    LevelResult,   // 레벨이 끝남. Enter로 다음 레벨(통과) 또는 다시 도전(실패)
    Finished       // 마지막 레벨까지 통과. Enter로 처음부터
}

// 조리대 플레이테스트 한 판의 진행 (기획서 3.3). 순수 타이핑 모드: 주문서가 하나씩 나오고 고기 → 야채만 한다.
// 레벨(통 6·9·12·15개)마다 주문 난이도 0~LastStage단계를 차례로, 단계마다 주문 OrdersPerStage개.
// 화면은 모두 Enter로 넘긴다. 조리대에서 나갈 수 없다: 매장(ShopController) 없이 작업 화면 카메라만 고기 ↔ 야채를 오간다.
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
    [Tooltip("실시간 음악. 첫 레벨부터 계속 튼다")]
    [SerializeField] private TypingMusic music;

    private readonly List<PlaytestRecord> records = new List<PlaytestRecord>();
    private readonly Dictionary<int, int> attempts = new Dictionary<int, int>();
    private readonly Dictionary<int, int> bestScores = new Dictionary<int, int>();
    private int stateFrame;   // 상태가 바뀐 프레임. 레벨을 끝낸 바로 그 Enter로 다음 화면을 넘기지 않으려고
    private ZoneType? shownZone;   // 카메라가 보고 있는 조리대

    public PlaytestRules Rules => rules;
    public PlaytestState State { get; private set; } = PlaytestState.Thanks;
    public int LevelIndex { get; private set; }   // 0부터
    public PlaytestLevel Level => rules.Levels[LevelIndex];
    public int Stage { get; private set; }
    public int OrderInStage { get; private set; }   // 0부터
    public int LevelScore { get; private set; }
    public int LastZoneScore { get; private set; }
    public bool LastLevelPassed { get; private set; }
    public bool NoticeIsLevelStart { get; private set; }   // 안내가 레벨 시작인가(새 칸을 보여 준다), 단계만 바뀌었나
    public IReadOnlyList<PlaytestRecord> Records => records;
    public int AttemptOf(int levelIndex) => attempts.TryGetValue(levelIndex, out int n) ? n : 0;
    public int BestScoreOf(int levelIndex) => bestScores.TryGetValue(levelIndex, out int s) ? s : 0;
    public bool IsLastLevel => LevelIndex >= rules.Levels.Count - 1;

    // 이 레벨에서 새로 열린 칸과 그 재료. 첫 레벨은 열린 칸 전부.
    public IReadOnlyList<Key> NewKeys
    {
        get
        {
            int before = LevelIndex > 0 ? rules.Levels[LevelIndex - 1].BinCount : 0;
            return TypingKeyLayout.OpenOrder(Level.BinCount).Skip(before).ToList();
        }
    }
    public IEnumerable<IngredientData> NewIngredients(ZoneType zone)
    {
        IReadOnlyList<IngredientData> bins = zone == ZoneType.Meat ? Level.MeatBins : Level.VegetableBins;
        int before = LevelIndex == 0 ? 0
            : (zone == ZoneType.Meat ? rules.Levels[LevelIndex - 1].MeatBins : rules.Levels[LevelIndex - 1].VegetableBins).Count;
        return bins.Skip(before);
    }

    public event Action Changed;   // 화면이 다시 그린다

    private void Start()
    {
        controller.ZoneSubmitted += OnZoneSubmitted;
        line.SandwichCompleted += OnSandwichCompleted;
        typingInput.EnterPressed += OnEnter;
        typingInput.enabled = true;   // 매장이 없으므로 처음부터 켠다. 화면이 떠 있는 동안 재료 키는 조리하는 손이 무시한다

        // 시작하자마자 조리대 작업 화면 (구현 중 결정 2026-12-21). 첫 레벨 통을 미리 놓아 둔다.
        prepTable.ApplyLayout(ZoneType.Meat, rules.Levels[0].MeatBins);
        prepTable.ApplyLayout(ZoneType.Vegetable, rules.Levels[0].VegetableBins);
        ShowCounter(ZoneType.Meat);
        SetState(PlaytestState.Thanks);
    }

    private void OnDestroy()
    {
        if (controller != null)
            controller.ZoneSubmitted -= OnZoneSubmitted;
        if (line != null)
            line.SandwichCompleted -= OnSandwichCompleted;
        if (typingInput != null)
            typingInput.EnterPressed -= OnEnter;
    }

    // 조리하는 손이 고기 ↔ 야채를 넘어가면 카메라도 그 조리대로 간다.
    private void Update()
    {
        if (controller.IsInZone)
            ShowCounter(controller.CurrentZone);
    }

    private void ShowCounter(ZoneType zone)
    {
        if (shownZone == zone || shopCamera == null)
            return;
        shownZone = zone;
        ShopZone counter = zone == ZoneType.Vegetable ? vegetableCounter : meatCounter;
        if (counter != null)
            shopCamera.ShowZone(counter);
    }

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
                StartLevel(0);
                break;
            case PlaytestState.Notice:
                BeginStage();
                break;
            case PlaytestState.LevelResult:
                StartLevel(LastLevelPassed ? LevelIndex + 1 : LevelIndex);
                break;
            case PlaytestState.Finished:
                StartLevel(0);
                break;
        }
    }

    // 레벨을 준비하고 안내를 띄운다. 주문은 Enter로 안내를 닫을 때 나온다.
    private void StartLevel(int index)
    {
        LevelIndex = index;
        attempts[index] = AttemptOf(index) + 1;

        // 만들던 것을 통에 돌려준 뒤 줄을 비우고, 이 레벨의 통을 놓는다.
        controller.StartNewDay();
        line.StartNewDay();
        prepTable.ApplyLayout(ZoneType.Meat, Level.MeatBins);
        prepTable.ApplyLayout(ZoneType.Vegetable, Level.VegetableBins);

        Stage = 0;
        OrderInStage = 0;
        LevelScore = 0;
        LastZoneScore = 0;
        if (music != null)
            music.SetPlaying(true);
        ShowCounter(ZoneType.Meat);
        NoticeIsLevelStart = true;
        SetState(PlaytestState.Notice);
    }

    private void BeginStage()
    {
        SetState(PlaytestState.Playing);
        controller.EnterZone(ZoneType.Meat);
        AddOrder();
    }

    // 통은 주문마다 가득 채운다. 플레이테스트에는 재고가 없다.
    private void AddOrder()
    {
        prepTable.RefillAllForTest();
        // 주문 난이도 단계(기획서 4.3)는 고기·야채 구역 모두에 같이 적용한다 (구현 중 결정 2026-12-21).
        SandwichRecipe recipe = Level.Menu[UnityEngine.Random.Range(0, Level.Menu.Count)];
        OrderShape shape = OrderShape.Make(Stage, recipe, OpenIngredients, rules.StageNumbers);
        line.TryAddOrder(recipe, Array.Empty<IngredientData>(), null, out _, shape);
        Changed?.Invoke();
    }

    private IEnumerable<IngredientData> OpenIngredients(ZoneType zone) =>
        zone == ZoneType.Meat ? Level.MeatBins : Level.VegetableBins;

    private void OnZoneSubmitted(ZoneWork work)
    {
        if (State != PlaytestState.Playing)
            return;

        LastZoneScore = rules.ScoreOf(work);
        LevelScore += LastZoneScore;

        TypingMeter meter = TypingMeter.Active;
        var record = new PlaytestRecord(LevelIndex + 1, Level.BinCount, AttemptOf(LevelIndex), Stage, OrderInStage + 1, work,
                                        meter != null ? meter.KeysPerMinute : -1f, meter != null ? meter.Accuracy : -1f,
                                        LastZoneScore);
        records.Add(record);
        Debug.Log($"[플레이테스트] {record.ToCsv()}");
        Changed?.Invoke();
    }

    // 야채 구역까지 확정하면 샌드위치 하나가 끝난다.
    private void OnSandwichCompleted(SandwichResult result)
    {
        if (State != PlaytestState.Playing)
            return;

        OrderInStage++;
        if (OrderInStage < rules.OrdersPerStage)
        {
            AddOrder();
            return;
        }

        OrderInStage = 0;
        Stage++;
        if (Stage > rules.LastStage)
        {
            EndLevel();
            return;
        }

        // 다음 단계 안내. 안내를 읽는 동안은 조리대에서 손을 뗀다(시간이 점수에 안 들어가게).
        controller.LeaveZone();
        NoticeIsLevelStart = false;
        SetState(PlaytestState.Notice);
    }

    private void EndLevel()
    {
        controller.LeaveZone();
        LastLevelPassed = LevelScore >= Level.PassScore;
        if (LevelScore > BestScoreOf(LevelIndex))
            bestScores[LevelIndex] = LevelScore;

        Debug.Log($"[플레이테스트] 레벨 {LevelIndex + 1} ({Level.DisplayName}) 끝: {LevelScore}점 / 통과 {Level.PassScore}점 → {(LastLevelPassed ? "통과" : "실패")}");
        SetState(LastLevelPassed && IsLastLevel ? PlaytestState.Finished : PlaytestState.LevelResult);
    }

    private void SetState(PlaytestState state)
    {
        State = state;
        stateFrame = Time.frameCount;
        Changed?.Invoke();
    }
}
