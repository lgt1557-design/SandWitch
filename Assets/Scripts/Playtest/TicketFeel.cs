using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 주문서의 손맛: 맞으면 아이콘이 톡 튀고, 틀리면 종이가 흔들리고, 지우면 재료가 튀어나가고, 조리대를 빨리 끝낼수록 Enter가 세진다.
// (구현 중 결정 2026-12-28, 시안 Docs/UI/치는재미_시안.html: 틀림은 약하게, 잘 침은 세게)
// 눈이 머무는 주문서에서 바로 느끼게 한다. 보여 주고 들려주기만 하고 입력은 막거나 늦추지 않는다.
// 틀린 키와 지우기의 소리는 스킨 카드(CounterSkin)에 있다. 여기는 움직임과, 빠르기에 따라 달라지는 Enter의 소리만 맡는다.
[RequireComponent(typeof(TicketView))]
[DefaultExecutionOrder(10)]   // 주문서가 다시 그려진 뒤에 새 아이콘을 튀긴다
public class TicketFeel : MonoBehaviour
{
    [SerializeField] private MakingController controller;

    [Header("맞음: 넣은 아이콘이 톡 튄다")]
    [SerializeField, Min(1f)] private float popScale = 1.75f;       // TODO(임시)
    [SerializeField, Min(0f)] private float popHeight = 18f;        // TODO(임시)
    [SerializeField, Min(0.01f)] private float popSeconds = 0.2f;   // TODO(임시)

    [Header("틀림: 종이가 흔들리고 음악이 잠깐 눌린다")]
    [SerializeField, Min(0f)] private float shake = 5f;                       // TODO(임시)
    [SerializeField, Min(0.01f)] private float shakeSeconds = 0.16f;          // TODO(임시)
    [SerializeField] private Color wrongEdge = new Color(1f, 0.16f, 0.08f, 0.8f);
    [SerializeField, Min(0.01f)] private float wrongEdgeSeconds = 0.32f;      // TODO(임시)
    [SerializeField, Min(0f)] private float dipSeconds = 0.13f;               // TODO(임시)
    [Tooltip("눌린 동안 음악에서 이보다 높은 소리를 깎는다(Hz)")]
    [SerializeField, Min(100f)] private float dipHertz = 1400f;               // TODO(임시)
    [Tooltip("눌린 동안 음악의 크기(배)")]
    [SerializeField, Range(0f, 1f)] private float dipLoudness = 0.63f;        // TODO(임시)

    [Header("방패가 막음: 푸른빛이 퍼지고 종이는 흔들리지 않는다")]
    [SerializeField] private Color shieldEdge = new Color(0.3f, 0.72f, 1f, 1f);
    [SerializeField] private Color shieldBurst = new Color(0.45f, 0.82f, 1f, 0.95f);
    [SerializeField, Min(0.01f)] private float shieldEdgeSeconds = 0.55f;     // TODO(임시)
    [SerializeField] private AudioClip shieldSound;
    [SerializeField, Range(0f, 1f)] private float shieldVolume = 0.9f;        // TODO(임시)

    [Header("지움: 재료가 튀어나간다")]
    [SerializeField, Min(0f)] private float flingHeight = 60f;       // TODO(임시)
    [SerializeField, Min(0.01f)] private float flingSeconds = 0.52f; // TODO(임시)

    [Header("빨리 끝냄 (초당 키 수. Great 이상만)")]
    [SerializeField, Min(0.1f)] private float fastFrom = 3f;        // TODO(임시)
    [SerializeField, Min(0.1f)] private float veryFastFrom = 5f;    // TODO(임시)
    [Tooltip("Enter 소리의 크기(배): 보통, 빠름, 아주 빠름")]
    [SerializeField] private Vector3 enterLoudness = new Vector3(0.63f, 1.13f, 1.75f);   // TODO(임시)
    [Tooltip("Enter 소리의 높이(배)")]
    [SerializeField] private Vector3 enterPitch = new Vector3(0.94f, 1f, 1.07f);         // TODO(임시)
    [Tooltip("Great 글자가 커지는 배수")]
    [SerializeField] private Vector3 verdictScale = new Vector3(1.05f, 1.25f, 1.6f);     // TODO(임시)
    [Tooltip("아주 빠를 때 더해지는 소리")]
    [SerializeField] private AudioClip fastSound;
    [SerializeField, Range(0f, 1f)] private float fastVolume = 0.9f;                     // TODO(임시)
    [Tooltip("끝낸 주문서가 날아가는 곳: 보통, 빠름, 아주 빠름")]
    [SerializeField] private Vector2[] flyTo = { new Vector2(0f, 90f), new Vector2(135f, 330f), new Vector2(630f, 690f) };   // TODO(임시)
    [SerializeField] private Vector3 flyTilt = new Vector3(0f, -6f, -21f);               // TODO(임시)
    [SerializeField] private Vector3 flySeconds = new Vector3(0.16f, 0.22f, 0.3f);       // TODO(임시)
    [Tooltip("새 주문서가 이만큼 위에서 떨어져 걸린다")]
    [SerializeField] private Vector3 dropFrom = new Vector3(15f, 39f, 72f);              // TODO(임시)
    [SerializeField] private Vector3 dropSeconds = new Vector3(0.09f, 0.15f, 0.19f);     // TODO(임시)
    [Tooltip("아주 빠를 때 종이 뒤에서 퍼지는 빛")]
    [SerializeField] private Color burstColor = new Color(1f, 0.95f, 0.69f, 0.9f);

