using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 조리하는 손 (플레이어). 타이핑 공통 틀 1층(TypingInput, KeyGridView)의 입력을 받아
// 지금 구역의 작업 자리(MakingStation)에 "무엇을 시킬지"만 정한다.
// 재고 계산은 Sandwich, 진행·판정은 WorkSession(2층), 라인 흐름은 MakingLine이 한다.
public class MakingController : MonoBehaviour
{
    [SerializeField] private PrepTable prepTable;
    [SerializeField] private MakingLine line;
    [SerializeField] private TypingInput typingInput;
    [Tooltip("회색 키 격자. 조리대 모형이 없는 구역(포장)에서 쓴다")]
    [SerializeField] private KeyGridView grid;
    [Tooltip("키 격자를 대신하는 조리대 모형. 모형이 없는 MakingTest 씬에서는 비워 둔다")]
    [SerializeField] private CounterKeyGrid[] counters = Array.Empty<CounterKeyGrid>();
    [Tooltip("직원이 재료를 가져오는 중인지 알려 준다. 직원이 없는 MakingTest 씬에서는 비워 둔다")]
    [SerializeField] private StaffManager staff;
    [Tooltip("TODO(임시): 매장이 없는 MakingTest 씬에서만 켠다. 시작부터 고기 구역에 있고 ← →로 구역을 오간다")]
    [SerializeField] private bool arrowZonesForTest = true;
    [Tooltip("플레이테스트(기획서 3.3) 순수 타이핑 모드: 고기 구역에서 Enter하면 야채 구역으로, 야채 구역에서 Enter하면 고기 구역으로 바로 넘어간다")]
    [SerializeField] private bool autoNextZone;

    private const string PlayerName = "나";   // 리뷰에 적히는 만든 사람

    private readonly Dictionary<ZoneType, MakingStation> stations = new Dictionary<ZoneType, MakingStation>();

    // TODO(임시): MakingTest 씬(arrowZonesForTest)에서만 쓰는 키. ← →는 구역 이동, F5는 통 채우기.
    private InputAction zoneLeftAction;
    private InputAction zoneRightAction;
    private InputAction refillAction;
    private IKeyGrid currentGrid;   // 지금 구역의 키를 보여 주는 화면: 조리대 모형 또는 회색 격자
    private bool gridIsOld;   // 직원이 재료를 쓰거나 채워 통의 양이 바뀌었다

    public ZoneType CurrentZone { get; private set; } = ZoneType.Meat;
    public bool IsInZone { get; private set; }   // 구역에 들어와 있는가. 매장을 돌아다니는 중이면 false
    public bool ArrowZonesForTest => arrowZonesForTest;
    public MakingStation CurrentStation => StationOf(CurrentZone);

    public MakingStation StationOf(ZoneType zone)
    {
        BuildStations();
        return stations[zone];
    }
    public ComboCounter Combo { get; } = new ComboCounter();
    public TypingGrade LastGrade { get; private set; }   // 마지막으로 확정한 구역의 등급 (연속 Great까지 반영)
    public string Message { get; private set; } = "";

    // Enter로 구역을 확정했을 때. 화면이 등급을 띄우고, 플레이테스트가 기록한다.
    public event Action<ZoneWork> ZoneSubmitted;

    // 구역에서 재료 키를 눌렀을 때. 플레이테스트가 키별로 기록하고, 주문서가 반응한다.
    public event Action<Key, KeyResult> KeyJudged;

    // 이어지던 콤보가 Enter 전에 끊겼다: 틀린 키를 누르거나 지운 순간. (구현 중 결정 2026-12-28)
    public event Action ComboBroken;

    // 재료가 아닌 키(약초 등)를 먼저 볼 사람. 참을 돌려주면 그 키는 재료로 치지 않고, 틀린 키로도 세지 않는다.
    public Func<Key, bool> ClaimKey { get; set; }

    // 틀린 키를 눌렀을 때 막아 줄 사람. 참을 돌려주면 없던 일이 되어 판정과 콤보가 그대로다. 틀린 키로는 그대로 기록한다. (끝없는 배고픔의 방패)
    public Func<Key, bool> BlockMistake { get; set; }

    // 손을 뗀다: 주문서와 조리대는 그대로 보이고, 키·Backspace·Enter만 받지 않는다. 플레이테스트의 안내가 떠 있는 동안 쓴다.
    public bool HandsOff { get; set; }

