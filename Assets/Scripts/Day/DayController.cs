using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 하루를 진행하는 사람: Day(흐름)의 시간을 흘리고, 손님이 오면 매장에 들여보내고, 손님이 주문하면 제조 라인에 넣고,
// 결과를 장부(DayLedger)에 적고, 밤이 되면 전투 씬을 불러왔다가 끝나면 닫는다.
// 제조와 전투의 규칙은 모른다. 각자(MakingLine, BattleController)가 한다.
public class DayController : MonoBehaviour
{
    [SerializeField] private DayRules rules;
    [SerializeField] private MakingLine line;
    [SerializeField] private ShopController shop;
    [SerializeField] private KitchenStock stock;
    [SerializeField] private CustomerFloor customers;
    [SerializeField] private MakingController making;
    [SerializeField] private PrepController prep;
    [SerializeField] private SupplyController supply;
    [SerializeField] private StaffManager staff;
    [Tooltip("이야기(대화·컷신·영상) 중에는 하루가 멈춘다. 시간대가 바뀔 때와 밤에 이겼을 때 알려 준다")]
    [SerializeField] private StoryDirector story;
    [Tooltip("설정창이 열린 동안에도 하루가 멈춘다 (이야기 중과 같다)")]
    [SerializeField] private DaySettingsWindow settings;
    [Tooltip("낮에만 움직이는 것들 (매장, 손님, 조리하는 손, 직원, 제조 라인, 제조 화면). 마감 화면과 밤에는 멈춘다")]
    [SerializeField] private Behaviour[] makingParts;
    [Tooltip("실시간 음악(기획서 4.16). 가게에서 일하는 시간(준비 ~ 마감 주문 처리)에만 틀고, 이야기 장면 중에는 끈다. 비우면 음악 없음")]
    [SerializeField] private TypingMusic music;
    [SerializeField] private Camera dayCamera;
    [Tooltip("낮의 귀(소리를 듣는 곳). 밤 전투 씬은 자기 귀를 가져오므로 밤에는 끈다. 귀가 둘이면 Unity가 경고한다")]
    [SerializeField] private AudioListener dayListener;
    [Tooltip("낮의 마우스 입력(EventSystem). 밤 전투 씬은 자기 것을 가져오므로 밤에는 끈다. 둘이면 Unity가 경고한다")]
    [SerializeField] private GameObject dayMouseInput;
    [Tooltip("화면이 바뀐 직후 Enter를 무시하는 시간. 타이핑하던 Enter로 화면을 넘기지 않게 한다")]
    [SerializeField, Min(0f)] private float enterGuardSeconds = 0.5f;

    private InputAction enterAction;
    private InputAction skipAction;
    private float phaseStartedAt;
    private bool nightEnding;
    private int morningMoney;   // 오늘 아침의 보유 금액
    private readonly List<Sandwich> hopeless = new List<Sandwich>();
    private readonly List<(Sandwich sandwich, IngredientData side)> sideless = new List<(Sandwich sandwich, IngredientData side)>();

    public int DayNumber { get; private set; }
    public int Money => morningMoney + Ledger.NetProfit;   // 지금 보유 금액. 마이너스가 될 수 있다 (기획서 4.4 돈 규칙)
    public Day Day { get; private set; }
    public DayLedger Ledger { get; private set; }
    public DayRules Rules => rules;
    public KitchenStock Stock => stock;
    public BattleOutcome? NightOutcome { get; private set; }
    public int ReviewPage { get; private set; }

    // 준비 시간에 Enter로 가게를 일찍 열 수 있는가. 구역 안에서 작업하던 Enter로 열리지 않게 한다.
    public bool CanOpenEarly => Day.Phase == DayPhase.Prep && IsWalking;
    public bool IsWalking => shop.CurrentZone == null;   // 구역에 들어가지 않고 매장을 걸어 다니는 중

    // 하루가 멈춘 동안: 이야기 장면 또는 설정창. 시계, 손님, 직원, 매장이 모두 멈춘다.
    private bool IsPaused => story.IsBusy || (settings != null && settings.IsOpen);

    public const int ReviewsPerPage = 10;
    public int ReviewPageCount => Mathf.Max(1, Mathf.CeilToInt((float)Ledger.Results.Count / ReviewsPerPage));

    private void Awake()
    {
        enterAction = new InputAction("DayEnter", InputActionType.Button);
        enterAction.AddBinding("<Keyboard>/enter");
        enterAction.AddBinding("<Keyboard>/numpadEnter");
        enterAction.performed += _ => OnEnter();

        // TODO(임시): F6 = 다음 시간대로 건너뛰기 (테스트용, 출시 빌드에서는 동작하지 않음)
        skipAction = new InputAction("DaySkip", InputActionType.Button, "<Keyboard>/f6");
        skipAction.performed += _ => SkipForTest();

        morningMoney = rules.startingMoney;
        OpenNewDay();
        line.SandwichCompleted += OnSandwichCompleted;
        customers.Ordering += OnCustomerOrdering;
        supply.Confirmed += OnSupplyConfirmed;
        story.BusyChanged += OnPauseChanged;
        if (settings != null)
            settings.OpenChanged += OnPauseChanged;
    }

