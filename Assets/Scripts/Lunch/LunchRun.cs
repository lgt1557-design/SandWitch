using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 점심 영업의 진행: 아무도 안 맡은 주문 가운데 먼저 온 손님의 것부터 조리대에 올리고, 만든 샌드위치를 가져다주면 돈을 받는다. 만들기 전에 인내심이 다 닳은 손님은 그냥 떠난다. (Docs/가게_초안.md)
// 만드는 일(조리하는 손, 제조 라인)은 스테이지 방식과 같은 부품이고, 이 씬에는 PlaytestRun이 없다.
[DefaultExecutionOrder(10)]   // 조리하는 손의 Start 뒤에 조리대로 들어간다
public class LunchRun : MonoBehaviour
{
    [SerializeField] private LunchRules rules;
    [SerializeField] private GuestSeats seats;
    [Tooltip("붐비는 시간인지 알려고 시각만 읽는다. 비어 있으면 늘 한산하다")]
    [SerializeField] private ShopDay day;
    [SerializeField] private PrepTable prepTable;
    [SerializeField] private MakingLine line;
    [SerializeField] private MakingController controller;
    [SerializeField] private TypingInput typingInput;
    [SerializeField] private CounterFlip counterFlip;
    [SerializeField] private TypingMusic music;
    [SerializeField] private MusicTrack startTrack;
    [Tooltip("문을 연 뒤 첫 손님은 직원이 자리에 설 때까지 기다린다. 직원이 늦어도 이만큼(초) 지나면 온다")]
    [SerializeField, Min(0f)] private float staffWaitSeconds = 8f;   // TODO(임시)

    private float forgiveUntil;   // 이때까지 주문에 없는 키는 떠난 손님의 주문을 치던 것으로 본다
    private int requiredKeys;     // 지금 샌드위치의 주문에 적힌 재료 수와, 그 가운데 맞게 넣은 수(더 넣은 것은 뺀다)
    private int rightKeys;
    private ZoneType stopped = ZoneType.Meat;   // 조리대에서 떨어져 있는 동안, 돌아오면 이어서 할 조리대
    private float leftAt;         // 조리대를 떠난 시각
    private bool welcomed;        // 오늘의 첫 손님을 불렀다
    private float welcomeBy;      // 직원이 다 오지 않았어도 이때는 첫 손님을 부른다
    private float takeoutAfter;
    private bool taleInEvening;   // 이야기 장면이 저녁에 시작했다
    private LunchGuest friend;    // 이야기에서 그냥 만들어 주는 사람의 주문. 손님 줄에는 없다
    private bool friendFed;
    private LunchOrders feastOrders;   // 강도단의 주문을 내는 것과, 그 주문에만 쓰는 재료
    private LunchStock feastStock;
    private const int FeastSlices = 999;   // 가게의 재료가 떨어져 이야기가 막히지 않게 늘 넉넉하다

