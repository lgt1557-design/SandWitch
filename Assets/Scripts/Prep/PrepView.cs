using System.Linq;
using System.Text;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 손질 화면의 글자: 지금 재료의 작업서, 다음 재료, 판정, 창고 상태. (기획서 4.5)
// 보여 주기만 한다. 정보는 PrepController에서 읽는다.
// TODO(임시): 회색 임시 UI. 시작할 때 스스로 그린다. 디자인은 HTML 시안으로 고른다.
[RequireComponent(typeof(RectTransform))]
public class PrepView : MonoBehaviour
{
    [SerializeField] private PrepController controller;

    [Header("판정 연출 (입력을 막지 않는다)")]
    [SerializeField] private Color perfectColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color goodColor = new Color(0.5f, 0.9f, 0.5f);
    [SerializeField, Min(0f)] private float verdictHoldSeconds = 0.5f;
    [SerializeField, Min(0f)] private float verdictFadeSeconds = 0.4f;

    private Text receiptTitle;
    private Text receiptLines;
    private Text nextText;
    private Text verdictText;
    private Text comboText;
    private Text stockHeader;
    private GameObject stockPanel;
    private Text stockText;
    private Text messageText;
    private Image lookImage;   // 오른쪽: 손질되어 가는 재료의 그림. 그림이 없으면 회색 칸에 글자
    private Text lookText;
    private Sprite shownSprite;
    private bool stockOpen;

    // 배치 (구현 중 결정 2026-12-19, 사용자 그림): 위 가운데 영수증, 오른쪽 위 다음 재료, 왼쪽 도구 9칸(씬의 KeyGrid),
    // 오른쪽 재료 모습, 왼쪽 위 접는 재고 목록, 영수증 아래 판정·안내. 좌표는 1920×1080 화면 가운데 기준.
    [Header("배치 (TODO(임시): 디자인은 UI 시안으로 정함)")]
    [SerializeField] private Vector2 receiptPosition = new Vector2(0f, 330f);
    [SerializeField] private Vector2 receiptSize = new Vector2(480f, 320f);
    [SerializeField] private Color receiptColor = new Color(0.97f, 0.95f, 0.88f, 1f);
    [SerializeField] private Vector2 nextPosition = new Vector2(740f, 290f);
    [SerializeField] private Vector2 lookPosition = new Vector2(400f, -140f);
    [SerializeField] private Vector2 lookSize = new Vector2(640f, 520f);
    [SerializeField] private Vector2 stockPosition = new Vector2(-760f, 320f);
    [SerializeField, Min(100f)] private float stockPanelHeight = 500f;
    [SerializeField] private Color lookEmptyColor = new Color(1f, 1f, 1f, 0.12f);
    [SerializeField, Min(0f)] private float lookPunch = 0.08f;

    private const string ReceiptDoneColor = "#9a9488";

    private void Awake()
    {
        Image shade = TempUi.CreateImage(transform, "Shade", Vector2.zero, new Vector2(4000f, 4000f), new Color(0f, 0f, 0f, 0.55f));
        shade.transform.SetAsFirstSibling();   // 키 격자보다 뒤에 그린다

        BuildReceipt();
        nextText = TempUi.CreateText(transform, "Next", nextPosition, new Vector2(360f, 320f), 26, TextAnchor.UpperLeft);
        messageText = TempUi.CreateText(transform, "Message", receiptPosition + new Vector2(0f, -receiptSize.y / 2f - 35f), new Vector2(900f, 50f), 28, TextAnchor.MiddleCenter);
        verdictText = TempUi.CreateText(transform, "Verdict", receiptPosition + new Vector2(0f, -receiptSize.y / 2f - 100f), new Vector2(600f, 90f), 60, TextAnchor.MiddleCenter);
        comboText = TempUi.CreateText(transform, "Combo", receiptPosition + new Vector2(0f, -receiptSize.y / 2f - 160f), new Vector2(600f, 40f), 28, TextAnchor.MiddleCenter);
        lookImage = TempUi.CreateImage(transform, "Look", lookPosition, lookSize, lookEmptyColor);
        lookImage.preserveAspect = true;
        lookText = TempUi.CreateText(lookImage.transform, "LookText", Vector2.zero, lookSize - new Vector2(30f, 30f), 30, TextAnchor.MiddleCenter);
        lookText.horizontalOverflow = HorizontalWrapMode.Wrap;
        BuildStock();   // 펼친 목록이 키 격자를 덮도록 맨 마지막에 그린다

        controller.IngredientFinished += ShowVerdict;
    }

    // 영수증: 밝은 종이에 제목(재료 이름)과 단계마다 한 줄.
    private void BuildReceipt()
    {
        Image paper = TempUi.CreateImage(transform, "Receipt", receiptPosition, receiptSize, receiptColor);
        float top = receiptSize.y / 2f;
        receiptTitle = TempUi.CreateText(paper.transform, "Title", new Vector2(0f, top - 40f), new Vector2(receiptSize.x - 40f, 50f), 36, TextAnchor.MiddleCenter);
        receiptTitle.color = Color.black;
        Image rule = TempUi.CreateImage(paper.transform, "Rule", new Vector2(0f, top - 72f), new Vector2(receiptSize.x - 50f, 2f), new Color(0f, 0f, 0f, 0.35f));
        rule.raycastTarget = false;
        receiptLines = TempUi.CreateText(paper.transform, "Lines", new Vector2(0f, -40f), new Vector2(receiptSize.x - 60f, receiptSize.y - 110f), 30, TextAnchor.UpperLeft);
        receiptLines.color = new Color(0.12f, 0.12f, 0.12f);
        receiptLines.lineSpacing = 1.15f;
    }