    private void OnEnable()
    {
        enterAction.Enable();
        skipAction.Enable();
    }

    private void OnDisable()
    {
        enterAction.Disable();
        skipAction.Disable();
    }

    private void OnDestroy()
    {
        enterAction.Dispose();
        skipAction.Dispose();
        if (line == null)
            return;
        line.SandwichCompleted -= OnSandwichCompleted;
        story.BusyChanged -= OnPauseChanged;
        if (settings != null)
            settings.OpenChanged -= OnPauseChanged;
    }

    private void Start() => Day.Begin();

    // 시계와 장부를 새로 꺼낸다. 돈과 재고는 그대로 이어진다.
    private void OpenNewDay()
    {
        DayNumber++;
        Day = new Day(rules);
        Ledger = new DayLedger(rules.electricityCost, Mathf.RoundToInt(staff.HourlyWages * rules.WorkHours));
        Day.CustomerArrived += OnCustomerArrived;
        Day.PhaseChanged += OnPhaseChanged;
    }

    // 하루 끝 화면에서 다음 날 아침으로.
    public void StartNextDay()
    {
        morningMoney = Money;
        making.StartNewDay();   // 예약한 재료를 먼저 돌려준 뒤에 줄을 비운다
        staff.StartNewDay();
        line.StartNewDay();
        customers.StartNewDay();
        prep.Combo.Reset();
        supply.Deliver();
        ReviewPage = 0;
        NightOutcome = null;
        nightEnding = false;
        OpenNewDay();
        Day.Begin();
    }

    private void Update()
    {
        if (IsPaused)
            return;   // 이야기 중(기획서 4.1 대화창)과 설정창이 열린 동안에는 시계도 손님도 멈춘다
        ResolveShortages();
        Day.Tick(Time.deltaTime);
    }

    // ---------- 낮 ----------

    // 원하는 것은 들어올 때 정해진다. 만들 수 있는 메뉴가 하나도 없으면 들어오지 않는다.
    private void OnCustomerArrived()
    {
        if (rules.menu.Any(stock.CanMake))
            customers.Enter(rules.menu[Random.Range(0, rules.menu.Count)], rules.sides.Pick());
        else
            MissCustomer();
    }

    // 손님이 키오스크에서 주문한다. 품절은 이 순간의 재고로 판단한다.
    private void OnCustomerOrdering(Customer customer)
    {
        if (TryOrder(customer.WantedRecipe, customer.WantedSides, new List<string>(), out int orderNumber))
        {
            customers.TakeOrder(customer, orderNumber);
            return;
        }
        customers.SendAway(customer);
        MissCustomer();
    }

    private void MissCustomer()
    {
        Ledger.AddMissedCustomer();
        Day.FinishOrder();
    }

    // 재료를 확인하고 주문을 넣는다. 만들 수 있는 메뉴가 하나도 없으면 false. (기획서 4.3 품절)
    // 원하던 메뉴가 품절이면 다른 메뉴를, 원하던 사이드가 품절이면 그 사이드를 빼고 주문하고 별을 깎는다.
    private bool TryOrder(SandwichRecipe wanted, IReadOnlyList<IngredientData> wantedSides, List<string> soldOutWishes,
                          out int orderNumber)
    {
        orderNumber = 0;
        List<SandwichRecipe> available = rules.menu.Where(stock.CanMake).ToList();
        if (available.Count == 0)
            return false;

        SandwichRecipe recipe = wanted;
        if (!available.Contains(wanted))
        {
            soldOutWishes.Add(wanted.DisplayName);
            recipe = available[Random.Range(0, available.Count)];
        }

        List<IngredientData> sides = wantedSides.Where(stock.HasSpare).ToList();
        soldOutWishes.AddRange(wantedSides.Except(sides).Select(side => side.DisplayName));
        if (!line.TryAddOrder(recipe, sides, soldOutWishes, out orderNumber))
            return false;
        stock.TakeBread(recipe);
        return true;
    }

    // 주문을 받은 뒤 재료를 잘못 써서 못 만들게 된 주문: 환불하고 다른 메뉴로 다시 주문한다.
    // 만들 수 있는 메뉴가 없으면 손님이 떠난다. 사이드만 떨어졌으면 그 사이드만 뺀다. (기획서 4.3 품절)
    private void ResolveShortages()
    {
        if (Day.Phase > DayPhase.Closing)
            return;

        hopeless.Clear();
        sideless.Clear();
        stock.FindShortages(hopeless, sideless);

        foreach ((Sandwich sandwich, IngredientData side) in sideless)
        {
            sandwich.DropSoldOutSide(side);
            line.FinishIfNothingToPack(sandwich);
        }
        foreach (Sandwich sandwich in hopeless)   // 모두 뺀 다음에 다시 주문해야 남은 재료가 맞게 계산된다
        {
            if (line.MeatQueue.Items.Contains(sandwich))   // 아직 굽지 않은 빵
                stock.ReturnBread(sandwich.Recipe);
            line.CancelOrder(sandwich);
        }

        foreach (Sandwich sandwich in hopeless)
        {
            SandwichOrder order = sandwich.Order;
            Ledger.AddSoldOutRefund(order.Price);
            if (TryOrder(order.Recipe, order.Sides, order.SoldOutWishes.ToList(), out int newNumber))
            {
                customers.ChangeOrder(order.Number, newNumber);
                continue;
            }
            customers.SendAway(order.Number);
            Day.FinishOrder();
        }
    }

