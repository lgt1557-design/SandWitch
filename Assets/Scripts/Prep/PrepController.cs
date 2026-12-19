using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 손질하는 손 (플레이어). 타이핑 공통 틀의 입력을 손질 도구로 바꿔 작업서 순서대로 진행한다. (기획서 4.5)
// 재고는 StockRoom, 진행·판정은 WorkSession(2층)이 한다.
// 손질대를 떠나면 하던 재료 하나만 남기고 나머지는 창고에 돌려놓는다. 돌아오면 이어서 한다. (구현 중 결정 2026-12-16)
public class PrepController : MonoBehaviour
{
    [SerializeField] private PrepRules rules;
    [SerializeField] private TypingInput typingInput;
    [SerializeField] private KeyGridView grid;

    private readonly List<IngredientData> tray = new List<IngredientData>();   // 가져온 재료. 맨 앞이 지금 손질하는 것
    private readonly HashSet<PrepTool> suppliedTools = new HashSet<PrepTool>();   // 지금 재료에 이미 넣은 보조 재료 칸

    public StockRoom Stock { get; private set; }
    public IReadOnlyList<IngredientData> Tray => tray;
    public IngredientData Current => tray.Count > 0 ? tray[0] : null;
    public WorkSession Session { get; private set; }   // 손질할 것이 없으면 null
    public int FreeBackupSpace => Stock.BackupSpace - tray.Count;   // 가져온 재료가 들어갈 자리를 뺀 빈자리
    public int CountInTray(IngredientData ingredient) => tray.FindAll(item => item == ingredient).Count;
    public bool IsWorking { get; private set; }
    public bool IsReadyToFinish => Session != null && Session.ExpectedNext() == null;   // 순서를 다 했다. Enter만 남았다
    public ComboCounter Combo { get; } = new ComboCounter();
    public string Message { get; private set; } = "";
    public string SupplyWarning { get; private set; } = "";   // 보조 재료가 모자라 가져오지 못한 재료 안내
    // 오른쪽 화면에 보일 지금 재료의 모습. 맞게 누른 횟수로 정해진다.
    public PrepLook CurrentLook => Session != null ? rules.LookAfter(Current, Session.Entries.Count) : null;
    public PrepRules Rules => rules;

    // 재료 하나를 마쳤을 때. 화면이 Perfect/Good을 띄운다.
    public event Action<TypingVerdict> IngredientFinished;

    private void Awake()
    {
        Stock = new StockRoom(rules.BackupLimit);
        foreach (IngredientData ingredient in rules.Ingredients)
        {
            if (!rules.HasRecipeFor(ingredient))
            {
                Debug.LogError($"[손질] {ingredient.DisplayName}의 손질 순서가 PrepRules에 없습니다.", rules);
                continue;
            }

            Stock.AddRaw(ingredient, rules.StartingStockPerIngredient);
        }
        StoreReadyIngredients();

        typingInput.KeyPressed += OnKey;
        typingInput.EnterPressed += OnEnter;
    }

    private void OnDestroy()
    {
        if (typingInput == null)
            return;
        typingInput.KeyPressed -= OnKey;
        typingInput.EnterPressed -= OnEnter;
    }

    private void Update() => StoreReadyIngredients();

    // 손질하지 않는 재료(치즈, 소스)는 바로 쓸 수 있는 통으로 백업 냉장고에 들어간다.
    // 자리가 없으면 창고에서 기다린다. 가져온 재료가 들어갈 자리는 남겨 둔다.
    private void StoreReadyIngredients()
    {
        foreach (IngredientData ingredient in rules.Ingredients)
            while (Stock.RawOf(ingredient) > 0 && FreeBackupSpace > 0 && !rules.NeedsPrep(ingredient))
            {
                Stock.TryTakeRaw(ingredient);
                Stock.TryAddBackup(ingredient, ingredient.UnitsPerBin);
            }
    }

    public void Enter()
    {
        IsWorking = true;
        Message = "";
        RefreshGrid();
        FillTray();
        StartNext();
    }

    // 손대지 않은 재료는 창고에 돌려놓는다. 그래야 직원이 손질할 수 있다.
    public void Leave()
    {
        if (!IsWorking)
            return;
        IsWorking = false;

        bool started = Session != null && (Session.Entries.Count > 0 || Session.WrongKeyCount > 0);
        if (!started)
            Session = null;
        for (int i = tray.Count - 1; i >= (started ? 1 : 0); i--)
        {
            Stock.AddRaw(tray[i], 1);
            tray.RemoveAt(i);
        }
    }

    private void OnKey(Key key)
    {
        if (!IsWorking)
            return;

        PrepTool tool = ToolAt(key);
        if (tool == null || Session == null)
        {
            grid.Flash(key, false);   // 닫힌 칸이거나 손질할 것이 없음. 실수로 세지 않는다 (제조와 같다)
            return;
        }

        bool right = Session.ExpectedNext() == tool;
        grid.Flash(key, right);
        if (!right)
        {
            Session.RecordWrongKey();
            return;
        }

        Message = "";
        if (tool.UsesSupply && suppliedTools.Add(tool))
            Stock.TakeUnits(tool.Supply, tool.SupplyUnits);   // 가져올 때 확인했다. 그사이 조리대로 옮겨졌으면 있는 만큼만 쓴다
        Session.Add(rules.EntryFor(tool));
    }

