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
    [SerializeField] private KeyGridView grid;
    [Tooltip("직원이 재료를 가져오는 중인지 알려 준다. 직원이 없는 MakingTest 씬에서는 비워 둔다")]
    [SerializeField] private StaffManager staff;
    [Tooltip("TODO(임시): 매장이 없는 MakingTest 씬에서만 켠다. 시작부터 고기 구역에 있고 ← →로 구역을 오간다")]
    [SerializeField] private bool arrowZonesForTest = true;

    private const string PlayerName = "나";   // 리뷰에 적히는 만든 사람

    private readonly Dictionary<ZoneType, MakingStation> stations = new Dictionary<ZoneType, MakingStation>();

    // TODO(임시): MakingTest 씬(arrowZonesForTest)에서만 쓰는 키. ← →는 구역 이동, F5는 통 채우기.
    private InputAction zoneLeftAction;
    private InputAction zoneRightAction;
    private InputAction refillAction;
    private bool gridIsOld;   // 직원이 재료를 쓰거나 채워 통의 양이 바뀌었다

    public ZoneType CurrentZone { get; private set; } = ZoneType.Meat;
    public bool IsInZone { get; private set; }   // 구역에 들어와 있는가. 매장을 돌아다니는 중이면 false
    public bool ArrowZonesForTest => arrowZonesForTest;
    public MakingStation CurrentStation => stations[CurrentZone];
    public MakingStation StationOf(ZoneType zone) => stations[zone];
    public ComboCounter Combo { get; } = new ComboCounter();
    public string Message { get; private set; } = "";

    // Enter로 구역을 확정했을 때. 화면이 Perfect/Good/Bad를 띄운다.
    public event Action<TypingVerdict> ZoneSubmitted;

    private void Awake()
    {
        zoneLeftAction = new InputAction("ZoneLeft", InputActionType.Button, "<Keyboard>/leftArrow");
        zoneRightAction = new InputAction("ZoneRight", InputActionType.Button, "<Keyboard>/rightArrow");
        refillAction = new InputAction("RefillForTest", InputActionType.Button, "<Keyboard>/f5");
        zoneLeftAction.performed += _ => SwitchZone(CurrentZone - 1);
        zoneRightAction.performed += _ => SwitchZone(CurrentZone + 1);
        refillAction.performed += _ => RefillForTest();
    }

    private void Start()
    {
        foreach (ZoneType zone in Enum.GetValues(typeof(ZoneType)))
        {
            stations[zone] = new MakingStation(prepTable.GetZone(zone), line.QueueOf(zone));
            foreach (IngredientBin bin in prepTable.GetZone(zone).Bins)
                bin.Changed += () => gridIsOld = true;
        }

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

    private void OnDestroy()
    {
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

        // 자리가 비어 있으면 대기열 맨 앞 샌드위치를 맡는다.
        MakingStation current = CurrentStation;
        if (current.Current == null)
        {
            if (current.TryClaim(out string failReason))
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

        if (gridIsOld)
            RefreshGrid();
    }

    // ---------- 입력 ----------

    // 손질대와 같은 입력(TypingInput)을 쓰므로, 제조 구역에 있을 때만 받는다.
    private void OnKey(Key key)
    {
        if (!IsInZone)
            return;

        MakingStation station = CurrentStation;
        if (station.Current == null || !station.Zone.TryGetBin(key, out IngredientBin bin))
        {
            grid.Flash(key, false);   // 닫힌 칸이거나 맡은 샌드위치가 없음
            return;
        }

        AddResult result = station.Current.TryAdd(bin);
        if (result == AddResult.Added)
        {
            Message = "";
            var ingredient = bin.Ingredient;
            station.Session.Add(new WorkEntry(key, ingredient, ingredient.Category.ToString(), ingredient.DisplayName));
        }
        else
        {
            Message = result switch
            {
                AddResult.EmptyBin => $"{TypingKeyLayout.Label(key)} 칸에 배치된 재료가 없습니다.",
                AddResult.OutOfStock => IsBeingFetched(bin.Ingredient) ? "재료를 가져오는 중입니다." : "재료가 부족합니다.",
                _ => ""
            };
        }

        RefreshGrid();
        grid.Flash(key, result == AddResult.Added);
    }

    private bool IsBeingFetched(IngredientData ingredient) => staff != null && staff.IsFetching(ingredient);

    private void OnBackspace()
    {
        MakingStation station = CurrentStation;
        if (!IsInZone || station.Current == null)
            return;

        // 1층 입력 칸(WorkSession 안의 TypingBuffer)과 재고(Sandwich)를 같이 되돌린다.
        if (station.Session.RemoveLast())
        {
            station.Current.Undo();
            RefreshGrid();
        }
    }

    private void OnEnter()
    {
        MakingStation station = CurrentStation;
        if (!IsInZone || station.Current == null)
            return;

        if (!line.CanSendOn(CurrentZone, station.Current, out string blockedReason))
        {
            Message = blockedReason;
            return;
        }

        Sandwich done = station.Submit(PlayerName, out TypingVerdict verdict);
        line.SendOn(CurrentZone, done);
        Combo.Record(verdict);
        Message = "";
        RefreshGrid();
        ZoneSubmitted?.Invoke(verdict);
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

    // 키 격자: 지금 구역의 통 9칸을 열고 "재료 이름 / 남은 양"을 쓴다.
    private void RefreshGrid()
    {
        gridIsOld = false;
        IngredientZone zone = prepTable.GetZone(CurrentZone);
        foreach (Key key in TypingKeyLayout.AllKeys)
        {
            if (zone.TryGetBin(key, out IngredientBin bin) && bin.HasIngredient)
                grid.SetCell(key, $"{bin.Ingredient.DisplayName}\n{bin.Remaining}", true);
            else
                grid.SetCell(key, "", zone.TryGetBin(key, out _));
        }
    }
}
