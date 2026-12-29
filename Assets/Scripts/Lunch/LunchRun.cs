using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 점심 영업의 진행: 맨 앞 손님의 주문을 조리대에 올리고, 다 만들면 그 손님에게 준다. 인내심이 다 닳은 손님은 그냥 떠난다. (Docs/가게_초안.md)
// 만드는 일(조리하는 손, 제조 라인)은 스테이지 방식과 같은 부품이고, 이 씬에는 PlaytestRun이 없다.
[DefaultExecutionOrder(10)]   // 조리하는 손의 Start 뒤에 조리대로 들어간다
public class LunchRun : MonoBehaviour
{
    [SerializeField] private LunchRules rules;
    [SerializeField] private PrepTable prepTable;
    [SerializeField] private MakingLine line;
    [SerializeField] private MakingController controller;
    [SerializeField] private TypingInput typingInput;
    [SerializeField] private ShopCamera shopCamera;
    [Tooltip("카메라가 볼 조리대. 고기와 야채가 같은 자리에 겹쳐 있다")]
    [SerializeField] private ShopZone counter;
    [SerializeField] private CounterFlip counterFlip;
    [SerializeField] private TypingMusic music;
    [SerializeField] private MusicTrack startTrack;

    private LunchGuest ordered;   // 조리대에 주문이 올라간 손님
    private float forgiveUntil;   // 이때까지 주문에 없는 키는 떠난 손님의 주문을 치던 것으로 본다

    public GuestQueue Guests { get; private set; }
    public int ServedCount { get; private set; }
    public int LostCount { get; private set; }
    public float UrgentPatience => rules.UrgentPatience;

    public event Action<LunchGuest> Served;   // 샌드위치가 완성되어 이 손님에게 간다
    public event Action<LunchGuest> GaveUp;   // 기다리다 지쳐 떠난다

    private void Awake() => Guests = new GuestQueue(rules);

    private void Start()
    {
        PlaytestLevel level = rules.Level;
        prepTable.ApplyLayout(ZoneType.Meat, level.MeatBins, level.Keys);
        prepTable.ApplyLayout(ZoneType.Vegetable, level.VegetableBins, level.Keys);
        controller.ThickOpen = rules.Orders.HasThick;
        controller.EraseWrongOnly = true;
        controller.ClaimKey = IsMeantForLost;
        line.SandwichCompleted += OnSandwichCompleted;
        typingInput.enabled = true;
        shopCamera.StandAt(counter);
        music.StartWith(startTrack);
        controller.EnterZone(ZoneType.Meat);
    }

    private void OnDestroy()
    {
        if (line != null)
            line.SandwichCompleted -= OnSandwichCompleted;
    }

    private void Update()
    {
        Guests.Tick(Time.deltaTime);
        if (Guests.Front != null && Guests.Front.IsFedUp)
            LoseFront();
        TakeOrder();
        counterFlip.Show(controller.CurrentZone);
    }

    private void TakeOrder()
    {
        if (ordered != null || Guests.Front == null)
            return;
        ordered = Guests.Front;
        line.TryAddOrder(ordered.Recipe, Array.Empty<IngredientData>(), null, out _, ordered.Order);
    }

    // 맨 앞 손님이 떠난다. 만들던 것은 치우고 고기 조리대부터 다음 주문을 시작한다. 잃는 것은 그 손님뿐이고 콤보는 그대로다.
    private void LoseFront()
    {
        foreach (ZoneType zone in new[] { ZoneType.Meat, ZoneType.Vegetable })
        {
            controller.StationOf(zone).Abandon();
            foreach (Sandwich sandwich in line.QueueOf(zone).Items.ToArray())
                line.CancelOrder(sandwich);
        }
        controller.LeaveZone();
        controller.EnterZone(ZoneType.Meat);
        controller.WaitsForFirstKey = true;   // 떠난 손님의 것을 확정하려던 Enter로 빈 샌드위치가 나가지 않게
        forgiveUntil = Time.time + rules.ForgiveSeconds;
        LostCount++;
        ordered = null;
        GaveUp?.Invoke(Guests.ReleaseFront());
        TakeOrder();
    }

    // 손님이 떠난 바로 뒤, 지금 주문에 없는 키는 떠난 손님의 것을 치던 손이다. 틀린 키로 치지 않고 흘려보낸다.
    private bool IsMeantForLost(Key key)
    {
        if (Time.time >= forgiveUntil)
            return false;
        MakingStation station = controller.CurrentStation;
        if (station.Session == null || !station.Zone.TryGetBin(key, out IngredientBin bin))
            return true;
        return station.Session.Order.InOrder ? bin.Ingredient != station.Session.ExpectedNext() : station.Session.Order.RequiredOf(bin.Ingredient) == 0;
    }

    private void OnSandwichCompleted(SandwichResult result)
    {
        ServedCount++;
        ordered = null;
        Served?.Invoke(Guests.ReleaseFront());
        TakeOrder();   // 다음 Update를 기다리면 Enter 바로 뒤에 친 재료 키가 사라진다
    }
}
