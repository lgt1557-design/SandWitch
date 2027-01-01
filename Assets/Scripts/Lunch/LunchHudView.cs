using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 지금 시각과 가진 돈을 적은 종이(오른쪽 위. 아래쪽에는 ReputationView의 평판 막대가 놓인다), 돈을 받을 때 손님 위로 떠오르는 "+92", 시급이 나갈 때 직원 위로 떠오르는 "-21". 보여 주기만 한다. (시안 Docs/UI/가게화면_새단장_시안.html 3번)
public class LunchHudView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;
    [SerializeField] private LunchGuestsView guests;
    [SerializeField] private Camera view;
    [Tooltip("떠오르는 돈이 놓이는 층. 주문서와 조리대보다 뒤라서 그 위로 비치지 않는다 (손님 표시와 같은 GuestSigns)")]
    [SerializeField] private RectTransform payLayer;

    [Header("모양 (화면 가운데가 0)")]
    [Tooltip("종이의 자리와 크기. 할 일 쪽지(TodoNoteView)와 너비가 같다")]
    [SerializeField] private Vector2 cardAt = new Vector2(733f, 434f);        // TODO(임시)
    [SerializeField] private Vector2 cardSize = new Vector2(394f, 164f);      // TODO(임시)
    [Tooltip("시각과 돈이 놓이는 높이. 종이의 가운데가 0")]
    [SerializeField] private float lineAt = 34f;                              // TODO(임시)
    [SerializeField] private Color paperColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color moneyColor = new Color(0.72f, 0.48f, 0.06f);
    [SerializeField] private Color lateColor = new Color(0.76f, 0.23f, 0.13f);
    [Tooltip("이 시부터 시각이 붉어진다. 자정은 24. 새벽 3시(27)까지 안 자면 늦잠을 잔다")]
    [SerializeField, Range(6, 27)] private int lateHour = 24;                 // TODO(임시)
    [SerializeField, Min(1)] private int moneyFontSize = 28;                  // TODO(임시)

    [Header("받은 돈과 나간 시급")]
    [Tooltip("직원의 발에서 머리까지(m)")]
    [SerializeField, Min(0f)] private float staffHeight = 1.6f;               // TODO(임시)
    [Tooltip("여러 직원의 시급은 이만큼씩 늦게 차례로 떠오른다(초). 직원이 붙어 서 있어도 숫자가 겹치지 않게")]
    [SerializeField, Min(0f)] private float wageGap = 0.4f;                   // TODO(임시)
    [Tooltip("머리에서 이만큼 위에서 떠오른다")]
    [SerializeField, Min(0f)] private float payAbove = 30f;                   // TODO(임시)
    [SerializeField, Min(0f)] private float payRise = 70f;                    // TODO(임시)
    [SerializeField, Min(0.01f)] private float paySeconds = 0.9f;             // TODO(임시)
    [Tooltip("저장을 읽다가 생긴 일을 알리는 시간(초). 저장하지 못하는 동안에는 계속 알린다")]
    [SerializeField, Min(0f)] private float noticeSeconds = 8f;               // TODO(임시)

    private RectTransform box;
    private Text clock;
    private CoinText money;
    private Text notice;
    private float nextWageAt;   // 다음 직원의 시급이 떠오를 수 있는 때

    private void Awake()
    {
        Image board = art.NewBackedCard(transform, "LunchHud", cardAt, cardSize, out _);
        UiArt.HangBoard(board, 60f);
        box = board.rectTransform;
        float left = -cardSize.x / 2f + 26f, clockWidth = 126f, moneyWidth = cardSize.x - clockWidth - 70f;   // 종이의 그늘이 오른쪽에 있다
        clock = TempUi.CreateText(box, "Clock", new Vector2(left + clockWidth / 2f, lineAt), new Vector2(clockWidth, 60f), 44, TextAnchor.MiddleLeft, font, inkColor);
        clock.Shrink(20);
        money = CoinText.Create(box, "Money", new Vector2(left + clockWidth + 8f + moneyWidth / 2f, lineAt), new Vector2(moneyWidth, 60f), moneyFontSize, 1f, font, moneyColor, art);
        notice = TempUi.CreateText(transform, "Notice", new Vector2(0f, 500f), new Vector2(1500f, 60f), 32, TextAnchor.MiddleCenter, font, paperColor);
        Rim(notice, inkColor);
    }

    private void Start()
    {
        run.Paid += OnPaid;
        day.WagePaid += OnWagePaid;
    }

    private void OnDestroy()
    {
        if (run != null)
            run.Paid -= OnPaid;
        if (day != null)
            day.WagePaid -= OnWagePaid;
        money.transform.DOKill();
    }

    private void LateUpdate()
    {
        box.gameObject.SetActive(run.IsWorking);
        int minute = day.MinuteOfDay;
        bool closing = run.IsOpen && !run.IsDoorOpen;   // 앉은 손님을 마저 받는 중
        clock.text = closing ? GameText.Get("shop.closed") : $"{minute / 60 % 24}:{minute % 60:00}";
        clock.color = closing || minute >= lateHour * 60 ? lateColor : inkColor;
        money.Show(day.Progress.Money);
        bool showNotice = day.LoadNotice != "" && (!day.CanSave || Time.timeSinceLevelLoad < noticeSeconds);
        notice.text = Time.time < day.MissedCastleAt + noticeSeconds ? GameText.Get("castle.missed")
            : Time.time < day.OversleptAt + noticeSeconds ? GameText.Get("shop.overslept")
            : showNotice ? GameText.Get(day.LoadNotice) : "";
    }

    private void OnPaid(LunchGuest guest, int amount) => Float(guests.HeadOf(guest), amount, "+{0}", moneyColor);

    private void OnWagePaid(ShopWorker worker, int amount)
    {
        float at = Mathf.Max(Time.time, nextWageAt);
        nextWageAt = at + wageGap;
        DOVirtual.DelayedCall(at - Time.time, Show, false).SetLink(gameObject);

        void Show()
        {
            if (day.FeetOf(worker) is Vector3 feet)
                Float(feet + Vector3.up * staffHeight, amount, "-{0}", lateColor);
        }
    }

    // 머리 위로 돈이 떠오르고, 오른쪽 위의 돈이 튄다
    private void Float(Vector3 head, int amount, string format, Color color)
    {
        CoinText pay = CoinText.Create(payLayer, "Pay", Vector2.zero, new Vector2(400f, 90f), 66, 0.5f, font, color, art);
        pay.Show(amount, format);
        foreach (Text text in pay.GetComponentsInChildren<Text>())
            Rim(text, paperColor);
        var fade = pay.gameObject.AddComponent<CanvasGroup>();
        var rect = (RectTransform)pay.transform;
        Rise(0f);
        DOTween.Sequence().SetTarget(rect).SetLink(rect.gameObject).SetUpdate(UpdateType.Late)   // 카메라가 옮겨 간 다음에 자리를 잡는다
               .Append(DOTween.To(Rise, 0f, payRise, paySeconds).SetEase(Ease.OutCubic))
               .Insert(paySeconds * 0.6f, fade.DOFade(0f, paySeconds * 0.4f))
               .OnComplete(() => Destroy(rect.gameObject));

        money.transform.DOKill(true);
        money.transform.DOPunchScale(Vector3.one * 0.25f, 0.25f, 1, 0f);

        // 카메라가 움직이는 중에도 그 자리에 머문다
        void Rise(float up)
        {
            rect.gameObject.SetActive(view.enabled);   // 마을에 나가 있으면 가게가 보이지 않는다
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