    // 끄면 Great가 아무리 이어져도 Great까지만 준다. 가게에는 콤보가 없어서 Perfect와 Marvelous도 없다 (사용자, 2026-12-31)
    public bool PraisesStreak { get; set; } = true;
    // 켜 두면 첫 재료를 누르기 전의 Enter를 듣지 않는다. 손을 올리며 한 번 더 친 Enter로 빈 샌드위치가 나가지 않게 (끝없는 배고픔의 라운드 시작)
    public bool WaitsForFirstKey { get; set; }

    // 켜면 Backspace가 틀린 재료만 하나씩 뺀다. 맞게 넣은 것은 그대로이고, 틀린 것이 없으면 아무 일도 없다. (끝없는 배고픔)
    public bool EraseWrongOnly { get; set; }

    // 켜면 Shift를 누른 채 친 재료가 두툼하게 들어간다. 끄면 Shift는 아무 일도 하지 않는다. (끝없는 배고픔의 왼손 연주)
    public bool ThickOpen { get; set; }
    // 줄지 않는 통(무한)에 적을 글. 비우면 아무것도 적지 않는다. (가게의 남은 재료)
    public Func<IngredientData, string> AmountText { get; set; }
    public bool HoldingThick => ThickOpen && TypingInput.ShiftHeld;   // 지금 치면 두툼하게 들어가나

    private bool justBlocked;   // 방패가 막은 바로 뒤. 버릇대로 친 Backspace가 멀쩡한 재료를 지우지 않게 한 번 넘긴다

    // Backspace로 재료 하나를 실제로 지웠다. 지울 것이 없으면 알리지 않는다.
    public event Action IngredientUndone;

    private void Awake()
    {
        zoneLeftAction = new InputAction("ZoneLeft", InputActionType.Button, "<Keyboard>/leftArrow");
        zoneRightAction = new InputAction("ZoneRight", InputActionType.Button, "<Keyboard>/rightArrow");
        refillAction = new InputAction("RefillForTest", InputActionType.Button, "<Keyboard>/f5");
        zoneLeftAction.performed += _ => SwitchZone(CurrentZone - 1);
        zoneRightAction.performed += _ => SwitchZone(CurrentZone + 1);
        refillAction.performed += _ => RefillForTest();
    }

    // 작업 자리는 Start에서 만들지만, 이 컴포넌트가 꺼진 채로 시작하면(예: 씬이 열리자마자 이야기 장면) Start가 늦게 돈다.
    // 그 사이에 도마 모형(SandwichBoard)이 물어도 되도록, 처음 묻는 쪽이 있으면 그때 만든다.
    private void BuildStations()
    {
        if (stations.Count > 0)
            return;
        foreach (ZoneType zone in Enum.GetValues(typeof(ZoneType)))
        {
            stations[zone] = new MakingStation(prepTable.GetZone(zone), line.QueueOf(zone));
            foreach (IngredientBin bin in prepTable.GetZone(zone).Bins)
                bin.Changed += () => gridIsOld = true;
        }
    }

    private void Start()
    {
        GameText.Changed += RedrawGrid;
        BuildStations();
        currentGrid = grid;   // 하루 동안 구역에 한 번도 안 들어가도 다음 날을 시작할 수 있게 한다
        if (!IsInZone)
            grid.Show(false);   // 구역에 들어가야 보인다. 성에서 막 돌아온 영수증처럼 아무 구역에도 안 들어간 화면에 비치지 않게
        typingInput.KeyPressed += OnKey;
        typingInput.BackspacePressed += OnBackspace;
        typingInput.EnterPressed += OnEnter;
        if (arrowZonesForTest)
            EnterZone(ZoneType.Meat);
    }

    private void OnEnable()
    {
        zoneLeftAction.Enable();
        zoneRightAction.Enable();
        refillAction.Enable();
    }

    private void OnDisable()
    {
        zoneLeftAction.Disable();
        zoneRightAction.Disable();
        refillAction.Disable();
    }

    public void RedrawGrid() => gridIsOld = true;   // 언어나 남은 재료가 바뀌면 통의 글을 다시 쓴다

    private void OnDestroy()
    {
        GameText.Changed -= RedrawGrid;
        zoneLeftAction.Dispose();
        zoneRightAction.Dispose();
        refillAction.Dispose();

        if (typingInput == null)
            return;
        typingInput.KeyPressed -= OnKey;
        typingInput.BackspacePressed -= OnBackspace;
        typingInput.EnterPressed -= OnEnter;
    }

    private void Update()
    {
        if (stations.Count == 0)
            return;

        // 떠나 온 자리의 만들다 만 샌드위치: 시간이 지나면 재료를 통에 돌려준다.
        foreach (MakingStation station in stations.Values)
            if (station.CheckAbandon(Time.time, line.Rules.AbandonSeconds))
                RefreshGrid();

        if (!IsInZone)
            return;

        ClaimNext();

        if (gridIsOld)
            RefreshGrid();
    }

