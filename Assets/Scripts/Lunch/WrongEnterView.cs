using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 틀린 채 Enter를 쳤을 때: 주문서 뒤에서 붉은 빛이 퍼지고, 주문서 오른쪽에 무엇이 빠졌고 무엇을 더 넣었는지 적은 쪽지가 잠깐 붙는다. (사용자의 요청 2026-12-31)
// 쪽지의 재료는 하나씩 튀어나와 무엇이 틀렸는지 몸짓으로 보여 준다: 빠진 것은 흐린 그림이 깜빡이고, 더 넣은 것은 빨간 X가 찍히고, 순서나 Shift가 다른 것은 좌우로 흔들린다. (사용자의 요청 2027-01-01)
// 주문서는 Enter와 함께 바로 다음 것으로 바뀌므로, 다음 주문을 가리지 않게 옆에 붙인다. 입력은 막거나 늦추지 않는다. 보여 주고 들려주기만 한다.
// 가게(씬 Lunch)에만 있다. 숲과 성에는 없다.
public class WrongEnterView : MonoBehaviour
{
    [SerializeField] private MakingController controller;
    [SerializeField] private TicketView ticket;
    [SerializeField] private BinFoodLook look;   // 재료의 그림
    [SerializeField] private UiArt art;
    [SerializeField] private Font font;

    [Header("쪽지")]
    [Tooltip("주문서의 오른쪽 위 끝에서 쪽지의 왼쪽 위 끝까지. 위에는 평판 막대가 있다")]
    [SerializeField] private Vector2 offset = new Vector2(10f, -128f);        // TODO(임시)
    [SerializeField, Min(1f)] private float width = 272f;                     // TODO(임시)
    [SerializeField, Min(1f)] private float rowHeight = 50f;                  // TODO(임시)
    [SerializeField, Min(1f)] private float iconSize = 44f;                   // TODO(임시)
    [Tooltip("이보다 많이 틀렸으면 나머지는 줄인다")]
    [SerializeField, Min(1)] private int maxRows = 4;                         // TODO(임시)
    [SerializeField] private Color wrongColor = new Color(0.78f, 0.14f, 0.09f);
    [SerializeField] private Color titleColor = new Color(1f, 0.965f, 0.875f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);

    [Header("주문서 뒤의 붉은 빛")]
    [SerializeField] private Color burstColor = new Color(1f, 0.16f, 0.08f, 0.95f);
    [SerializeField] private Vector2 burstScale = new Vector2(1.16f, 1.3f);   // TODO(임시)
    [SerializeField, Min(0.01f)] private float burstSeconds = 0.45f;          // TODO(임시)

    [Header("시간(초)")]
    [SerializeField, Min(0.01f)] private float comeSeconds = 0.2f;            // TODO(임시)
    [SerializeField, Min(0f)] private float staySeconds = 2f;                 // TODO(임시)
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.25f;           // TODO(임시)
    [Tooltip("틀린 재료가 하나씩 나오는 사이")]
    [SerializeField, Min(0f)] private float rowGap = 0.14f;                   // TODO(임시)
    [SerializeField] private Color missingTint = new Color(0.55f, 0.55f, 0.55f, 0.35f);   // 아직 안 넣은 재료. 주문서와 비슷하게 흐리다

    [Header("소리")]
    [SerializeField] private AudioClip sound;   // 재료를 잘못 넣었을 때의 소리를 길게 늘인 것 (사용자 2027-01-01)
    [SerializeField, Range(0f, 1f)] private float volume = 1f;                // TODO(임시)
    [SerializeField, Range(0.5f, 1.5f)] private float pitch = 1f;
    [Tooltip("틀렸을 때 보통의 Enter 소리의 크기(배). 0이면 틀린 소리만 난다")]
    [SerializeField, Range(0f, 1f)] private float confirmLoudness = 0f;       // TODO(임시)

    private enum Kind { Missing, Extra, Swapped }   // 빠졌다, 더 넣었다, 순서나 Shift가 다르다

    private struct Mistake
    {
        public Kind Kind;
        public IngredientData Item;
        public string Text;
    }

    private const float TitleHeight = 48f, Margin = 14f, BottomMargin = 34f;   // 종이의 아래에는 찢긴 자리와 그늘이 있다