    private const float ShortestSeconds = 0.2f;   // 한 키짜리 주문이 끝없이 빠르게 재이지 않게
    private const float BurstSeconds = 0.32f;

    private TicketView ticket;
    private AudioSource source;
    private Outline edge;
    private WorkSession timed;     // 지금 재는 조리대
    private float firstKeyAt;
    private bool popNext;

    private void Awake()
    {
        ticket = GetComponent<TicketView>();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
    }

    private void Start()
    {
        edge = ticket.Paper.gameObject.AddComponent<Outline>();
        edge.effectDistance = new Vector2(4f, 4f);
        edge.enabled = false;
        controller.KeyJudged += OnKey;
        controller.IngredientUndone += Fling;
        controller.ZoneSubmitted += OnDone;
    }

    private void OnDestroy()
    {
        this.DOKill();
        if (controller == null)
            return;
        controller.KeyJudged -= OnKey;
        controller.IngredientUndone -= Fling;
        controller.ZoneSubmitted -= OnDone;
    }

    // 이 조리대를 얼마나 빨리 끝냈나: 0 보통, 1 빠름, 2 아주 빠름. 첫 키부터 Enter까지로 잰다(주문서를 읽은 시간은 뺀다).
    // 확정했다는 알림(ZoneSubmitted)을 받는 동안에만 물어볼 수 있다.
    public int PaceOf(ZoneWork work)
    {
        if (controller.LastGrade < TypingGrade.Great)
            return 0;
        float speed = work.PressedKeys / Mathf.Max(ShortestSeconds, Time.time - firstKeyAt);
        return speed >= veryFastFrom ? 2 : speed >= fastFrom ? 1 : 0;
    }

    public float VerdictScaleOf(ZoneWork work) => verdictScale[PaceOf(work)];

    private void OnKey(UnityEngine.InputSystem.Key key, KeyResult result)
    {
        WorkSession session = controller.CurrentStation.Session;
        if (session != null && session != timed)
        {
            timed = session;
            firstKeyAt = Time.time;
        }
        if (result == KeyResult.Right)
            popNext = true;
        else if (result == KeyResult.Blocked)
            Shielded();
        else
            Shake();
    }

    private void LateUpdate()
    {
        if (!popNext)
            return;
        popNext = false;
        if (ticket.LastIcon == null)
            return;
        // 칸은 그대로 두고 그 안의 그림만 튀긴다. 칸을 움직이면 줄이 흔들린다
        var picture = (RectTransform)ticket.LastIcon.GetChild(0);
        picture.localScale = Vector3.one * popScale;
        picture.anchoredPosition = new Vector2(0f, popHeight);
        picture.DOScale(1f, popSeconds).SetEase(Ease.OutBack).SetUpdate(true).SetLink(picture.gameObject);
        picture.DOAnchorPos(Vector2.zero, popSeconds).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(picture.gameObject);
    }

    private void Shake()
    {
        MoveBy(shakeSeconds, t => new Vector2(Mathf.Sin(t * Mathf.PI * 5f) * shake * (1f - t), 0f));
        LightEdge(wrongEdge, wrongEdgeSeconds);
        if (TypingMusic.Active != null)
            TypingMusic.Active.Dip(dipSeconds, dipHertz, dipLoudness);
    }

    private void Shielded()
    {
        LightEdge(shieldEdge, shieldEdgeSeconds);
        if (ticket.Paper.gameObject.activeInHierarchy)
            Burst(shieldBurst);
        if (shieldSound != null)
            source.PlayOneShot(shieldSound, shieldVolume);
    }

    private void LightEdge(Color color, float seconds)
    {
        edge.DOKill();
        edge.enabled = true;
        edge.effectColor = color;
        edge.DOFade(0f, seconds).SetUpdate(true).SetLink(edge.gameObject).OnComplete(() => edge.enabled = false);
    }

    // 종이를 제자리에서 잠깐 벗어나게 한다. path: 0~1 동안의 벗어난 거리. 끝나면 제자리
    private void MoveBy(float seconds, System.Func<float, Vector2> path)
    {
        this.DOKill();
        ticket.Nudge = path(0f);
        DOVirtual.Float(0f, 1f, seconds, t => ticket.Nudge = path(t)).SetEase(Ease.Linear).SetUpdate(true).SetTarget(this)
            .OnComplete(() => ticket.Nudge = Vector2.zero);
    }

