using DG.Tweening;
using UnityEngine;

// 조리대 건너편의 손님: 올라와 서고, 주문서가 그 손님의 말풍선이 되고, 다 만들면 제 몫을 받고 간다. (시안 Docs/UI/손님주문_시안.html B)
// 보여 주기만 한다. 누가 왔는지는 PlaytestRun의 Guest에서 읽는다. 샌드위치를 나눠 던지는 일은 TurtleRaceView가 한다.
// 샌드위치는 Enter 뒤 한참 있다가 날아가므로, 다음 손님이 다르면 앞 손님은 옆으로 비켜서서 기다린다. 새 주문과 입력은 기다리지 않는다.
// 그림은 월드에 세운 납작한 판이라, 조리대와 날아가는 샌드위치가 앞을 가린다.
public class GuestView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private TicketView ticket;
    [Tooltip("주문하는 손님")]
    [SerializeField] private SpriteRenderer speaker;
    [Tooltip("비켜서서 제 몫을 기다리는 앞 손님")]
    [SerializeField] private SpriteRenderer waiter;
    [Tooltip("비켜서는 자리: 주문하는 자리에서 오른쪽으로 (이 물체 기준, m)")]
    [SerializeField] private float asideX = 1.15f;             // TODO(임시)
    [Tooltip("조리대 아래로 숨을 만큼의 깊이 (m)")]
    [SerializeField, Min(0f)] private float hideDepth = 1.6f;     // TODO(임시)
    [Tooltip("샌드위치를 받는 자리: 그림 한가운데에서 (그림의 크기 기준)")]
    [SerializeField] private Vector3 hands = new Vector3(0f, -2.5f, 0f);   // TODO(임시)
    [Tooltip("먹으며 끄덕이는 깊이 (m)")]
    [SerializeField, Min(0f)] private float nodDepth = 0.06f;         // TODO(임시)
    [SerializeField, Min(0.01f)] private float comeSeconds = 0.3f;    // TODO(임시)
    [SerializeField, Min(0.01f)] private float goSeconds = 0.22f;     // TODO(임시)
    [SerializeField, Min(0.01f)] private float asideSeconds = 0.35f;  // TODO(임시)
    [SerializeField, Min(0.01f)] private float eatSeconds = 0.45f;    // TODO(임시)

    private const float GiveUpSeconds = 4f;   // 샌드위치가 안 오면 그냥 간다

    private OrderGuest shown;     // 지금 서서 주문하는 손님
    private OrderGuest owed;      // 샌드위치를 아직 못 받은 손님
    private bool aside;           // owed가 비켜서 있다
    private float giveUpAt;
    private int served;

    public bool Expects => owed != null;   // 지금 날아가는 샌드위치의 한 몫을 받을 손님이 있다
    public Vector3 HandsPosition => (aside ? waiter : speaker).transform.TransformPoint(hands);

    private void Awake() => Clear();

    private void Update()
    {
        if (run.Endless == null || run.State != PlaytestState.Playing)
        {
            if (shown != null || owed != null)
                Clear();
            ticket.Speaks = false;
            served = 0;
            return;
        }
        if (run.Served != served)
        {
            served = run.Served;
            if (owed != null)
                Finish();   // 앞 손님이 아직 안 갔다
            owed = run.LastGuest;
            giveUpAt = Time.time + GiveUpSeconds;
        }
        if (owed != null && Time.time >= giveUpAt)
            Finish();
        OrderGuest next = run.Guest;
        bool between = next == null && (run.Choosing || run.Announcing);   // 다음 주문이 아직 없다. 같은 손님이 이어서 주문할 수도 있어 기다린다
        if (next != shown && !between)
            Change(next);
        ticket.Speaks = next != null;
    }

    private void Change(OrderGuest next)
    {
        bool waits = owed != null && owed == shown;
        if (waits)
            StepAside();
        shown = next;
        if (next == null)
        {
            if (waits)
                speaker.enabled = false;   // 비켜선 그림이 대신한다
            else
                Sink(speaker);
            return;
        }
        speaker.transform.DOKill();
        speaker.sprite = next.Art;
        speaker.enabled = true;
        speaker.transform.localPosition = Vector3.down * hideDepth;
        speaker.transform.DOLocalMove(Vector3.zero, comeSeconds).SetEase(Ease.OutCubic);
    }

    private void StepAside()
    {
        aside = true;
        waiter.transform.DOKill();
        waiter.sprite = shown.Art;
        waiter.enabled = true;
        waiter.transform.localPosition = Vector3.zero;
        waiter.transform.DOLocalMove(Vector3.right * asideX, asideSeconds).SetEase(Ease.OutQuad);
    }

    // 제 몫이 손에 닿았다: 끄덕이며 먹고, 비켜서 있었으면 내려간다.
    public void Eat()
    {
        if (owed == null)
            return;
        Transform body = (aside ? waiter : speaker).transform;
        body.DOKill(complete: true);
        giveUpAt = Time.time + eatSeconds;   // 다 먹으면 Update가 마무리한다
        // 아래로만 움직인다. 위로 뛰면 그림의 잘린 아랫단이 조리대 위로 보인다
        body.DOLocalMoveY(-nodDepth, eatSeconds / 4f).SetEase(Ease.InOutSine).SetLoops(4, LoopType.Yoyo);
    }

    private void Finish()
    {
        if (aside)
            Sink(waiter);
        owed = null;
        aside = false;
    }

    private void Sink(SpriteRenderer who)
    {
        who.transform.DOKill();
        who.transform.DOLocalMoveY(-hideDepth, goSeconds).SetEase(Ease.InQuad).OnComplete(() => who.enabled = false);
    }

    private void Clear()
    {
        shown = owed = null;
        aside = false;
        foreach (SpriteRenderer who in new[] { speaker, waiter })
        {
            who.transform.DOKill();
            who.enabled = false;
        }
    }

    private void OnDestroy()
    {
        speaker.transform.DOKill();
        waiter.transform.DOKill();
    }
}
