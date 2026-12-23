using UnityEngine;
using UnityEngine.UI;

// 주문서 오른쪽의 약초 쪽지 (4라운드). 지금 넣은 약초와 다음에 먹을 이를 보여 준다. 조리대가 바뀌어도 그대로 있다.
// 경주 화면(TurtleRaceView)이 만들고 매 프레임 Show를 부른다. 보여 주기만 한다. 글자는 영어(itch.io).
// 누가 앞서는지는 적지 않는다: 플레이어가 경주장을 보고 약초를 고르는 것이 이 라운드의 놀이다. (구현 중 결정 2026-12-23)
// TODO(임시): HTML 시안 없이 만든 모양.
public class HerbCard
{
    private static readonly Color Paper = new Color(0.95f, 0.89f, 0.76f);
    private static readonly Color Ink = new Color(0.24f, 0.157f, 0.078f);
    private static readonly Color Faded = new Color(0.86f, 0.79f, 0.65f);
    private static readonly Color SleepyColor = new Color(0.45f, 0.4f, 0.82f);
    private static readonly Color ZippyColor = new Color(0.93f, 0.43f, 0.13f);
    private static readonly Vector2 Size = new Vector2(196f, 236f);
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
    private readonly Text eater;
    private readonly Row[] rows;

    public HerbCard(Transform parent, Vector2 position, Font font)
    {
        Image paper = TempUi.CreateImage(parent, "HerbCard", position, Size, Paper);
        card = paper.gameObject;
        eater = NewText(paper.transform, new Vector2(0f, 82f), 28, font);
        rows = new[]
        {
            NewRow(paper.transform, Herb.Sleepy, SleepyColor, TypingKeyLayout.Label(PlaytestRun.SleepyKey), 18f, font),
            NewRow(paper.transform, Herb.Zippy, ZippyColor, TypingKeyLayout.Label(PlaytestRun.ZippyKey), -66f, font)
        };
        Hide();
    }

    public void Hide() => card.SetActive(false);

    public void Show(Herb picked, bool witchAsleep)
    {
        card.SetActive(true);
        eater.text = witchAsleep ? "Feed: <b>Leader</b>" : "Feed: <b>Witch</b>";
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

    private static Row NewRow(Transform parent, Herb herb, Color color, string key, float y, Font font)
    {
        Image back = TempUi.CreateImage(parent, herb.ToString(), new Vector2(0f, y), new Vector2(Size.x - 20f, 74f), Faded);
        Text text = NewText(back.transform, Vector2.zero, 32, font);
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
