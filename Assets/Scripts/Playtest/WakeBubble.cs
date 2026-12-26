using UnityEngine;
using UnityEngine.UI;

// 자는 이의 머리 위에 뜨는 잠 방울 (4라운드). 깨기까지 남은 초를 보여 주고, 다 자면 터진다. (시안 A: Docs/UI/깨기전카운트다운_시안.html)
// 경주 화면(TurtleRaceView)이 마녀, 토끼, 거북이마다 하나씩 만들고 매 프레임 Show를 부른다. 보여 주기만 한다.
public class WakeBubble
{
    private static readonly Color Ink = new Color(0.11f, 0.075f, 0.055f);
    private static readonly Color Skin = new Color(0.953f, 0.941f, 1f);
    private static readonly Color Number = new Color(0.847f, 0.29f, 0.231f);
    private const float Line = 3f;            // 펜 선의 굵기
    private const float BeatSeconds = 0.35f;  // 숫자가 바뀔 때 커졌다가 돌아오는 시간
    private const float BeatSize = 0.22f;
    private const float PopSeconds = 0.25f;
    private const float RipeSeconds = 0.25f;  // 이만큼 남았다가 깨면 다 잔 것이다. 더 남았는데 깨면(각성제, 라운드 끝) 터지지 않고 사라진다
    private const int Drops = 6;
    private const float Follow = 12f;         // 자는 이를 따라가는 빠르기. 뒤척여도 숫자가 떨리지 않게 천천히 따라간다
    private static readonly Vector2 TailEnd = new Vector2(0.78f, -1.3f);   // 꼬리 끝 방울의 자리 (반지름 = 1)
    private const float TailEndSize = 0.16f;

    private readonly RectTransform root;
    private readonly RectTransform ball;
    private readonly RectTransform tail;
    private readonly RectTransform[] drops = new RectTransform[Drops];
    private readonly CanvasGroup look;
    private readonly Text number;
    private readonly float radius;
    private int shown;        // 지금 보이는 숫자. 0이면 안 보인다
    private float left;
    private float beatAt;
    private float poppedAt = float.MinValue;

    public WakeBubble(Transform parent, string name, Font font, float radius)
    {
        this.radius = radius;
        root = NewPart(parent, name);
        for (int i = 0; i < Drops; i++)
            drops[i] = Dot(root, Vector2.zero, radius * 0.18f);
        ball = NewPart(root, "Ball");
        look = ball.gameObject.AddComponent<CanvasGroup>();
        tail = NewPart(ball, "Tail");
        Dot(tail, TailEnd * radius, radius * TailEndSize);
        Dot(tail, new Vector2(0.5f, -1.02f) * radius, radius * 0.24f);
        Dot(ball, Vector2.zero, radius);
        Image shine = TempUi.CreateImage(ball, "Shine", new Vector2(-0.5f, 0.55f) * radius, new Vector2(0.4f, 0.22f) * radius, Color.white);
        shine.sprite = TempUi.Circle;
        shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 42f);
        number = TempUi.CreateText(ball, "Number", new Vector2(0f, radius * 0.04f), Vector2.one * radius * 2f, Mathf.RoundToInt(radius * 1.25f), TextAnchor.MiddleCenter);
        if (font != null)
            number.font = font;
        number.color = Number;
        Hide();
    }

    // 꼬리 끝이 이 자리에 닿는 방울 한가운데의 자리. side: 방울이 뜨는 쪽 (왼쪽 -1, 오른쪽 1)
    public Vector2 Above(Vector2 head, float side) => head + new Vector2(side * TailEnd.x, TailEndSize - TailEnd.y) * radius;

    public void Hide()
    {
        shown = 0;
        poppedAt = float.MinValue;
        root.gameObject.SetActive(false);
    }

    // at: 방울 한가운데의 자리. owner: 자는 이의 자리, 꼬리가 이쪽을 향한다. sleepLeft: 깨기까지 남은 시간(초). counting: 이제 셀 때인가
    public void Show(Vector2 at, Vector2 owner, float sleepLeft, bool counting)
    {
        if (counting)
        {
            root.anchoredPosition = shown == 0 ? at : Vector2.Lerp(root.anchoredPosition, at, 1f - Mathf.Exp(-Follow * Time.deltaTime));
            tail.localScale = new Vector3(owner.x < at.x ? -1f : 1f, 1f, 1f);
            left = sleepLeft;
            Count(Mathf.CeilToInt(sleepLeft));
            return;
        }
        if (shown > 0)
        {
            bool ripe = left <= RipeSeconds;
            Hide();
            if (!ripe)
                return;
            poppedAt = Time.time;
            root.gameObject.SetActive(true);
        }
        if (root.gameObject.activeSelf)
            Pop((Time.time - poppedAt) / PopSeconds);
    }

    private void Count(int seconds)
    {
        if (seconds != shown)
        {
            shown = seconds;
            beatAt = Time.time;
            number.text = seconds.ToString();
            root.gameObject.SetActive(true);
            look.alpha = 1f;
            foreach (RectTransform drop in drops)
                drop.gameObject.SetActive(false);
        }
        float beat = 1f - Mathf.Clamp01((Time.time - beatAt) / BeatSeconds);
        ball.localScale = Vector3.one * (1f + BeatSize * beat * beat);
    }

    // 방울이 부풀며 사라지고 물방울이 사방으로 튄다
    private void Pop(float share)
    {
        if (share >= 1f)
        {
            Hide();
            return;
        }
        look.alpha = 1f - Mathf.Clamp01(share * 2f);
        ball.localScale = Vector3.one * (1f + 0.35f * share);
        for (int i = 0; i < Drops; i++)
        {
            float angle = (i + 0.5f) / Drops * Mathf.PI * 2f;
            drops[i].gameObject.SetActive(true);
            drops[i].anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * Mathf.Lerp(0.8f, 1.7f, share));
            drops[i].localScale = Vector3.one * (1f - share);
        }
    }

    // 펜 선을 두른 동그라미
    private static RectTransform Dot(Transform parent, Vector2 at, float radius)
    {
        Image line = TempUi.CreateImage(parent, "Dot", at, Vector2.one * (radius + Line) * 2f, Ink);
        line.sprite = TempUi.Circle;
        TempUi.CreateImage(line.transform, "Skin", Vector2.zero, Vector2.one * radius * 2f, Skin).sprite = TempUi.Circle;
        return line.rectTransform;
    }

    private static RectTransform NewPart(Transform parent, string name)
    {
        var part = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        part.SetParent(parent, false);
        return part;
    }
}
