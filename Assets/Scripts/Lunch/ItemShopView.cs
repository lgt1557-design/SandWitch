using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 물건을 파는 자리 앞에서 E를 누르면 왼쪽에서 밀려 나오는 판. 물건 하나와 값, 모자란 돈을 보여 주고, 다음 물건 자리는 "?"로 둔다. 파는 자리마다 하나씩 있다.
// 자리에 놓인 물건도 팔릴 때까지만 보인다. 보여 주기만 하고 사는 일은 ItemShop이 한다. (시안 Docs/UI/항아리상점_시안.html B)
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
    [SerializeField] private Vector2 noteSize = new Vector2(440f, 650f);       // TODO(임시)
    [SerializeField] private Vector2 pictureSize = new Vector2(175f, 210f);    // TODO(임시)
    [Tooltip("다음 물건 자리의 수와 크기, 사이. 0이면 자리 대신, 오늘 하나를 샀을 때 하루에 하나만 판다고 적는다")]
    [SerializeField, Min(0)] private int nextSlots = 3;
    [SerializeField, Min(1f)] private float slotSize = 134f;                   // TODO(임시)
    [SerializeField, Min(1f)] private float slotStep = 149f;                   // TODO(임시)
    [SerializeField] private Color woodColor = new Color(0.47f, 0.26f, 0.15f);
    [SerializeField] private Color slotColor = new Color(0.4f, 0.21f, 0.12f);
    [SerializeField] private Color slotTextColor = new Color(0.69f, 0.48f, 0.33f);
    [SerializeField] private Color paperColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.5f, 0.4f, 0.27f);
    [SerializeField] private Color priceColor = new Color(0.72f, 0.48f, 0.06f);
    [SerializeField] private Color shortColor = new Color(0.76f, 0.23f, 0.13f);
    [SerializeField] private Color boughtColor = new Color(0.25f, 0.48f, 0.11f);

    private RectTransform panel;
    private Image picture;
    private Text title, subtitle, itemName, description, state, warning, nextTitle, close;
    private CoinText money, price, missing;
    private float slid;

    public float Reach { get; private set; }   // 판이 화면 왼쪽을 덮은 폭
    public Transform HintSpot => shop.IsHere && !shop.IsOpen ? shop.transform : null;   // "E를 눌러 물건 보기"를 띄울 자리. 없으면 null

    private void Awake()
    {
        panel = TempUi.CreateImage(transform, "ItemPanel", Vector2.zero, panelSize, woodColor).rectTransform;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0f, 0.5f);   // 화면 왼쪽 끝에 붙는다
        TempUi.CreateImage(panel, "Note", new Vector2(0f, panelSize.y / 2f - noteSize.y / 2f - 30f), noteSize, paperColor);
        title = Line("Title", 474f, 44, inkColor);
        subtitle = Line("Subtitle", 426f, 28, dimColor);
        money = Coins("Money", 376f, 34, priceColor);
        picture = UiArt.NewPicture(panel, "Picture", new Vector2(0f, 230f), pictureSize, null);
        itemName = Line("Name", 92f, 44, inkColor);
        description = Line("Description", 45f, 28, dimColor);
        description.Shrink(18);   // 긴 설명은 두 줄로 줄여 넣는다
        price = Coins("Price", -8f, 46, priceColor);
        state = Line("State", -64f, 30, inkColor);
        missing = Coins("Missing", -64f, 30, shortColor);
        warning = Line("Warning", -108f, 25, shortColor);
        nextTitle = Line("NextTitle", -205f, 28, paperColor);
        for (int i = 0; i < nextSlots; i++)
        {
            var at = new Vector2((i - (nextSlots - 1) / 2f) * slotStep, -312f);
            Image slot = TempUi.CreateImage(panel, "NextSlot", at, Vector2.one * slotSize, slotColor);
            TempUi.CreateText(slot.transform, "Empty", Vector2.zero, Vector2.one * slotSize, 64, TextAnchor.MiddleCenter, font, slotTextColor).text = "?";
        }
        close = Line("Close", -455f, 28, paperColor);   // TODO(임시)
        panel.gameObject.SetActive(false);

        Text Line(string lineName, float y, int size, Color color) =>
            TempUi.CreateText(panel, lineName, new Vector2(0f, y), new Vector2(noteSize.x - 20f, 60f), size, TextAnchor.MiddleCenter, font, color);
        CoinText Coins(string coinsName, float y, int size, Color color) =>
            CoinText.Create(panel, coinsName, new Vector2(0f, y), new Vector2(noteSize.x - 30f, 60f), size, 0.5f, font, color, art);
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
        money.Show(day.Progress.Money, GameText.Get("shop.receipt.money") + "  {0}");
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
        nextTitle.text = nextSlots > 0 ? GameText.Get("shop.later") : shop.TodaysJob != null ? GameText.Get("shop.one_a_day") : "";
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
