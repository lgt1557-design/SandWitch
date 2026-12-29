using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 하루의 정산. 영수증에 줄이 하나씩 찍히고 마지막에 오늘 번 돈이 차오른다. 보여 주기만 한다. (시안 Docs/UI/정산_시안.html 1번)
// 숫자는 장부(LunchLedger)와 가게의 진행(ShopProgress)에서 읽는다. 위에서부터 더하고 빼면 오늘 번 돈이 된다.
public class ReceiptView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private UiArt art;
    [SerializeField] private Font font;

    [Header("모양")]
    [SerializeField] private Vector2 paperSize = new Vector2(740f, 880f);     // TODO(임시)
    [SerializeField, Min(1f)] private float lineWidth = 560f;                 // TODO(임시)
    [SerializeField, Min(1f)] private float lineHeight = 66f;                 // TODO(임시)
    [SerializeField] private Color shadeColor = new Color(0.12f, 0.07f, 0.03f, 0.5f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.5f, 0.4f, 0.27f);
    [SerializeField] private Color tipColor = new Color(0.72f, 0.48f, 0.06f);
    [SerializeField] private Color lossColor = new Color(0.76f, 0.23f, 0.13f);

    [Header("빠르기(초). 모두 더해 ShopDay의 settleSeconds보다 짧게")]
    [Tooltip("마지막 손님이 먹는 모습을 보고 나서 영수증이 나온다")]
    [SerializeField, Min(0f)] private float waitSeconds = 1.6f;               // TODO(임시)
    [SerializeField, Min(0.01f)] private float comeSeconds = 0.3f;            // TODO(임시)
    [SerializeField, Min(0.01f)] private float lineSeconds = 0.14f;           // TODO(임시)
    [SerializeField, Min(0.01f)] private float countSeconds = 0.5f;           // TODO(임시)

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
        hint.text = day.CanGoOn ? GameText.Get(day.HasShop ? "shop.enter" : "shop.next") : "";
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

        Line(GameText.Get("shop.receipt.orders", ledger.OrderCount), Money(ledger.OrderValue), 38, inkColor);
        Line(GameText.Get("shop.receipt.lost", ledger.LostCount), Money(-ledger.LostValue), 38, ledger.LostCount > 0 ? lossColor : dimColor);
        if (ledger.MistakeValue > 0)
            Line(GameText.Get("shop.receipt.mistakes"), Money(-ledger.MistakeValue), 38, lossColor);
        Line(GameText.Get("shop.receipt.tips"), $"+{Money(ledger.Tips)}", 38, tipColor);

        nextY -= 8f;
        Image rule = TempUi.CreateImage(lines, "Rule", new Vector2(0f, nextY + 20f), new Vector2(lineWidth, 4f), dimColor);
        rule.gameObject.SetActive(false);
        printing.AppendCallback(() => rule.gameObject.SetActive(true));
        nextY -= 42f;
        Text earned = Line(GameText.Get("shop.receipt.earned"), Coins.Text(0), 54, inkColor);
        printing.AppendCallback(() => CountStarted?.Invoke(countSeconds))
                .Append(DOVirtual.Int(0, ledger.Earned, countSeconds, value => earned.text = Money(value)).SetEase(Ease.OutCubic))
                .Append(earned.transform.DOPunchScale(Vector3.one * 0.15f, 0.25f, 1, 0f));
        nextY -= 10f;
        Line(GameText.Get("shop.receipt.money"), Money(day.Progress.Money), 34, dimColor);
    }

    // 한 줄을 찍는다. 오른쪽 숫자를 돌려준다.
    private Text Line(string label, string amount, int fontSize, Color color)
    {
        Text left = NewText(lines, "Label", new Vector2(0f, nextY), fontSize, color, TextAnchor.MiddleLeft);
        Text right = NewText(lines, "Amount", new Vector2(0f, nextY), fontSize, color, TextAnchor.MiddleRight);
        left.text = label;
        right.text = amount;
        right.rectTransform.pivot = new Vector2(1f, 0.5f);   // 커질 때 오른쪽 끝은 그대로
        right.rectTransform.anchoredPosition = new Vector2(lineWidth / 2f, nextY);
        nextY -= lineHeight;

        left.gameObject.SetActive(false);
        right.gameObject.SetActive(false);
        printing.AppendInterval(lineSeconds).AppendCallback(() =>
        {
            left.gameObject.SetActive(true);
            right.gameObject.SetActive(true);
            LinePrinted?.Invoke();
        });
        return right;
    }

    private Text NewText(Transform parent, string textName, Vector2 at, int fontSize, Color color, TextAnchor alignment)
    {
        Text text = TempUi.CreateText(parent, textName, at, new Vector2(lineWidth, lineHeight), fontSize, alignment);
        text.font = font;
        text.color = color;
        return text;
    }

    private static string Money(int amount) => Coins.Text(amount);
}
