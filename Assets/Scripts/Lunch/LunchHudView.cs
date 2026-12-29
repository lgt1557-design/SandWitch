using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 영업 중의 남은 시간과 오늘 번 돈(오른쪽 위), 돈을 받을 때 손님 위로 떠오르는 "+920". 보여 주기만 한다. (시안 Docs/UI/정산_시안.html)
public class LunchHudView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private Font font;
    [SerializeField] private LunchGuestsView guests;
    [SerializeField] private Camera view;

    [Header("모양 (화면 가운데가 0)")]
    [SerializeField] private Vector2 position = new Vector2(-745f, 455f);     // TODO(임시)
    [SerializeField] private Vector2 size = new Vector2(330f, 74f);           // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 6f;                        // TODO(임시)
    [SerializeField] private Color paperColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color moneyColor = new Color(0.72f, 0.48f, 0.06f);
    [SerializeField] private Color lateColor = new Color(0.76f, 0.23f, 0.13f);
    [Tooltip("남은 시간이 이만큼이면 붉어진다(초)")]
    [SerializeField, Min(0f)] private float lateSeconds = 20f;                // TODO(임시)

    [Header("받은 돈")]
    [Tooltip("손님 머리에서 이만큼 위에서 떠오른다")]
    [SerializeField, Min(0f)] private float payAbove = 30f;                   // TODO(임시)
    [SerializeField, Min(0f)] private float payRise = 70f;                    // TODO(임시)
    [SerializeField, Min(0.01f)] private float paySeconds = 0.9f;             // TODO(임시)
    [Tooltip("저장을 읽다가 생긴 일을 알리는 시간(초)")]
    [SerializeField, Min(0f)] private float noticeSeconds = 8f;               // TODO(임시)

    private RectTransform box;
    private Text clock;
    private Text money;
    private Text notice;

    private void Awake()
    {
        box = TempUi.CreateImage(transform, "LunchHud", position, size + Vector2.one * edge * 2f, inkColor).rectTransform;
        TempUi.CreateImage(box, "Paper", Vector2.zero, size, paperColor);
        clock = NewText(box, "Clock", new Vector2(-size.x / 4f, 0f), new Vector2(size.x / 2f, size.y), 42, inkColor);
        money = NewText(box, "Money", new Vector2(size.x / 4f - 8f, 0f), new Vector2(size.x / 2f, size.y), 42, moneyColor);
        notice = NewText(transform, "Notice", new Vector2(0f, 500f), new Vector2(1500f, 60f), 32, paperColor);
        Rim(notice, inkColor);
    }

    private void Start() => run.Paid += OnPaid;

    private void OnDestroy()
    {
        if (run != null)
            run.Paid -= OnPaid;
        money.transform.DOKill();
        foreach (Transform child in transform)
            child.DOKill();
    }

    private void LateUpdate()
    {
        box.gameObject.SetActive(run.IsOpen);
        int seconds = Mathf.CeilToInt(run.SecondsLeft);
        clock.text = seconds > 0 ? $"{seconds / 60}:{seconds % 60:00}" : GameText.Get("shop.closed");
        clock.color = run.SecondsLeft <= lateSeconds ? lateColor : inkColor;
        money.text = run.Ledger.Earned.ToString("N0");
        bool showNotice = day.LoadNotice != "" && Time.timeSinceLevelLoad < noticeSeconds;
        notice.text = showNotice ? GameText.Get(day.LoadNotice) : "";
    }

    private void OnPaid(LunchGuest guest, int amount)
    {
        Text pay = NewText(transform, "Pay", Vector2.zero, new Vector2(400f, 90f), 66, moneyColor);
        pay.text = $"+{amount:N0}";
        Rim(pay, paperColor);
        RectTransform rect = pay.rectTransform;
        Vector2 at = view.WorldToScreenPoint(guests.HeadOf(guest));
        rect.position = at;
        rect.anchoredPosition += Vector2.up * payAbove;
        DOTween.Sequence().SetTarget(rect)
               .Append(rect.DOAnchorPosY(rect.anchoredPosition.y + payRise, paySeconds).SetEase(Ease.OutCubic))
               .Insert(paySeconds * 0.6f, pay.DOFade(0f, paySeconds * 0.4f))
               .OnComplete(() => Destroy(rect.gameObject));

        money.transform.DOKill(true);
        money.transform.DOPunchScale(Vector3.one * 0.25f, 0.25f, 1, 0f);
    }

    private Text NewText(Transform parent, string textName, Vector2 at, Vector2 area, int fontSize, Color color)
    {
        Text text = TempUi.CreateText(parent, textName, at, area, fontSize, TextAnchor.MiddleCenter);
        text.font = font;
        text.color = color;
        return text;
    }

    private static void Rim(Text text, Color color)
    {
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(4f, 4f);
    }
}
