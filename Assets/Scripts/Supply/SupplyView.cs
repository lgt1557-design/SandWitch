using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 발주 화면: 왼쪽에 재고·발주 메뉴와 탭, 위에 여유 공간과 돈, 가운데 표, 오른쪽 아래 발주 완료. (기획서 4.13, Docs/스케치/발주앱.png)
// 보여 주고 누른 것을 전하기만 한다. 수량은 SupplyOrder, 재고는 SupplyController가 안다.
// TODO(임시): 회색 임시 UI. 시작할 때 스스로 그린다.
[RequireComponent(typeof(RectTransform))]
public class SupplyView : MonoBehaviour
{
    private const string NoSpace = "창고 공간이 부족합니다. 창고를 확장하거나 다른 주문을 취소하고 다시 주문해주세요.";
    private const float RowHeight = 58f;

    private static readonly Color FrameColor = new Color(0.12f, 0.12f, 0.15f);
    private static readonly Color ScreenColor = new Color(0.2f, 0.2f, 0.25f);
    private static readonly Color LineColor = new Color(0.27f, 0.27f, 0.33f);
    private static readonly Color ChosenColor = new Color(0.25f, 0.45f, 0.7f);
    private static readonly Color ButtonColor = new Color(0.3f, 0.3f, 0.38f);
    private static readonly string[] TabNames = { "고기", "야채", "기타" };

    [SerializeField] private SupplyController supply;
    [SerializeField] private DayController day;
    [Tooltip("마우스 입력. 밤 전투의 것과 겹치지 않게 발주 화면에서만 켠다")]
    [SerializeField] private GameObject mouseInput;

    // 표의 한 줄. 탭을 바꾸면 같은 줄에 다른 품목을 쓴다.
    private class Row
    {
        public SupplyItem Item;
        public GameObject Root;
        public Text Name;
        public Text Cost;
        public InputField Count;
        public Text Stock;
        public Text Total;
        public GameObject Minus;
        public GameObject Plus;
    }

    private readonly List<Row> rows = new List<Row>();
    private readonly List<(Image image, bool ordering, SupplyTab tab)> tabs = new List<(Image, bool, SupplyTab)>();
    private GameObject page;
    private Text infoText;
    private Text costHeader;
    private Text totalHeader;
    private Text messageText;
    private Text confirmText;
    private bool ordering = true;   // 발주 메뉴인가, 재고 메뉴인가
    private SupplyTab tab;

    private void Awake()
    {
        page = TempUi.CreateImage(transform, "SupplyPage", Vector2.zero, new Vector2(4000f, 4000f), FrameColor).gameObject;
        Transform root = page.transform;
        TempUi.CreateImage(root, "Screen", new Vector2(0f, 30f), new Vector2(1640f, 880f), ScreenColor);

        BuildMenu(root, "재고", 400f, false);
        BuildMenu(root, "발주", 70f, true);
        infoText = TempUi.CreateText(root, "Info", new Vector2(150f, 415f), new Vector2(1260f, 60f), 28, TextAnchor.MiddleLeft);

        TempUi.CreateImage(root, "Header", new Vector2(150f, 345f), new Vector2(1300f, 50f), LineColor);
        CreateCell(root, "사진", -440f, 345f, 100f);
        CreateCell(root, "품목 이름", -230f, 345f, 280f);
        costHeader = CreateCell(root, "단가", 20f, 345f, 180f);
        CreateCell(root, "수량", 290f, 345f, 280f);
        totalHeader = CreateCell(root, "품목별 총 금액", 620f, 345f, 260f);

        int rowCount = supply.Rules.items.GroupBy(item => item.Tab).Max(group => group.Count());
        for (int i = 0; i < rowCount; i++)
            rows.Add(CreateRow(root, 285f - i * RowHeight));

        messageText = TempUi.CreateText(root, "Message", new Vector2(-120f, -460f), new Vector2(1300f, 50f), 26, TextAnchor.MiddleLeft);
        messageText.color = new Color(1f, 0.45f, 0.45f);
        confirmText = TempUi.CreateButton(root, "Confirm", new Vector2(690f, -460f), new Vector2(260f, 70f), 32, supply.Confirm);
        page.SetActive(false);
        mouseInput.SetActive(false);
    }

    private void Update()
    {
        bool open = supply.Order != null;
        if (open != page.activeSelf)
        {
            page.SetActive(open);
            mouseInput.SetActive(open);
            if (open)
                Show(true, SupplyTab.Meat);
        }
    }

    private void BuildMenu(Transform root, string title, float top, bool isOrder)
    {
        TempUi.CreateText(root, title, new Vector2(-660f, top), new Vector2(240f, 60f), 38, TextAnchor.MiddleCenter).text = title;
        for (int i = 0; i < TabNames.Length; i++)
        {
            var target = (SupplyTab)i;
            Text label = TempUi.CreateButton(root, TabNames[i], new Vector2(-640f, top - 65f - i * 62f), new Vector2(200f, 54f), 28,
                                             () => Show(isOrder, target));
            tabs.Add((label.GetComponentInParent<Image>(), isOrder, target));
        }
    }

