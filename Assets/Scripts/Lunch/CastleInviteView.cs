using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 영주의 하인이 건네는 초대장과, 답한 뒤 위에서 잠깐 내려오는 한마디. 보여 주기만 한다. (시안 Docs/UI/성초대와보수_시안.html의 초대장 1번)
[RequireComponent(typeof(RectTransform))]
public class CastleInviteView : MonoBehaviour
{
    [SerializeField] private CastleServant servant;
    [SerializeField] private ShopDay day;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;
    [SerializeField] private Sprite castlePicture;
    [SerializeField] private Sprite housePicture;

    [Header("초대장 (화면 가운데가 0)")]
    [SerializeField] private Vector2 paperPosition = new Vector2(0f, -5f);    // TODO(임시)
    [SerializeField] private Vector2 paperSize = new Vector2(920f, 850f);     // TODO(임시)
    [SerializeField, Min(0.01f)] private float comeSeconds = 0.3f;            // TODO(임시)
    [SerializeField] private Vector2 buttonSize = new Vector2(320f, 92f);     // TODO(임시)
    [SerializeField] private Color shadeColor = new Color(0.12f, 0.07f, 0.03f, 0.5f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.5f, 0.4f, 0.27f);
    [SerializeField] private Color paperColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color pickedColor = new Color(0.784f, 0.282f, 0.184f);
    [SerializeField] private Color pickedTextColor = new Color(1f, 0.973f, 0.902f);
    [SerializeField] private Color pickedEdgeColor = new Color(1f, 0.835f, 0.4f);

    [Header("답한 뒤의 한마디. 평판의 쪽지(ReputationView)와 같은 자리와 모양이다")]
    [SerializeField] private Vector2 notePosition = new Vector2(40f, 458f);   // TODO(임시)
    [SerializeField] private Vector2 noteSize = new Vector2(384f, 96f);       // TODO(임시)
    [SerializeField, Min(0.01f)] private float noteSeconds = 0.35f;           // TODO(임시)
    [SerializeField, Min(0f)] private float noteStaySeconds = 3f;             // TODO(임시)

    private class Choice
    {
        public Image Edge;
        public Image Fill;
        public Text Label;
    }

    private const float Middle = -5f;   // 종이의 그늘 때문에 글의 가운데가 그림의 가운데보다 왼쪽이다
    private const float IconSize = 56f;

    private Image shade;
    private RectTransform paper;
    private Text title, from, ask, closed, once, keys;
    private CoinText prize;
    private Choice go, later;
    private RectTransform note;
    private Text noteText;
    private Sequence telling;

    private void Awake()
    {
        shade = TempUi.CreateImage(transform, "InviteShade", Vector2.zero, new Vector2(4000f, 4000f), shadeColor);
        Image sheet = UiArt.NewPicture(shade.transform, "Invitation", paperPosition, paperSize, art.WidePaper);
        UiArt.Slice(sheet, art.WidePaper);
        paper = sheet.rectTransform;
        NewSeal(paper, new Vector2(Middle, 409f), 140f, castlePicture, inkColor, pickedColor);

        title = NewText("Title", 293f, 780f, 56, inkColor);
        from = NewText("From", 228f, 780f, 32, dimColor);
        ask = NewText("Ask", 141f, 780f, 38, inkColor);
        ask.rectTransform.sizeDelta = new Vector2(780f, 100f);
        ask.Shrink(24);   // 하인의 말은 길이가 저마다 다르다
        TempUi.CreateImage(paper, "Rule", new Vector2(Middle, 67f), new Vector2(730f, 4f), dimColor);

        closed = NewFact("Closed", 9f, icon =>
        {
            UiArt.NewPicture(icon, "House", Vector2.zero, Vector2.one * IconSize, housePicture);
            PathArt.Segment(icon, new Vector2(-24f, -22f), new Vector2(24f, 22f), 7f, pickedColor);   // 문을 열지 않는다
        });
        once = NewFact("Once", -67f, icon =>
        {
            Vector2[] back = { new Vector2(-20f, -14f), new Vector2(6f, -14f), new Vector2(16f, -9f), new Vector2(20f, 0f), new Vector2(16f, 9f), new Vector2(6f, 14f), new Vector2(-6f, 14f) };
            PathArt.Line(icon, back, back.Length, 7f, inkColor);
            Image head = UiArt.NewPicture(icon, "Head", new Vector2(-14f, 14f), Vector2.one * 28f, PathArt.Arrow);
            head.color = inkColor;
            head.rectTransform.localRotation = PathArt.Along(Vector2.left);
        });
        RectTransform coin = NewIcon("Prize", -143f);
        UiArt.NewPicture(coin, "Coin", Vector2.zero, Vector2.one * IconSize, art.CoinOf(Coin.Silver));
        prize = CoinText.Create(paper, "PrizeText", new Vector2(FactLeft + FactWidth / 2f, -143f), new Vector2(FactWidth, 60f), 38, 0f, font, inkColor, art);

        go = NewChoice("Go", -1, () => servant.Click(true));
        later = NewChoice("Later", 1, () => servant.Click(false));
        keys = NewText("Keys", -340f, 780f, 28, inkColor);
        shade.gameObject.SetActive(false);

        note = TempUi.CreateRounded(transform, "CastleNote", notePosition, noteSize, 14f, inkColor).rectTransform;
        TempUi.CreateRounded(note, "Paper", Vector2.zero, noteSize - Vector2.one * 12f, 9f, paperColor);
        UiArt.NewPicture(note, "Icon", new Vector2(-noteSize.x / 2f + 49f, 0f), Vector2.one * 62f, castlePicture);
        float width = noteSize.x - 104f;
        noteText = TempUi.CreateText(note, "Text", new Vector2(noteSize.x / 2f - 18f - width / 2f, 0f), new Vector2(width, 60f), 27, TextAnchor.MiddleLeft, font, inkColor);
        noteText.Shrink(14);
        note.gameObject.SetActive(false);
    }

