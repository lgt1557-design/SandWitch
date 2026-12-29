using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 정산 다음에 여는 상점. 물건을 카드로 늘어놓고, 빈 자리는 "?"로 둔다. 보여 주기만 한다. (시안 Docs/UI/물건사기_시안.html 2번)
// 사는 일은 ShopDay가 하고, 여기서는 샀는지 못 샀는지를 듣는다.
public class UpgradeShopView : MonoBehaviour
{
    [SerializeField] private ShopDay day;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양")]
    [SerializeField, Min(1)] private int slots = 3;
    [SerializeField, Min(1f)] private float slotGap = 500f;                 // TODO(임시)
    [SerializeField] private Vector2 cardSize = new Vector2(440f, 610f);    // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 7f;                      // TODO(임시)
    [SerializeField] private Vector2 pictureSize = new Vector2(195f, 234f); // TODO(임시)
    [SerializeField, Range(0f, 1f)] private float emptyAlpha = 0.4f;        // TODO(임시)
    [SerializeField] private Color shadeColor = new Color(0.12f, 0.07f, 0.03f, 0.78f);
    [SerializeField] private Color paperColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.5f, 0.4f, 0.27f);
    [SerializeField] private Color priceColor = new Color(0.72f, 0.48f, 0.06f);
    [SerializeField] private Color moneyColor = new Color(1f, 0.835f, 0.4f);
    [SerializeField] private Color shortColor = new Color(0.76f, 0.23f, 0.13f);
    [SerializeField] private Color boughtColor = new Color(0.25f, 0.48f, 0.11f);

    private class Card
    {
        public ShopItem Item;
        public RectTransform Body;
        public Text State;
        public CoinText Missing;   // "~ 더 모으면 살 수 있어요"
    }

    private readonly List<Card> cards = new List<Card>();
    private Image shade;
    private Text title;
    private CoinText money;
    private Text hint;
    private Text warning;
    private int shownMoney;

    private void Awake()
    {
        shade = TempUi.CreateImage(transform, "ShopShade", Vector2.zero, new Vector2(4000f, 4000f), shadeColor);
        title = NewText(shade.transform, "Title", new Vector2(0f, 435f), new Vector2(800f, 100f), 72, paperColor);
        money = CoinText.Create(shade.transform, "Money", new Vector2(740f, 435f), new Vector2(400f, 80f), 54, 0.5f, font, moneyColor, art);
        hint = NewText(shade.transform, "Hint", new Vector2(0f, -430f), new Vector2(1200f, 60f), 38, paperColor);
        warning = NewText(shade.transform, "Warning", new Vector2(0f, -490f), new Vector2(1200f, 50f), 30, moneyColor);
        shade.gameObject.SetActive(false);
    }

    private void Start()
    {
        day.Bought += OnBought;
        day.BuyRefused += OnRefused;
    }

    private void OnDestroy()
    {
        if (day != null)
        {
            day.Bought -= OnBought;
            day.BuyRefused -= OnRefused;
        }
        money.DOKill();
        foreach (Card card in cards)
            card.Body.DOKill();
    }

    private void LateUpdate()
    {
        if (day.IsShopping != shade.gameObject.activeSelf)
        {
            shade.gameObject.SetActive(day.IsShopping);
            if (day.IsShopping)
                Open();
        }
        if (!day.IsShopping)
            return;
        money.Show(shownMoney);
        warning.text = day.SaveFailed ? GameText.Get("shop.save.failed") : "";
        foreach (Card card in cards)
            Refresh(card);
    }

    private void Open()
    {
        money.DOKill();
        shownMoney = day.Progress.Money;
        title.text = GameText.Get("shop.title");
        hint.text = GameText.Get("shop.next");
        foreach (Card card in cards)
        {
            card.Body.DOKill();
            Destroy(card.Body.gameObject);
        }
        cards.Clear();

        // 첫 물건이 가운데, 그다음이 오른쪽, 왼쪽
        for (int i = 0; i < Mathf.Max(slots, day.Items.Count); i++)
        {
            int side = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
            cards.Add(NewCard(i < day.Items.Count ? day.Items[i] : null, side * slotGap));
        }
    }

    private Card NewCard(ShopItem item, float x)
    {
        var card = new Card { Item = item };
        card.Body = TempUi.CreateImage(shade.transform, "Card", new Vector2(x, 10f), cardSize + Vector2.one * edge * 2f, inkColor).rectTransform;
        TempUi.CreateImage(card.Body, "Paper", Vector2.zero, cardSize, paperColor);
        card.State = NewText(card.Body, "State", new Vector2(0f, -235f), new Vector2(cardSize.x - 20f, 90f), 32, inkColor);
        if (item == null)
        {
            card.Body.gameObject.AddComponent<CanvasGroup>().alpha = emptyAlpha;
            NewText(card.Body, "Empty", Vector2.zero, cardSize, 150, inkColor).text = "?";
            return card;
        }

        UiArt.NewPicture(card.Body, "Picture", new Vector2(0f, 155f), pictureSize, item.Picture);
        NewText(card.Body, "Name", new Vector2(0f, -10f), new Vector2(cardSize.x, 60f), 50, inkColor).text = item.Name;
        NewText(card.Body, "Description", new Vector2(0f, -70f), new Vector2(cardSize.x - 30f, 50f), 30, dimColor).text = item.Description;
        CoinText.Create(card.Body, "Price", new Vector2(0f, -145f), new Vector2(cardSize.x, 70f), 56, 0.5f, font, priceColor, art).Show(item.Price);
        card.Missing = CoinText.Create(card.Body, "Missing", card.State.rectTransform.anchoredPosition, card.State.rectTransform.sizeDelta, 32, 0.5f, font, shortColor, art);
        return card;
    }

    private void Refresh(Card card)
    {
        if (card.Item == null)
            return;
        int missing = card.Item.Price - day.Progress.Money;
        bool owned = day.Progress.Owns(card.Item.Id);
        card.State.text = owned ? GameText.Get("shop.bought")
            : missing <= 0 && card.Item == day.NextToBuy ? GameText.Get("shop.buy") : "";
        card.State.color = owned ? boughtColor : inkColor;
        card.Missing.gameObject.SetActive(!owned && missing > 0);
        if (missing > 0)
            card.Missing.Show(missing, GameText.Get("shop.short"));
    }

    private void OnBought(ShopItem item)
    {
        DOTween.To(() => shownMoney, value => shownMoney = value, day.Progress.Money, 0.5f).SetEase(Ease.OutCubic).SetTarget(money);
        Card card = cards.Find(c => c.Item == item);
        card.Body.DOKill(true);
        card.Body.DOPunchScale(Vector3.one * 0.12f, 0.35f, 2, 0.3f);
    }

    // 돈이 모자란다: 카드가 고개를 젓는다
    private void OnRefused(ShopItem item)
    {
        Card card = cards.Find(c => c.Item == item);
        card.Body.DOKill(true);
        card.Body.DOShakeAnchorPos(0.25f, new Vector2(16f, 0f), 25, 0f);
    }

    private Text NewText(Transform parent, string textName, Vector2 at, Vector2 area, int fontSize, Color color)
    {
        Text text = TempUi.CreateText(parent, textName, at, area, fontSize, TextAnchor.MiddleCenter);
        text.font = font;
        text.color = color;
        return text;
    }
}