    private void OnSandwichCompleted(SandwichResult result)
    {
        Ledger.Add(result);
        if (result.IsRefund)
            customers.SendAway(result.OrderNumber);
        else
            customers.Serve(result.OrderNumber);
        Day.FinishOrder();
    }

    // ---------- 단계 넘기기 ----------

    private void OnPhaseChanged()
    {
        phaseStartedAt = Time.unscaledTime;
        story.OnPhaseStarted(DayNumber, Day.Phase);   // 이 때의 장면이 있으면 바로 시작해서, 아래에서 멈춘 상태로 켠다
        ApplyMakingParts();

        bool open = Day.Phase != DayPhase.Prep;
        staff.IsOpen = open;
        shop.IsOpen = open;
        ApplyMusic();

        if (Day.Phase == DayPhase.Order)
            supply.Open();
        if (Day.Phase == DayPhase.Night)
            StartCoroutine(OpenNight());
    }

    // 낮에 움직이는 것들은 영업 시간이고 이야기 장면이 아닐 때만 켠다.
    private void ApplyMakingParts()
    {
        bool making = Day.Phase <= DayPhase.Closing && !IsPaused;
        foreach (Behaviour part in makingParts)
            part.enabled = making;
    }

    // 멈춤이 바뀔 때(이야기·설정창). 풀리면 그 Enter가 다음 화면까지 넘기지 않게 화면이 바뀐 것으로 친다.
    private void OnPauseChanged()
    {
        if (!IsPaused)
            phaseStartedAt = Time.unscaledTime;
        ApplyMakingParts();
        ApplyMusic();
    }

    // 음악은 영업 시간(준비 ~ 마감 주문 처리)에 튼다. 이야기 장면 중에는 서서히 끈다.
    // 설정창이 열린 동안에는 계속 튼다(곡을 바꿔 들어 볼 수 있게).
    private void ApplyMusic()
    {
        if (music != null)
            music.SetPlaying(Day.Phase <= DayPhase.Closing && !story.IsBusy);
    }

    private void OnSupplyConfirmed(int cost)
    {
        Ledger.AddSupply(cost);
        Day.Next();
    }

    private void OnEnter()
    {
        if (IsPaused || Time.unscaledTime - phaseStartedAt < enterGuardSeconds)
            return;

        switch (Day.Phase)
        {
            case DayPhase.Prep:
                if (CanOpenEarly)
                    Day.Next();
                break;
            case DayPhase.Settlement:
                Day.Next();
                break;
            case DayPhase.Review:
                if (ReviewPage + 1 < ReviewPageCount)
                    ReviewPage++;
                else
                    Day.Next();
                break;
            case DayPhase.Finished:
                StartNextDay();
                break;
        }
    }

    private void SkipForTest()
    {
        if (Debug.isDebugBuild && !IsPaused && Day.Phase <= DayPhase.Closing)
            Day.Next();
    }

    // ---------- 밤 ----------

    private IEnumerator OpenNight()
    {
        yield return new WaitWhile(() => story.IsBusy);   // 밤 시작 장면(모래의 재촉 등)을 먼저 본다
        SetDayInputs(false);   // 전투 씬의 귀·마우스 입력이 켜지기 전에 끈다
        yield return SceneManager.LoadSceneAsync(rules.nightScene, LoadSceneMode.Additive);
        dayCamera.enabled = false;

        BattleController battle = SceneManager.GetSceneByName(rules.nightScene).GetRootGameObjects()
            .Select(root => root.GetComponentInChildren<BattleController>())
            .First(found => found != null);
        battle.CanGiveUp = !story.IsStoryNight(DayNumber);   // 이야기가 걸린 밤은 지면 다시 싸우기만 (기획서 3.0)
        battle.Closed += outcome =>
        {
            if (nightEnding)
                return;
            nightEnding = true;
            NightOutcome = outcome;
            StartCoroutine(CloseNight(outcome));
        };
    }

    private void SetDayInputs(bool on)
    {
        dayListener.enabled = on;
        dayMouseInput.SetActive(on);
    }

    private IEnumerator CloseNight(BattleOutcome outcome)
    {
        if (outcome == BattleOutcome.Win)
        {
            story.OnNightWon(DayNumber);   // 추궁 장면은 전투 화면 위에서 본다
            yield return new WaitWhile(() => story.IsBusy);
        }
        DOTween.KillAll();   // 사라질 전투 화면의 연출이 남지 않게 한다
        dayCamera.enabled = true;
        yield return SceneManager.UnloadSceneAsync(rules.nightScene);
        SetDayInputs(true);   // 전투 씬의 귀·마우스 입력이 사라진 뒤에 켠다
        Day.Next();
    }
}