    private void OnEnable() => servant.Answered += Tell;
    private void OnDisable() => servant.Answered -= Tell;

    private void OnDestroy()
    {
        paper.DOKill();
        shade.DOKill();
        telling?.Kill();
    }

    private void LateUpdate()
    {
        if (servant.IsOpen != shade.gameObject.activeSelf)
        {
            shade.gameObject.SetActive(servant.IsOpen);
            if (servant.IsOpen)
                Show();
        }
        if (!servant.IsOpen)
            return;
        Paint(go, servant.WillGo);
        Paint(later, !servant.WillGo);
    }

    private void Show()
    {
        title.text = GameText.Get("castle.invite.title");
        from.text = GameText.Get("castle.invite.from");
        ask.text = GameText.Get("castle.invite.ask." + day.Progress.Castle.Reason);
        closed.text = GameText.Get("castle.invite.closed");
        once.text = GameText.Get("castle.invite.once");
        prize.Show(Mathf.Max(1, Mathf.RoundToInt((float)day.CastleReward / Coins.Silver)) * Coins.Silver, GameText.Get("castle.invite.prize"));   // "쯤"이라 실버까지만 보인다
        go.Label.text = GameText.Get("castle.invite.yes");
        later.Label.text = GameText.Get("castle.invite.no");
        keys.text = GameText.Get("castle.invite.keys");

        paper.DOKill();
        shade.DOKill();
        shade.color = Color.clear;
        shade.DOColor(shadeColor, comeSeconds);
        paper.anchoredPosition = paperPosition + Vector2.down * (paperSize.y + 200f);
        paper.DOAnchorPos(paperPosition, comeSeconds).SetEase(Ease.OutCubic);
    }

    private void Paint(Choice choice, bool picked)
    {
        choice.Edge.color = picked ? pickedEdgeColor : inkColor;
        choice.Fill.color = picked ? pickedColor : paperColor;
        choice.Label.color = picked ? pickedTextColor : inkColor;
    }

    private void Tell(bool goes)
    {
        telling?.Kill();
        noteText.text = GameText.Get(goes ? "castle.invite.accepted" : "castle.invite.refused");
        note.gameObject.SetActive(true);
        Vector2 above = notePosition + Vector2.up * (noteSize.y + 100f);
        note.anchoredPosition = above;
        telling = DOTween.Sequence()
                         .Append(note.DOAnchorPos(notePosition, noteSeconds).SetEase(Ease.OutBack, 1.1f))
                         .AppendInterval(noteStaySeconds)
                         .Append(note.DOAnchorPos(above, noteSeconds).SetEase(Ease.InCubic))
                         .OnComplete(() => note.gameObject.SetActive(false));
    }

    private const float FactLeft = -235f, FactWidth = 640f;

    private Text NewFact(string name, float y, System.Action<RectTransform> draw)
    {
        draw(NewIcon(name, y));
        Text text = TempUi.CreateText(paper, name + "Text", new Vector2(FactLeft + FactWidth / 2f, y), new Vector2(FactWidth, 60f), 38, TextAnchor.MiddleLeft, font, inkColor);
        text.Shrink(20);
        return text;
    }

    private RectTransform NewIcon(string name, float y)
    {
        var icon = (RectTransform)new GameObject(name + "Icon", typeof(RectTransform)).transform;
        icon.SetParent(paper, false);
        icon.anchoredPosition = new Vector2(FactLeft - 20f - IconSize / 2f, y);
        icon.sizeDelta = Vector2.one * IconSize;
        return icon;
    }

    private Choice NewChoice(string name, int side, UnityEngine.Events.UnityAction press)
    {
        const float edge = 6f, gap = 24f;
        var at = new Vector2(Middle + side * (buttonSize.x + gap) / 2f, -257f);
        Image rim = TempUi.CreateRounded(paper, name, at, buttonSize, 14f, inkColor);
        Image fill = TempUi.CreateRounded(rim.transform, "Fill", Vector2.zero, buttonSize - Vector2.one * edge * 2f, 9f, paperColor);
        Text label = TempUi.CreateText(rim.transform, "Label", Vector2.zero, buttonSize - Vector2.one * 28f, 38, TextAnchor.MiddleCenter, font, inkColor);
        label.Shrink(20);
        TempUi.MakeButton(rim, press);
        return new Choice { Edge = rim, Fill = fill, Label = label };
    }

    private Text NewText(string name, float y, float width, int size, Color color) =>
        TempUi.CreateText(paper, name, new Vector2(Middle, y), new Vector2(width, size * 1.4f), size, TextAnchor.MiddleCenter, font, color);

    // 성의 도장: 빨간 동그라미 안의 성. 초대장과 성의 영수증이 함께 쓴다
    public static RectTransform NewSeal(Transform parent, Vector2 at, float size, Sprite castle, Color ink, Color red)
    {
        Image rim = PathArt.Dot(parent, at, size, ink);
        PathArt.Dot(rim.transform, Vector2.zero, size - 12f, red);
        UiArt.NewPicture(rim.transform, "Castle", Vector2.zero, Vector2.one * size * 0.61f, castle);
        return rim.rectTransform;
    }
}