    public bool AtCounter { get; private set; }   // 조리대 앞에 서 있나. 떨어져 있어도 손님은 오고 인내심은 닳는다
    public LunchRules Rules => rules;
    public LunchStock Stock { get; private set; }     // 가게의 재료. ShopDay가 아침마다 준다
    public OpenGoods Open { get; private set; }       // 지금 파는 메뉴와 재료. 영업 중에도 는다. ShopDay가 준다
    public IReadOnlyList<ShopStep> OpenOrders { get; private set; }   // 오늘 들어오는 주문. 아침에 열려 있던 것만
    public bool IsPreparing { get; private set; }     // 오늘 문을 열기 전. 걸어 다니며 재료를 준비한다
    public bool IsEvening { get; private set; }       // 영업을 마친 뒤. 하루에 한 번만 열므로 준비하거나 잘 수 있을 뿐이다
    public bool IsWorking => IsPreparing || IsOpen || IsEvening || IsTreating;   // 걸어 다닐 수 있는 동안. 정산이 아니다
    public bool InTale { get; private set; }          // 이야기 장면이 나오는 중이다. 만들어 주는 동안에도 참이다
    public bool IsTreating { get; private set; }      // 이야기에서 손님 하나에게 그냥 만들어 주는 중. 시계가 멈춰 있고 인내심과 돈이 없다
    public bool IsFeasting { get; private set; }      // 강도단을 먹이는 중 (BanditRun). 그냥 만들어 주는 것과 같고(IsTreating도 참이다), 주문이 끝없이 이어지고 조리대를 떠나지 못한다
    public bool IsDoorOpen { get; private set; }      // 새 손님이 온다
    public bool HandsBusy { get; set; }               // 재료를 썰고 있어서 걷지 못한다. 도마가 정한다
    public bool HasCook { get; set; }                 // 주문을 만드는 조리 직원이 있다. 조리대를 떠나면 주문을 놓아 직원이 맡게 한다. 없거나 모두 재료 준비를 맡았으면 떠나 있어도 주문은 내 것이다. 영업 중에도 바뀐다. ShopDay가 정한다
    public bool StaffComing { get; set; }             // 직원이 문에서 자리로 걸어오는 중이다. 첫 손님은 그 뒤에 온다. ShopDay가 정한다
    public bool GuestsInside { get; set; }            // 걸어 나가는 손님까지, 매장에 손님이 보인다. LunchGuestsView가 정한다
    public GuestQueue Guests { get; private set; }
    public LunchLedger Ledger { get; private set; }
    public bool IsOpen { get; private set; }          // 영업 중. 문을 닫고 마지막 손님이 먹고 나갈 때까지 참
    public float ExtraTip { get; private set; }       // 산 물건이 팁의 최대 비율에 더하는 만큼
    public float ShopTip { get; private set; }        // 그 가운데 가게를 고치고 넓힌 몫
    // 앉은 손님이 인내심을 하나도 잃지 않았을 때의 팁의 비율. 팁을 늘리거나 줄이는 것은 모두 여기에 더한다
    public float TipRate(float staffTip) => Mathf.Max(0f, rules.MaxTip + ExtraTip + MenuTip + SkillOf(ShopSkill.Tip) + staffTip - LitterTipLoss);
    public float SkillOf(ShopSkill kind) => day != null ? day.SkillOf(kind) : 0f;   // 플레이어의 스킬이 지금 주는 값
    public float MenuTip => rules.MenuTip(ReadyMenus);
    public int ReadyMenus { get; private set; }       // 하나라도 만들 만큼 썬 재료가 있는 메뉴의 수. 많을수록 팁이 는다
    public float LitterTipLoss { get; set; }          // 바닥의 쓰레기가 팁의 최대 비율에서 빼는 만큼. ShopLitter가 정한다
    public bool IsBusy => day != null && rules.IsBusyAt(day.MinuteOfDay);   // 점심이나 저녁이라 포장 손님이 더 자주 온다
    public float UrgentPatience => rules.UrgentPatience;

    public event Action<LunchGuest, int> Paid;   // 샌드위치를 받은 손님이 낸 돈 (팁까지)
    public event Action MineLeaving;             // 내가 만들던 손님이 지쳐 떠난다. 주문서와 재료를 치우기 바로 전
    public event Action Treated;                 // 이야기에서 만들어 주기로 한 샌드위치를 다 만들었다
    public event Action<float> FeastServed;      // 강도단의 샌드위치 하나를 다 만들었다. 주문대로 만든 비율(0~1)
    public event Action Closed;                  // 문을 닫고 마지막 손님까지 먹고 나갔다

    private void ResetDay()
    {
        Guests = new GuestQueue(rules, seats.Count, seats.HasPairs, seats.LineLength);
        Ledger = new LunchLedger();
        forgiveUntil = 0f;
    }

