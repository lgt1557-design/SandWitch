using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;

// 직원을 뽑을 수 없는 까닭
public enum HiringBlock { None, Small, Full, Money }

// 성에 다녀온 결과. 성의 영수증이 보여 준다
public class CastleReturn
{
    public bool Won { get; }
    public int Fed { get; }    // 먹인 샌드위치
    public int Paid { get; }   // 받은 돈 (브론즈)

    public CastleReturn(bool won, int fed, int paid)
    {
        Won = won;
        Fed = fed;
        Paid = paid;
    }
}

// 가게의 하루: 시계를 흘리고, 받은 돈을 가게의 돈에 더하고, 영업이 끝나면 저장한다. 자면 오늘의 정산이 나오고, Enter로 넘기면 다음 날 아침이 된다.
// 시계는 걸어 다닐 수 있는 동안만 간다. 정산에서는 멈춘다. (Docs/가게_초안.md 8장)
// 샌드위치를 주면 평판이 쌓인다. 새 메뉴의 재료는 바로 나오고, 새 주문은 다음 날 문을 열 때 먼저 방법을 알려 준다.
// 영업 안의 일은 LunchRun이, 돈과 날짜는 ShopProgress가, 파일은 ShopSaveFile이 맡는다.
[DefaultExecutionOrder(20)]   // LunchRun이 첫날을 연 뒤에 듣는다
public class ShopDay : MonoBehaviour, IVillageClock, IEscWindow
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopLayout layout;
    [SerializeField] private TypingInput typingInput;
    [SerializeField, Min(0)] private int startingMoney = 0;
    [Tooltip("정산이 나온 뒤 이만큼은 Enter를 듣지 않는다. 다 찍히기 전에 넘기지 않게")]
    [SerializeField, Min(0f)] private float settleSeconds = 2.4f;   // TODO(임시)

    [Tooltip("켤 때 저장 파일이 잠겨 있으면 다시 열어 보는 횟수와 그 사이의 초. 백신 등이 잠깐 잡고 있을 때가 있다. 그동안 화면이 멈춘다")]
    [SerializeField, Min(0)] private int loadRetries = 4;           // TODO(임시)
    [SerializeField, Min(0f)] private float retrySeconds = 0.2f;    // TODO(임시)

    [Tooltip("가게에 두는 물건을 파는 곳들(마르타, 목수). 무엇을 파는지는 ItemShop에 있다")]
    [SerializeField] private ItemShop[] itemShops = Array.Empty<ItemShop>();

    [Header("직원")]
    [SerializeField] private ShopStaffRules staffRules;
    [Tooltip("서빙 직원이 서는 자리. 앞에서부터 쓴다")]
    [SerializeField] private StaffServer[] servers = Array.Empty<StaffServer>();
    [Tooltip("조리 직원이 서는 자리. 앞에서부터 쓴다")]
    [SerializeField] private StaffCook[] cooks = Array.Empty<StaffCook>();

    [Header("플레이어의 스킬")]
    [Tooltip("비어 있으면 스킬이 없고 수첩도 열리지 않는다 (메뉴 Sandwich > 손님과 화면을 씬에 넣기)")]
    [SerializeField] private ShopSkillRules skillRules;

    [Header("영주의 성")]
    [Tooltip("하인이 오는 날, 보수, 어려움. 비어 있으면 하인이 오지 않는다 (메뉴 Sandwich > 성의 하인을 씬에 넣기)")]
    [SerializeField] private CastleRules castle;
    [Tooltip("성의 라운드를 하는 씬")]
    [SerializeField] private string castleScene = "PlaytestMaking";
    [Tooltip("성의 영수증이 나온 뒤 이만큼은 Enter를 듣지 않는다(초). 다 찍히기 전에 넘기지 않게")]
    [SerializeField, Min(0f)] private float castleReceiptSeconds = 1.4f;   // TODO(임시)
    [Tooltip("새벽 3시가 넘어 하인에게 답하면 이만큼 뒤에 잠든다(초). 답한 뒤의 쪽지를 정산이 가리지 않게")]
    [SerializeField, Min(0f)] private float servantNoteSeconds = 4f;       // TODO(임시)

    [Header("새 주문의 안내")]
    [Tooltip("안내가 나온 뒤 이만큼은 Enter를 듣지 않는다. 읽기 전에 넘기지 않게")]
    [SerializeField, Min(0f)] private float guideSeconds = 0.8f;   // TODO(임시)

    [Header("이야기")]
    [Tooltip("어느 장면이 언제 나오나. 비어 있으면 장면이 없고 알림판이 처음부터 열려 있다 (메뉴 Sandwich > 이야기 장면을 씬에 넣기)")]
    [SerializeField] private TaleRules tales;

    private readonly Queue<ShopStep> guides = new Queue<ShopStep>();   // 만들기 전에 알려 줄 주문
    private Action afterGuides;   // 안내를 다 읽으면 할 일: 문을 열기, 이야기에서 만들어 주기
    private readonly WageClock wageClock = new WageClock();
    private ShopSaveFile file;
    private float readyAt;
    private float extraReputation;   // 오늘 쓰는 물건이 쌓이는 평판에 더하는 비율
    private float answeredAt = float.NegativeInfinity;   // 하인에게 답한 때
    private bool hasReceipt;   // 오늘 영업을 마쳤고 정산을 아직 안 봤다. 저장하지 않으므로, 껐다 켜면 정산 없이 잔다
    private bool stockMoved;   // 재료의 수가 바뀌었는데 아직 저장하지 않았다
    private bool sleepsLate;   // 정산을 넘기면 늦잠을 잔다
    private bool castlePaid;   // 성에서 받은 돈을 더했는데 아직 저장하지 못했다. 저장되면 쪽지를 지운다

    public event Action<ShopWorker, int> WagePaid;   // 직원에게 나간 시급. 돈이 없어서 못 준 직원은 알리지 않는다

    public ShopProgress Progress { get; private set; }
    public Weekday Today => Progress.Today;
    public int MinuteOfDay => (int)Progress.Minute;
    public float OversleptAt { get; private set; } = float.NegativeInfinity;   // 늦잠에서 깬 때(Time.time). 화면이 알린다
    public float MissedCastleAt { get; private set; } = float.NegativeInfinity;   // 저장하지 못해 성에 못 간 때(Time.time). 화면이 알린다
    public bool IsSettling { get; private set; }
    public ShopStep Guiding => guides.Count > 0 ? guides.Peek() : null;   // 지금 방법을 알려 주는 주문
    public int GuidesLeft => guides.Count;
    public bool OpensAfterGuides => !run.InTale;   // 안내를 다 읽으면 문을 연다. 아니면 이야기에서 하나를 만들어 준다
    public TaleRules Tales => tales;
    public Tale DueTale => tales == null || !CanSave || !(run.IsPreparing || run.IsEvening) ? null : tales.NextFor(Progress, run.IsEvening ? TaleTime.Evening : TaleTime.Morning);   // 지금 나올 이야기 장면. 없으면 null. 저장을 못 열어 임시로 연 가게에는 나오지 않는다
    public bool StaffIsOpen => tales == null || !CanSave || tales.StaffIsOpen(Progress);   // 직원을 뽑을 수 있다. 첫 직원을 소개받은 뒤다
    public CastleReturn CastleResult { get; private set; }   // 성에서 막 돌아와 영수증을 보는 중이다. 아니면 null
    public bool CanGoOn => (IsSettling || Guiding != null || CastleResult != null) && Time.time >= readyAt;
    public bool ServantIsHere => castle != null && CanSave && run.IsEvening && Progress.Castle.ServantComes(Progress.Day, castle.Schedule);   // 영주의 하인이 와서 답을 기다린다
    public int CastleReward => castle.Pay.For(true, Progress.Castle.BestDay);   // 지금 성에 가서 이기면 받는 돈 (브론즈)
    public bool IsInUse(ShopItem item) => Progress.IsInUse(item.Id);   // 산 날에는 아직 거짓이다
    public bool CanSave { get; private set; } = true;   // 거짓이면 켤 때 저장을 열지 못해서, 끌 때까지 아무것도 저장하지 않는다
    public bool SaveFailed { get; private set; }
    public string LoadNotice { get; private set; } = "";   // 저장을 읽다가 알릴 일의 번역표 이름. 없으면 빈 글

    private void Awake()
    {
        file = ShopSlots.FileOf(ShopSlots.Current);   // 시작 화면에서 고른 칸
        try
        {
            Progress = Load(out bool damaged);
            if (damaged)
                LoadNotice = Progress != null ? "shop.save.restored" : "shop.save.broken";
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // 다른 프로그램이 잡고 있거나 더 새 게임이 쓴 것일 뿐 깨진 것이 아니다. 멀쩡한 저장을 덮어쓰지 않게 이번에는 저장하지 않는다.
            Debug.LogWarning($"[가게] 저장을 열지 못함: {e.Message}");
            CanSave = false;
            LoadNotice = e is NewerSaveException ? "shop.save.newer" : "shop.save.locked";
        }
        bool loaded = Progress != null;
        Progress ??= new ShopProgress(startingMoney);
        if (Progress.Stock.IsEmpty)   // 첫날이거나, 재료 준비가 생기기 전의 저장
            foreach (IngredientData item in run.Rules.GoodsAt(Progress.Reputation).Items)
                Progress.Stock.Add(item, run.Rules.FirstChunks, run.Rules.FirstSlices);
        Progress.Stock.Changed += MarkStock;
        ReturnFromCastle(loaded);
        StartDay();
        if (castlePaid)
            Save();
    }

    // 성에서 돌아왔으면 쪽지를 돈으로 바꾼다. loaded: 저장을 읽었다. 못 읽어서 임시로 연 새 가게에는 더하지 않는다
    private void ReturnFromCastle(bool loaded)
    {
        CastleVisit visit = CastleVisit.Now;
        if (visit == null)
            return;
        int paid = 0;
        castlePaid = loaded && castle != null && visit.TryPay(ShopSlots.Current, Progress, castle.Pay, castle.Schedule, castle.ReturnMinute, out paid);
        if (castlePaid)
        {
            CastleResult = new CastleReturn(visit.Won, visit.SandwichesFed, paid);
            Debug.Log($"[성] 돌아옴: {(visit.Won ? "이김" : "짐")}, 이긴 라운드 {visit.RoundsWon}, 먹인 샌드위치 {visit.SandwichesFed}, 받은 돈 {paid}브론즈");
        }
        else
        {
            Debug.LogWarning($"[성] 돈을 더하지 않음: 저장을 읽음 {loaded}, 끝난 방문 {visit.IsOver}, 떠난 칸 {visit.Slot}과 날 {visit.Day}, 지금 칸 {ShopSlots.Current}과 날 {Progress.Day}");
            CastleVisit.Discard();
        }
    }

    // 하인의 초대에 답한다 (CastleServant). 받아들이면 자고 일어난 아침에 떠난다
    public void AnswerServant(bool accept)
    {
        if (!ServantIsHere)
            return;
        if (accept)
            Progress.Castle.Accept(Progress.Day);
        else
            Progress.Castle.Refuse(Progress.Day, castle.Schedule);
        answeredAt = Time.time;
        Save();
    }

    // 성에 가기로 한 날의 아침이면 떠난다. 성에서 하다가 끄고 다시 켠 아침에도 다시 떠난다. 떠나지 못하면 오늘은 보통 날이고, 하인이 저녁에 다시 온다
    private void LeaveIfPromised()
    {
        int tripDay = Progress.Castle.TripDay;
        if (tripDay == 0 || tripDay > Progress.Day || tripDay == Progress.Day && TryLeaveForCastle())
            return;
        if (SaveFailed)
            MissedCastleAt = Time.time;
        Progress.Castle.Miss();
        Save();
    }

    // 성으로 떠난다. 문을 열기 전에만 떠날 수 있고, 하루를 다 쓴다. 저장하지 못하면 돌아올 가게가 없으므로 떠나지 않고 false.
    // 에디터의 시험 메뉴(CastleVisitCheck)도 부른다.
    public bool TryLeaveForCastle()
    {
        if (castle == null || !run.IsPreparing || run.HandsBusy)
            return false;
        Save();
        if (SaveFailed)
            return false;
        // 주문서 읽는 법(Basics)은 가게를 하는 사람이면 모두 안다
        IEnumerable<string> known = run.OpenOrders.Where(order => Progress.Knows(order.Id)).Select(order => PlaytestRun.LessonOf(order.Stage)).Append(PlaytestGuide.Basics).Select(guide => guide.ToString());
        CastleVisit.Leave(ShopSlots.Current, Progress.Day, run.Open, run.Rules.Orders.Bins, castle.HardnessAfter(Progress.Castle.WonLast), Progress.Castle, known);
        SceneCurtain.Go(castleScene, 0f);
        return true;
    }

    // 다른 프로그램이 파일을 잡고 있으면 잠깐씩 쉬며 다시 열어 본다. 끝까지 안 되면 그 오류를 그대로 낸다.
    private ShopProgress Load(out bool damaged)
    {
        for (int left = loadRetries; ; left--)
        {
            try
            {
                return file.Load(out damaged);
            }
            catch (Exception e) when (left > 0 && (e is IOException || e is UnauthorizedAccessException) && !(e is NewerSaveException))
            {
                Thread.Sleep((int)(retrySeconds * 1000f));
            }
        }
    }

    private void StartDay()
    {
        List<ShopItem> inUse = itemShops.SelectMany(shop => shop.Items).Where(IsInUse).ToList();
        layout.SetSize(inUse.Sum(item => item.Wider));
        layout.SetMended(inUse.Aggregate(ShopPart.None, (mended, item) => mended | item.Repairs));
        extraReputation = inUse.Sum(item => item.ExtraReputation);
        run.SetDay(Progress.Stock, inUse.Sum(item => item.ExtraTip), inUse.Where(item => item.ImprovesShop).Sum(item => item.ExtraTip), run.Rules.FirstTables + inUse.Sum(item => item.Tables), run.Rules.GoodsAt(Progress.Reputation));
        Progress.Staff.GiveTraits(staffRules);
        Progress.Staff.DrawApplicants(Progress.Day, layout.Now, staffRules);
        PlaceStaff();
    }

    // 가게를 연다. 처음 들어오는 주문이 있으면 방법부터 알려 준다.
    public void OpenShop()
    {
        SaveIfClosed();   // 영업하다가 끄면 문을 연 바로 이때로 돌아온다
        TeachThen(run.OpenOrders, StartTrading);
    }

    // 이야기에서 손님 하나에게 만들어 준다 (TaleStage). 만드는 방법을 처음 배우는 때라 안내부터 보여 준다. 문을 열 때는 다시 나오지 않는다
    public void StartTreat() => TeachThen(run.OpenOrders.Take(1), run.StartTreat);

    // 아직 모르는 주문의 방법을 알려 준 다음에 then을 한다
    private void TeachThen(IEnumerable<ShopStep> orders, Action then)
    {
        foreach (ShopStep order in orders.Where(order => !Progress.Knows(order.Id)))
            guides.Enqueue(order);
        afterGuides = then;
        if (Guiding == null)
        {
            then();
            return;
        }
        run.StopWorking();
        readyAt = Time.time + guideSeconds;
    }

    // 이야기 장면이 끝났다 (TaleStage). 건너뛰었어도 같다
    public void FinishTale(Tale tale)
    {
        Progress.See(tale.Id);
        if (tale.Gift == TaleGift.FirstStaff && Progress.Staff.FreeSlots(tales.FirstStaff.Job, layout.Now, staffRules) > 0)
        {
            ShopWorker friend = tales.FirstStaff.Copy();
            if (!staffRules.HasTraits(friend))
                staffRules.GiveTraits(friend);
            Progress.Staff.Welcome(friend);
            Progress.Learn(ShopTodo.IdOf(TodoStep.Hire));   // 직접 뽑은 것이 아니라서 쪽지에 해 본 일로 줄을 긋지 않는다
        }
        run.EndTale();
        Save();
    }

    // 안내 한 장을 읽었다. 알게 된 것은 영업이 끝날 때 함께 저장된다: 영업하다가 끄면 다시 알려 준다.
    private void FinishGuide()
    {
        Progress.Learn(guides.Dequeue().Id);
        readyAt = Time.time + guideSeconds;
        if (Guiding == null)
            afterGuides();
    }

    // 직원이 일하는 날에는 심심하지 않게 포장 손님이 더 빨리 온다
    private void StartTrading()
    {
        PlaceStaff();
        foreach (StaffServer server in servers)
            server.Come();
        foreach (StaffCook cook in cooks)
            cook.Come();
        WatchStaff();
        wageClock.Open(Progress.Minute);
        run.OpenShop(cooks.Any(cook => cook.Assigned != null) || servers.Any(server => server.Assigned != null) ? staffRules.TakeoutAfter : run.Rules.TakeoutAfter);
    }

    // 직원이 오는 중인지, 만드는 직원이 있는지를 LunchRun에 알린다. 영업 중에 재료 준비로 바꾸면 만드는 직원이 없을 수 있다
    private void WatchStaff()
    {
        run.StaffComing = servers.Any(server => server.IsComing) || cooks.Any(cook => cook.IsComing);
        run.HasCook = cooks.Any(cook => cook.Assigned != null && !cook.Assigned.Preps);
    }

    // 오늘 일할 직원을 자리마다 정한다. 문을 열어야 걸어 들어온다
    private void PlaceStaff()
    {
        ShopWorker Hired(ShopJob job, int number) => Progress.Staff.Workers.Where(worker => worker.Job == job).ElementAtOrDefault(number);
        for (int i = 0; i < servers.Length; i++)
            servers[i].Assign(Hired(ShopJob.Server, i));
        for (int i = 0; i < cooks.Length; i++)
            cooks[i].Assign(Hired(ShopJob.Cook, i));
        WatchStaff();
    }

    private void Start()
    {
        run.Paid += Earn;
        run.Closed += Settle;
        typingInput.EnterPressed += OnEnter;
        if (CastleResult != null)
        {
            run.StopWorking();   // 영수증을 넘기면 저녁이다
            readyAt = Time.time + castleReceiptSeconds;
        }
        else if (Progress.HasTraded)   // 영업을 마치고 껐던 날. 다시 켜도 또 열 수 없다
            run.StartEvening();
        else
            LeaveIfPromised();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (CastleResult != null && Time.timeScale > 0f && keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            OnEnter();   // 성의 영수증은 Space로도 넘긴다
        WatchStaff();
        if (!run.IsWorking || run.IsTreating)
            return;
        Progress.Pass(Time.deltaTime * run.Rules.MinutesPerSecond);
        if (run.IsDoorOpen)   // 문을 닫은 뒤에는 앉은 손님을 받는 동안에도 시급이 나가지 않는다
            PayWages();
        if (Progress.Minute < VillageDay.End)
            return;
        if (run.IsOpen)
            run.CloseDoor();   // 앉은 손님까지 받은 뒤에 잠든다
        else if (!run.HandsBusy && !ServantIsHere && Time.time >= answeredAt + servantNoteSeconds)
            GoToBed(true);   // 하인이 와 있으면 답을 들은 뒤에 잠든다. 침대에서는 답하지 않고도 잘 수 있다 (사용자, 2026-12-31)
    }

    // 재료 하나를 썰어도 수는 여러 번 바뀐다. 파일은 프레임의 끝에 한 번만 쓴다.
    private void LateUpdate()
    {
        if (stockMoved)
            SaveIfClosed();
        stockMoved = false;
    }

    private void MarkStock() => stockMoved = true;

    // 문을 연 때부터 한 시간이 찰 때마다 시급을 준다. 돈은 영업이 끝날 때 함께 저장된다: 하다가 끄면 나가지 않은 것이 된다
    private void PayWages()
    {
        for (int hours = wageClock.HoursUntil(Progress.Minute); hours > 0; hours--)
            foreach (ShopWorker worker in Progress.Staff.Workers)
            {
                int paid = Progress.PayWage(worker, staffRules);
                run.Ledger.PayWages(paid);
                if (paid > 0)
                    WagePaid?.Invoke(worker, paid);
            }
    }

    // 일하는 직원이 서 있는 곳. 몸이 없으면 null
    public Vector3? FeetOf(ShopWorker worker)
    {
        StaffServer server = Array.Find(servers, each => each.Worker == worker);
        if (server != null)
            return server.Feet;
        StaffCook cook = Array.Find(cooks, each => each.Worker == worker);
        return cook != null ? cook.Feet : (Vector3?)null;
    }

    // 가게를 떠난다: 시작 화면으로 가거나 게임을 끈다. 걸어 다닌 시각도 남게 저장한다.
    // 안내를 읽는 중이면 문을 열 때 저장한 것을 그대로 둔다. 그래야 다음에 안내를 처음부터 다시 보여 준다.
    private void OnDestroy()
    {
        if (Guiding == null)
            SaveIfClosed();
        Progress.Stock.Changed -= MarkStock;
        if (run != null)
        {
            run.Paid -= Earn;
            run.Closed -= Settle;
        }
        if (typingInput != null)
            typingInput.EnterPressed -= OnEnter;
    }

    // 받은 돈은 바로 가게의 돈이 된다. 영업 중에도 그 돈으로 재료를 살 수 있게.
    private void Earn(LunchGuest guest, int paid)
    {
        Progress.Earn(paid);
        if (guest.IsBread)
            return;
        float right = guest.Right * (guest.IsTakeout ? run.Rules.TakeoutRate : 1f);
        float skilled = SkillOf(ShopSkill.Fame);
        int gained = run.Rules.ReputationFor(right, extraReputation + skilled);
        Progress.GainReputation(gained);
        run.Ledger.AddReputation(gained, gained - run.Rules.ReputationFor(right, skilled));   // 평판을 더하는 물건은 고치기뿐이다
        OpenGoods open = run.Rules.GoodsAt(Progress.Reputation);
        if (open.StepCount > run.Open.StepCount)
            run.SetOpen(open);
    }

    // 지금 내가 사는 값. 스킬이 깎아 준다
    public int ChunkPriceOf(IngredientData item) => run.Rules.ChunkPriceOf(item, SkillOf(ShopSkill.Shopping));

    // 담아 둔 재료 덩어리를 한꺼번에 산다. 돈이 모자라면 아무것도 바꾸지 않고 false.
    public bool TryBuyChunks(ShoppingCart cart) => cart.TryBuy(Progress, ChunkPriceOf);

    // 가게에 두는 물건을 산다. 다음 날부터 쓴다. 돈이 모자라면 아무것도 바꾸지 않고 false.
    public bool TryBuyItem(ShopItem item)
    {
        if (!Progress.TryBuy(item.Id, item.Price))
            return false;
        SaveIfClosed();
        return true;
    }

    public ShopSkillRules SkillRules => skillRules;

    // 아직 쓰지 않은 스킬 포인트. 평판의 단계가 하나 열릴 때마다 하나씩 는다
    public int SkillPoints => skillRules == null ? 0 : skillRules.PointsLeft(run.Rules.StepsBetween(0, Progress.Reputation).Count(), Progress.Skills);

    // 스킬이 지금 주는 값. 올린 것은 바로 듣는다
    public float SkillOf(ShopSkill kind) => skillRules == null ? 0f : skillRules.AmountOf(kind, Progress.Skills);

    // 포인트 하나로 스킬을 한 단계 올린다. 포인트가 없거나 끝까지 올렸으면 아무것도 바꾸지 않고 false. 영업 중에 올린 것은 번 돈처럼 영업이 끝날 때 저장된다
    public bool TryRaiseSkill(ShopSkillData skill)
    {
        if (SkillPoints == 0 || skillRules.LevelOf(skill, Progress.Skills) >= skill.MaxLevel)
            return false;
        Progress.Skills.Raise(skill.Id);
        SaveIfClosed();
        return true;
    }

    // 이 일에 둘 수 있는 직원의 수. 가게의 크기를 따른다
    public int StaffSlotsOf(ShopJob job) => staffRules.SlotsAt(job, layout.Now);
    public bool CanHireSomeone => Progress.Staff.Applicants.Any(applicant => BlockOf(applicant) == HiringBlock.None);   // 자리도 돈도 있다

    // 이 지원자를 지금 뽑을 수 없는 까닭. 뽑을 수 있으면 None
    public HiringBlock BlockOf(ShopWorker applicant)
    {
        if (StaffSlotsOf(applicant.Job) == 0)
            return HiringBlock.Small;
        if (Progress.Staff.FreeSlots(applicant.Job, layout.Now, staffRules) == 0)
            return HiringBlock.Full;
        return Progress.Money < staffRules.FeeOf(applicant) ? HiringBlock.Money : HiringBlock.None;
    }

    // 지금 내보내면 오늘까지는 일한다. 앉은 손님을 받는 동안도 영업 중이다. 뽑은 사람은 언제나 내일부터 일한다
    public bool FiresAfterToday => run.IsOpen;

    // 계약금을 내고 뽑는다. 언제 뽑았든 내일부터 일한다 (사용자, 2026-12-31)
    public bool TryHire(ShopWorker applicant)
    {
        if (BlockOf(applicant) != HiringBlock.None || !Progress.TryHire(applicant, layout.Now, staffRules))
            return false;
        AfterStaffChange();
        return true;
    }

    // 내보낸다. 영업 중이면 오늘까지는 일한다. 계약금은 돌려받지 못한다
    public bool TryFire(ShopWorker worker)
    {
        if (!Progress.Staff.Fire(worker, FiresAfterToday))
            return false;
        AfterStaffChange();
        return true;
    }

    // 영업 중에는 일하는 직원이 그대로이고 저장도 하지 않는다: 하다가 끄면 계약금까지 문을 연 때로 돌아간다
    private void AfterStaffChange()
    {
        if (run.IsOpen)
            return;
        if (run.IsPreparing)   // 저녁에는 걸어 나가는 직원을 그대로 둔다. 자리는 아침에 다시 정한다
            PlaceStaff();
        Save();
    }

    // 영업 전후에 사고 썬 것은 그 프레임 안에 저장한다. 영업 중의 것은 영업이 끝날 때 저장한다: 하다가 끄면 문을 열기 전으로 돌아간다.
    // 이야기 장면도 끝날 때 저장한다: 보다가 끄면 장면을 처음부터 다시 본다.
    private void SaveIfClosed()
    {
        if (!run.IsOpen && !run.InTale)
            Save();
    }

    // 마지막 손님이 나갔다. 저장한다. 시급은 문을 연 동안 이미 주었다. 정산은 잘 때 보여 준다 (사용자, 2026-12-30)
    private void Settle()
    {
        foreach (StaffServer server in servers)   // 걸어 나가는 동안에도 하루는 그대로 넘어간다. 잠들면 남은 길은 건너뛴다
            server.GoHome();
        foreach (StaffCook cook in cooks)
            cook.GoHome();
        Progress.FinishTrading();   // 번 돈은 받을 때마다 더했다
        Progress.Castle.RecordDay(run.Ledger.Earned);
        hasReceipt = true;
        Save();
        run.StartEvening();
    }

    // 정산과 성의 영수증, 새 주문의 안내도 Esc로 넘긴다. Enter와 같은 일이다
    bool IEscWindow.IsOpen => IsSettling || CastleResult != null || Guiding != null;
    void IEscWindow.Close() => OnEnter();

    private void OnEnter()
    {
        if (!CanGoOn)
            return;
        if (Guiding != null)
        {
            FinishGuide();
            return;
        }
        if (CastleResult != null)
        {
            CastleResult = null;
            run.StartEvening();
            return;
        }
        IsSettling = false;
        StartNextDay(sleepsLate);
    }

    public bool HasReceipt => hasReceipt;   // 자기 전에 볼 정산이 있다

    // 잠자리에 들었다 (ShopBed).
    public void Sleep() => GoToBed(false);

    // 오늘 영업했으면 정산을 먼저 본다. late: 새벽 3시까지 자지 않았다
    private void GoToBed(bool late)
    {
        if (!hasReceipt)
        {
            StartNextDay(late);
            return;
        }
        hasReceipt = false;
        sleepsLate = late;
        IsSettling = true;
        readyAt = Time.time + settleSeconds;
        run.StopWorking();
    }

    // late: 새벽 3시까지 자지 않아서 늦게 일어난다
    private void StartNextDay(bool late)
    {
        Progress.StartNextDay(late ? run.Rules.LateWakeMinute : VillageDay.Start);
        if (late)
            OversleptAt = Time.time;
        ClearNotice();
        StartDay();
        run.StartMorning();
        Save();
        LeaveIfPromised();
    }

    // 저장하지 않는다는 알림은 지우지 않는다
    private void ClearNotice()
    {
        if (CanSave)
            LoadNotice = "";
    }

    private void Save()
    {
        stockMoved = false;
        string error = "";
        SaveFailed = !CanSave || !file.TrySave(Progress, out error);
        if (SaveFailed)
            Debug.LogWarning($"[가게] 저장하지 못함: {error}");
        else if (castlePaid)
        {
            castlePaid = false;
            CastleVisit.Discard();
        }
    }
}
