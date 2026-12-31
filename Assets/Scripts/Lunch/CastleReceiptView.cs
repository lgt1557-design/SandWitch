using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 성의 영수증: 성에서 돌아오면 먹인 샌드위치와 받은 돈을 보여 준다. 보여 주기만 한다. 넘기는 일은 ShopDay가 한다. (시안 Docs/UI/성초대와보수_시안.html의 보수 1번)
[RequireComponent(typeof(RectTransform))]
public class CastleReceiptView : MonoBehaviour
{
    [SerializeField] private ShopDay day;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;
    [SerializeField] private Sprite castlePicture;

    [Header("모양 (화면 가운데가 0)")]
    [SerializeField] private Vector2 paperPosition = new Vector2(0f, 10f);    // TODO(임시)
    [SerializeField] private Vector2 paperSize = new Vector2(780f, 760f);     // TODO(임시)
    [SerializeField, Min(1f)] private float lineWidth = 620f;                 // TODO(임시)
    [SerializeField] private Color shadeColor = new Color(0.12f, 0.07f, 0.03f, 0.5f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.5f, 0.4f, 0.27f);
    [SerializeField] private Color payColor = new Color(0.72f, 0.48f, 0.06f);
    [SerializeField] private Color lossColor = new Color(0.76f, 0.23f, 0.13f);
    [SerializeField] private Color sealColor = new Color(0.784f, 0.282f, 0.184f);

    [Header("빠르기(초). ShopDay의 castleReceiptSeconds보다 짧게")]
    [Tooltip("받은 돈이 이만큼 있다가 차오른다")]
    [SerializeField, Min(0f)] private float waitSeconds = 0.3f;               // TODO(임시)
    [SerializeField, Min(0.01f)] private float countSeconds = 0.5f;           // TODO(임시)
    [Tooltip("이기면 돈이 다 찬 뒤 도장이 튀어나오는 시간")]
    [SerializeField, Min(0.01f)] private float sealSeconds = 0.45f;           // TODO(임시)

    private const float Middle = -5f;   // 종이의 그늘 때문에 글의 가운데가 그림의 가운데보다 왼쪽이다

    private CastleReturn shown;
    private RectTransform shade;
    private Text hint;
    private Text warning;
    private Sequence printing;

    private void OnDestroy() => printing?.Kill();

    private void LateUpdate()
    {
        if (day.CastleResult != shown)
        {
            printing?.Kill();
            if (shade != null)
                Destroy(shade.gameObject);
            shown = day.CastleResult;
            if (shown != null)
                Print();
        }
        if (shown == null)
            return;
        hint.text = day.CanGoOn ? GameText.Get("castle.receipt.next") : "";
        warning.text = day.CanGoOn && day.SaveFailed ? GameText.Get("shop.save.failed") : "";
    }

    // 하루에 한 번 볼까 말까 한 화면이라 그때 만들고, 넘기면 지운다. 화면이 까만 채로 돌아오므로 종이는 처음부터 제자리에 있다
    private void Print()
    {
        shade = TempUi.CreateImage(transform, "CastleReceiptShade", Vector2.zero, new Vector2(4000f, 4000f), shadeColor).rectTransform;
        Image sheet = UiArt.NewPicture(shade, "CastleReceipt", paperPosition, paperSize, art.WidePaper);
        UiArt.Slice(sheet, art.WidePaper);
        Transform paper = sheet.transform;

        Text title = NewText(paper, "Title", 282f, 56, shown.Won ? inkColor : lossColor, TextAnchor.MiddleCenter);
        title.text = GameText.Get(shown.Won ? "castle.receipt.won" : "castle.receipt.lost");
        title.Shrink(30);
        NewText(paper, "Fed", 162f, 40, inkColor, TextAnchor.MiddleLeft).text = GameText.Get("castle.receipt.fed");
        NewText(paper, "FedCount", 162f, 40, inkColor, TextAnchor.MiddleRight).text = GameText.Get("castle.receipt.count", shown.Fed);
        TempUi.CreateImage(paper, "Rule", new Vector2(0f, 112f), new Vector2(lineWidth, 4f), dimColor);
        NewText(paper, "Pay", 55f, 50, inkColor, TextAnchor.MiddleLeft).text = GameText.Get(shown.Won ? "castle.receipt.reward" : "castle.receipt.tip");
        CoinText pay = NewMoney(paper, "PayMoney", 55f, 50, payColor);
        pay.Show(0, "+{0}");
        NewText(paper, "Have", -21f, 34, dimColor, TextAnchor.MiddleLeft).text = GameText.Get("shop.receipt.money");
        NewMoney(paper, "HaveMoney", -21f, 34, dimColor).Show(day.Progress.Money);
        hint = NewText(paper, "Hint", -293f, 32, inkColor, TextAnchor.MiddleCenter);
        warning = NewText(paper, "Warning", -330f, 24, lossColor, TextAnchor.MiddleCenter);

        int paid = shown.Paid;
        printing = DOTween.Sequence().AppendInterval(waitSeconds)
                          .Append(DOVirtual.Int(0, paid, countSeconds, value => pay.Show(value, "+{0}")).SetEase(Ease.OutCubic));
        var at = new Vector2(Middle, -183f);
        if (!shown.Won)
        {
            UiArt.NewPicture(paper, "Castle", at, Vector2.one * 130f, castlePicture).color = new Color(1f, 1f, 1f, 0.4f);
            return;
        }
        RectTransform seal = CastleInviteView.NewSeal(paper, at, 150f, castlePicture, inkColor, sealColor);
        seal.localRotation = Quaternion.Euler(0f, 0f, 10f);
        seal.localScale = Vector3.zero;
        printing.Append(seal.DOScale(1f, sealSeconds).SetEase(Ease.OutBack));
    }

    private Text NewText(Transform paper, string name, float y, int size, Color color, TextAnchor alignment) =>
        TempUi.CreateText(paper, name, new Vector2(alignment == TextAnchor.MiddleCenter ? Middle : 0f, y), new Vector2(lineWidth, size * 1.4f), size, alignment, font, color);

    private CoinText NewMoney(Transform paper, string name, float y, int size, Color color) =>
        CoinText.Create(paper, name, new Vector2(0f, y), new Vector2(lineWidth, size * 1.4f), size, 1f, font, color, art);
}