    private void Start()
    {
        LayBins();
        controller.EraseWrongOnly = true;
        controller.ClaimKey = IsMeantForLost;
        controller.ZoneSubmitted += CountKeys;
        line.SandwichCompleted += OnSandwichCompleted;
        typingInput.enabled = true;
        controller.AmountText = item => IsFeasting ? "" : Stock.SlicesOf(item).ToString();
        controller.PraisesStreak = false;   // 가게에서는 Great까지만
        controller.HandsOff = true;   // 문을 열기 전에는 만들 것이 없다
        if (!music.HasPick)   // 고른 곡이 있으면 그 곡으로 (사용자, 2026-12-30)
            music.StartWith(startTrack);
        music.SetPlaying(true);
        IsPreparing = true;
    }

    // 조리대 앞에 섰다: 하던 데서 이어 만든다. 자리는 CounterSpot이 본다.
    public void StepUp()
    {
        AtCounter = true;
        controller.EnterZone(stopped);
    }

    // 조리대에서 걸어 나갔다. 만들던 것은 도마에 남는다.
    public void StepAway()
    {
        AtCounter = false;
        leftAt = Time.time;
        stopped = controller.CurrentZone;
        controller.LeaveZone();
        if (HasCook && !HasStarted)
            PutOrderDown();
    }

    // 맡은 주문에 재료를 넣었나. 고기 조리대를 확정했으면 야채를 안 넣었어도 만들던 것이다. 조리대를 떠난 뒤에 본다(빈 자리는 떠날 때 비워진다)
    private bool HasStarted => controller.StationOf(ZoneType.Meat).Current != null || line.QueueOf(ZoneType.Vegetable).Count > 0;

    // 맡은 주문을 놓는다. 만들던 것은 치우고, 손님은 그대로 기다린다.
    private void PutOrderDown()
    {
        if (Guests.Mine == null)
            return;
        ClearCounter();
        Guests.PutDown(Guests.Mine);
    }

    // 고기 조리대부터 새로 시작한다. 떨어져 있으면 돌아왔을 때.
    private void StartFromMeat()
    {
        stopped = ZoneType.Meat;
        controller.LeaveZone();
        if (AtCounter)
            controller.EnterZone(ZoneType.Meat);
    }

    // 오늘 쓸 재료, 산 물건의 효과, 탁자의 수, 들어오는 주문. 켤 때와 하루를 시작할 때마다 ShopDay가 알려 준다.
    public void SetDay(LunchStock stock, float extraTip, float shopTip, int tables, OpenGoods open)
    {
        seats.SetTables(tables);
        ResetDay();   // 손님 줄은 탁자의 수를 안 뒤에 만든다
        if (Stock != null)
            Stock.Changed -= OnStockChanged;
        Stock = stock;
        Stock.Changed += OnStockChanged;
        ExtraTip = extraTip;
        ShopTip = shopTip;
        OpenOrders = open.Orders;
        SetOpen(open);
        controller.ThickOpen = OpenOrders.Any(order => order.Stage == OrderShape.ThickStage);
    }

    // 새 메뉴와 재료가 열렸다. 새 재료의 칸을 열고, 다음 손님부터 시킬 수 있다.
    public void SetOpen(OpenGoods open)
    {
        Open = open;
        Guests.SetOpen(open);
        LayBins();
        OnStockChanged();
    }

    private void OnStockChanged()
    {
        ReadyMenus = Open.Menus.Count(menu => Stock.HasFor(menu.BuildRequiredAmounts()));
        controller.RedrawGrid();
    }

    // 나온 재료의 칸만 연다. 나머지 칸은 뚜껑으로 덮인다. 재료마다 제 키가 있어서 늦게 나와도 자리가 바뀌지 않는다
    private void LayBins()
    {
        PlaytestLevel level = rules.Level;
        foreach ((ZoneType zone, IReadOnlyList<IngredientData> bins) in new[] { (ZoneType.Meat, level.MeatBins), (ZoneType.Vegetable, level.VegetableBins) })
        {
            List<int> open = Enumerable.Range(0, bins.Count).Where(i => Open.Has(bins[i])).ToList();
            prepTable.ApplyLayout(zone, open.Select(i => bins[i]).ToList(), open.Select(i => level.Keys[i]).ToList());
        }
    }

