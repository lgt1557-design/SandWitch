using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 물건을 파는 자리 앞에서 E를 누르면 왼쪽에서 밀려 나오는 나무 판. 핀으로 꽂은 종이에 물건 하나와 값, 모자란 돈을 보여 주고, 아래의 작은 종이에는 다음에 팔 물건을 미리 보여 준다. 파는 자리마다 하나씩 있다.
// 자리에 놓인 물건도 팔릴 때까지만 보인다. 보여 주기만 하고 사는 일은 ItemShop이 한다. (시안 Docs/UI/가게화면_새단장_시안.html 2번)
public class ItemShopView : MonoBehaviour
{
    [SerializeField] private ItemShop shop;
    [SerializeField] private ShopDay day;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;
    [Tooltip("자리에 놓인 물건의 모형. 사면 사라진다. 없으면 비워 둔다")]
    [SerializeField] private GameObject onShelf;
    [Tooltip("판의 제목과 그 아래 줄의 번역표 이름")]
    [SerializeField] private string titleId = "shop.title";
    [SerializeField] private string subtitleId = "shop.subtitle";

    [Header("모양 (판 가운데가 0. 재료 판과 같은 크기와 색)")]
    [SerializeField] private Vector2 panelSize = new Vector2(495f, 1080f);     // TODO(임시)
    [SerializeField, Min(0.01f)] private float slideSeconds = 0.22f;           // TODO(임시)
    [Tooltip("그림을 꽂은 종이와 설명을 적은 종이의 크기")]
    [SerializeField] private Vector2 pictureCard = new Vector2(424f, 250f);    // TODO(임시)
    [SerializeField] private Vector2 textCard = new Vector2(424f, 226f);       // TODO(임시)
    [SerializeField] private Vector2 pictureSize = new Vector2(175f, 210f);    // TODO(임시)
    [Tooltip("다음 물건이 정해지지 않은 자리에 물음표 종이를 둘 수. 0이면 정해진 것만 꽂고, 오늘 하나를 샀을 때 하루에 하나만 판다고 적는다")]
    [SerializeField, Min(0)] private int nextSlots = 3;
    [SerializeField, Min(1f)] private float slotSize = 134f;                   // TODO(임시)
    [SerializeField, Min(1f)] private float slotStep = 149f;                   // TODO(임시)
    [Tooltip("값을 적은 종이와 다음 물건의 종이에 물들이는 색")]
    [SerializeField] private Color priceTint = new Color(1f, 0.9f, 0.62f);
    [SerializeField] private Color nextTint = new Color(0.93f, 0.88f, 0.8f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.5f, 0.4f, 0.27f);
    [SerializeField] private Color priceColor = new Color(0.72f, 0.48f, 0.06f);
    [SerializeField] private Color shortColor = new Color(0.76f, 0.23f, 0.13f);
    [SerializeField] private Color boughtColor = new Color(0.25f, 0.48f, 0.11f);

    private const int NextCards = 3;

    private RectTransform panel;
    private Image picture;
    private Text title, subtitle, itemName, description, state, warning, nextTitle, close;
    private CoinText price, missing;
    private readonly List<(Image card, Image picture, Text empty)> nexts = new List<(Image, Image, Text)>();
    private float slid;

    public float Reach { get; private set; }   // 판이 화면 왼쪽을 덮은 폭
    public Transform HintSpot => shop.IsHere && !shop.IsOpen ? shop.transform : null;   // "E를 눌러 물건 보기"를 띄울 자리. 없으면 null

    private void Awake()
    {
        panel = (RectTransform)new GameObject("ItemPanel", typeof(RectTransform)).transform;
        panel.SetParent(transform, false);
        panel.sizeDelta = panelSize;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0f, 0.5f);   // 화면 왼쪽 끝에 붙는다
        art.NewBoard(panel, "Board", new Vector2(6f, 0f), panelSize + new Vector2(12f, 0f));
        title = Line("Title", 484f, 46, UiArt.WoodTextColor);
        subtitle = Line("Subtitle", 436f, 26, UiArt.WoodTextColor);

        Image pictureNote = art.NewCard(panel, "PictureCard", new Vector2(0f, 266f), pictureCard, Color.white);
        art.NewPin(pictureNote);
        picture = UiArt.NewPicture(panel, "Picture", new Vector2(-3f, 268f), pictureSize, null);
        Image textNote = TempUi.CreateImage(panel, "TextCard", new Vector2(0f, 14f), textCard, Color.white);
        UiArt.Slice(textNote, art.TornPaper);
        art.NewPin(textNote);
        itemName = Line("Name", 76f, 42, inkColor);
        itemName.Shrink(24);
        description = Line("Description", 26f, 28, dimColor);
        description.Shrink(18);   // 긴 설명은 두 줄로 줄여 넣는다
        state = Line("State", -28f, 29, inkColor);
        missing = CoinText.Create(panel, "Missing", new Vector2(0f, -28f), new Vector2(textCard.x - 60f, 60f), 29, 0.5f, font, shortColor, art);

