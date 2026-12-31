using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 첫날 안내의 할 일. 적힌 차례가 쪽지에 보이는 차례다.
public enum TodoStep { Walk, SliceMeat, SliceVegetable, Open, Make, Serve, Refill, Close, LastGuests, Sleep }

// 할 일: 지금 할 수 있는 일, 해 본 일, 플레이어가 고른 일 하나를 안다. (Docs/가게_초안.md 8장)
// 고르지 않고 해도 해 본 일이 된다. 해 본 일은 ShopProgress에 적혀 세이브마다 따로 남고, 못 해 본 일은 다음 날에도 나온다.
// 보이는 것은 TodoNoteView(쪽지)와 TodoSignView(푯말)가 맡는다.
public class ShopTodo : MonoBehaviour
{
    // 저장과 번역표의 이름. TodoStep의 차례대로. 저장에 적히므로 바꾸지 않는다
    private static readonly string[] Ids =
        { "todo.walk", "todo.slice", "todo.slice_veg", "todo.open", "todo.make", "todo.serve", "todo.refill", "todo.close", "todo.last", "todo.sleep" };
    private const string PickedId = "todo.picked";   // 쪽지를 한 번이라도 눌러 봤다

    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private CuttingBoard board;
    [SerializeField] private IngredientMarket market;
    [Tooltip("해 본 일이 줄이 그어진 채 쪽지에 남아 있는 시간(초)")]
    [SerializeField, Min(0f)] private float doneSeconds = 2f;   // TODO(임시)

    private readonly Dictionary<TodoStep, float> doneAt = new Dictionary<TodoStep, float>();
    private bool wasAtCounter;
    private bool anyServed;   // 앉은 손님이 받은 적이 있다. 누가 날랐든
    private int lastDay;
    private float lastOverslept;

    public static readonly IReadOnlyList<TodoStep> Steps = (TodoStep[])Enum.GetValues(typeof(TodoStep));

    public TodoStep? Picked { get; private set; }        // 푯말로 알려 줄 일. 없으면 null
    public IngredientData ToFill { get; private set; }   // "채우기"가 말하는 모자란 재료. 모자란 적이 없으면 null
    public bool HasEverPicked => day.Progress.Knows(PickedId);

    // 이쪽 재료 가운데 지금 썰 수 있는 것. 가장 적게 남은 것이 먼저다. 없으면 null
    public IngredientData NextToSlice(ZoneType zone) =>
        ItemsOf(zone).Where(item => day.Progress.Stock.ChunksOf(item) > 0 && day.Progress.Stock.HasMixFor(item)).OrderBy(day.Progress.Stock.SlicesOf).FirstOrDefault();

    public static string IdOf(TodoStep step) => Ids[(int)step];
    public bool IsDone(TodoStep step) => day.Progress.Knows(IdOf(step));

    // 쪽지에 적히는 일: 지금 할 수 있는 일과, 방금 한 일
    public bool IsListed(TodoStep step) =>
        run.IsWorking && (IsDone(step) ? doneAt.TryGetValue(step, out float at) && Time.time < at + doneSeconds : CanDo(step));

    // 할 일을 고른다. 한 번에 하나만 고르고, 고른 것을 다시 누르면 꺼진다.
    public void Pick(TodoStep step)
    {
        if (IsDone(step) || !CanDo(step))
            return;
        Picked = Picked == step ? null : step;
        day.Progress.Learn(PickedId);
    }

    // Start에서 듣기 시작하는 ShopDay보다 먼저 듣는다. 그래야 정산의 저장에 함께 적힌다
    private void Awake()
    {
        run.Paid += OnPaid;
        run.Closed += OnClosed;
        foreach (StockDesk desk in board.Group)
            desk.Accepted += OnSliced;
    }

    private void Start()
    {
        lastDay = day.Progress.Day;
        lastOverslept = day.OversleptAt;
    }

    private void OnDestroy()
    {
        if (run != null)
        {
            run.Paid -= OnPaid;
            run.Closed -= OnClosed;
        }
        foreach (StockDesk desk in board.Group)
            desk.Accepted -= OnSliced;
    }

