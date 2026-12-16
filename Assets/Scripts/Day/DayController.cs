using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 하루를 진행하는 사람: Day(흐름)의 시간을 흘리고, 손님이 오면 제조 라인에 주문을 넣고,
// 결과를 장부(DayLedger)에 적고, 밤이 되면 전투 씬을 불러왔다가 끝나면 닫는다.
// 제조와 전투의 규칙은 모른다. 각자(MakingLine, BattleController)가 한다.
public class DayController : MonoBehaviour
{
    [SerializeField] private DayRules rules;
    [SerializeField] private MakingLine line;
    [SerializeField] private ShopController shop;
    [SerializeField] private KitchenStock stock;
    [Tooltip("낮에만 움직이는 것들 (매장, 조리하는 손, 제조 라인, 제조 화면). 마감 화면과 밤에는 멈춘다")]
    [SerializeField] private Behaviour[] makingParts;
    [SerializeField] private Camera dayCamera;
    [Tooltip("화면이 바뀐 직후 Enter를 무시하는 시간. 타이핑하던 Enter로 화면을 넘기지 않게 한다")]
    [SerializeField, Min(0f)] private float enterGuardSeconds = 0.5f;

    private InputAction enterAction;
    private InputAction skipAction;
    private float phaseStartedAt;
    private bool nightEnding;
    private readonly List<Sandwich> hopeless = new List<Sandwich>();
    private readonly List<(Sandwich sandwich, IngredientData side)> sideless = new List<(Sandwich sandwich, IngredientData side)>();

    public Day Day { get; private set; }
    public DayLedger Ledger { get; private set; }
    public DayRules Rules => rules;
    public KitchenStock Stock => stock;
    public BattleOutcome? NightOutcome { get; private set; }
    public int ReviewPage { get; private set; }

    // 준비 시간에 Enter로 가게를 일찍 열 수 있는가. 구역 안에서 작업하던 Enter로 열리지 않게 한다.
    public bool CanOpenEarly => Day.Phase == DayPhase.Prep && IsWalking;
    public bool IsWalking => shop.CurrentZone == null;   // 구역에 들어가지 않고 매장을 걸어 다니는 중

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

        Day = new Day(rules);
        Ledger = new DayLedger(rules.electricityCost);
        Day.CustomerArrived += OnCustomerArrived;
        Day.PhaseChanged += OnPhaseChanged;
        line.SandwichCompleted += OnSandwichCompleted;
        line.SandwichBurned += OnSandwichBurned;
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
        line.SandwichBurned -= OnSandwichBurned;
    }

    private void Start() => Day.Begin();

    private void Update()
    {
        ResolveShortages();
        Day.Tick(Time.deltaTime);
    }

    // ---------- 낮 ----------

    private void OnCustomerArrived()
    {
        SandwichRecipe wanted = rules.menu[Random.Range(0, rules.menu.Count)];
        if (TryOrder(wanted, rules.sides.Pick(), new List<string>()))
            return;
        Ledger.AddMissedCustomer();
        Day.FinishOrder();
    }

    // 재료를 확인하고 주문을 넣는다. 만들 수 있는 메뉴가 하나도 없으면 false. (기획서 4.3 품절)
    // 원하던 메뉴가 품절이면 다른 메뉴를, 원하던 사이드가 품절이면 그 사이드를 빼고 주문하고 별을 깎는다.
    private bool TryOrder(SandwichRecipe wanted, IReadOnlyList<IngredientData> wantedSides, List<string> soldOutWishes)
    {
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
        return line.TryAddOrder(recipe, sides, soldOutWishes);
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
            line.CancelOrder(sandwich);

        foreach (Sandwich sandwich in hopeless)
        {
            SandwichOrder order = sandwich.Order;
            Ledger.AddSoldOutRefund(order.Price);
            if (!TryOrder(order.Recipe, order.Sides, order.SoldOutWishes.ToList()))
                Day.FinishOrder();
        }
    }

    private void OnSandwichCompleted(SandwichResult result)
    {
        Ledger.Add(result);
        Day.FinishOrder();
    }

    private void OnSandwichBurned(Sandwich sandwich)
    {
        Ledger.AddBurned(sandwich.Order.Price);
        Day.FinishOrder();
    }

    // ---------- 단계 넘기기 ----------

    private void OnPhaseChanged()
    {
        phaseStartedAt = Time.unscaledTime;
        bool making = Day.Phase <= DayPhase.Closing;
        foreach (Behaviour part in makingParts)
            part.enabled = making;

        if (Day.Phase == DayPhase.Night)
            StartCoroutine(OpenNight());
    }

    private void OnEnter()
    {
        if (Time.unscaledTime - phaseStartedAt < enterGuardSeconds)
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
            case DayPhase.Finished:   // TODO(Day2): 다음 날로 이어진다
                SceneManager.LoadScene(gameObject.scene.name);
                break;
        }
    }

    private void SkipForTest()
    {
        if (Debug.isDebugBuild && Day.Phase <= DayPhase.Closing)
            Day.Next();
    }

    // ---------- 밤 ----------

    private IEnumerator OpenNight()
    {
        yield return SceneManager.LoadSceneAsync(rules.nightScene, LoadSceneMode.Additive);
        dayCamera.enabled = false;

        BattleController battle = SceneManager.GetSceneByName(rules.nightScene).GetRootGameObjects()
            .Select(root => root.GetComponentInChildren<BattleController>())
            .First(found => found != null);
        battle.Closed += outcome =>
        {
            if (nightEnding)
                return;
            nightEnding = true;
            NightOutcome = outcome;
            StartCoroutine(CloseNight());
        };
    }

    private IEnumerator CloseNight()
    {
        DOTween.KillAll();   // 사라질 전투 화면의 연출이 남지 않게 한다
        dayCamera.enabled = true;
        yield return SceneManager.UnloadSceneAsync(rules.nightScene);
        Day.Next();
    }
}
