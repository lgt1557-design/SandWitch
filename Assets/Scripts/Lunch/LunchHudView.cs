using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 지금 시각과 가진 돈(오른쪽 위), 돈을 받을 때 손님 위로 떠오르는 "+92". 보여 주기만 한다. (시안 Docs/UI/정산_시안.html)
public class LunchHudView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;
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
    [Tooltip("이 시부터 시각이 붉어진다. 자정은 24. 새벽 3시(27)까지 안 자면 늦잠을 잔다")]
    [SerializeField, Range(6, 27)] private int lateHour = 24;                 // TODO(임시)
    [SerializeField, Min(1)] private int moneyFontSize = 28;                  // TODO(임시)

    [Header("받은 돈")]
    [Tooltip("손님 머리에서 이만큼 위에서 떠오른다")]
    [SerializeField, Min(0f)] private float payAbove = 30f;                   // TODO(임시)
    [SerializeField, Min(0f)] private float payRise = 70f;                    // TODO(임시)
    [SerializeField, Min(0.01f)] private float paySeconds = 0.9f;             // TODO(임시)
    [Tooltip("저장을 읽다가 생긴 일을 알리는 시간(초). 저장하지 못하는 동안에는 계속 알린다")]
    [SerializeField, Min(0f)] private float noticeSeconds = 8f;               // TODO(임시)

    private RectTransform box;
    private Text clock;
    private CoinText money;
    private Text notice;
    private Text reputation;   // TODO(임시): 게이지로 바꾼다

    private void Awake()
    {
        box = TempUi.CreateImage(transform, "LunchHud", position, size + Vector2.one * edge * 2f, inkColor).rectTransform;
        TempUi.CreateImage(box, "Paper", Vector2.zero, size, paperColor);
        clock = TempUi.CreateText(box, "Clock", new Vector2(-size.x / 4f, 0f), new Vector2(size.x / 2f, size.y), 42, TextAnchor.MiddleCenter, font, inkColor);
        money = CoinText.Create(box, "Money", new Vector2(size.x / 4f - 8f, 0f), new Vector2(size.x / 2f, size.y), moneyFontSize, 0.5f, font, moneyColor, art);
        reputation = TempUi.CreateText(box, "Reputation", new Vector2(-size.x / 2f - 170f, 0f), new Vector2(300f, size.y), 30, TextAnchor.MiddleRight, font, paperColor);
        Rim(reputation, inkColor);
        notice = TempUi.CreateText(transform, "Notice", new Vector2(0f, 500f), new Vector2(1500f, 60f), 32, TextAnchor.MiddleCenter, font, paperColor);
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
        box.gameObject.SetActive(run.IsWorking);
        int minute = day.MinuteOfDay;
        bool closing = run.IsOpen && !run.IsDoorOpen;   // 앉은 손님을 마저 받는 중
        clock.text = closing ? GameText.Get("shop.closed") : $"{minute / 60 % 24}:{minute % 60:00}";
        clock.color = closing || minute >= lateHour * 60 ? lateColor : inkColor;
        money.Show(day.Progress.Money);
        ShopStep next = run.Rules.NextStep(day.Progress.Reputation);
        reputation.text = next != null ? GameText.Get("shop.reputation", day.Progress.Reputation, next.Reputation) : GameText.Get("shop.reputation.full", day.Progress.Reputation);
        bool showNotice = day.LoadNotice != "" && (!day.CanSave || Time.timeSinceLevelLoad < noticeSeconds);
        notice.text = Time.time < day.OversleptAt + noticeSeconds ? GameText.Get("shop.overslept")
            : showNotice ? GameText.Get(day.LoadNotice) : "";
    }

    private void OnPaid(LunchGuest guest, int amount)
    {
        CoinText pay = CoinText.Create(transform, "Pay", Vector2.zero, new Vector2(400f, 90f), 66, 0.5f, font, moneyColor, art);
        pay.Show(amount, "+{0}");
        foreach (Text text in pay.GetComponentsInChildren<Text>())
            Rim(text, paperColor);
        var fade = pay.gameObject.AddComponent<CanvasGroup>();
        var rect = (RectTransform)pay.transform;
        Vector3 head = guests.HeadOf(guest);
        Rise(0f);
        DOTween.Sequence().SetTarget(rect).SetUpdate(UpdateType.Late)   // 카메라가 옮겨 간 다음에 자리를 잡는다
               .Append(DOTween.To(Rise, 0f, payRise, paySeconds).SetEase(Ease.OutCubic))
               .Insert(paySeconds * 0.6f, fade.DOFade(0f, paySeconds * 0.4f))
               .OnComplete(() => Destroy(rect.gameObject));

        money.transform.DOKill(true);
        money.transform.DOPunchScale(Vector3.one * 0.25f, 0.25f, 1, 0f);

        // 카메라가 움직이는 중에도 손님 위에 머문다
        void Rise(float up)
        {
            rect.position = (Vector2)view.WorldToScreenPoint(head);
            rect.anchoredPosition += Vector2.up * (payAbove + up);
        }
    }

    private static void Rim(Text text, Color color)
    {
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(4f, 4f);
    }
}