        // 값은 그림 종이의 오른쪽 아래에 비스듬히 붙는다
        Image priceNote = art.NewCard(panel, "PriceCard", new Vector2(124f, 152f), new Vector2(206f, 84f), priceTint);
        priceNote.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 5f);
        price = CoinText.Create(priceNote.transform, "Price", new Vector2(-3f, 4f), new Vector2(166f, 60f), 44, 0.5f, font, priceColor, art);

        nextTitle = Line("NextTitle", -164f, 28, UiArt.WoodTextColor);
        for (int i = 0; i < NextCards; i++)
        {
            Image card = art.NewCard(panel, "NextCard", new Vector2((i - (NextCards - 1) / 2f) * slotStep, -270f), Vector2.one * slotSize, nextTint);
            Image next = UiArt.NewPicture(card.transform, "Picture", new Vector2(-3f, 2f), Vector2.one * slotSize * 0.62f, null);
            next.preserveAspect = true;
            Text empty = TempUi.CreateText(card.transform, "Empty", new Vector2(-3f, 2f), Vector2.one * slotSize, 60, TextAnchor.MiddleCenter, font, dimColor);
            empty.text = "?";
            art.NewPin(card);
            nexts.Add((card, next, empty));
        }
        warning = Line("Warning", -371f, 25, UiArt.WoodTextColor);
        close = Line("Close", -474f, 30, UiArt.WoodTextColor);
        panel.gameObject.SetActive(false);

        Text Line(string lineName, float y, int size, Color color) =>
            TempUi.CreateText(panel, lineName, new Vector2(0f, y), new Vector2(textCard.x - 44f, 60f), size, TextAnchor.MiddleCenter, font, color);
    }

    private void Start()
    {
        shop.Bought += OnBought;
        shop.Refused += OnRefused;
    }

    private void OnDestroy()
    {
        if (shop != null)
        {
            shop.Bought -= OnBought;
            shop.Refused -= OnRefused;
        }
        picture.rectTransform.DOKill();
    }

    private void LateUpdate()
    {
        if (onShelf != null)
            onShelf.SetActive(shop.NextToBuy != null);
        slid = Mathf.MoveTowards(slid, shop.IsOpen ? 1f : 0f, Time.deltaTime / slideSeconds);
        panel.gameObject.SetActive(slid > 0f);
        Reach = (1f - (1f - slid) * (1f - slid)) * panelSize.x;
        panel.anchoredPosition = new Vector2(Reach - panelSize.x, 0f);
        if (slid > 0f)
            Refresh();
    }

    private void Refresh()
    {
        ShopItem item = shop.TodaysJob ?? shop.NextToBuy ?? shop.Items[shop.Items.Count - 1];   // 다 샀으면 마지막에 산 것이 남아 있다
        bool owned = day.Progress.Owns(item.Id);
        int more = item.Price - day.Progress.Money;
        title.text = GameText.Get(titleId);
        subtitle.text = GameText.Get(subtitleId);
        picture.sprite = item.Picture;
        itemName.text = item.Name;
        description.text = item.Description;
        price.Show(item.Price);
        state.text = owned ? GameText.Get(day.IsInUse(item) ? "shop.using" : "shop.bought") : more <= 0 ? GameText.Get("shop.buy") : "";
        state.color = owned ? boughtColor : inkColor;
        missing.gameObject.SetActive(!owned && more > 0);
        if (missing.gameObject.activeSelf)
            missing.Show(more, GameText.Get("shop.short"));
        warning.text = day.SaveFailed ? GameText.Get("shop.save.failed") : "";
        close.text = GameText.Get("window.close");

        List<ShopItem> later = shop.Items.Where(each => each != item && !day.Progress.Owns(each.Id)).Take(NextCards).ToList();
        for (int i = 0; i < nexts.Count; i++)
        {
            bool known = i < later.Count;
            nexts[i].card.gameObject.SetActive(known || i < nextSlots);
            nexts[i].picture.enabled = known;
            nexts[i].empty.enabled = !known;
            if (known)
                nexts[i].picture.sprite = later[i].Picture;
        }
        nextTitle.text = nextSlots == 0 && shop.TodaysJob != null ? GameText.Get("shop.one_a_day")
            : nextSlots > 0 || later.Count > 0 ? GameText.Get("shop.later") : "";
    }

    private void OnBought()
    {
        picture.rectTransform.DOKill(true);
        picture.rectTransform.DOPunchScale(Vector3.one * 0.2f, 0.35f, 2, 0.3f);
    }

    // 돈이 모자란다: 물건이 고개를 젓는다
    private void OnRefused()
    {
        picture.rectTransform.DOKill(true);
        picture.rectTransform.DOShakeAnchorPos(0.25f, new Vector2(16f, 0f), 25, 0f);
    }
}