    // 제조와 같이 Enter로 확정한다 (구현 중 결정 2026-12-15). 순서를 다 하기 전의 Enter는 실수로 세지 않는다.
    private void OnEnter()
    {
        if (!IsWorking || Session == null)
            return;

        if (IsReadyToFinish)
        {
            FinishCurrent();
            grid.Confirm();
        }
        else
            Message = "아직 손질이 끝나지 않았습니다.";
    }

    // 통이 백업 냉장고로 들어가고 다음 재료로 넘어간다.
    private void FinishCurrent()
    {
        IngredientData done = Current;
        int wrongKeys = Session.WrongKeyCount;
        TypingVerdict verdict = Session.Submit();
        int units = rules.UnitsAfter(done, wrongKeys);

        // 가져올 때 백업 냉장고의 남은 자리만큼만 가져오므로 항상 들어간다.
        if (!Stock.TryAddBackup(done, units))
            Debug.LogError($"[손질] 백업 냉장고가 꽉 차 {done.DisplayName} 통을 넣지 못했습니다.", this);
        Combo.Record(verdict);
        Message = wrongKeys == 0
            ? $"{done.DisplayName} {units}장 → 백업 냉장고"
            : $"{done.DisplayName} {units}장 → 백업 냉장고 (틀린 키 {wrongKeys}번)";

        tray.RemoveAt(0);
        Session = null;
        suppliedTools.Clear();
        StartNext();
        IngredientFinished?.Invoke(verdict);
    }

    private void StartNext()
    {
        if (Session != null)
            return;
        if (tray.Count == 0)
            FillTray();
        if (Current != null)
            Session = new WorkSession(rules.BuildWorkOrder(Current), allowBackspace: false);
    }

    // 빈자리만큼, 백업이 적은 재료부터 자동으로 가져온다 (구현 중 결정 2026-12-15).
    private void FillTray()
    {
        int room = Mathf.Min(rules.CarryLimit, Stock.BackupSpace);
        SupplyWarning = "";
        while (tray.Count < room)
        {
            IngredientData next = FindLowestBackup();
            if (next == null || !Stock.TryTakeRaw(next))
                return;
            tray.Add(next);
        }
    }

    private IngredientData FindLowestBackup()
    {
        IngredientData lowest = null;
        int lowestCount = int.MaxValue;
        foreach (IngredientData ingredient in rules.Ingredients)
        {
            if (Stock.RawOf(ingredient) == 0 || !rules.NeedsPrep(ingredient))
                continue;
            PrepTool shortTool = ShortSupplyOf(ingredient);
            if (shortTool != null)
            {
                SupplyWarning = $"{shortTool.Supply.DisplayName} 부족 · {ingredient.DisplayName} 손질 불가";
                continue;
            }
            int count = Stock.BackupOf(ingredient) + CountInTray(ingredient);
            if (count >= lowestCount)
                continue;
            lowest = ingredient;
            lowestCount = count;
        }
        return lowest;
    }

    // 보조 재료(예: 마요)가 백업 냉장고에 넉넉한가. 가져온 재료가 쓸 양은 이미 맡아 둔 것으로 본다. (게임데이터 2.9)
    // 모자라면 그 재료는 가져오지 않는다. 직원도 같은 규칙을 쓴다.
    public bool CanSupply(IngredientData ingredient) => ShortSupplyOf(ingredient) == null;

    // 보조 재료가 모자란 도구. 넉넉하면 null.
    private PrepTool ShortSupplyOf(IngredientData ingredient)
    {
        foreach (PrepTool tool in rules.SupplyToolsOf(ingredient))
            if (Stock.BackupUnitsOf(tool.Supply) - ReservedOf(tool.Supply) < tool.SupplyUnits)
                return tool;
        return null;
    }

    // 직원은 손질을 시작할 때 보조 재료를 한꺼번에 쓴다.
    public void TakeSupplies(IngredientData ingredient)
    {
        foreach (PrepTool tool in rules.SupplyToolsOf(ingredient))
            Stock.TakeUnits(tool.Supply, tool.SupplyUnits);
    }

    // 가져온 재료가 앞으로 쓸 보조 재료의 양. 지금 재료에 이미 넣은 것은 뺀다.
    private int ReservedOf(IngredientData supply)
    {
        int total = 0;
        for (int i = 0; i < tray.Count; i++)
            foreach (PrepTool tool in rules.SupplyToolsOf(tray[i]))
                if (tool.Supply == supply && !(i == 0 && suppliedTools.Contains(tool)))
                    total += tool.SupplyUnits;
        return total;
    }

    private PrepTool ToolAt(Key key)
    {
        foreach (PrepTool tool in rules.Tools)
            if (tool.Key == key)
                return tool;
        return null;
    }

    // 처음 여는 9칸(QWE / ASD / ZXC, 빈칸 포함)과 도구가 있는 칸만 그린다. (기획서 4.5)
    private void RefreshGrid()
    {
        grid.ShowOnly(TypingKeyLayout.StartKeys.Concat(rules.Tools.Select(tool => tool.Key)).Distinct());
        foreach (Key key in TypingKeyLayout.AllKeys)
        {
            PrepTool tool = ToolAt(key);
            grid.SetCell(key, tool != null ? tool.DisplayName : "", tool != null);
        }
    }
}
