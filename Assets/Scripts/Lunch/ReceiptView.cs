using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 하루의 정산. 영업한 날 잠자리에 들면 나온다. 영수증에 줄이 하나씩 찍히고 오늘 번 돈이 차오른다. 그 아래에 직원에게 준 시급의 합을 적는다. 보여 주기만 한다. (시안 Docs/UI/정산_시안.html 1번)
// 숫자는 장부(LunchLedger)와 가게의 진행(ShopProgress)에서 읽는다. 위에서부터 더하고 빼면 오늘 번 돈이 된다.
// 돈 아래에 오늘 쌓은 평판과 오늘 열린 것을 덧붙인다. (시안 Docs/UI/평판_시안.html 1번)
public class ReceiptView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private UiArt art;
    [SerializeField] private Font font;
    [SerializeField] private BinFoodLook foodLook;   // 재료의 그림

    [Header("모양")]
    [SerializeField] private Vector2 paperSize = new Vector2(740f, 1000f);     // TODO(임시)
    [SerializeField, Min(1f)] private float lineWidth = 560f;                 // TODO(임시)
    [SerializeField, Min(1f)] private float lineHeight = 58f;                 // TODO(임시)
    [Tooltip("줄 이름 바로 아래에 작게 적는 \"가게 덕분\"의 자리와 글자 크기. 줄을 더하지 않고 줄 사이에 넣는다")]
    [SerializeField] private Vector2 fromShopOffset = new Vector2(2f, -28f);   // TODO(임시)
    [SerializeField, Min(1)] private int fromShopSize = 21;                   // TODO(임시)
    [SerializeField] private Color shadeColor = new Color(0.12f, 0.07f, 0.03f, 0.5f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.5f, 0.4f, 0.27f);
    [SerializeField] private Color tipColor = new Color(0.72f, 0.48f, 0.06f);
    [SerializeField] private Color lossColor = new Color(0.76f, 0.23f, 0.13f);

    [Header("빠르기(초). 모두 더해 ShopDay의 settleSeconds보다 짧게")]
    [Tooltip("잠자리에 든 뒤 이만큼 있다가 영수증이 나온다")]
    [SerializeField, Min(0f)] private float waitSeconds = 0.2f;               // TODO(임시)
    [SerializeField, Min(0.01f)] private float comeSeconds = 0.3f;            // TODO(임시)
    [SerializeField, Min(0.01f)] private float lineSeconds = 0.14f;           // TODO(임시)
    [SerializeField, Min(0.01f)] private float countSeconds = 0.5f;           // TODO(임시)
    [Tooltip("평판의 막대가 차는 시간. 줄을 다 찍은 뒤에도 이어서 차므로 위의 합에 넣지 않는다")]
    [SerializeField, Min(0.01f)] private float barSeconds = 0.4f;             // TODO(임시)

    public event Action LinePrinted;
    public event Action<float> CountStarted;   // 오늘 번 돈이 차오르기 시작한다. 다 찰 때까지 걸리는 시간(초)

    private Image shade;
    private RectTransform paper;
    private Text hint;
    private Text warning;
    private RectTransform lines;
    private Sequence printing;
    private float nextY;

    private void Awake()
    {
        shade = TempUi.CreateImage(transform, "ReceiptShade", Vector2.zero, new Vector2(4000f, 4000f), shadeColor);
        paper = UiArt.NewPicture(shade.transform, "Receipt", Vector2.zero, paperSize, art.WidePaper).rectTransform;
        UiArt.Slice(paper.GetComponent<Image>(), art.WidePaper);
        hint = NewText(paper, "Hint", new Vector2(0f, -paperSize.y / 2f + 135f), 32, inkColor, TextAnchor.MiddleCenter);
        warning = NewText(paper, "Warning", new Vector2(0f, -paperSize.y / 2f + 190f), 25, lossColor, TextAnchor.MiddleCenter);
        shade.gameObject.SetActive(false);
    }

    private void OnDestroy() => printing?.Kill();

    private void LateUpdate()
    {
        if (day.IsSettling != shade.gameObject.activeSelf)
        {
            shade.gameObject.SetActive(day.IsSettling);
            if (day.IsSettling)
                Print();
            else
                printing?.Kill();
        }
        if (!day.IsSettling)
            return;
        hint.text = day.CanGoOn ? GameText.Get("shop.next") : "";
        warning.text = day.CanGoOn && day.SaveFailed ? GameText.Get("shop.save.failed") : "";
    }

    private void Print()
    {
        if (lines != null)
            Destroy(lines.gameObject);
        lines = (RectTransform)new GameObject("Lines", typeof(RectTransform)).transform;
        lines.SetParent(paper, false);
        nextY = paperSize.y / 2f - 105f;

        shade.color = Color.clear;
        paper.anchoredPosition = new Vector2(0f, -paperSize.y - 200f);
        printing = DOTween.Sequence().AppendInterval(waitSeconds)
                          .Append(shade.DOColor(shadeColor, comeSeconds))
                          .Join(paper.DOAnchorPosY(0f, comeSeconds).SetEase(Ease.OutCubic));

        LunchLedger ledger = run.Ledger;
        Text title = NewText(lines, "Title", new Vector2(0f, nextY), 54, inkColor, TextAnchor.MiddleCenter);
        title.text = GameText.Get("shop.receipt.title", day.Progress.Day);
        nextY -= 115f;

        Line(GameText.Get("shop.receipt.orders", ledger.OrderCount), ledger.OrderValue, 38, inkColor);
        Line(GameText.Get("shop.receipt.lost", ledger.LostCount), -ledger.LostValue, 38, ledger.LostCount > 0 ? lossColor : dimColor);
        if (ledger.MistakeValue > 0)
            Line(GameText.Get("shop.receipt.mistakes"), -ledger.MistakeValue, 38, lossColor);
        Line(GameText.Get("shop.receipt.tips"), ledger.Tips, 38, tipColor, "+{0}", ledger.ShopTips);

        nextY -= 8f;
        Image rule = TempUi.CreateImage(lines, "Rule", new Vector2(0f, nextY + 20f), new Vector2(lineWidth, 4f), dimColor);
        rule.gameObject.SetActive(false);
        printing.AppendCallback(() => rule.gameObject.SetActive(true));
        nextY -= 42f;
        CoinText earned = Line(GameText.Get("shop.receipt.earned"), 0, 54, inkColor);
        printing.AppendCallback(() => CountStarted?.Invoke(countSeconds))
                .Append(DOVirtual.Int(0, ledger.Earned, countSeconds, value => earned.Show(value)).SetEase(Ease.OutCubic));
        float countedAt = printing.Duration(false);
        nextY -= 10f;
        if (ledger.Wages > 0)
            Line(GameText.Get("shop.receipt.wages"), -ledger.Wages, 34, lossColor);
        Line(GameText.Get("shop.receipt.money"), day.Progress.Money, 34, dimColor);
        PrintReputation(ledger.Reputation, ledger.ShopReputation);
        printing.Insert(countedAt, earned.transform.DOPunchScale(Vector3.one * 0.15f, 0.25f, 1, 0f));
    }

    // 오늘 쌓은 평판과 막대, 오늘 열린 것. fromShop: 그 가운데 가게 덕분인 것
    private void PrintReputation(int gained, int fromShop)
    {
        int now = day.Progress.Reputation;
        nextY -= 10f;
        RectTransform row = NewRow("Reputation");
        UiArt.NewPicture(row, "Star", new Vector2(-lineWidth / 2f + 21f, 0f), Vector2.one * 44f, art.Star);
        Text label = NewText(row, "Label", new Vector2(56f, 0f), 36, tipColor, TextAnchor.MiddleLeft);
        label.text = GameText.Get("shop.receipt.reputation", gained);
        if (fromShop > 0)
            NewText(label.transform, "FromShop", fromShopOffset, fromShopSize, dimColor, TextAnchor.MiddleLeft).text = GameText.Get("shop.receipt.from_shop", fromShop);
        RoundBar bar = RoundBar.Create(row, "Bar", new Vector2(lineWidth / 2f - 125f, 0f), new Vector2(250f, 32f), 5f, inkColor);
        float barAt = printing.Duration(false);

        List<ShopStep> opened = run.Rules.StepsBetween(now - gained, now).ToList();
        if (opened.Count > 0)
        {
            nextY += fromShop > 0 ? -8f : 8f;   // "가게 덕분"이 있으면 그 글자와 겹치지 않게 조금 내린다
            RectTransform news = NewRow("Opened");
            NewText(news, "Label", Vector2.zero, 29, dimColor, TextAnchor.MiddleLeft).text = GameText.Get("shop.receipt.opened");
            Text names = NewText(news, "Names", new Vector2(95f, 0f), 29, inkColor, TextAnchor.MiddleRight);
            names.rectTransform.sizeDelta = new Vector2(lineWidth - 190f, 44f);
            names.text = string.Join(", ", opened.Select(step => step.Title));
            names.Shrink(16);
            if (opened.Count == 1 && opened[0].Menus.Count == 1)   // 메뉴 하나면 그 재료의 그림을 이름 앞에 붙인다
                UiArt.NewPicture(news, "Icon", new Vector2(lineWidth / 2f - names.preferredWidth - 32f, 0f), Vector2.one * 46f, foodLook.Find(opened[0].Menus[0].MainIngredient)?.icon);
        }
        printing.Insert(barAt, DOTween.To(() => bar.Value, value => bar.Value = value, run.Rules.StepPart(now), barSeconds).SetEase(Ease.OutCubic));
    }

    // 돈이 아닌 줄의 자리. 차례가 되면 나온다.
    private RectTransform NewRow(string rowName)
    {
        var row = (RectTransform)new GameObject(rowName, typeof(RectTransform)).transform;
        row.SetParent(lines, false);
        row.anchoredPosition = new Vector2(0f, nextY);
        nextY -= lineHeight;
        ShowInTurn(row.gameObject);
        return row;
    }

    // 한 줄을 찍는다. 오른쪽의 돈을 돌려준다. format: 돈의 앞뒤에 붙는 말 (CoinText). fromShop: 그 가운데 가게 덕분인 돈. 0이면 적지 않는다
    private CoinText Line(string label, int amount, int fontSize, Color color, string format = "{0}", int fromShop = 0)
    {
        Text left = NewText(lines, "Label", new Vector2(0f, nextY), fontSize, color, TextAnchor.MiddleLeft);
        CoinText right = CoinText.Create(lines, "Amount", Vector2.zero, new Vector2(lineWidth, lineHeight), fontSize, 1f, font, color, art);
        left.text = label;
        if (fromShop > 0)
            CoinText.Create(left.transform, "FromShop", fromShopOffset, new Vector2(lineWidth, lineHeight), fromShopSize, 0f, font, dimColor, art).Show(fromShop, GameText.Get("shop.receipt.from_shop"));
        right.Show(amount, format);
        var rect = (RectTransform)right.transform;
        rect.pivot = new Vector2(1f, 0.5f);   // 커질 때 오른쪽 끝은 그대로
        rect.anchoredPosition = new Vector2(lineWidth / 2f, nextY);
        nextY -= lineHeight;

        ShowInTurn(left.gameObject, right.gameObject);
        return right;
    }

    private void ShowInTurn(params GameObject[] parts)
    {
        foreach (GameObject part in parts)
            part.SetActive(false);
        printing.AppendInterval(lineSeconds).AppendCallback(() =>
        {
            foreach (GameObject part in parts)
                part.SetActive(true);
            LinePrinted?.Invoke();
        });
    }

    private Text NewText(Transform parent, string textName, Vector2 at, int fontSize, Color color, TextAnchor alignment) =>
        TempUi.CreateText(parent, textName, at, new Vector2(lineWidth, lineHeight), fontSize, alignment, font, color);
}