    // 왼쪽 위 재고: 머리를 누르면 펼치고 접는다. 처음에는 접혀 있다.
    private void BuildStock()
    {
        stockHeader = TempUi.CreateButton(transform, "", stockPosition, new Vector2(380f, 44f), 22, ToggleStock);
        stockHeader.alignment = TextAnchor.MiddleLeft;
        stockHeader.rectTransform.sizeDelta = new Vector2(350f, 44f);
        TempUi.CreateText(transform, "EscHint", stockPosition + new Vector2(0f, -40f), new Vector2(380f, 30f), 20, TextAnchor.MiddleLeft)
            .text = "Esc: 매장으로";

        float panelHeight = stockPanelHeight;
        Image panel = TempUi.CreateImage(transform, "StockPanel", stockPosition + new Vector2(0f, -22f - panelHeight / 2f), new Vector2(380f, panelHeight), new Color(0.1f, 0.1f, 0.13f, 0.95f));
        stockPanel = panel.gameObject;
        stockText = TempUi.CreateText(panel.transform, "Stock", Vector2.zero, new Vector2(340f, panelHeight - 30f), 22, TextAnchor.UpperLeft);
        stockPanel.SetActive(stockOpen);
    }

    private void ToggleStock()
    {
        stockOpen = !stockOpen;
        stockPanel.SetActive(stockOpen);
    }

    private void OnDestroy()
    {
        if (controller != null)
            controller.IngredientFinished -= ShowVerdict;
    }

    private void Update()
    {
        WorkSession session = controller.Session;
        receiptTitle.text = session != null ? $"<b>{session.Order.Title}</b>" : "";
        receiptLines.text = session != null
            ? WorkSheetText.BuildLines(session, ReceiptDoneColor)
            : BuildNothingLeft();
        nextText.text = $"<b>다음 재료</b>\n{string.Join("\n", controller.Tray.Skip(1).Select(item => item.DisplayName))}";
        StockRoom stock = controller.Stock;
        stockHeader.text = $"{(stockOpen ? "▼" : "▶")} 손질대 재고   백업 냉장고 {stock.BackupCount}/{stock.BackupLimit}";
        if (stockOpen)
            stockText.text = BuildStockList();
        messageText.text = controller.IsReadyToFinish ? "Enter: 완료"
            : !string.IsNullOrEmpty(controller.Message) ? controller.Message
            : controller.SupplyWarning;
        ShowLook(controller.CurrentLook);
    }

    // 모습이 바뀌면 살짝 튕긴다. 입력을 막지 않는다.
    private void ShowLook(PrepLook look)
    {
        bool hasLook = look != null;
        lookImage.enabled = hasLook;
        lookText.enabled = hasLook;
        if (!hasLook)
            return;

        string text = look.sprite == null ? look.text : "";
        if (look.sprite == shownSprite && lookText.text == text)
            return;

        shownSprite = look.sprite;
        lookImage.sprite = look.sprite;
        lookImage.color = look.sprite != null ? Color.white : lookEmptyColor;
        lookText.text = text;
        lookImage.transform.DOKill(true);
        lookImage.transform.DOPunchScale(Vector3.one * lookPunch, 0.15f);
    }

    private string BuildNothingLeft() => controller.Stock.BackupSpace <= 0
        ? "백업 냉장고가 꽉 찼습니다."
        : "손질할 재료가 없습니다.";

    private string BuildStockList()
    {
        StockRoom stock = controller.Stock;
        var sb = new StringBuilder();
        sb.AppendLine("<size=18>재료: 백업 통 (손질 전)</size>");
        foreach (IngredientData ingredient in controller.Rules.Ingredients)
            sb.AppendLine($"{ingredient.DisplayName}: {stock.BackupOf(ingredient)} ({stock.RawOf(ingredient)})");
        return sb.ToString();
    }

    private void ShowVerdict(TypingVerdict verdict)
    {
        bool perfect = verdict == TypingVerdict.Perfect;   // 틀린 키가 들어가지 않으므로 Bad는 없다
        verdictText.DOKill();
        verdictText.transform.DOKill();
        verdictText.text = perfect ? "Perfect!" : "Good";
        verdictText.color = perfect ? perfectColor : goodColor;
        verdictText.transform.localScale = Vector3.one;
        verdictText.transform.DOPunchScale(Vector3.one * 0.3f, 0.2f);
        verdictText.DOFade(0f, verdictFadeSeconds).SetDelay(verdictHoldSeconds);

        int combo = controller.Combo.Combo;
        comboText.text = combo >= 2 ? $"{combo} Combo" : "";
    }
}
