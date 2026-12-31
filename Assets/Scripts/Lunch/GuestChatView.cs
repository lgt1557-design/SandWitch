using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// 매장에 앉은 손님의 일상 대화: 가끔 머리 위에 짧은 말풍선이 뜬다. 한 번에 한 대화만 하고, 함께 온 일행이면 주고받는다. 보여 주기만 한다. (사용자의 요청 2026-12-31)
// 주문 말풍선(GuestSignView)보다 작고 그 뒤에 그려진다. 급하거나 화난 손님, 받을 것이 다 만들어진 손님, 직원이 만들고 있는 손님은 그 표시가 떠 있으므로 말하지 않는다.
// 조리대에 서 있을 때는 덜 하고, 가운데의 조리대와 주문서에 가려지는 손님은 말하지 않는다.
// 대사는 번역표에 있다: chat.wait.(기다리며) chat.eat.(먹으며) chat.pair.번호.차례(둘이 주고받기). 줄을 더하면 저절로 쓰고, 하나도 없으면 아무 말도 하지 않는다.
public class GuestChatView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private LunchGuestsView guests;
    [SerializeField] private Camera view;
    [Tooltip("가운데의 조리대와 주문서")]
    [SerializeField] private CounterPanel panel;
    [SerializeField] private Font font;

    [Header("얼마나 자주")]
    [Tooltip("한 대화가 끝나고 다음 대화까지(초). 이 사이에서 고른다")]
    [SerializeField] private Vector2 gapSeconds = new Vector2(5f, 11f);       // TODO(임시)
    [Tooltip("조리대에 서 있는 동안 기다리는 시간이 흐르는 빠르기(배). 작을수록 덜 말한다")]
    [SerializeField, Range(0f, 1f)] private float atCounterRate = 0.4f;       // TODO(임시)
    [Tooltip("일행이 있을 때 혼잣말 대신 주고받을 확률")]
    [SerializeField, Range(0f, 1f)] private float pairChance = 0.65f;         // TODO(임시)
    [Tooltip("말풍선이 떠 있는 시간(초)과, 글자마다 더하는 시간(초)")]
    [SerializeField, Min(0f)] private float staySeconds = 1.5f;               // TODO(임시)
    [SerializeField, Min(0f)] private float letterSeconds = 0.07f;            // TODO(임시)
    [Tooltip("앞사람의 말풍선이 이만큼 지났을 때 대답한다 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float answerAt = 0.75f;           // TODO(임시)

    [Header("모양")]
    [SerializeField, Min(1)] private int fontSize = 23;                       // TODO(임시)
    [SerializeField, Min(1f)] private float height = 42f;                     // TODO(임시)
    [SerializeField, Min(0f)] private float padding = 18f;                    // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 3f;                        // TODO(임시)
    [Tooltip("머리에서 말풍선의 아래 끝까지")]
    [SerializeField, Min(0f)] private float above = 24f;                      // TODO(임시)
    [Tooltip("등을 보이고 앉은 손님의 말풍선은 옆에 둔다. 머리에서 말풍선의 왼쪽 끝까지")]
    [SerializeField] private Vector2 acrossAt = new Vector2(66f, -60f);       // TODO(임시)
    [SerializeField, Min(0f)] private float screenEdge = 14f;                 // TODO(임시)
    [SerializeField, Min(0.01f)] private float popSeconds = 0.18f;            // TODO(임시)
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.2f;            // TODO(임시)
    [SerializeField] private Color paperColor = new Color(1f, 0.965f, 0.875f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);

    private const string WaitLines = "chat.wait.", EatLines = "chat.eat.", PairLines = "chat.pair.";
    private static readonly float[] DotSizes = { 13f, 9f };   // 말풍선에서 손님 쪽으로 차례로

    private class Bubble
    {
        public RectTransform Root, Body, Paper;
        public RectTransform[] Dots;
        public CanvasGroup Group;
        public Text Text;
        public LunchGuestsView.Walker Who;   // 비었으면 쓰지 않는 중
        public float BornAt, Until;
        public float Width;
    }

    private readonly Bubble[] bubbles = new Bubble[2];   // 말하는 사람마다 하나
    private readonly Dictionary<string, List<string>> unsaid = new Dictionary<string, List<string>>();   // 다 말하기 전에는 같은 말을 다시 하지 않는다
    private readonly List<string> lines = new List<string>();   // 지금 대화의 줄들
    private readonly LunchGuestsView.Walker[] speakers = new LunchGuestsView.Walker[2];
    private readonly List<Rect> covers = new List<Rect>();
    private int said;          // 그 가운데 이미 한 줄의 수
    private float nextLineAt;
    private float wait;        // 다음 대화까지 남은 시간(초)

    private void Awake()
    {
        for (int i = 0; i < bubbles.Length; i++)
            bubbles[i] = NewBubble();
        wait = Random.Range(gapSeconds.x, gapSeconds.y);
    }

    private void LateUpdate()
    {
        covers.Clear();
        if (panel != null)
            panel.FindCovers(covers);
        bool open = run.IsOpen && view.enabled;   // 마을에 나가 있으면 가게가 보이지 않는다
        if (!open)
            lines.Clear();
        foreach (Bubble bubble in bubbles)
            Show(bubble, open);
        if (!open)
            return;
        if (lines.Count > 0)
            GoOn();
        else if ((wait -= Time.deltaTime * (run.AtCounter ? atCounterRate : 1f)) <= 0f)
            Begin();
    }

    // ---------- 무엇을 말하나 ----------

    private void Begin()
    {
        wait = 1f;   // 말할 사람이 없으면 조금 뒤에 다시 본다
        List<LunchGuestsView.Walker> free = guests.Walkers.Where(IsFree).ToList();
        if (free.Count == 0)
            return;
        LunchGuestsView.Walker first = free[Random.Range(0, free.Count)];
        LunchGuestsView.Walker mate = free.Find(each => each != first && each.Guest.Table == first.Guest.Table);
        if (mate != null && Random.value < pairChance && Pick(PairLines, PartOf) is string pair)
            lines.AddRange(GameText.KeysUnder(pair));
        else if (Pick(first.Guest.IsServed ? EatLines : WaitLines, key => key) is string alone)
            lines.Add(alone);
        speakers[0] = first;
        speakers[1] = mate;
        said = 0;
        nextLineAt = Time.time;
    }

    private void GoOn()
    {
        if (Time.time < nextLineAt)
            return;
        LunchGuestsView.Walker who = said < lines.Count ? speakers[said % 2] : null;
        if (who == null || !IsFree(who))   // 다 했거나, 그 사이에 급해지거나 일어났다
        {
            lines.Clear();
            wait = Random.Range(gapSeconds.x, gapSeconds.y);
            return;
        }
        float stay = Say(who, GameText.Get(lines[said]));
        said++;
        nextLineAt = Time.time + stay * (said < lines.Count ? answerAt : 1f);
    }

    // chat.pair.03.a → chat.pair.03.
    private static string PartOf(string key) => key.Substring(0, key.LastIndexOf('.') + 1);

    // 아직 안 한 말 가운데 하나. 번역표에 그런 줄이 없으면 null
    private string Pick(string prefix, Func<string, string> partOf)
    {
        if (!unsaid.TryGetValue(prefix, out List<string> left))
            unsaid[prefix] = left = new List<string>();
        if (left.Count == 0)
            left.AddRange(GameText.KeysUnder(prefix).Select(partOf).Distinct());
        if (left.Count == 0)
            return null;
        int at = Random.Range(0, left.Count);
        string picked = left[at];
        left.RemoveAt(at);
        return picked;
    }

    // ---------- 누가 말하나 ----------

    private bool IsFree(LunchGuestsView.Walker walker) => IsCalm(walker) && Head(walker) is Vector2 head && HasRoom(walker, head);

    // 앉아 있고 머리 위에 다른 표시가 없다
    private bool IsCalm(LunchGuestsView.Walker walker)
    {
        LunchGuest guest = walker.Guest;
        if (!walker.IsSitting || guest.IsTakeout)
            return false;
        return guest.IsServed || !guest.IsMade && guest.Maker != OrderMaker.Staff && guest.Patience >= run.UrgentPatience;
    }

    // 머리의 자리(픽셀). 화면 밖이면 null
    private Vector2? Head(LunchGuestsView.Walker walker)
    {
        Vector3 at = view.WorldToScreenPoint(walker.Head);
        return at.z > 0f && at.x > 0f && at.x < Screen.width && at.y > 0f && at.y < Screen.height ? at : (Vector2?)null;
    }

    private bool HasRoom(LunchGuestsView.Walker walker, Vector2 head)
    {
        float scale = transform.lossyScale.y;
        Vector2 middle = head + MiddleOf(walker, height * 3f) * scale;
        Vector2 size = new Vector2(height * 3f, height) * scale;
        var box = new Rect(middle - size / 2f, size);
        return !covers.Any(cover => cover.Overlaps(box));
    }

    // 머리에서 말풍선의 가운데까지
    private Vector2 MiddleOf(LunchGuestsView.Walker walker, float width) =>
        walker.Guest.IsAcross ? acrossAt + Vector2.right * (width / 2f) : Vector2.up * (above + height / 2f);

    // ---------- 그리기 ----------

    // 말풍선을 띄우고, 떠 있을 시간(초)을 돌려준다
    private float Say(LunchGuestsView.Walker who, string text)
    {
        Bubble bubble = Array.Find(bubbles, each => each.Who == who) ?? Array.Find(bubbles, each => each.Who == null) ?? bubbles.OrderBy(each => each.Until).First();
        float stay = staySeconds + letterSeconds * text.Length;
        bubble.Who = who;
        bubble.BornAt = Time.time;
        bubble.Until = Time.time + stay;
        bubble.Text.text = text;
        bubble.Width = Mathf.Max(height * 1.4f, bubble.Text.preferredWidth + padding * 2f);
        bubble.Body.sizeDelta = new Vector2(bubble.Width, height);
        bubble.Paper.sizeDelta = bubble.Body.sizeDelta - Vector2.one * edge * 2f;
        return stay;
    }

    private void Show(Bubble bubble, bool open)
    {
        Vector2? head = open && bubble.Who != null && guests.Walkers.Contains(bubble.Who) ? Head(bubble.Who) : null;
        float left = bubble.Until - Time.time;
        bool shown = head != null && left > 0f && IsCalm(bubble.Who) && HasRoom(bubble.Who, head.Value);
        bubble.Root.gameObject.SetActive(shown);
        if (!shown)
        {
            bubble.Who = null;
            return;
        }

        float scale = transform.lossyScale.y;
        bubble.Root.position = head.Value;
        Vector2 middle = MiddleOf(bubble.Who, bubble.Width);
        float room = Mathf.Max(0f, (Screen.width / scale - bubble.Width) / 2f - screenEdge), center = (head.Value.x - Screen.width / 2f) / scale;
        middle.x = Mathf.Clamp(center + middle.x, -room, room) - center;   // 화면 옆으로 나가지 않는다
        bubble.Body.anchoredPosition = middle;
        bool across = bubble.Who.Guest.IsAcross;
        float at = across ? acrossAt.x : above;
        for (int i = 0; i < bubble.Dots.Length; i++)
        {
            at -= DotSizes[i] / 2f + 1f;
            bubble.Dots[i].anchoredPosition = across ? new Vector2(at, acrossAt.y) : new Vector2(0f, at);
            at -= DotSizes[i] / 2f;
        }
        float come = Mathf.Clamp01((Time.time - bubble.BornAt) / popSeconds);
        bubble.Root.localScale = Vector3.one * (Mathf.Lerp(0.6f, 1f, come) + 0.12f * Mathf.Sin(come * Mathf.PI));
        bubble.Group.alpha = Mathf.Min(come, Mathf.Clamp01(left / fadeSeconds));
    }

    private Bubble NewBubble()
    {
        var root = (RectTransform)new GameObject("Chat", typeof(RectTransform), typeof(CanvasGroup)).transform;
        root.SetParent(transform, false);
        Image body = TempUi.CreateRounded(root, "Bubble", Vector2.zero, Vector2.one * height, height / 2f, inkColor);
        Image paper = TempUi.CreateRounded(body.transform, "Paper", Vector2.zero, Vector2.one * height, height / 2f - edge, paperColor);
        Text text = TempUi.CreateText(body.transform, "Text", Vector2.zero, new Vector2(0f, height), fontSize, TextAnchor.MiddleCenter, font, inkColor);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        var group = root.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        root.gameObject.SetActive(false);
        return new Bubble { Root = root, Body = body.rectTransform, Paper = paper.rectTransform, Dots = DotSizes.Select(NewDot).ToArray(), Group = group, Text = text };

        RectTransform NewDot(float round)
        {
            Image dot = UiArt.NewPicture(root, "Tail", Vector2.zero, Vector2.one * round, TempUi.Circle);
            dot.color = inkColor;
            UiArt.NewPicture(dot.transform, "Inside", Vector2.zero, Vector2.one * Mathf.Max(0f, round - edge * 2f), TempUi.Circle).color = paperColor;
            return dot.rectTransform;
        }
    }
}