    // 자리가 비어 있으면 대기열 맨 앞 샌드위치를 맡는다.
    private void ClaimNext()
    {
        MakingStation current = CurrentStation;
        if (current.Current != null)
            return;

        if (current.TryClaim(Time.time, out string failReason))
        {
            Message = "";
            RefreshGrid();
        }
        else if (failReason != null)
        {
            Message = current.Queue.FirstUnclaimed().MissingIn(current.Zone).Any(IsBeingFetched)
                ? "재료를 가져오는 중입니다."
                : $"{failReason}  ({(arrowZonesForTest ? "F5: 통 채우기" : "백업 냉장고에서 R로 통을 가져오세요")})";
        }
    }

    // ---------- 입력 ----------

    // 손질대와 같은 입력(TypingInput)을 쓰므로, 제조 구역에 있을 때만 받는다.
    private void OnKey(Key key)
    {
        if (!IsInZone || HandsOff || (ClaimKey != null && ClaimKey(key)))
            return;
        WaitsForFirstKey = false;

        MakingStation station = CurrentStation;
        if (station.Current == null || !station.Zone.TryGetBin(key, out IngredientBin bin))
        {
            // 닫힌 칸이거나 맡은 샌드위치가 없음
            if (station.Current != null && Blocked(key))
                return;
            station.RecordMissedKey();
            currentGrid.Flash(key, false);
            KeyJudged?.Invoke(key, KeyResult.Wrong);
            if (station.Current != null)
                BreakCombo();
            return;
        }

        bool right = false;   // 주문에 없거나 더 넣은 재료는 들어가지만 틀린 키다
        AddResult result = station.Current.TryAdd(bin);
        if (result == AddResult.Added)
        {
            Message = "";
            var ingredient = bin.Ingredient;
            station.Session.Add(new WorkEntry(key, ingredient, ingredient.Category.ToString(), ingredient.DisplayName, HoldingThick));
            right = !station.Session.LastIsWrong;   // 더 넣음·없는 재료·순서 틀림 (주문 1·2단계)
            if (!right && Blocked(key))
            {
                station.Session.CancelLast();
                station.Current.Undo();
                RefreshGrid();
                return;
            }
        }
        else
        {
            if (result == AddResult.EmptyBin)
                station.RecordMissedKey();
            Message = result switch
            {
                AddResult.EmptyBin => $"{TypingKeyLayout.Label(key)} 칸에 배치된 재료가 없습니다.",
                AddResult.OutOfStock => IsBeingFetched(bin.Ingredient) ? "재료를 가져오는 중입니다." : "재료가 부족합니다.",
                _ => ""
            };
        }

        RefreshGrid();
        currentGrid.Flash(key, right);
        KeyJudged?.Invoke(key, right ? KeyResult.Right : KeyResult.Wrong);
        if (right)
            justBlocked = false;
        else
            BreakCombo();
    }

    // 재료를 넣지 않고 조리대만 울린다. 라운드 전에 손을 올릴 때 (Enter는 확정 소리)
    public void Knock(Key key)
    {
        if (key == Key.Enter)
            currentGrid.Confirm();
        else
            currentGrid.Flash(key, true);
    }

    // 틀린 키를 방패가 막았으면 참. 막았다는 반응까지 여기서 보인다.
    private bool Blocked(Key key)
    {
        justBlocked = BlockMistake != null && BlockMistake(key);
        if (!justBlocked)
            return false;
        currentGrid.FlashBlocked(key);
        KeyJudged?.Invoke(key, KeyResult.Blocked);
        return true;
    }

    // 틀리거나 지운 순간 이 조리대는 Great가 될 수 없다. Enter를 기다리지 않고 콤보를 끊는다.
    private void BreakCombo()
    {
        if (Combo.Combo == 0)
            return;
        Combo.Break();
        ComboBroken?.Invoke();
    }

    private bool IsBeingFetched(IngredientData ingredient) => staff != null && staff.IsFetching(ingredient);

    public void Undo() => OnBackspace();   // Backspace를 누른 것과 같다. 안내(ShopGuide)가 멈춘 동안 들은 키를 대신 넘긴다

