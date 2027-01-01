using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 도마 앞에 서거나 마을의 재료 상점에서 E를 누르면 왼쪽에서 밀려 나오는 재료 판, 손질하는 동안 주인공 머리 위에 차오르는 초록 게이지, 잠자리의 안내.
// 섞는 동안에는 재료 그림을 가리고 키만 보인다. 칠 키가 켜진다. (시안 Docs/UI/레시피와시장_시안.html 1번)
// 보여 주기만 한다. (시안 Docs/UI/아침준비_시안.html 1번)
public class StockDeskView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private CuttingBoard board;
    [SerializeField] private IngredientMarket market;
    [SerializeField] private ShopBed bed;
    [SerializeField] private ShopSkillBook skillBook;
    [SerializeField] private BinFoodLook foodLook;
    [SerializeField] private Transform player;
    [SerializeField] private Camera view;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("판")]
    [Tooltip("판의 너비는 조리대의 칸 수를 따라 저절로 정해진다 (15칸이면 605)")]
    [SerializeField, Min(1f)] private float panelHeight = 1080f;
    [Tooltip("재료 칸에서 판의 왼쪽과 오른쪽 끝까지")]
    [SerializeField, Min(0f)] private float sideMargin = 12.5f;                // TODO(임시)
    [SerializeField, Min(0.01f)] private float slideSeconds = 0.22f;           // TODO(임시)
    [SerializeField] private Vector2 noteSize = new Vector2(440f, 520f);       // TODO(임시)
    [Tooltip("재료 칸의 크기, 칸 사이, 줄마다 오른쪽으로 밀리는 만큼 (키보드 모양)")]
    [SerializeField] private Vector2 cellSize = new Vector2(104f, 116f);       // TODO(임시)
    [SerializeField] private Vector2 cellStep = new Vector2(110f, 126f);       // TODO(임시)
    [SerializeField] private float rowShift = 18f;                             // TODO(임시)
    [Tooltip("상점에서 칸 아래에 깔리는 값 띠의 높이")]
    [SerializeField, Min(0f)] private float priceHeight = 30f;                 // TODO(임시)
    [SerializeField] private Vector2 iconAt = new Vector2(0f, 2f);             // TODO(임시)
    [SerializeField, Min(1f)] private float iconSize = 66f;                    // TODO(임시)
    [Tooltip("상점에서는 값 띠 때문에 썬 개수가 올라온다. 겹치지 않게 그림을 오른쪽으로 옮기고 줄인다")]
    [SerializeField] private Vector2 buyIconAt = new Vector2(19f, 6f);         // TODO(임시)
    [SerializeField, Min(1f)] private float buyIconSize = 50f;                 // TODO(임시)
    [Tooltip("상점에서 담은 개수를 적는 표. 재료 그림의 오른쪽 아래에 걸친다")]
    [SerializeField] private Vector2 cartAt = new Vector2(33f, -10f);          // TODO(임시)
    [SerializeField] private Vector2 cartSize = new Vector2(34f, 30f);         // TODO(임시)
    [SerializeField, Min(0f)] private float messageSeconds = 1.4f;             // TODO(임시)
    [SerializeField] private Color cellColor = new Color(0.29f, 0.14f, 0.075f);
    [SerializeField] private Color paperColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.5f, 0.4f, 0.27f);
    [SerializeField] private Color moneyColor = new Color(0.72f, 0.48f, 0.06f);
    [SerializeField] private Color lowColor = new Color(0.91f, 0.33f, 0.23f);
    [SerializeField] private Color nowColor = new Color(1f, 0.835f, 0.4f);

    [Header("섞는 동안의 키")]
    [SerializeField, Min(1)] private int strokeFontSize = 52;                  // TODO(임시)
    [Tooltip("칠 키의 바탕, 젓는 다른 키의 테두리, 젓지 않는 키의 글자")]
    [SerializeField] private Color strokeColor = new Color(0.54f, 0.35f, 0.09f);
    [SerializeField] private Color ringColor = new Color(0.78f, 0.6f, 0.235f);
    [SerializeField] private Color offColor = new Color(1f, 1f, 1f, 0.3f);

    [Header("써는 게이지")]
    [SerializeField] private Vector2 gaugeSize = new Vector2(170f, 22f);       // TODO(임시)
    [SerializeField, Min(0f)] private float gaugeEdge = 4f;                    // TODO(임시)
    [Tooltip("발에서 게이지까지(m)")]
    [SerializeField, Min(0f)] private float gaugeHeight = 2.5f;                // TODO(임시)
    [SerializeField] private Color gaugeColor = new Color(0.3f, 0.75f, 0.25f); // 초록은 사용자가 정함(2026-12-29)
    [SerializeField] private Color gaugeEmptyColor = new Color(0.55f, 0.47f, 0.36f);

    private class Cell
    {
        public RectTransform Root;
        public Key Key;
        public Image Edge;
        public Image Wood;
        public Image Icon;
        public Text KeyText;
        public Text Chunks;
        public Text Slices;
        public Image PriceTag;   // 상점에서만 보인다
        public CoinText Price;
        public Image CartTag;    // 담은 것이 있을 때만 보인다
        public Text CartCount;
    }

    private const int KeyFontSize = 26;
    private const int Rows = 3;   // 고기와 야채의 통은 세 줄이다
    private readonly List<Cell> cells = new List<Cell>();
    private Vector2 panelSize;
    private RectTransform panel;
    private CoinText money, cartTotal, cartLeft;   // 가진 돈, 담은 합계, 사고 남을 돈
    private Text title, zoneName, state, message, howTo, howToAll, flip, hint;
    private Text menuTip;   // 준비된 메뉴의 수와 팁
    private RectTransform gauge;
    private Image gaugeFill;
    private StockDesk shown;   // 판에 보이는 자리. 들어가는 동안에도 남는다
    private float slid;
    private float messageUntil;

    public bool IsOut => slid >= 1f;                 // 판이 다 나왔다
    public int DemoCart { get; set; }                // 안내의 시범: 첫 재료를 이만큼 담은 것처럼 보인다. 진짜 장바구니는 그대로다
    public string DemoKey => shown != null && DemoItem != null ? TypingKeyLayout.Label(shown.Keys.First(key => shown.ItemAt(key) == DemoItem)) : "";
    private IngredientData DemoItem => shown.Items.FirstOrDefault();
    public float Reach { get; private set; }   // 판이 화면 왼쪽을 덮은 폭
    public Transform HintSpot => market.Here is StockDesk shop && !shop.IsOpen ? shop.transform : null;   // "E를 눌러 물건 보기"를 띄울 상점. 없으면 null

    private void Awake()
    {
        // 조리대와 같은 키가 같은 자리에 놓인다. 칸이 늘면 판도 넓어진다
        Key[][] rows = TypingKeyLayout.Rows.Take(Rows).Select(row => row.Where(run.Rules.Level.Keys.Contains).ToArray()).ToArray();
        panelSize = new Vector2(sideMargin * 2f + cellSize.x + (rows.Max(row => row.Length) - 1) * cellStep.x + (Rows - 1) * rowShift, panelHeight);
        panel = (RectTransform)new GameObject("StockPanel", typeof(RectTransform)).transform;
        panel.SetParent(transform, false);
        panel.sizeDelta = panelSize;
        art.NewBoard(panel, "Board", new Vector2(6f, 0f), panelSize + new Vector2(12f, 0f));   // 오른쪽 테두리는 칸의 바깥에 있다
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0f, 0.5f);   // 화면 왼쪽 끝에 붙는다
        BuildNote();
        for (int row = 0; row < Rows; row++)
            for (int column = 0; column < rows[row].Length; column++)
                cells.Add(NewCell(rows[row][column], column, row));

        gauge = TempUi.CreateImage(transform, "SliceGauge", Vector2.zero, gaugeSize + Vector2.one * gaugeEdge * 2f, inkColor).rectTransform;
        TempUi.CreateImage(gauge, "Empty", Vector2.zero, gaugeSize, gaugeEmptyColor);
        gaugeFill = TempUi.CreateImage(gauge, "Fill", new Vector2(-gaugeSize.x / 2f, 0f), gaugeSize, gaugeColor);
        gaugeFill.rectTransform.pivot = new Vector2(0f, 0.5f);

        hint = TempUi.CreateText(transform, "Hint", new Vector2(0f, -470f), new Vector2(1200f, 60f), 38, TextAnchor.MiddleCenter, font, paperColor);
        var rim = hint.gameObject.AddComponent<Outline>();
        rim.effectColor = inkColor;
        rim.effectDistance = new Vector2(3f, 3f);
        panel.gameObject.SetActive(false);
    }

    private void Start()
    {
        foreach (StockDesk desk in board.Group.Concat(market.Group))
        {
            desk.Accepted += OnAccepted;
            desk.Refused += OnRefused;
        }
        foreach (IngredientMarket shop in market.Group)
        {
            shop.Removed += OnRemoved;
            shop.Bought += OnBought;
        }
    }

    private void OnDestroy()
    {
        foreach (StockDesk desk in board.Group.Concat(market.Group))
        {
            desk.Accepted -= OnAccepted;
            desk.Refused -= OnRefused;
        }
        foreach (IngredientMarket shop in market.Group)
        {
            shop.Removed -= OnRemoved;
            shop.Bought -= OnBought;
        }
        money.transform.DOKill();
        foreach (Cell cell in cells)
            cell.Root.DOKill();
    }

    private void LateUpdate()
    {
        StockDesk here = board.Here != null ? board.Here : market.Here;
        bool open = here != null && here.IsOpen;
        if (open)
            shown = here;
        slid = Mathf.MoveTowards(slid, open ? 1f : 0f, Time.deltaTime / slideSeconds);
        panel.gameObject.SetActive(slid > 0f);
        Reach = (1f - (1f - slid) * (1f - slid)) * panelSize.x;
        panel.anchoredPosition = new Vector2(Reach - panelSize.x, 0f);
        if (slid > 0f)
            Refresh();

        CuttingBoard cutter = board.Cutter;
        gauge.gameObject.SetActive(cutter != null);
        if (cutter != null)
        {
            gauge.position = (Vector2)view.WorldToScreenPoint(player.position + Vector3.up * gaugeHeight);
            gaugeFill.rectTransform.sizeDelta = new Vector2(gaugeSize.x * cutter.Progress, gaugeSize.y);
        }
        hint.text = !view.enabled ? ""   // 마을에 나가 있다. 아래쪽은 대화창이 쓴다
            : bed.IsHere ? GameText.Get(bed.Hint)
            : skillBook.IsHere ? GameText.Get("shop.cauldron")
            : run.IsEvening ? GameText.Get("shop.go_bed") : "";
    }

    private void Refresh()
    {
        var desk = shown as CuttingBoard;       // 상점이면 null
        var shop = shown as IngredientMarket;   // 도마면 null
        bool cutting = desk != null, mixing = cutting && desk.IsMixing;
        IngredientData current = cutting ? desk.Current : null;
        title.text = GameText.Get(OwnKey(cutting ? "prep.title" : "prep.market"));
        zoneName.text = ZoneName(shown.Zone);
        money.Show(day.Progress.Money, GameText.Get("shop.receipt.money") + "  {0}");
        menuTip.text = MenuTipView.TextOf(run);
        state.text = current == null ? ""
            : GameText.Get(mixing ? "prep.mixing" : SliceKey("prep.slicing", current), GameText.Name(current.DisplayName))
              + (desk.Waiting.Count > 0 ? "\n" + GameText.Get("prep.next", desk.Waiting.Count) : "");
        if (Time.time >= messageUntil)
            message.text = "";
        howTo.text = GameText.Get(mixing ? "prep.mix" : cutting ? OwnKey("prep.slice") : "prep.buy");
        howToAll.text = GameText.Get(mixing ? "prep.mix_wait" : cutting ? "prep.slice_all" : "prep.cart.keys");
        ShowCart(shop);
        flip.text = !cutting ? GameText.Get("window.close") : !shown.CanFlip ? "" : GameText.Get("prep.flip", ZoneName(shown.Zone == ZoneType.Meat ? ZoneType.Vegetable : ZoneType.Meat));

        for (int i = 0; i < cells.Count; i++)
        {
            Cell cell = cells[i];
            IngredientData item = shown.ItemAt(cell.Key);
            cell.Root.gameObject.SetActive(item != null || mixing);
            ShowKeyOnly(cell, mixing);
            if (mixing)
            {
                bool next = cell.Key == desk.NextStroke, ring = CuttingBoard.IsStroke(cell.Key);
                cell.Edge.color = next ? nowColor : ring ? ringColor : inkColor;
                cell.Wood.color = next ? strokeColor : cellColor;
                cell.KeyText.color = ring ? Color.white : offColor;
                continue;
            }
            if (item == null)
                continue;
            int chunks = shown.Stock.ChunksOf(item);
            cell.Icon.sprite = foodLook.Find(item)?.icon;
            cell.Icon.enabled = cell.Icon.sprite != null;
            cell.Chunks.text = chunks > 0 ? $"+{chunks}" : "";   // 아직 안 썬 덩어리
            cell.Slices.text = shown.Stock.SlicesOf(item).ToString();
            cell.Slices.color = board.IsLow(item) ? lowColor : Color.white;
            cell.Icon.rectTransform.anchoredPosition = cutting ? iconAt : buyIconAt;
            cell.Icon.rectTransform.sizeDelta = Vector2.one * (cutting ? iconSize : buyIconSize);
            cell.Slices.rectTransform.anchoredPosition = cutting ? Vector2.zero : Vector2.up * priceHeight;
            cell.PriceTag.gameObject.SetActive(!cutting);
            cell.Price.Show(market.PriceOf(item));
            int inCart = cutting ? 0 : DemoCart > 0 && item == DemoItem ? DemoCart : shop.InCart(item);
            cell.CartTag.gameObject.SetActive(inCart > 0);
            cell.CartCount.text = inCart.ToString();
            cell.Edge.color = item == current || inCart > 0 ? nowColor : board.IsLow(item) ? lowColor : inkColor;
        }
    }

    // 담은 것이 있을 때만 합계와 사고 남을 돈을 적는다
    private void ShowCart(IngredientMarket shop)
    {
        bool demo = shop != null && DemoCart > 0;
        bool filled = demo || shop != null && !shop.IsCartEmpty;
        cartTotal.gameObject.SetActive(filled);
        cartLeft.gameObject.SetActive(filled);
        if (!filled)
            return;
        int total = demo ? shop.PriceOf(DemoItem) * DemoCart : shop.CartTotal;
        cartTotal.Show(total, GameText.Get("prep.cart.total") + "  {0}");
        cartLeft.Show(Mathf.Max(0, day.Progress.Money - total), GameText.Get("prep.cart.left") + "  {0}");   // 담은 뒤에 시급이 나가면 모자랄 수 있다
    }

    // 섞는 동안에는 칸에 키만 크게 보인다. 끝나면 그림과 개수가 돌아온다
    private void ShowKeyOnly(Cell cell, bool only)
    {
        cell.KeyText.fontSize = only ? strokeFontSize : KeyFontSize;
        cell.KeyText.alignment = only ? TextAnchor.MiddleCenter : TextAnchor.UpperLeft;
        cell.Chunks.enabled = cell.Slices.enabled = !only;
        if (only)
        {
            cell.Icon.enabled = false;
            cell.PriceTag.gameObject.SetActive(false);
            cell.CartTag.gameObject.SetActive(false);
            return;
        }
        cell.Wood.color = cellColor;
        cell.KeyText.color = Color.white;
    }

    private Cell CellOf(IngredientData item) => cells.FirstOrDefault(cell => shown.ItemAt(cell.Key) == item);

    private void OnAccepted(IngredientData item) => Punch(item, 0.18f);
    private void OnRemoved(IngredientData item) => Punch(item, -0.14f);   // 뺄 때는 움츠린다

    // 산 칸들이 함께 튀고, 줄어든 돈도 튄다
    private void OnBought(IngredientData[] items)
    {
        foreach (IngredientData item in items)
            Punch(item, 0.18f);
        money.transform.DOKill(true);
        money.transform.DOPunchScale(Vector3.one * 0.18f, 0.25f, 1, 0f);
    }

    private void Punch(IngredientData item, float size)
    {
        RectTransform cell = shown == null ? null : CellOf(item)?.Root;   // 뒤집힌 쪽의 재료면 없다
        if (cell == null)
            return;
        cell.DOKill(true);
        cell.DOPunchScale(Vector3.one * size, 0.25f, 1, 0f);
    }

    private void OnRefused(IngredientData item, string reason)
    {
        message.text = item != null && item.NeedsMix ? GameText.Get(reason, GameText.Name(item.MixWith.DisplayName)) : GameText.Get(reason);   // {0}은 섞을 재료
        messageUntil = Time.time + messageSeconds;
        RectTransform cell = shown != null && item != null ? CellOf(item)?.Root : null;
        if (cell == null)
            return;
        cell.DOKill(true);
        cell.DOShakeAnchorPos(0.25f, new Vector2(10f, 0f), 25, 0f);
    }

    // 한쪽 재료만 다루는 자리는 이름과 말이 따로 있다
    private string OwnKey(string key) => shown.CanFlip ? key : key + (shown.Zone == ZoneType.Meat ? "_meat" : "_vegetable");

    // 소스처럼 담는 재료는 "썰기" 대신 "담기"라고 적는다. 하는 일은 같다 (사용자, 2026-12-30). 썰지 않고 섞는 허니머스터드는 "섞기"
    public static string SliceKey(string key, IngredientData item) => !item.IsPoured ? key : key + (item.NeedsMix ? "_mix" : "_sauce");

    private static string ZoneName(ZoneType zone) => GameText.Get(zone == ZoneType.Meat ? "prep.meat" : "prep.vegetable");

    private void BuildNote()
    {
        Image paper = art.NewCard(panel, "Note", new Vector2(0f, panelSize.y / 2f - noteSize.y / 2f - 30f), noteSize, Color.white);
        art.NewPin(paper);
        RectTransform note = paper.rectTransform;
        float top = noteSize.y / 2f, wide = noteSize.x - 40f;
        title = Line("Title", 45f, 44, inkColor);
        zoneName = Line("Zone", 95f, 28, dimColor);
        money = CoinText.Create(note, "Money", new Vector2(0f, top - 142f), new Vector2(wide, 60f), 34, 0.5f, font, moneyColor, art);
        menuTip = Line("MenuTip", 187f, 25, dimColor);
        state = Line("State", 245f, 32, inkColor);
        cartTotal = CoinText.Create(note, "CartTotal", new Vector2(0f, top - 232f), new Vector2(wide, 40f), 32, 0.5f, font, inkColor, art);   // 도마의 state와 같은 자리
        cartLeft = CoinText.Create(note, "CartLeft", new Vector2(0f, top - 270f), new Vector2(wide, 36f), 26, 0.5f, font, dimColor, art);
        message = Line("Message", 310f, 30, lowColor);
        howTo = Line("HowTo", 365f, 25, inkColor);
        howToAll = Line("HowToAll", 415f, 25, inkColor);
        flip = Line("Flip", 465f, 25, inkColor);

        Text Line(string lineName, float down, int fontSize, Color color) =>
            TempUi.CreateText(note, lineName, new Vector2(0f, top - down), new Vector2(wide, 60f), fontSize, TextAnchor.MiddleCenter, font, color);
    }

    private Cell NewCell(Key key, int column, int row)
    {
        float left = -panelSize.x / 2f + sideMargin + cellSize.x / 2f;
        float bottom = -panelSize.y / 2f + 25f + cellSize.y / 2f;
        var at = new Vector2(left + column * cellStep.x + row * rowShift, bottom + (Rows - 1 - row) * cellStep.y);
        var cell = new Cell { Key = key, Edge = TempUi.CreateImage(panel, $"Cell_{key}", at, cellSize, inkColor) };
        cell.Root = cell.Edge.rectTransform;
        cell.Wood = TempUi.CreateImage(cell.Root, "Wood", Vector2.zero, cellSize - Vector2.one * 8f, cellColor);
        cell.Icon = TempUi.CreateImage(cell.Root, "Icon", iconAt, Vector2.one * iconSize, Color.white);
        cell.Icon.preserveAspect = true;
        Vector2 area = cellSize - new Vector2(16f, 12f);
        cell.KeyText = TempUi.CreateText(cell.Root, "Key", Vector2.zero, area, KeyFontSize, TextAnchor.UpperLeft, font, Color.white);
        cell.KeyText.text = TypingKeyLayout.Label(key);
        cell.Chunks = TempUi.CreateText(cell.Root, "Chunks", Vector2.zero, area, 24, TextAnchor.UpperRight, font, nowColor);
        cell.Slices = TempUi.CreateText(cell.Root, "Slices", Vector2.zero, area, 24, TextAnchor.LowerLeft, font, Color.white);
        var tag = new Vector2(cellSize.x - 8f, priceHeight);
        cell.PriceTag = TempUi.CreateImage(cell.Root, "PriceTag", new Vector2(0f, (priceHeight - cellSize.y) / 2f + 4f), tag, paperColor);
        cell.Price = CoinText.Create(cell.PriceTag.transform, "Price", Vector2.zero, tag, 23, 0.5f, font, inkColor, art);
        cell.CartTag = TempUi.CreateImage(cell.Root, "CartTag", cartAt, cartSize, nowColor);
        cell.CartCount = TempUi.CreateText(cell.CartTag.transform, "Count", Vector2.zero, cartSize, 24, TextAnchor.MiddleCenter, font, inkColor);
        return cell;
    }
}
