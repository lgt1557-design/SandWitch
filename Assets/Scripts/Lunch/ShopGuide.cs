using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게의 안내 한 장. 이름과 차례는 저장에 적히지 않는다 (적히는 것은 ShopGuide.IdOf)
public enum ShopLesson { Walk, Todo, Fix, Takeout, Basket, NewItem, Skill, Carpenter, Hire }

// 가게의 가이드: 무엇을 언제 알려 줄지와, 어느 키로 넘기는지를 안다. 숲의 안내처럼 한 번에 한 장씩, 저장마다 한 번만 나온다. (Docs/이어하기/가이드_넘겨주기.md 2장)
// 떠 있는 동안 가게의 시간과 키가 멈춘다. 걷기만은 실제로 걸어야 해서 멈추지 않는다. 그리는 일은 ShopGuideView가 맡는다.
// 영업 중에 뜨는 것은 처음 틀렸을 때와 첫 포장 손님뿐이고, 급하지 않은 것은 아침에 하루 한 장씩 나온다.
public class ShopGuide : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private ShopPause pause;
    [SerializeField] private PlayerMover player;
    [SerializeField] private VillageTrip trip;
    [SerializeField] private MakingController controller;
    [SerializeField] private IngredientMarket market;
    [SerializeField] private StockDeskView stockPanel;
    [SerializeField] private ShopBed bed;
    [SerializeField] private ShopTodo todo;
    [SerializeField] private ShopSkillBook skillBook;
    [Tooltip("가게를 고치고 넓히는 목수의 자리")]
    [SerializeField] private ItemShop carpenter;
    [Tooltip("가게의 구역 카메라. 비어 있으면 늘 앞쪽이 보인다")]
    [SerializeField] private AreaCamera areas;
    [Tooltip("뜨자마자 친 키로 넘어가지 않게, 이만큼 지난 뒤부터 Enter를 듣는다(초)")]
    [SerializeField, Min(0f)] private float readSeconds = 0.4f;    // TODO(임시)
    [Tooltip("걷기 안내는 이만큼 걸으면 넘어간다(m)")]
    [SerializeField, Min(0.1f)] private float walkDistance = 2f;   // TODO(임시)

    private int lastMorning;    // 아침의 안내를 보여 준 날. 하루에 한 장만 나온다
    private float walked;
    private Vector3 walkedFrom;

    public ShopLesson? Now { get; private set; }
    public float ShownAt { get; private set; }   // 뜬 때(Time.unscaledTime)
    public IReadOnlyList<IngredientData> NewItems { get; private set; } = Array.Empty<IngredientData>();   // "새 재료"가 말하는 재료들
    public LunchGuest Takeout { get; private set; }   // "포장 손님"이 비추는 손님

    public static string IdOf(ShopLesson lesson) => lesson switch
    {
        ShopLesson.Walk => "guide.walk",
        ShopLesson.Todo => "guide.todo",
        ShopLesson.Fix => "guide.fix",
        ShopLesson.Takeout => "guide.takeout",
        ShopLesson.Basket => "guide.basket",
        ShopLesson.Skill => "guide.skill",
        ShopLesson.Carpenter => "guide.carpenter",
        ShopLesson.Hire => "guide.hire",
        _ => "guide.new"
    };
    public static string IdOf(IngredientData item) => $"guide.new.{item.Id}";   // 새 재료는 재료마다 한 번 알려 준다

    private bool Knows(ShopLesson lesson) => day.Progress.Knows(IdOf(lesson));

    private void Start()
    {
        run.Paid += OnPaid;
        controller.IngredientUndone += OnUndone;
    }

    private void OnDestroy()
    {
        if (run != null)
            run.Paid -= OnPaid;
        if (controller != null)
            controller.IngredientUndone -= OnUndone;
    }

    // 알려 주기 전에 스스로 해 봤으면 알려 주지 않는다
    private void OnUndone() => day.Progress.Learn(IdOf(ShopLesson.Fix));

    private void OnPaid(LunchGuest guest, int paid)
    {
        if (guest.IsTakeout)
            day.Progress.Learn(IdOf(ShopLesson.Takeout));
    }

    // 다른 것들이 이번 프레임의 키를 다 들은 뒤에 본다. 안내를 넘긴 키로 다른 일까지 하지 않게
    private void LateUpdate()
    {
        if (Now == null)
        {
            if (Time.timeScale > 0f && Next() is ShopLesson lesson)
                Begin(lesson);
        }
        else if (pause.IsPaused)
            return;
        else if (Now == ShopLesson.Walk)
            Walk();
        else if (Now == ShopLesson.Basket && !(market.Here is StockDesk shop && shop.IsOpen))   // Esc로 상점을 닫았다
            End();
        else
            Listen();
    }

    private void Listen()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;
        if (Now == ShopLesson.Fix)
        {
            if (!keyboard.backspaceKey.wasPressedThisFrame)
                return;
            End();
            controller.Undo();
        }
        else if (Time.unscaledTime < ShownAt + readSeconds)
            return;
        else if (Now == ShopLesson.Skill)
        {
            if (!keyboard[ShopSkillBook.OpenKey].wasPressedThisFrame)
                return;
            End();
            skillBook.Toggle();
        }
        else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            End();
    }

    private void Walk()
    {
        Vector3 at = player.transform.position;
        walked += Vector3.ProjectOnPlane(at - walkedFrom, Vector3.up).magnitude;
        walkedFrom = at;
        if (walked >= walkDistance || !run.IsPreparing || trip.IsOut || player.Held || run.HandsBusy || day.Guiding != null || pause.HasOpenWindow)
            End();
    }

    private void Begin(ShopLesson lesson)
    {
        if (lesson == ShopLesson.NewItem)
            foreach (IngredientData item in NewItems)
                day.Progress.Learn(IdOf(item));
        else
            day.Progress.Learn(IdOf(lesson));
        Now = lesson;
        ShownAt = Time.unscaledTime;
        walked = 0f;
        walkedFrom = player.transform.position;
        if (lesson != ShopLesson.Walk)
            pause.Freeze();
    }

    private void End()
    {
        bool wasFrozen = Now != ShopLesson.Walk;
        Now = null;
        if (wasFrozen)
            pause.Unfreeze();
    }

    // 지금 띄울 안내. 없으면 null
    private ShopLesson? Next()
    {
        if (!run.IsWorking || day.Guiding != null || run.HandsBusy || player.Held || bed.IsUsed || trip.Darkness > 0f)
            return null;
        if (market.Here is IngredientMarket shop && shop.IsOpen)
            return !Knows(ShopLesson.Basket) && shop.IsCartEmpty && stockPanel.IsOut ? ShopLesson.Basket : (ShopLesson?)null;
        if (pause.HasOpenWindow || trip.IsOut)
            return null;
        if (run.AtCounter && !Knows(ShopLesson.Fix) && controller.IsInZone && !controller.HandsOff && controller.CurrentStation.Session is WorkSession work && work.LastIsWrong)
            return ShopLesson.Fix;
        if (run.IsOpen)
            return NextGuest();
        return run.IsPreparing ? NextMorning() : null;
    }

    // 조리대에 서 있으면 손님이 가려지므로 나왔을 때 알려 준다
    private ShopLesson? NextGuest()
    {
        if (Knows(ShopLesson.Takeout) || run.AtCounter || areas != null && areas.HidesGuests)
            return null;
        Takeout = run.Guests.Waiting.FirstOrDefault(guest => guest.IsTakeout && guest.HasArrived && guest.HasOrdered);
        return Takeout != null ? ShopLesson.Takeout : (ShopLesson?)null;
    }

    private ShopLesson? NextMorning()
    {
        if (day.Progress.Day == 1)   // 첫날이 지난 저장에는 나오지 않는다
            return !Knows(ShopLesson.Walk) && !todo.IsDone(TodoStep.Walk) ? ShopLesson.Walk
                : !Knows(ShopLesson.Todo) && !todo.HasEverPicked ? ShopLesson.Todo : (ShopLesson?)null;
        if (lastMorning == day.Progress.Day)
            return null;
        lastMorning = day.Progress.Day;
        NewItems = ItemsToTell();
        return NewItems.Count > 0 ? ShopLesson.NewItem
            : !Knows(ShopLesson.Skill) && day.SkillPoints > 0 && !day.SkillRules.Skills.Any(skill => day.SkillRules.LevelOf(skill, day.Progress.Skills) > 0) ? ShopLesson.Skill
            : !Knows(ShopLesson.Carpenter) && todo.CanImprove ? ShopLesson.Carpenter
            : !Knows(ShopLesson.Hire) && todo.CanHire ? ShopLesson.Hire : (ShopLesson?)null;
    }

    // 새로 열렸는데 아직 가져 본 적 없는 재료. 살 돈이 모자라면 다음 아침으로 미룬다. 가져 본 것은 알려 준 것으로, 썰어 본 것으로 적는다
    private List<IngredientData> ItemsToTell()
    {
        var tell = new List<IngredientData>();
        foreach (IngredientData item in todo.LaterItems.Where(item => !day.Progress.Knows(IdOf(item))).ToArray())
        {
            if (day.Progress.Stock.HasHad(item))
            {
                day.Progress.Learn(IdOf(item));
                day.Progress.Learn(ShopTodo.NewIdOf(item));
            }
            else if (todo.CanGet(item))
                tell.Add(item);
        }
        return tell;
    }
}