    private void OnPaid(LunchGuest guest, int paid)
    {
        if (guest.IsTakeout)   // 바에서 받아 가서 나른 것이 아니다
            return;
        anyServed = true;
        if (!guest.IsWithStaff)
            Finish(TodoStep.Serve);
    }

    private void OnClosed() => Finish(TodoStep.LastGuests);

    private void OnSliced(IngredientData item)
    {
        Finish(ItemsOf(ZoneType.Meat).Contains(item) ? TodoStep.SliceMeat : TodoStep.SliceVegetable);
        if (day.Progress.Stock.SlicesOf(item) - run.Rules.SlicesPerChunk <= run.Rules.LowSlices)   // 썰기 전에 모자랐다
            Finish(TodoStep.Refill);
    }

    private void Update()
    {
        if (wasAtCounter && !run.AtCounter)
            Finish(TodoStep.Walk);
        wasAtCounter = run.AtCounter;
        if (run.IsDoorOpen)
            Finish(TodoStep.Open);
        if (run.Guests.Here.Any(guest => guest.IsMade && !guest.IsBread && guest.Maker != OrderMaker.Staff))
            Finish(TodoStep.Make);
        if (IsClosing && day.MinuteOfDay < VillageDay.End)   // 새벽 3시에 저절로 닫힌 것은 해 본 것이 아니다
            Finish(TodoStep.Close);
        if (day.Progress.Day != lastDay)
        {
            if (day.OversleptAt == lastOverslept)   // 늦잠이 아니라 잠자리에서 잤다
                Finish(TodoStep.Sleep);
            lastDay = day.Progress.Day;
            lastOverslept = day.OversleptAt;
        }

        if (!IsDone(TodoStep.Refill) && !CanFill(ToFill))   // 사러 다녀오는 동안 다른 재료로 바뀌지 않게, 채울 때까지 그대로 둔다
            ToFill = AllItems.Where(CanFill).OrderBy(day.Progress.Stock.SlicesOf).FirstOrDefault() ?? ToFill;
        if (Picked is TodoStep step && !CanDo(step))
            Picked = null;
    }

    private void Finish(TodoStep step)
    {
        if (IsDone(step))
            return;
        day.Progress.Learn(IdOf(step));
        doneAt[step] = Time.time;
        if (Picked == step)
            Picked = null;
    }

    private bool IsClosing => run.IsOpen && !run.IsDoorOpen;

    private bool CanDo(TodoStep step) => !IsDone(step) && step switch
    {
        TodoStep.Walk => run.IsPreparing,
        TodoStep.SliceMeat => (run.IsPreparing || run.IsDoorOpen) && NextToSlice(ZoneType.Meat) != null,
        TodoStep.SliceVegetable => (run.IsPreparing || run.IsDoorOpen) && NextToSlice(ZoneType.Vegetable) != null,
        TodoStep.Open => run.IsPreparing,
        TodoStep.Make => run.IsDoorOpen,
        TodoStep.Serve => run.IsDoorOpen && run.Guests.Ready.Any(guest => !guest.IsWithStaff),   // 바 위에 있거나 내가 들고 있다
        TodoStep.Refill => run.IsDoorOpen && CanFill(ToFill),
        TodoStep.Close => run.IsDoorOpen && (anyServed || IsDone(TodoStep.Serve)),
        TodoStep.LastGuests => IsClosing,
        TodoStep.Sleep => run.IsEvening,
        _ => false
    };

    // 모자란데 채울 수 있다: 썰 덩어리가 있거나 살 돈이 있다. 섞을 마요네즈가 없으면 마요네즈부터 채운다
    private bool CanFill(IngredientData item) =>
        item != null && board.IsLow(item) && day.Progress.Stock.HasMixFor(item) && (day.Progress.Stock.ChunksOf(item) > 0 || day.Progress.Money >= market.PriceOf(item));

    private IEnumerable<IngredientData> ItemsOf(ZoneType zone) => (zone == ZoneType.Meat ? run.Rules.Level.MeatBins : run.Rules.Level.VegetableBins).Where(run.Open.Has);
    private IEnumerable<IngredientData> AllItems => ItemsOf(ZoneType.Meat).Concat(ItemsOf(ZoneType.Vegetable));
}