    // 다음 날 아침. SetDay 다음에 부른다. 씬은 그대로 쓴다. 문은 플레이어가 연다 (ShopDay.OpenShop).
    public void StartMorning()
    {
        line.StartNewDay();
        controller.StartNewDay();
        controller.HandsOff = true;
        StartFromMeat();
        IsEvening = false;
        IsPreparing = true;
    }

    // 영업을 마쳤다. 오늘은 더 열지 않고, 잘 때까지 걸어 다닌다. 정산은 잘 때 본다.
    public void StartEvening()
    {
        controller.HandsOff = true;
        StartFromMeat();
        IsPreparing = false;
        IsEvening = true;
    }

    // 새 주문의 안내나 정산을 읽는다. 그동안 걷지 못하고 시계도 멈춘다.
    public void StopWorking() => IsPreparing = IsEvening = false;

    // 영업을 마친 날에 별장에 다녀왔다. 떠나기 전의 장부로 정산한다. SetDay 다음에 부른다
    public void ResumeLedger(LunchLedger ledger) => Ledger = ledger;

    // 이야기 장면이 시작하고 끝난다 (TaleStage). 그동안 정산처럼 걷지 못하고 시계가 멈추고, 끝나면 하던 아침이나 저녁으로 돌아간다
    public void StartTale()
    {
        InTale = true;
        taleInEvening = IsEvening;
        StopWorking();
    }

    public void EndTale()
    {
        InTale = false;
        IsEvening = taleInEvening;
        IsPreparing = !taleInEvening;
    }

    // 이야기에서 하나를 만들어 준다. 가장 쉬운 주문이고, 손님 줄에 넣지 않아서 인내심, 돈, 평판, 기록이 없다. 재료도 줄지 않는다: 장면을 어떻게 보든 끝난 뒤가 같게
    public void StartTreat()
    {
        LunchGuest next = new LunchOrders(rules, Stock, OpenOrders.Take(1), Open).NextTakeout();
        if (next == null)   // 재료가 없어 만들 것이 없다
            return;
        if (!line.TryAddOrder(next.Recipe, Array.Empty<IngredientData>(), null, out _, next.Order))
        {
            Stock.Release(next.Order.Amounts);
            return;
        }
        friend = next;
        friendFed = false;
        IsTreating = true;
        controller.HandsOff = false;
        controller.WaitsForFirstKey = true;   // 대화를 넘기던 Enter로 빈 샌드위치가 나가지 않게
    }

    private void FinishTreat()
    {
        IsTreating = friendFed = false;
        controller.HandsOff = true;
        controller.WaitsForFirstKey = false;
        StartFromMeat();
        Stock.Release(friend.Order.Amounts);
        friend = null;
        Treated?.Invoke();
    }

    // 강도단을 먹이기 시작한다. 들어오는 주문은 오늘 가게의 것과 같다. EndFeast까지 한 주문을 끝내면 바로 다음 주문이 온다
    public void StartFeast()
    {
        IsTreating = IsFeasting = true;
        feastStock = new LunchStock();
        foreach (IngredientData item in Open.Items)
            feastStock.Add(item, 0, FeastSlices);
        feastOrders = new LunchOrders(rules, feastStock, OpenOrders, Open);
        ClearCounter();
        controller.HandsOff = false;
        controller.WaitsForFirstKey = true;   // 앞 화면을 넘기던 Enter로 빈 샌드위치가 나가지 않게
        controller.RedrawGrid();
        NextFeastOrder();
    }

