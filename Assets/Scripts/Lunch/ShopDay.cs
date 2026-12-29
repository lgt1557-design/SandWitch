using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게의 하루: 받은 돈을 가게의 돈에 더하고, 영업이 끝나면 저장하고, 상점을 열고, 다음 날 아침으로 넘어간다. Enter로 넘어가고 Space로 산다.
// 영업 안의 일은 LunchRun이, 돈과 날짜는 ShopProgress가, 파일은 ShopSaveFile이 맡는다.
[DefaultExecutionOrder(20)]   // LunchRun이 첫날을 연 뒤에 듣는다
public class ShopDay : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private TypingInput typingInput;
    [SerializeField, Min(0)] private int startingMoney = 0;
    [Tooltip("영업이 끝난 뒤 이만큼은 Enter를 듣지 않는다. 마지막 샌드위치를 내던 손이 정산을 넘기지 않게")]
    [SerializeField, Min(0f)] private float settleSeconds = 3.6f;   // TODO(임시)

    [Header("상점")]
    [Tooltip("파는 물건. 앞에 있는 것부터 산다")]
    [SerializeField] private List<ShopItem> items = new List<ShopItem>();
    [Tooltip("상점이 열린 뒤 이만큼은 Enter를 듣지 않는다. 두 번 누른 Enter로 상점을 지나치지 않게")]
    [SerializeField, Min(0f)] private float shopSeconds = 0.5f;   // TODO(임시)

    private ShopSaveFile file;
    private InputAction buyAction;
    private bool canSave = true;
    private float readyAt;
    private List<ShopItem> inUse = new List<ShopItem>();   // 아침에 가지고 있던 물건. 저녁에 산 것은 다음 날부터 쓴다

    public ShopProgress Progress { get; private set; }
    public int ShownDay { get; private set; }       // 지금 영업 중이거나 정산 중인 날
    public bool IsSettling { get; private set; }
    public bool IsShopping { get; private set; }
    public bool CanGoOn => (IsSettling || IsShopping) && Time.time >= readyAt;
    public IReadOnlyList<ShopItem> Items => items;
    public ShopItem NextToBuy => items.Find(item => !Progress.Owns(item.Id));
    public bool HasShop => NextToBuy != null;   // 다 샀으면 상점을 열지 않는다
    public bool IsInUse(ShopItem item) => inUse.Contains(item);
    public bool SaveFailed { get; private set; }
    public string LoadNotice { get; private set; } = "";   // 저장을 읽다가 알릴 일의 번역표 이름. 없으면 빈 글

    public event Action<ShopItem> Bought;
    public event Action<ShopItem> BuyRefused;   // 돈이 모자란다

    private void Awake()
    {
        buyAction = new InputAction("ShopBuy", InputActionType.Button, "<Keyboard>/space");
        buyAction.performed += _ => OnBuy();
        file = new ShopSaveFile(Path.Combine(Application.persistentDataPath, "Shop"));
        try
        {
            Progress = file.Load(out bool damaged);
            if (damaged)
                LoadNotice = Progress != null ? "shop.save.restored" : "shop.save.broken";
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // 다른 프로그램이 잡고 있을 뿐 깨진 것이 아니다. 멀쩡한 저장을 덮어쓰지 않게 이번에는 저장하지 않는다.
            Debug.LogWarning($"[가게] 저장을 열지 못함: {e.Message}");
            canSave = false;
            LoadNotice = "shop.save.locked";
        }
        Progress ??= new ShopProgress(startingMoney);
        if (Progress.Stock.IsEmpty)   // 첫날이거나, 재료 준비가 생기기 전의 저장
            foreach (IngredientData item in run.Rules.Level.MeatBins.Concat(run.Rules.Level.VegetableBins))
                Progress.Stock.Add(item, run.Rules.FirstChunks, run.Rules.FirstSlices);
        Progress.Stock.Changed += SaveMorning;
        StartDay();
    }

    private void OnEnable() => buyAction.Enable();
    private void OnDisable() => buyAction.Disable();

    private void StartDay()
    {
        ShownDay = Progress.Day;
        inUse = items.Where(item => Progress.Owns(item.Id)).ToList();
        run.SetDay(Progress.Stock, inUse.Sum(item => item.ExtraTip));
    }

    private void Start()
    {
        run.Paid += Earn;
        run.Closed += Settle;
        typingInput.EnterPressed += OnEnter;
    }

    private void OnDestroy()
    {
        buyAction.Dispose();
        Progress.Stock.Changed -= SaveMorning;
        if (run != null)
        {
            run.Paid -= Earn;
            run.Closed -= Settle;
        }
        if (typingInput != null)
            typingInput.EnterPressed -= OnEnter;
    }

    // 받은 돈은 바로 가게의 돈이 된다. 영업 중에도 그 돈으로 재료를 살 수 있게.
    private void Earn(LunchGuest guest, int paid) => Progress.Earn(paid);

    // 재료 덩어리 하나를 산다. 돈이 모자라면 아무것도 바꾸지 않고 false.
    public bool TryBuyChunk(IngredientData item)
    {
        if (!Progress.TrySpend(run.Rules.ChunkPriceOf(item)))
            return false;
        Progress.Stock.Add(item, 1, 0);
        return true;
    }

    // 문을 열기 전에 사고 썬 것은 바로 저장한다. 영업 중의 것은 정산 때 저장한다: 하다가 끄면 문을 열기 전으로 돌아간다.
    private void SaveMorning()
    {
        if (run.IsPreparing)
            Save();
    }

    private void Settle()
    {
        Progress.FinishDay(0);   // 번 돈은 받을 때마다 더했다
        IsSettling = true;
        readyAt = Time.time + settleSeconds;
        Save();
    }

    private void OnEnter()
    {
        if (!CanGoOn)
            return;
        if (IsSettling && HasShop)
        {
            IsSettling = false;
            IsShopping = true;
            readyAt = Time.time + shopSeconds;
            return;
        }
        IsSettling = IsShopping = false;
        LoadNotice = "";
        StartDay();
        run.StartMorning();
    }

    private void OnBuy()
    {
        ShopItem item = NextToBuy;
        if (!IsShopping || item == null)
            return;
        if (!Progress.TryBuy(item.Id, item.Price))
        {
            BuyRefused?.Invoke(item);
            return;
        }
        Save();
        Bought?.Invoke(item);
    }

    private void Save()
    {
        string error = "";
        SaveFailed = !canSave || !file.TrySave(Progress, out error);
        if (SaveFailed)
            Debug.LogWarning($"[가게] 저장하지 못함: {error}");
    }
}