    private void OnBackspace()
    {
        MakingStation station = CurrentStation;
        if (!IsInZone || HandsOff || station.Current == null)
            return;

        if (EraseWrongOnly)
        {
            int removed = station.Session.RemoveLastWrong();
            if (removed >= 0)
            {
                station.Current.UndoAt(removed);
                ShowUndone();
            }
            return;
        }

        if (justBlocked)
        {
            justBlocked = false;
            return;
        }

        // 1층 입력 칸(WorkSession 안의 TypingBuffer)과 재고(Sandwich)를 같이 되돌린다.
        if (station.Session.RemoveLast())
        {
            station.Current.Undo();
            ShowUndone();
        }
    }

    private void ShowUndone()
    {
        currentGrid.Undo();
        RefreshGrid();
        IngredientUndone?.Invoke();
        BreakCombo();
    }

    private void OnEnter()
    {
        MakingStation station = CurrentStation;
        if (!IsInZone || HandsOff || WaitsForFirstKey || station.Current == null)
            return;

        if (!line.CanSendOn(CurrentZone, station.Current, out string blockedReason))
        {
            Message = blockedReason;
            return;
        }

        justBlocked = false;
        Sandwich done = station.Submit(PlayerName, Time.time, out ZoneWork work);
        Combo.Record(work.Verdict);
        LastGrade = TypingVerdictRule.GradeOf(work.Verdict, PraisesStreak ? Combo.Combo : 0, line.Rules.PerfectStreak, line.Rules.MarvelousStreak);
        ZoneSubmitted?.Invoke(work);   // 완성(SendOn) 전에 알린다. 플레이테스트가 마지막 구역 점수를 먼저 더해야 한다
        line.SendOn(CurrentZone, done);
        currentGrid.Confirm();
        Message = "";
        RefreshGrid();

        // 완성을 들은 쪽(플레이테스트)이 레벨을 끝내 구역에서 내보냈으면 넘어가지 않는다.
        if (autoNextZone && IsInZone && (CurrentZone == ZoneType.Meat || CurrentZone == ZoneType.Vegetable))
        {
            ZoneType next = CurrentZone == ZoneType.Meat ? ZoneType.Vegetable : ZoneType.Meat;
            LeaveZone();
            EnterZone(next);
            ClaimNext();   // 다음 Update를 기다리면, 같은 프레임에 Enter 바로 뒤에 친 재료 키가 사라진다
        }
    }

    private void SwitchZone(ZoneType zone)
    {
        if (!arrowZonesForTest || !IsInZone || !stations.ContainsKey(zone))
            return;

        LeaveZone();
        EnterZone(zone);
    }

    // 구역에 들어온다. 만들다 만 샌드위치가 있으면 이어서 만든다.
    public void EnterZone(ZoneType zone)
    {
        IsInZone = true;
        CurrentZone = zone;
        currentGrid.Show(false);
        currentGrid = GridOf(zone);
        currentGrid.Show(true);
        CurrentStation.Return();
        Message = "";
        RefreshGrid();
    }

    // 구역에서 나간다. 만들다 만 샌드위치는 자리에 남는다. (4.3 작업 자리)
    public void LeaveZone()
    {
        if (!IsInZone)
            return;
        IsInZone = false;
        currentGrid.Show(false);
        CurrentStation.Leave(Time.time);
    }

    // 새 날: 만들던 것을 치우고(재료는 통으로 돌아간다) 콤보를 처음부터 센다.
    public void StartNewDay()
    {
        foreach (MakingStation station in stations.Values)
            station.Abandon();
        Combo.Reset();
        Message = "";
    }

    private void RefillForTest()
    {
        if (!arrowZonesForTest)
            return;
        prepTable.RefillAllForTest();
        Message = "테스트: 모든 통을 가득 채웠습니다.";
        RefreshGrid();
    }

    // 조리대 모형이 있는 구역은 모형이, 없는 구역은 회색 격자가 키를 보여 준다.
    private IKeyGrid GridOf(ZoneType zone)
    {
        CounterKeyGrid counter = Array.Find(counters, c => c.Zone == zone);
        return counter != null ? counter : grid;
    }

    // 키 격자: 지금 구역의 통 9칸을 열고 "재료 이름 / 남은 양"을 쓴다.
    private void RefreshGrid()
    {
        gridIsOld = false;
        IngredientZone zone = prepTable.GetZone(CurrentZone);
        foreach (Key key in TypingKeyLayout.AllKeys)
        {
            if (zone.TryGetBin(key, out IngredientBin bin) && bin.HasIngredient)
                currentGrid.SetCell(key, GameText.Name(bin.Ingredient.DisplayName), true, bin.IsInfinite ? AmountText?.Invoke(bin.Ingredient) ?? "" : bin.Remaining.ToString());
            else
                currentGrid.SetCell(key, "", zone.TryGetBin(key, out _));
        }
    }
}