    // 만들던 것을 치우고 조리대를 닫는다
    public void EndFeast()
    {
        IsTreating = IsFeasting = false;
        controller.HandsOff = true;
        controller.WaitsForFirstKey = false;
        ClearCounter();
        controller.RedrawGrid();
        friend = null;
    }

    private void NextFeastOrder()
    {
        friend = feastOrders.NextTakeout();
        requiredKeys = rightKeys = 0;
        line.TryAddOrder(friend.Recipe, Array.Empty<IngredientData>(), null, out _, friend.Order);
    }

    // takeoutAfter: 만들 주문이 이만큼(초) 없었으면 다음 포장 손님이 바로 온다
    public void OpenShop(float takeoutAfter)
    {
        IsPreparing = false;
        IsOpen = IsDoorOpen = true;
        controller.HandsOff = false;
        this.takeoutAfter = takeoutAfter;
        welcomed = false;
        welcomeBy = Time.time + staffWaitSeconds;
        WelcomeWhenReady();
    }

    // 직원이 모두 자리에 섰으면 첫 손님을 부른다. 그전에 문을 닫으면 오늘은 손님이 없다
    private void WelcomeWhenReady()
    {
        Guests.ApplySkills(SkillOf(ShopSkill.Patience), SkillOf(ShopSkill.Welcome), SkillOf(ShopSkill.Takeout));
        if (welcomed || !IsDoorOpen || StaffComing && Time.time < welcomeBy)
            return;
        welcomed = true;
        Guests.OpenDoor(Stock, OpenOrders, Open, takeoutAfter);
    }

    // 새 손님을 그만 받는다. 앉은 손님까지는 받는다.
    public void CloseDoor()
    {
        IsDoorOpen = false;
        Guests.CloseDoor();
    }

    private void OnDestroy()
    {
        if (line != null)
            line.SandwichCompleted -= OnSandwichCompleted;
        if (controller != null)
            controller.ZoneSubmitted -= CountKeys;
        if (Stock != null)
            Stock.Changed -= OnStockChanged;
    }

    private void Update()
    {
        if (IsWorking)
            counterFlip.Show(AtCounter ? controller.CurrentZone : stopped);
        if (friendFed)
            FinishTreat();
        if (!IsOpen)
            return;
        WelcomeWhenReady();
        Guests.Tick(Time.deltaTime, AtCounter, rules.TakeoutSeconds(IsBusy, HasCook));
        foreach (LunchGuest guest in Guests.Waiting.Where(guest => guest.IsFedUp).ToList())
            Lose(guest);
        // 떠나 있는 동안 직원이 재료 준비에서 만들기로 돌아왔으면, 시작하지 않은 주문은 바로 넘긴다
        if (HasCook && !AtCounter && (!HasStarted || Time.time - leftAt >= line.Rules.AbandonSeconds))
            PutOrderDown();
        TakeOrder();
        CloseIfDone();
    }

    private void CloseIfDone()
    {
        if (IsDoorOpen || Guests.Here.Count > 0 || GuestsInside)
            return;
        IsOpen = false;
        controller.LeaveZone();
        Closed?.Invoke();
    }

    // 손이 비었으면 아무도 안 맡은 가장 오래된 주문을 맡아 조리대에 올린다.
    private void TakeOrder()
    {
        LunchGuest next = Guests.Unclaimed;
        if (next == null || Guests.Mine != null || (HasCook && !AtCounter))
            return;
        if (!line.TryAddOrder(next.Recipe, Array.Empty<IngredientData>(), null, out _, next.Order))
            return;   // 조리대에 못 올린 주문을 맡으면, 그 손님이 떠날 때까지 다른 주문도 못 받는다
        Guests.Claim(next, OrderMaker.Me);
        requiredKeys = rightKeys = 0;
    }

