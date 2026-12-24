using UnityEngine;
using UnityEngine.UI;

// 주문서 바로 오른쪽에 나란히 걸린 약초 쪽지 (4라운드). 켜 둔 약초와 지금 완성하면 먹을 이(Witch, Hare, Turtle)를 보여 준다. 조리대가 바뀌어도 그대로 있다.
// 경주 화면(TurtleRaceView)이 만들고 매 프레임 Show를 부른다. 보여 주기만 한다. 글자는 영어(itch.io).
// 어느 약초가 맞는지는 적지 않는다: 그것을 고르는 것이 이 라운드의 놀이다.
// 모양은 시안 C (Docs/UI/UI통일_게이지_시안.html).
public class HerbCard
{
    private static readonly Color Ink = new Color(0.24f, 0.157f, 0.078f);
    private static readonly Color Faded = new Color(0.86f, 0.79f, 0.65f);
    private static readonly Color SleepyColor = new Color(0.45f, 0.4f, 0.82f);
    private static readonly Color ZippyColor = new Color(0.93f, 0.43f, 0.13f);
    private static readonly Vector2 Size = new Vector2(208f, 256f);
    private const float GuideLeft = 250f;   // 첫 주문 전의 안내에서 걸리는 자리: 가장 좁은 주문서의 오른쪽, 화면 위 끝에서 GuideDrop 아래
    private const float GuideDrop = 16f;
    private const float PopSeconds = 0.2f;

    // 약초 하나: 키와 이름이 적힌 띠. 고르면 색이 차고 커진다.
    private class Row
    {
        public Herb Herb;
        public Color Color;
        public Image Back;
        public Text Text;
        public float Since = 99f;   // 고르거나 뺀 뒤 지난 시간(초)
        public bool Picked;
    }

    private readonly GameObject card;
    private readonly RectTransform rect;
    private readonly GameObject clip;
    private readonly Vector3[] corners = new Vector3[4];
    private int placedOrder = -1;
    private float left;
    private readonly Text eater;
    private readonly Row[] rows;

    public HerbCard(Transform parent, Font font, UiArt art)
    {
        Image paper = UiArt.NewPicture(parent, "HerbCard", Vector2.zero, Size, art.TornPaper);
        paper.type = Image.Type.Sliced;
        card = paper.gameObject;
        rect = paper.rectTransform;
        rect.pivot = new Vector2(0f, 1f);
        clip = art.NewClip(rect, new Vector2(0f, Size.y / 2f - 9f)).gameObject;
        eater = NewText(paper.transform, new Vector2(-2f, 74f), 28, font);
        rows = new[]
        {
            NewRow(paper.transform, Herb.Sleepy, SleepyColor, TypingKeyLayout.Label(PlaytestRun.SleepyKey), 12f, font, art),
            NewRow(paper.transform, Herb.Zippy, ZippyColor, TypingKeyLayout.Label(PlaytestRun.ZippyKey), -66f, font, art)
        };
        Hide();
    }

    public RectTransform CardRect => rect;
    public RectTransform RowOf(Herb herb) => (RectTransform)rows[herb == Herb.Sleepy ? 0 : 1].Back.transform;

    public void Hide()
    {
        card.SetActive(false);
        placedOrder = -1;   // 다시 시작하면 주문 번호가 1로 돌아간다. 지난 판의 자리를 이어받지 않게
    }

    // 주문서 오른쪽 끝에 붙인다. 주문서는 주문마다, 조리대마다 폭이 다르다.
    // 한 주문 안에서는 가장 넓었던 자리에 머문다: 타이핑하는 동안 쪽지가 왔다 갔다 하지 않게.
    // 주문서가 넓어 화면 끝에 닿으면 주문서 아래로 내린다.
    public void PlaceBeside(RectTransform ticket, int order, float gap)
    {
        if (!card.activeSelf)
            return;
        if (!ticket.gameObject.activeInHierarchy)
        {
            rect.localPosition = new Vector2(GuideLeft, ((RectTransform)rect.parent).rect.yMax - GuideDrop);   // 첫 주문 전의 약초 안내
            clip.SetActive(true);
            return;
        }
        Rect paper = InParent(ticket);
        float beside = paper.xMax + gap;
        left = order == placedOrder ? Mathf.Max(left, beside) : beside;
        placedOrder = order;

        float x = left;
        float y = paper.yMax;
        float edge = ((RectTransform)rect.parent).rect.xMax - gap;
        bool onRope = x + Size.x <= edge;
        if (!onRope)
        {
            x = edge - Size.x;
            y = paper.yMin - gap;
        }
        clip.SetActive(onRope);   // 밧줄에서 내려오면 집게는 없다
        rect.localPosition = new Vector3(x, y, 0f);
    }

    // 살짝 기운 종이도 다 들어가는 네모 (쪽지의 부모 기준)
    private Rect InParent(RectTransform target)
    {
        target.GetWorldCorners(corners);
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        foreach (Vector3 corner in corners)
        {
            Vector2 point = rect.parent.InverseTransformPoint(corner);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    public void Show(Herb picked, string eaterName)
    {
        card.SetActive(true);
        eater.text = $"Feed: <b>{eaterName}</b>";
        foreach (Row row in rows)
        {
            bool on = row.Herb == picked;
            row.Since = on == row.Picked ? row.Since + Time.deltaTime : 0f;
            row.Picked = on;
            row.Back.color = on ? row.Color : Faded;
            row.Text.color = on ? Color.white : Ink;
            float pop = on ? Mathf.Lerp(1.25f, 1.06f, row.Since / PopSeconds) : 1f;
            row.Back.transform.localScale = Vector3.one * pop;
        }
    }

    private static Row NewRow(Transform parent, Herb herb, Color color, string key, float y, Font font, UiArt art)
    {
        Image back = TempUi.CreateImage(parent, herb.ToString(), new Vector2(-1f, y), new Vector2(Size.x - 26f, 80f), Faded);
        UiArt.Slice(back, art.Button);
        Text text = NewText(back.transform, new Vector2(-2f, 4f), 32, font);
        text.text = $"<size=44>{key}</size>  {herb}";
        return new Row { Herb = herb, Color = color, Back = back, Text = text };
    }

    private static Text NewText(Transform parent, Vector2 position, int size, Font font)
    {
        Text text = TempUi.CreateText(parent, "Text", position, new Vector2(Size.x, 70f), size, TextAnchor.MiddleCenter);
        if (font != null)
            text.font = font;
        text.color = Ink;
        text.supportRichText = true;
        return text;
    }
}