    // 지운 재료의 그림을 베껴 튀어나가게 한다. 주문서는 아직 다시 그려지기 전이다.
    private void Fling()
    {
        if (ticket.LastIcon == null || !ticket.Paper.gameObject.activeInHierarchy)
            return;
        RectTransform piece = Copy(ticket.LastIcon);
        piece.SetAsLastSibling();
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector2 from = piece.anchoredPosition;
        float up = flingSeconds * 0.35f, down = flingSeconds - up;
        DOTween.Sequence().SetUpdate(true).SetLink(piece.gameObject)
            .Append(piece.DOAnchorPos(from + new Vector2(side * 0.6f, 1f) * flingHeight, up).SetEase(Ease.OutQuad))
            .Append(piece.DOAnchorPos(from + new Vector2(side * 1.3f, -2f) * flingHeight, down).SetEase(Ease.InQuad))
            .Join(piece.GetComponent<CanvasGroup>().DOFade(0f, down))
            .Insert(0f, piece.DOLocalRotate(new Vector3(0f, 0f, -side * 260f), flingSeconds, RotateMode.FastBeyond360))
            .OnComplete(() => Destroy(piece.gameObject));
    }

    private void OnDone(ZoneWork work)
    {
        popNext = false;
        int pace = PaceOf(work);
        if (controller.LastGrade >= TypingGrade.Great)
        {
            if (CounterSkins.Active != null)
                CounterSkins.Active.ShapeConfirm(enterLoudness[pace], enterPitch[pace]);
            if (pace == 2 && fastSound != null)
                source.PlayOneShot(fastSound, fastVolume);
        }
        if (!ticket.Paper.gameObject.activeInHierarchy)
            return;

        // 끝낸 주문서를 베껴 날려 보내고, 새 주문서는 위에서 떨어져 걸린다
        RectTransform old = Copy(ticket.Paper);
        old.SetSiblingIndex(ticket.Paper.GetSiblingIndex());
        float seconds = flySeconds[pace];
        old.DOAnchorPos(old.anchoredPosition + flyTo[pace], seconds).SetEase(Ease.InQuad).SetUpdate(true).SetLink(old.gameObject);
        old.DOLocalRotate(new Vector3(0f, 0f, old.localEulerAngles.z + flyTilt[pace]), seconds, RotateMode.FastBeyond360).SetEase(Ease.InQuad).SetUpdate(true).SetLink(old.gameObject);
        old.GetComponent<CanvasGroup>().DOFade(0f, seconds).SetEase(Ease.InQuad).SetUpdate(true).SetLink(old.gameObject)
            .OnComplete(() => Destroy(old.gameObject));

        float drop = dropFrom[pace];
        MoveBy(dropSeconds[pace], t => new Vector2(0f, t < 0.6f ? Mathf.Lerp(drop, -drop * 0.2f, t / 0.6f) : Mathf.Lerp(-drop * 0.2f, 0f, (t - 0.6f) / 0.4f)));
        if (pace == 2)
            Burst(burstColor);
    }

    // 종이 모양의 빛이 종이 뒤에서 커지며 사라진다.
    private void Burst(Color color)
    {
        Image paper = ticket.Paper.GetComponent<Image>();
        Image light = TempUi.CreateImage(ticket.transform, "Burst", Vector2.zero, ticket.Paper.rect.size * ticket.Paper.localScale.x, color);
        UiArt.Slice(light, paper.sprite);
        light.color = color;
        light.transform.SetPositionAndRotation(ticket.Paper.TransformPoint(ticket.Paper.rect.center), ticket.Paper.rotation);
        light.transform.SetAsFirstSibling();
        light.transform.DOScale(new Vector3(1.15f, 1.33f, 1f), BurstSeconds).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(light.gameObject);
        light.DOFade(0f, BurstSeconds).SetUpdate(true).SetLink(light.gameObject).OnComplete(() => Destroy(light.gameObject));
    }

    // 떠난 손님의 주문서처럼, 다음 것으로 바뀐 뒤에도 움직일 주문서
    public RectTransform CopyPaper() => Copy(ticket.Paper);

    // 지금 보이는 모습 그대로 베낀다.
    private RectTransform Copy(RectTransform original)
    {
        RectTransform copy = Instantiate(original, original.position, original.rotation, ticket.transform);
        copy.name = original.name + "Copy";
        copy.sizeDelta = original.rect.size;
        copy.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        LayoutRebuilder.ForceRebuildLayoutImmediate(copy);   // 줄과 아이콘의 자리는 베껴지지 않아 다시 잰다
        return copy;
    }
}