    private Row CreateRow(Transform root, float y)
    {
        var row = new Row { Root = TempUi.CreateImage(root, "Row", new Vector2(150f, y), new Vector2(1300f, RowHeight - 4f), LineColor * 0.85f).gameObject };
        Transform parent = row.Root.transform;
        TempUi.CreateImage(parent, "Picture", new Vector2(-590f, 0f), new Vector2(44f, 44f), ButtonColor);   // TODO(임시): 재료 그림이 생기면 넣는다
        row.Name = CreateCell(parent, "", -380f, 0f, 280f);
        row.Cost = CreateCell(parent, "", -130f, 0f, 180f);
        row.Stock = CreateCell(parent, "", 140f, 0f, 280f);
        row.Total = CreateCell(parent, "", 470f, 0f, 260f);
        row.Minus = CreateStep(parent, "-", 40f, () => SetCount(row, supply.Order.CountOf(row.Item) - 1));
        row.Plus = CreateStep(parent, "+", 240f, () => SetCount(row, supply.Order.CountOf(row.Item) + 1));
        row.Count = TempUi.CreateNumberField(parent, "Count", new Vector2(140f, 0f), new Vector2(120f, 46f), 28);
        row.Count.onValueChanged.AddListener(text => SetCount(row, int.TryParse(text, out int count) ? count : 0));
        row.Count.onEndEdit.AddListener(_ => WriteCount(row));
        return row;
    }

    private static GameObject CreateStep(Transform parent, string label, float x, UnityEngine.Events.UnityAction onClick) =>
        TempUi.CreateButton(parent, label, new Vector2(x, 0f), new Vector2(60f, 46f), 32, onClick).transform.parent.gameObject;

    private static Text CreateCell(Transform parent, string text, float x, float y, float width)
    {
        Text cell = TempUi.CreateText(parent, "Cell", new Vector2(x, y), new Vector2(width, 46f), 26, TextAnchor.MiddleCenter);
        cell.text = text;
        return cell;
    }

    private void Show(bool showOrder, SupplyTab showTab)
    {
        ordering = showOrder;
        tab = showTab;
        messageText.text = "";
        foreach ((Image image, bool isOrder, SupplyTab target) in tabs)
            image.color = isOrder == ordering && target == tab ? ChosenColor : ButtonColor;
        costHeader.text = ordering ? "단가" : "";
        totalHeader.text = ordering ? "품목별 총 금액" : "";

        List<SupplyItem> items = supply.Rules.items.Where(item => item.Tab == tab).ToList();
        for (int i = 0; i < rows.Count; i++)
        {
            Row row = rows[i];
            row.Root.SetActive(i < items.Count);
            if (i >= items.Count)
                continue;

            row.Item = items[i];
            row.Name.text = items[i].IsBundle && ordering ? $"{items[i].Name} ({supply.Rules.bundleSize}개)" : items[i].Name;
            row.Cost.text = ordering ? $"{items[i].cost:N0}원" : "";
            row.Stock.text = ordering ? "" : $"{supply.UnitsOf(items[i])}{(items[i].IsBundle ? "개" : "장")}";
            row.Count.gameObject.SetActive(ordering);
            row.Minus.SetActive(ordering);
            row.Plus.SetActive(ordering);
            WriteCount(row);
        }
        RefreshTotals();
    }

    private void SetCount(Row row, int count)
    {
        messageText.text = supply.Order.TrySet(row.Item, count) ? "" : NoSpace;
        // 숫자를 지우고 다시 적는 중에는 칸을 비워 둔다
        if (row.Count.text != "" || count != 0)
            WriteCount(row);
        RefreshTotals();
    }

    private void WriteCount(Row row)
    {
        if (supply.Order != null)
            row.Count.SetTextWithoutNotify(supply.Order.CountOf(row.Item).ToString());
    }

    private void RefreshTotals()
    {
        SupplyOrder order = supply.Order;
        string money = day.Money < 0 ? $"<color=#ff5a5a>{day.Money:N0}원</color>" : $"{day.Money:N0}원";
        infoText.text = $"주문 가능 여유 공간: {order.SpaceLeft}칸        보유 금액: {money}" +
                        (ordering ? $"        주문 시 총 금액: {order.TotalCost:N0}원" : "");
        confirmText.text = order.TotalCount > 0 ? "발주 완료" : "발주 없음";
        foreach (Row row in rows)
            if (row.Root.activeSelf)
                row.Total.text = ordering ? $"{order.CountOf(row.Item) * row.Item.cost:N0}원" : "";
    }
}
