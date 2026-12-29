using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// 조리대 건너편의 손님 줄. 맨 앞 손님의 말풍선이 주문서다. 보여 주기만 하고, 새 주문과 입력은 이 움직임을 기다리지 않는다.
// 다 만들면 그 손님은 옆으로 비켜서서 날아오는 샌드위치를 받아 먹고 내려가고, 뒤의 손님이 앞으로 온다.
// 그림은 월드에 세운 납작한 판이라, 조리대와 날아가는 샌드위치가 앞을 가린다.
public class LunchGuestsView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private TicketView ticket;
    [Tooltip("샌드위치를 보내는 야채 도마")]
    [SerializeField] private SandwichBoard board;
    [Tooltip("손님 하나의 본. 줄의 손님마다 하나씩 베껴 쓴다")]
    [SerializeField] private SpriteRenderer body;

    [Header("자리 (이 물체 기준, m. x는 화면 오른쪽, z는 방 안쪽)")]
    [Tooltip("앞에서부터 줄을 서는 자리. 뒤로 갈수록 낮춰야 그림의 아랫단이 조리대에 가린다")]
    [SerializeField] private Vector3[] spots = { new Vector3(0f, -0.1f, 0f), new Vector3(-0.95f, -0.3f, 0.5f), new Vector3(-1.95f, -0.5f, 1f) };   // TODO(임시)
    [Tooltip("다 만든 뒤 비켜서서 샌드위치를 받는 자리")]
    [SerializeField] private Vector3 aside = new Vector3(1.15f, -0.1f, 0f);    // TODO(임시)
    [Tooltip("그림의 키 (m)")]
    [SerializeField, Min(0.1f)] private float height = 1.5f;                // TODO(임시)
    [Tooltip("샌드위치를 받는 손의 높이: 그림 한가운데에서 (m)")]
    [SerializeField] private float handsY = -0.35f;                         // TODO(임시)
    [Tooltip("조리대 아래로 숨을 만큼의 깊이 (m)")]
    [SerializeField, Min(0f)] private float hideDepth = 1.6f;               // TODO(임시)

    [Header("급한 손님")]
    [Tooltip("인내심이 얼마 안 남은 손님이 붉어지고 좌우로 까딱이는 각도와 빠르기(1초에 몇 번)")]
    [SerializeField] private Color urgentTint = new Color(1f, 0.87f, 0.83f);  // TODO(임시)
    [SerializeField, Min(0f)] private float fidgetAngle = 2f;                 // TODO(임시)
    [SerializeField, Min(0f)] private float fidgetsPerSecond = 3f;            // TODO(임시)
    [Tooltip("지쳐서 떠나는 손님이 고개를 젓는 각도")]
    [SerializeField, Min(0f)] private float refuseAngle = 7f;                 // TODO(임시)

    [Header("빠르기(초)")]
    [SerializeField, Min(0.01f)] private float comeSeconds = 0.3f;     // TODO(임시)
    [SerializeField, Min(0.01f)] private float stepSeconds = 0.3f;     // TODO(임시)
    [SerializeField, Min(0.01f)] private float eatSeconds = 0.45f;     // TODO(임시)
    [SerializeField, Min(0.01f)] private float goSeconds = 0.22f;      // TODO(임시)
    [SerializeField, Min(0.01f)] private float refuseSeconds = 0.4f;   // TODO(임시)
    [Tooltip("먹으며 끄덕이는 깊이 (m)")]
    [SerializeField, Min(0f)] private float nodDepth = 0.06f;          // TODO(임시)

    private class Shown
    {
        public Transform Body;
        public SpriteRenderer Look;
        public int Spot;
    }

    private readonly Dictionary<LunchGuest, Shown> inLine = new Dictionary<LunchGuest, Shown>();

    private void Start()
    {
        body.gameObject.SetActive(false);
        ticket.Speaks = true;
        run.Served += OnServed;
        run.GaveUp += OnGaveUp;
    }

    private void OnDestroy()
    {
        if (run != null)
        {
            run.Served -= OnServed;
            run.GaveUp -= OnGaveUp;
        }
        foreach (Transform child in transform)
            child.DOKill();
    }

    private void LateUpdate()
    {
        IReadOnlyList<LunchGuest> waiting = run.Guests.Waiting;
        for (int i = 0; i < waiting.Count; i++)
        {
            if (!inLine.TryGetValue(waiting[i], out Shown shown))
            {
                shown = Appear(waiting[i], i);
                inLine[waiting[i]] = shown;
            }
            else if (shown.Spot != i)
                shown.Body.DOLocalMove(SpotAt(i), stepSeconds).SetEase(Ease.OutQuad);
            shown.Spot = i;
            shown.Look.sortingOrder = -i;
            Fidget(shown, waiting[i].Patience < run.UrgentPatience);
        }
    }

    private Vector3 SpotAt(int index) => spots[Mathf.Min(index, spots.Length - 1)];

    private Shown Appear(LunchGuest guest, int spot)
    {
        SpriteRenderer look = Instantiate(body, transform);
        look.gameObject.SetActive(true);
        look.sprite = guest.Who.Art;
        look.transform.localScale = Vector3.one * (height / look.sprite.bounds.size.y);
        look.transform.localPosition = SpotAt(spot) + Vector3.down * hideDepth;
        look.transform.DOLocalMove(SpotAt(spot), comeSeconds).SetEase(Ease.OutCubic);
        return new Shown { Body = look.transform, Look = look };
    }

    private void Fidget(Shown shown, bool urgent)
    {
        shown.Look.color = urgent ? urgentTint : Color.white;
        float angle = urgent ? Mathf.Sin(Time.time * Mathf.PI * 2f * fidgetsPerSecond) * fidgetAngle : 0f;
        shown.Body.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    // 줄에서 빼서 따로 움직인다
    private Shown TakeOut(LunchGuest guest)
    {
        // 방금 온 손님이라 아직 그리지 않았으면 여기서 세운다
        Shown shown = inLine.TryGetValue(guest, out Shown found) ? found : Appear(guest, 0);
        inLine.Remove(guest);
        shown.Look.sortingOrder = 1;
        shown.Body.DOKill();
        return shown;
    }

    // 고개를 젓고 그 자리에서 내려간다
    private void OnGaveUp(LunchGuest guest)
    {
        Transform who = TakeOut(guest).Body;
        who.localRotation = Quaternion.identity;
        DOTween.Sequence().SetTarget(who)
               .Append(who.DOPunchRotation(Vector3.forward * refuseAngle, refuseSeconds, 6))
               .Append(who.DOLocalMoveY(who.localPosition.y - hideDepth, goSeconds).SetEase(Ease.InQuad))
               .OnComplete(() => Destroy(who.gameObject));
    }

    private void OnServed(LunchGuest guest)
    {
        Shown shown = TakeOut(guest);
        Fidget(shown, false);
        shown.Body.DOLocalMove(aside, stepSeconds).SetEase(Ease.OutQuad);
        board.SendTo = transform.TransformPoint(aside + Vector3.up * handsY);
        board.Delivered = _ => Eat(shown.Body);
    }

    // 끄덕이며 먹고 내려간다. 아래로만 움직인다: 위로 뛰면 그림의 아랫단이 조리대 위로 보인다
    private void Eat(Transform who)
    {
        if (who == null)
            return;   // 날아오는 동안 씬이 닫혔다
        who.DOKill(complete: true);
        DOTween.Sequence().SetTarget(who)
               .Append(who.DOLocalMoveY(aside.y - nodDepth, eatSeconds / 4f).SetEase(Ease.InOutSine).SetLoops(4, LoopType.Yoyo))
               .Append(who.DOLocalMoveY(aside.y - hideDepth, goSeconds).SetEase(Ease.InQuad))
               .OnComplete(() => Destroy(who.gameObject));
    }
}
