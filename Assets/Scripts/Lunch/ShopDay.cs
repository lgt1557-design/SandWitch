using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게의 하루: 시계를 흘리고, 받은 돈을 가게의 돈에 더하고, 영업이 끝나면 저장하고 상점을 연다. 자면 다음 날 아침이 된다. Enter로 넘어가고 Space로 산다.
// 시계는 걸어 다닐 수 있는 동안만 간다. 정산과 상점에서는 멈춘다. (Docs/가게_초안.md 8장)
// 번 돈으로 새 주문이 열리면, 다음 날 문을 열 때 먼저 방법을 알려 준다.
// 영업 안의 일은 LunchRun이, 돈과 날짜는 ShopProgress가, 파일은 ShopSaveFile이 맡는다.
[DefaultExecutionOrder(20)]   // LunchRun이 첫날을 연 뒤에 듣는다
public class ShopDay : MonoBehaviour, IVillageClock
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

    [Header("새 주문의 안내")]
    [Tooltip("안내가 나온 뒤 이만큼은 Enter를 듣지 않는다. 읽기 전에 넘기지 않게")]
    [SerializeField, Min(0f)] private float guideSeconds = 0.8f;   // TODO(임시)

    private readonly Queue<OrderUnlock> guides = new Queue<OrderUnlock>();   // 문을 열기 전에 알려 줄 주문
    private ShopSaveFile file;
    private InputAction buyAction;
    private bool canSave = true;
    private float readyAt;
    private List<ShopItem> inUse = new List<ShopItem>();   // 아침에 가지고 있던 물건. 저녁에 산 것은 다음 날부터 쓴다

    public ShopProgress Progress { get; private set; }
    public Weekday Today => Progress.Today;
    public int MinuteOfDay => (int)Progress.Minute;
    public float OversleptAt { get; private set; } = float.NegativeInfinity;   // 늦잠에서 깬 때(Time.time). 화면이 알린다
    public bool IsSettling { get; private set; }
    public bool IsShopping { get; private set; }
    public OrderUnlock Guiding => guides.Count > 0 ? guides.Peek() : null;   // 지금 방법을 알려 주는 주문
    public int GuidesLeft => guides.Count;
    public bool CanGoOn => (IsSettling || IsShopping || Guiding != null) && Time.time >= readyAt;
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
        Progress.Stock.Changed += SaveStock;
        StartDay();
    }

    private void OnEnable() => buyAction.Enable();
    private void OnDisable() => buyAction.Disable();

    private void StartDay()
    {
        inUse = items.Where(item => Progress.Owns(item.Id)).ToList();
        run.SetDay(Progress.Stock, inUse.Sum(item => item.ExtraTip), run.Rules.UnlockedBy(Progress.TotalEarned).ToList());
    }

    // 가게를 연다. 처음 들어오는 주문이 있으면 방법부터 알려 준다.
    public void OpenShop()
    {
        foreach (OrderUnlock unlock in run.OpenOrders.Where(unlock => !Progress.Knows(unlock.Id)))
            guides.Enqueue(unlock);
        if (Guiding == null)
        {
            run.OpenShop();
            return;
        }
        run.StopPreparing();
        readyAt = Time.time + guideSeconds;
    }

    // 안내 한 장을 읽었다. 알게 된 것은 정산 때 함께 저장된다: 영업하다가 끄면 다시 알려 준다.
    private void FinishGuide()
    {
        Progress.Learn(guides.Dequeue().Id);
        readyAt = Time.time + guideSeconds;
        if (Guiding == null)
            run.OpenShop();
    }

    private void Start()
    {
        run.Paid += Earn;
        run.Closed += Settle;
        typingInput.EnterPressed += OnEnter;
        if (Progress.HasTraded)   // 정산까지 마치고 껐던 날. 다시 켜도 또 열 수 없다
            run.StartEvening();
    }

    private void Update()
    {
        if (!run.IsWorking)
            return;
        Progress.Pass(Time.deltaTime * run.Rules.MinutesPerSecond);
        if (Progress.Minute < VillageDay.End)
            return;
        if (run.IsOpen)
            run.CloseDoor();   // 앉은 손님까지 받고 정산한 뒤에 잠든다
        else if (!run.HandsBusy)
            StartNextDay(true);
    }

    private void OnDestroy()
    {
        buyAction.Dispose();
        Progress.Stock.Changed -= SaveStock;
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

    // 영업 전후에 사고 썬 것은 바로 저장한다. 영업 중의 것은 정산 때 저장한다: 하다가 끄면 문을 열기 전으로 돌아간다.
    private void SaveStock()
    {
        if (!run.IsOpen)
            Save();
    }

    private void Settle()
    {
        Progress.FinishTrading();   // 번 돈은 받을 때마다 더했다
        IsSettling = true;
        readyAt = Time.time + settleSeconds;
        Save();
    }

    private void OnEnter()
    {
        if (!CanGoOn)
            return;
        if (Guiding != null)
        {
            FinishGuide();
            return;
        }
        if (IsSettling && HasShop)
        {
            IsSettling = false;
            IsShopping = true;
            readyAt = Time.time + shopSeconds;
            return;
        }
        IsSettling = IsShopping = false;
        LoadNotice = "";
        if (Progress.Minute >= VillageDay.End)
            StartNextDay(true);
        else
            run.StartEvening();
    }

    // 잠자리에 들었다 (ShopBed).
    public void Sleep() => StartNextDay(false);

    // late: 새벽 3시까지 자지 않아서 늦게 일어난다
    private void StartNextDay(bool late)
    {
        Progress.StartNextDay(late ? run.Rules.LateWakeMinute : VillageDay.Start);
        if (late)
            OversleptAt = Time.time;
        LoadNotice = "";
        StartDay();
        run.StartMorning();
        Save();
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