    // 손님이 지쳐 떠난다. 잃는 것은 그 손님뿐이고 콤보는 그대로다. 내가 맡은 손님일 때만 조리대를 비운다.
    private void Lose(LunchGuest guest)
    {
        if (guest == Guests.Mine)
        {
            MineLeaving?.Invoke();
            ClearCounter();
            controller.WaitsForFirstKey = true;   // 떠난 손님의 것을 확정하려던 Enter로 빈 샌드위치가 나가지 않게
            forgiveUntil = Time.time + rules.ForgiveSeconds;
        }
        Stock.Release(guest.Order.Amounts);
        Ledger.Lose(guest.Price);
        Guests.Leave(guest);
    }

    // 만들던 것을 치우고 고기 조리대로 돌아간다.
    private void ClearCounter()
    {
        foreach (ZoneType zone in new[] { ZoneType.Meat, ZoneType.Vegetable })
        {
            controller.StationOf(zone).Abandon();
            foreach (Sandwich sandwich in line.QueueOf(zone).Items.ToArray())
                line.CancelOrder(sandwich);
        }
        StartFromMeat();
    }

    // 손님이 떠난 바로 뒤, 지금 주문에 없는 키는 떠난 손님의 것을 치던 손이다. 틀린 키로 치지 않고 흘려보낸다.
    private bool IsMeantForLost(Key key)
    {
        if (Time.time >= forgiveUntil)
            return false;
        MakingStation station = controller.CurrentStation;
        if (station.Session == null || !station.Zone.TryGetBin(key, out IngredientBin bin) || !bin.HasIngredient)
            return true;
        return station.Session.Order.InOrder ? bin.Ingredient != station.Session.ExpectedNext() : station.Session.Order.RequiredOf(bin.Ingredient) == 0;
    }

    private void CountKeys(ZoneWork work)
    {
        requiredKeys += work.RequiredKeys;
        rightKeys += Mathf.Max(0, work.RightKeys - (work.PressedKeys - work.RightKeys));
    }

    private void OnSandwichCompleted(SandwichResult result)
    {
        float right = requiredKeys > 0 ? (float)rightKeys / requiredKeys : 1f;
        if (IsFeasting)
        {
            feastStock.Release(friend.Order.Amounts);
            NextFeastOrder();   // 다음 Update를 기다리면 Enter 바로 뒤에 친 재료 키가 사라진다
            FeastServed?.Invoke(right);
            return;
        }
        if (IsTreating)
        {
            friendFed = true;   // 조리하는 손이 이 Enter를 다 처리한 뒤에 끝낸다
            return;
        }
        Finish(Guests.Mine, right);
        TakeOrder();   // 다음 Update를 기다리면 Enter 바로 뒤에 친 재료 키가 사라진다
    }

    // 손님의 샌드위치를 다 만들어 바에 올렸다. 내가 만든 것은 여기서, 직원이 만든 것은 StaffCook이 부른다. right: 주문대로 만든 비율(0~1)
    public void Finish(LunchGuest guest, float right)
    {
        Stock.Use(guest.Order.Amounts);
        Guests.Finish(guest, right);
        if (guest.IsTakeout)   // 바 앞에 서 있어서 나르지 않는다
            Serve(guest);
    }

    // 만들어 둔 샌드위치를 손님 앞에 내려놓았다. 들고 가는 일은 Waiter와 직원(StaffServer)이 한다. staffTip: 나른 직원의 친절함이 팁의 최대 비율에 더하는 만큼
    public void Serve(LunchGuest guest, float staffTip = 0f)
    {
        float tipPart = guest.IsBread || guest.IsTakeout ? 0f : guest.Patience;   // 최대 팁 가운데 얼마나 주나
        float tip = TipRate(staffTip);
        int paid = Ledger.Serve(guest.Price, guest.Right, tip * tipPart, Mathf.Min(tip, ShopTip) * tipPart);   // 깎여서 가게의 몫보다 작아지면 그만큼만 가게 덕분이다
        Guests.Serve(guest);
        Paid?.Invoke(guest, paid);
    }
}