    private readonly Vector3[] corners = new Vector3[4];
    private AudioSource source;
    private WorkSession making;   // 지금 치는 조리대. 확정하고 나면 자리에서 사라지므로 미리 기억한다
    private RectTransform slip;   // 떠 있는 쪽지. 연달아 틀리면 새것으로 바꾼다

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
    }

    private void Start()
    {
        controller.KeyJudged += OnKey;
        controller.ZoneSubmitted += OnSubmitted;
    }

    private void OnDestroy()
    {
        if (controller == null)
            return;
        controller.KeyJudged -= OnKey;
        controller.ZoneSubmitted -= OnSubmitted;
    }

    private void OnKey(Key key, KeyResult result) => Remember();

    private void Remember()
    {
        if (controller.IsInZone && controller.CurrentStation.Session != null)
            making = controller.CurrentStation.Session;
    }

    private void LateUpdate()
    {
        Remember();
        if (slip != null && ticket.Paper.gameObject.activeInHierarchy)
            Follow();
    }

    private void OnSubmitted(ZoneWork work)
    {
        if (work.Verdict != TypingVerdict.Bad && work.Verdict != TypingVerdict.Miss)
            return;
        source.pitch = pitch;
        if (sound != null)
            source.PlayOneShot(sound, volume);
        if (CounterSkins.Active != null)
            CounterSkins.Active.ShapeConfirm(confirmLoudness, 1f);   // 바로 뒤에 나는 Enter 소리
        if (!ticket.Paper.gameObject.activeInHierarchy)
            return;
        Burst();
        // 아무 키도 안 누르고 같은 프레임에 넘어온 조리대라면 기억한 것이 앞의 것일 수 있다. 그때는 무엇이 틀렸는지는 적지 않는다
        bool isThis = making != null && making.IsSubmitted && making.Order.TotalRequired == work.RequiredKeys && making.Entries.Count == work.PressedKeys;
        Stick(isThis ? MistakesIn(making) : new List<Mistake>());
    }

    // 빠진 것과 더 넣은 것을 재료마다 모은다. 같은 재료가 양쪽에 다 있으면 재료가 아니라 순서나 Shift를 틀린 것이다
    private static List<Mistake> MistakesIn(WorkSession session)
    {
        var missing = new Dictionary<IngredientData, int>();
        var extra = new Dictionary<IngredientData, int>();
        for (int i = 0; i < session.Order.Lines.Count; i++)
            Count(missing, session.Order.Lines[i].Item, session.Order.Lines[i].Required - session.FilledAt(i));
        for (int i = 0; i < session.Entries.Count; i++)
            if (session.IsWrong(i))
                Count(extra, session.Entries[i].Item, 1);

        var found = new List<Mistake>();
        foreach (IngredientData item in missing.Keys.Union(extra.Keys))
        {
            missing.TryGetValue(item, out int less);
            extra.TryGetValue(item, out int more);
            int both = Mathf.Min(less, more);
            Add(Kind.Swapped, item, both, session.Order.InOrder ? "wrong.order" : "wrong.shift");
            Add(Kind.Missing, item, less - both, "wrong.missing");
            Add(Kind.Extra, item, more - both, "wrong.extra");
        }
        return found;

        void Add(Kind kind, IngredientData item, int count, string key)
        {
            if (count > 0)
                found.Add(new Mistake { Kind = kind, Item = item, Text = GameText.Get(key, count) });
        }
    }

    private static void Count(Dictionary<IngredientData, int> counts, ScriptableObject thing, int more)
    {
        if (more <= 0 || !(thing is IngredientData item))
            return;
        counts.TryGetValue(item, out int now);
        counts[item] = now + more;
    }

    private void Stick(List<Mistake> mistakes)
    {
        if (slip != null)
            Destroy(slip.gameObject);
        int rows = Mathf.Min(mistakes.Count, maxRows);
        bool more = mistakes.Count > rows;
        float height = Margin + TitleHeight + rows * rowHeight + (more ? rowHeight * 0.6f : 0f) + BottomMargin;

        Image paper = TempUi.CreateImage(ticket.transform, "WrongSlip", Vector2.zero, new Vector2(width, height), Color.white);
        UiArt.Slice(paper, art.TornPaper);
        slip = paper.rectTransform;
        slip.pivot = new Vector2(0f, 1f);
        var whole = slip.gameObject.AddComponent<CanvasGroup>();
        whole.blocksRaycasts = false;

        float y = height / 2f - Margin - TitleHeight / 2f;
        TempUi.CreateRounded(slip, "TitleBack", new Vector2(-3f, y), new Vector2(width - 34f, TitleHeight - 6f), 10f, wrongColor);
        NewText("Title", new Vector2(-3f, y), width - 44f, 29, TextAnchor.MiddleCenter, titleColor).text = GameText.Get("wrong.title");
        y -= TitleHeight / 2f + rowHeight / 2f;
        float showAt = comeSeconds;
        foreach (Mistake mistake in mistakes.Take(rows))
        {
            float left = -width / 2f + 20f;
            Image back = TempUi.CreateRounded(slip, "IconBack", new Vector2(left + iconSize / 2f, y), Vector2.one * (iconSize + 4f), 8f, Color.clear);
            BinFoodLook.Entry food = look.Find(mistake.Item);
            Image icon = UiArt.NewPicture(slip, "Icon", new Vector2(left + iconSize / 2f, y), Vector2.one * iconSize, food?.icon);
            icon.color = food != null ? food.tint : Color.white;
            icon.preserveAspect = true;
            icon.enabled = icon.sprite != null;
            float textWidth = width - iconSize - 52f;
            Text text = NewText("Text", new Vector2(left + iconSize + 8f + textWidth / 2f, y), textWidth, 27, TextAnchor.MiddleLeft, inkColor);
            text.text = mistake.Text;
            Act(mistake.Kind, icon, back, text, showAt);
            showAt += rowGap;
            y -= rowHeight;
        }
        if (more)
            NewText("More", new Vector2(0f, y + rowHeight * 0.2f), width - 44f, 22, TextAnchor.MiddleCenter, inkColor).text = GameText.Get("wrong.more", mistakes.Count - rows);

        Follow();
        slip.localScale = Vector3.one * 0.4f;
        slip.localRotation = Quaternion.Euler(0f, 0f, -9f);
        DOTween.Sequence().SetUpdate(true).SetLink(slip.gameObject)
            .Append(slip.DOScale(1f, comeSeconds).SetEase(Ease.OutBack))
            .Join(slip.DOLocalRotate(new Vector3(0f, 0f, -2f), comeSeconds).SetEase(Ease.OutBack))
            .AppendInterval(staySeconds + rows * rowGap)
            .Append(whole.DOFade(0f, fadeSeconds))
            .OnComplete(() => Destroy(paper.gameObject));
    }

    // 틀린 재료 하나가 튀어나와 무엇이 틀렸는지 몸짓으로 보여 준다
    private void Act(Kind kind, Image icon, Image back, Text text, float at)
    {
        Color full = icon.color, red = new Color(wrongColor.r, wrongColor.g, wrongColor.b, 0.3f);
        RectTransform picture = icon.rectTransform;
        picture.localScale = Vector3.zero;
        text.color = new Color(inkColor.r, inkColor.g, inkColor.b, 0f);
        Sequence show = DOTween.Sequence().SetUpdate(true).SetLink(slip.gameObject)
            .Insert(at, picture.DOScale(1f, 0.2f).SetEase(Ease.OutBack, 3f))
            .Insert(at, text.DOFade(1f, 0.12f))
            .Insert(at, back.DOColor(red, 0.08f));
        at += 0.2f;
        switch (kind)
        {
            case Kind.Missing:
                icon.color = missingTint;
                show.Insert(at, icon.DOColor(full, 0.16f).SetLoops(6, LoopType.Yoyo));
                break;
            case Kind.Extra:
                foreach (float tilt in new[] { 45f, -45f })
                {
                    Image bar = TempUi.CreateRounded(picture, "Cross", Vector2.zero, new Vector2(iconSize * 1.05f, 8f), 4f, new Color(wrongColor.r, wrongColor.g, wrongColor.b, 0f));
                    bar.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                    bar.transform.localScale = Vector3.one * 2f;
                    show.Insert(at, bar.DOFade(1f, 0.06f)).Insert(at, bar.transform.DOScale(1f, 0.14f).SetEase(Ease.InQuad));
                }
                show.Insert(at + 0.14f, picture.DOPunchScale(Vector3.one * -0.25f, 0.25f, 6));
                break;
            default:
                show.Insert(at, picture.DOPunchAnchorPos(new Vector2(9f, 0f), 0.7f, 8));
                break;
        }
    }

    // 다음 주문서가 더 넓으면 그만큼 밀려난다. 종이가 걸리며 위아래로 튀는 것은 따라가지 않는다
    private void Follow()
    {
        ticket.Paper.GetWorldCorners(corners);
        float right = ticket.transform.InverseTransformPoint(corners[2]).x - ticket.Nudge.x;
        float top = ticket.transform.InverseTransformPoint(corners[2]).y - ticket.Nudge.y;
        slip.localPosition = new Vector3(right + offset.x, top + offset.y, 0f);
    }

    // 종이 모양의 빛이 종이 뒤에서 커지며 사라진다. 뒤에 있어서 다음 주문의 글자를 가리지 않는다
    private void Burst()
    {
        Image light = TempUi.CreateImage(ticket.transform, "WrongBurst", Vector2.zero, ticket.Paper.rect.size, burstColor);
        UiArt.Slice(light, ticket.Paper.GetComponent<Image>().sprite);
        light.transform.SetPositionAndRotation(ticket.Paper.TransformPoint(ticket.Paper.rect.center), ticket.Paper.rotation);
        light.transform.SetAsFirstSibling();
        light.transform.DOScale(new Vector3(burstScale.x, burstScale.y, 1f), burstSeconds).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(light.gameObject);
        light.DOFade(0f, burstSeconds).SetEase(Ease.InQuad).SetUpdate(true).SetLink(light.gameObject).OnComplete(() => Destroy(light.gameObject));
    }

    private Text NewText(string textName, Vector2 at, float wide, int size, TextAnchor alignment, Color color)
    {
        Text text = TempUi.CreateText(slip, textName, at, new Vector2(wide, rowHeight), size, alignment, font, color);
        text.Shrink(16);
        return text;
    }
}
