using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 쪽지에서 고른 할 일을 알려 주는 푯말 하나. 할 일이 있는 자리나 눌러야 할 키 옆에 뜬다. 고른 일은 ShopTodo가 알고, 여기는 보여 주기만 한다.
// 가리키는 자리가 화면 위나 아래로 벗어나 있으면(가게의 앞쪽과 뒤쪽) 푯말은 그쪽 화면 끝에 붙는다.
// 그 자리에 이미 안내가 떠 있으면(문 앞, 잠자리, 바 앞) 푯말은 숨는다. (시안 Docs/UI/첫날안내_시안.html)
public class TodoSignView : MonoBehaviour
{
    [SerializeField] private ShopTodo todo;
    [SerializeField] private LunchRun run;
    [SerializeField] private VillageTrip trip;
    [SerializeField] private PlayerMover player;
    [SerializeField] private MakingController controller;
    [SerializeField] private Waiter waiter;
    [SerializeField] private GuestSeats seats;
    [SerializeField] private CuttingBoard board;
    [SerializeField] private IngredientMarket market;
    [SerializeField] private ShopBed bed;
    [SerializeField] private StockDeskView stockPanel;
    [SerializeField] private ShopDoorButton doorButton;
    [Tooltip("가게의 구역 카메라. 비어 있으면 늘 앞쪽이 보인다")]
    [SerializeField] private AreaCamera areas;
    [Tooltip("가운데의 조리대와 주문서. 푯말이 그 위에 놓이지 않게 한다")]
    [SerializeField] private CounterPanel panel;
    [Tooltip("목수의 자리와 직원 알림판. 처음 가 보라는 할 일이 가리킨다")]
    [SerializeField] private ItemShop carpenter;
    [SerializeField] private HiringBoard hiring;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("자리")]
    [SerializeField] private Transform counter;
    [SerializeField] private Collider bar;
    [Tooltip("가게에서 마을로 나가는 문. 가까운 문을 알려 준다")]
    [SerializeField] private Transform[] shopDoors = new Transform[0];
    [SerializeField] private Transform villageDoor;
    [Tooltip("잠자리에서 이만큼 떨어진 곳을 아래에서 가리킨다(m). 위쪽은 쪽지가 가린다")]
    [SerializeField] private Vector3 bedOffset = new Vector3(0.6f, 0f, -1.6f);   // TODO(임시)

    [Tooltip("뒤쪽에서 손질 자리를 가리킬 때, 자리에서 이만큼 떨어진 곳을 왼쪽에서 가리킨다(m). 옆 자리에 선 주인공의 모자를 가리지 않게")]
    [SerializeField] private Vector3 deskOffset = new Vector3(-0.4f, 0f, 0f);    // TODO(임시)
    [Tooltip("앞쪽에서 손질 자리를 가리킬 때, 조리대에 선 주인공의 오른쪽으로 비워 두는 만큼. 왼쪽은 부엌으로 드나드는 길이다")]
    [SerializeField, Min(0f)] private float counterRoom = 70f;                   // TODO(임시)
    [Tooltip("조리대에서 칠 키를 알려 줄 때의 높이(화면 가운데가 0). 재료 통의 오른쪽이다")]
    [SerializeField] private float besideCounterY = -290f;                       // TODO(임시)
    [Tooltip("화면 위쪽 끝에 붙을 때 비워 두는 오른쪽(할 일 쪽지)과 위쪽(시계, 여는 버튼)")]
    [SerializeField] private Vector2 hudRoom = new Vector2(420f, 110f);          // TODO(임시)

    [Header("모양")]
    [Tooltip("가리키는 곳에서 푯말까지")]
    [SerializeField, Min(0f)] private float gap = 50f;                           // TODO(임시)
    [Tooltip("종이의 여백(가로, 세로)")]
    [SerializeField] private Vector2 padding = new Vector2(64f, 40f);            // TODO(임시)
    [Tooltip("푯말이 화면 끝에서 떨어져 있는 만큼")]
    [SerializeField, Min(0f)] private float screenEdge = 20f;                    // TODO(임시)
    [SerializeField] private Vector2 arrowSize = new Vector2(44f, 33f);          // TODO(임시)
    [SerializeField] private Color arrowColor = new Color(1f, 0.71f, 0.18f);
    [SerializeField, Min(1)] private int fontSize = 32;                          // TODO(임시)
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [Tooltip("둘째 줄의 크기")]
    [SerializeField, Min(1)] private int smallFontSize = 25;                     // TODO(임시)
    [SerializeField] private Color smallColor = new Color(0.48f, 0.36f, 0.22f);
    [Tooltip("흔들리는 폭과 1초에 흔들리는 횟수")]
    [SerializeField, Min(0f)] private float bob = 6f;                            // TODO(임시)
    [SerializeField, Min(0f)] private float bobsPerSecond = 0.9f;                // TODO(임시)

    private enum Side { Above, Below, Left, Right }   // 가리키는 곳에서 푯말이 있는 쪽

    private RectTransform area, sign, arrow;
    private Text label;
    private Button door;
    private bool shown;
    private float leftLimit;   // 이번에 푯말의 왼쪽 끝이 넘어가지 않을 선

    private void Awake()
    {
        area = (RectTransform)transform;
        Image paper = TempUi.CreateImage(transform, "TodoSign", Vector2.zero, Vector2.zero, Color.white);
        UiArt.Slice(paper, art.Tag);
        sign = paper.rectTransform;
        label = TempUi.CreateText(sign, "Text", new Vector2(-2f, 3f), Vector2.zero, fontSize, TextAnchor.MiddleCenter, font, inkColor);   // 종이의 그늘만큼 왼쪽 위
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        arrow = UiArt.NewPicture(sign, "Arrow", Vector2.zero, arrowSize, art.Chevron).rectTransform;
        arrow.GetComponent<Image>().color = arrowColor;
        sign.gameObject.SetActive(false);
    }

    public RectTransform Sign => shown ? sign : null;   // 떠 있는 푯말. 안내가 비춘다

    private void Start() => door = doorButton.GetComponentInChildren<Button>(true);   // ShopDoorButton이 Awake에서 만든다

    private void LateUpdate()
    {
        shown = false;
        leftLimit = float.NegativeInfinity;
        if (run.IsWorking && !player.Held && todo.Picked is TodoStep step)   // 이웃과 말하거나 문을 나서는 동안은 숨는다
            Point(step);
        sign.gameObject.SetActive(shown);
    }

    private void Point(TodoStep step)
    {
        if (step == TodoStep.Refill)
            PointToFill(todo.ToFill, "todo.sign.exit");
        else if (step == TodoStep.NewItem)
            PointToFill(todo.NewItem, "todo.sign.new.exit");
        else if (step == TodoStep.Carpenter)
            PointToPlace(carpenter.transform, carpenter.IsHere, "todo.sign.carpenter");
        else if (step == TodoStep.Hire)
            PointToPlace(hiring.transform, hiring.IsHere, "todo.sign.hire");
        else if (trip.IsOut)
            PointToShop();
        else if (step == TodoStep.Walk)
            Put(BesidePlayer, Side.Right, "todo.sign.walk");
        else if (step == TodoStep.SliceMeat)
            PointToBoard(todo.NextToSlice(ZoneType.Meat), "todo.sign.board_meat");
        else if (step == TodoStep.SliceVegetable)
            PointToBoard(todo.NextToSlice(ZoneType.Vegetable), "todo.sign.board_vegetable");
        else if (step == TodoStep.Open)
            Put(UnderDoorButton, Side.Below, "todo.sign.open");
        else if (step == TodoStep.Make)
            PointToMaking();
        else if (step == TodoStep.Serve)
            PointToGuest();
        else if (step == TodoStep.Close)
            Put(UnderDoorButton, Side.Below, "todo.sign.close");
        else if (step == TodoStep.Sleep && !bed.IsHere)
            Put(InWorld(bed.transform.position + bedOffset), Side.Below, "todo.sign.sleep");
        // 남은 손님 받기는 가리킬 자리가 없다. 쪽지의 글이면 된다
    }

    private void PointToShop()
    {
        if (trip.DoorHere == null)
            Put(InWorld(villageDoor.position + Vector3.up * 3.3f), Side.Above, "todo.sign.back");
    }

    // 그 재료를 써는 자리. 앞에 서면 눌러야 할 키를 알려 준다. 두 자리와 조리대가 화면에서 거의 한 줄로 서 있어서, 푯말은 그 줄을 비켜 놓는다
    private void PointToBoard(IngredientData item, string farKey)
    {
        if (run.HandsBusy || item == null)   // 써는 중이거나 썰 것이 없다
            return;
        StockDesk desk = board.For(other => other == item);
        if (desk.IsHere)
            PointToKey(desk, item, StockDeskView.SliceKey("todo.sign.slice", item));
        else if (areas != null && areas.HidesGuests)   // 뒤쪽: 부엌의 빈 바닥에서 가리킨다. 옆 자리에 선 주인공을 가리지 않는다
            Put(InWorld(desk.transform.position + deskOffset), Side.Left, farKey, NameOf(item));
        else   // 앞쪽: 화면 위쪽이라 아래에서 가리킨다. 조리대에 선 주인공의 오른쪽에 놓는다
        {
            leftLimit = InWorld(counter.position).x + counterRoom;
            Put(InWorld(desk.transform.position), Side.Below, farKey, NameOf(item));
        }
    }

    private bool HasChunk(IngredientData item) => board.Stock.ChunksOf(item) > 0;

    // 왼쪽 판의 재료 키. 재료가 뒤집힌 쪽에 있으면(또는 이쪽에 썰 것이 없으면) 뒤집는 키부터 알려 준다
    private void PointToKey(StockDesk desk, IngredientData item, string key)
    {
        if (!desk.Items.Contains(item))
            Put(BesidePanel, Side.Right, "todo.sign.flip", GameText.Get(desk.Zone == ZoneType.Meat ? "prep.vegetable" : "prep.meat"));
        else
            Put(BesidePanel, Side.Right, key, TypingKeyLayout.Label(desk.Keys.First(each => desk.ItemAt(each) == item)), NameOf(item));
    }

    private void PointToMaking()
    {
        if (!run.AtCounter)
        {
            Put(InWorld(counter.position + Vector3.up * 1.6f), Side.Above, "todo.sign.counter");
            return;
        }
        WorkSession session = controller.CurrentStation.Session;
        if (session == null || panel == null)   // 손님이 들어오고 있다
            return;
        string key = session.IsExact ? controller.CurrentZone == ZoneType.Meat ? "todo.sign.next_zone" : "todo.sign.finish"
            : session.Order.InOrder ? "todo.sign.keys_in_order" : "todo.sign.keys";
        Put(BesideCounter, Side.Right, key);
    }

    private void PointToGuest()
    {
        if (waiter.Carried.Count > 0)
            Put(InWorld(seats.Of(waiter.Carried[0]).dish.position + new Vector3(1.35f, 0.3f, 0f)), Side.Right, "todo.sign.serve");
        else if (run.AtCounter)
            Put(BesidePlayer, Side.Right, "todo.sign.step_out");
        else if (waiter.HintSpot == null)
        {
            Bounds top = bar.bounds;
            Put(InWorld(new Vector3(top.center.x, top.max.y + 0.7f, top.center.z)), Side.Above, "todo.sign.bar");
        }
    }

    // 마을의 한 자리. 가게에 있으면 나가는 문부터 가리킨다
    private void PointToPlace(Transform place, bool isHere, string key)
    {
        if (!trip.IsOut)
            PointToExit(key + ".exit");
        else if (!isHere)   // 앞에 서면 "E를 눌러"가 같은 자리에 뜬다
            Put(InWorld(place.position + Vector3.up * 2.6f), Side.Above, key);
    }

    private void PointToExit(string key, params object[] values)
    {
        if (trip.DoorHere != null)
            return;
        Vector3 at = shopDoors.OrderBy(spot => (spot.position - player.transform.position).sqrMagnitude).First().position;
        Put(InWorld(at + Vector3.up * 1.2f), Side.Above, key, values);
    }

    // 재료를 사서 써는 길: 나가는 문, 상점, 담을 키, 사는 키, 돌아오는 문, 써는 자리
    private void PointToFill(IngredientData item, string exitKey)
    {
        bool bought = HasChunk(item);
        StockDesk shop = market.For(other => other == item);
        if (trip.IsOut)
        {
            if (bought)
                PointToShop();
            else if (shop.IsOpen && ((IngredientMarket)shop).InCart(item) > 0)   // 담았다. 이제 사면 된다
                Put(BesidePanel, Side.Right, "todo.sign.buy_all");
            else if (shop.IsOpen)
                PointToKey(shop, item, "todo.sign.buy");
            else if (!shop.IsHere)   // 앞에 서면 "E를 눌러 물건 보기"가 같은 자리에 뜬다
                Put(InWorld(shop.transform.position + Vector3.up * 2.6f), Side.Above, "todo.sign.market");
        }
        else if (bought)
            PointToBoard(item, StockDeskView.SliceKey("todo.sign.board_item", item));
        else
            PointToExit(exitKey, NameOf(item));
    }

    private static string NameOf(IngredientData item) => GameText.Name(item.DisplayName);

    // ---------- 자리: 화면 가운데가 0 ----------

    private Vector2 InWorld(Vector3 world) => area.InverseTransformPoint((Vector2)trip.View.WorldToScreenPoint(world));
    private Vector2 BesidePlayer => InWorld(player.transform.position + Vector3.up) + Vector2.right * 60f;
    private Vector2 BesidePanel => new Vector2(area.rect.xMin + stockPanel.Reach + 10f, -205f);     // 재료 칸의 윗줄 옆
    private bool CounterOut => run.AtCounter && panel != null;                                  // 조리대와 주문서가 화면 가운데에 나와 있다
    private float CounterLeft => area.rect.xMin + area.rect.width * panel.Left;
    private float CounterRight => area.rect.xMin + area.rect.width * panel.Right;
    private Vector2 BesideCounter => new Vector2(CounterRight, besideCounterY);
    private Vector2 UnderDoorButton
    {
        get
        {
            var rect = (RectTransform)door.transform;
            return area.InverseTransformPoint(rect.TransformPoint(new Vector3(rect.rect.center.x, rect.rect.yMin - 10f, 0f)));
        }
    }

    // ---------- 푯말 ----------

    // 번역표의 글에 줄이 둘이면 둘째 줄은 작게 쓴다
    private void Put(Vector2 at, Side side, string key, params object[] values)
    {
        shown = true;
        sign.gameObject.SetActive(true);   // 꺼져 있으면 글자의 크기를 화면에 맞게 재지 못한다
        string[] lines = GameText.Get(key, values).Split(new[] { '\n' }, 2);
        label.text = lines.Length < 2 ? lines[0]
            : $"{lines[0]}\n<size={smallFontSize}><color=#{ColorUtility.ToHtmlStringRGB(smallColor)}>{lines[1]}</color></size>";
        Vector2 size = new Vector2(label.preferredWidth, label.preferredHeight) + padding;
        sign.sizeDelta = label.rectTransform.sizeDelta = size;

        Rect room = area.rect;
        bool isOver = at.y > room.yMax, isUnder = at.y < room.yMin;
        if (isOver || isUnder)   // 화면 밖이다. 그쪽 끝에 붙어 화살표로 방향을 알려 준다
        {
            side = isOver ? Side.Below : Side.Above;
            room.xMin += stockPanel.Reach;
            if (isOver)
                room.max -= hudRoom;
            at.y = isOver ? room.yMax : room.yMin;
        }

        Vector2 way = side == Side.Above ? Vector2.up : side == Side.Below ? Vector2.down : side == Side.Left ? Vector2.left : Vector2.right;
        float sway = Mathf.Sin(Time.time * bobsPerSecond * 2f * Mathf.PI) * bob;
        Vector2 place = at + way * (gap + sway) + Vector2.Scale(way, size) / 2f;
        place.x = Mathf.Max(place.x, leftLimit + size.x / 2f);
        Vector2 edge = size / 2f + Vector2.one * screenEdge;
        if (CounterOut && place.x + size.x / 2f > CounterLeft && place.x - size.x / 2f < CounterRight)   // 주문서를 덮지 않게 그 오른쪽으로, 위쪽의 평판과 시계보다는 아래로
        {
            place.x = CounterRight + edge.x;
            place.y = Mathf.Min(place.y, area.rect.yMax - hudRoom.y - edge.y);
        }
        place.x = Mathf.Clamp(place.x, room.xMin + edge.x, room.xMax - edge.x);
        place.y = Mathf.Clamp(place.y, room.yMin + edge.y, room.yMax - edge.y);
        sign.anchoredPosition = place;

        // 화면 끝에서 푯말이 밀려나도 화살표는 가리키는 곳 쪽에 남는다
        float away = arrowSize.y / 2f + 2f;
        arrow.anchoredPosition = side == Side.Left || side == Side.Right
            ? new Vector2(-way.x * (size.x / 2f + away), Mathf.Clamp(at.y - place.y, -size.y / 2f, size.y / 2f))
            : new Vector2(Mathf.Clamp(at.x - place.x, -size.x / 2f + arrowSize.x, size.x / 2f - arrowSize.x), -way.y * (size.y / 2f + away));
        arrow.localRotation = Quaternion.Euler(0f, 0f, side == Side.Above ? 0f : side == Side.Below ? 180f : side == Side.Left ? 90f : -90f);
    }
}
