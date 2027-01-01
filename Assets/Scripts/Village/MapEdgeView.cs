using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 맵 끝의 농담: 마을의 끝에서 밖으로 계속 걸으면 주인공 머리 위에 "여기는 갈 수 없어..." 말풍선이 뜬다. 보여 주기만 하고 걷기를 막지 않는다. (Docs/공모전_스토리.md 2장)
// 막는 것은 마을의 보이지 않는 벽이고 여기는 그 벽을 읽기만 한다. 한 번 말하면 끝에서 떨어졌다 다시 와야 또 말한다.
// 대사는 번역표의 story.edge. 아래에 있다. 줄을 더하면 차례로 쓰고, 하나도 없으면 아무 말도 하지 않는다.
[RequireComponent(typeof(RectTransform))]
public class MapEdgeView : MonoBehaviour
{
    [SerializeField] private VillageTrip trip;
    [SerializeField] private PlayerMover player;
    [Tooltip("맵의 끝인 벽들. 건물 앞의 벽은 넣지 않는다")]
    [SerializeField] private Collider[] edges = new Collider[0];
    [SerializeField] private Font font;

    [Header("언제")]
    [Tooltip("벽에 이만큼 가까우면 끝이다(m)")]
    [SerializeField, Min(0.1f)] private float reach = 0.8f;          // TODO(임시)
    [Tooltip("끝에서 밖으로 이만큼 걸으면 말한다(초)")]
    [SerializeField, Min(0f)] private float pushSeconds = 0.25f;     // TODO(임시)
    [Tooltip("말풍선이 떠 있는 시간(초)과, 글자마다 더하는 시간(초)")]
    [SerializeField, Min(0f)] private float staySeconds = 1.5f;      // TODO(임시)
    [SerializeField, Min(0f)] private float letterSeconds = 0.06f;   // TODO(임시)

    [Header("모양")]
    [Tooltip("주인공의 발에서 말풍선의 꼬리까지(m)")]
    [SerializeField, Min(0f)] private float headHeight = 2.5f;       // TODO(임시)
    [SerializeField, Min(1)] private int fontSize = 32;              // TODO(임시)
    [SerializeField] private Vector2 padding = new Vector2(34f, 20f);   // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 4f;               // TODO(임시)
    [SerializeField, Min(0f)] private float corner = 30f;            // TODO(임시)
    [Tooltip("꼬리의 높이와, 화면 가장자리에서 띄우는 거리")]
    [SerializeField, Min(0f)] private float tail = 34f;              // TODO(임시)
    [SerializeField, Min(0f)] private float screenEdge = 20f;        // TODO(임시)
    [SerializeField, Min(0.01f)] private float popSeconds = 0.18f;   // TODO(임시)
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.2f;   // TODO(임시)
    [SerializeField] private Color paperColor = new Color(1f, 0.965f, 0.875f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);

    private const string Lines = "story.edge.";
    private static readonly float[] DotSizes = { 18f, 12f };   // 말풍선에서 머리 쪽으로 차례로

    private RectTransform root, body, paper;
    private CanvasGroup group;
    private Text text;
    private float pushed;      // 끝에서 밖으로 걸은 시간(초)
    private bool told;         // 이번에 끝에 와서 이미 말했다
    private int next;          // 다음에 할 줄
    private float bornAt, until;

    private void Awake()
    {
        root = (RectTransform)new GameObject("EdgeJoke", typeof(RectTransform), typeof(CanvasGroup)).transform;
        root.SetParent(transform, false);
        group = root.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        float y = tail;
        foreach (float round in DotSizes)
        {
            y -= round / 2f + 1f;
            Image dot = UiArt.NewPicture(root, "Tail", new Vector2(0f, y), Vector2.one * round, TempUi.Circle);
            dot.color = inkColor;
            UiArt.NewPicture(dot.transform, "Inside", Vector2.zero, Vector2.one * Mathf.Max(0f, round - edge * 2f), TempUi.Circle).color = paperColor;
            y -= round / 2f;
        }
        Vector2 size = Vector2.one * corner * 2f;
        Image back = TempUi.CreateRounded(root, "Bubble", Vector2.zero, size, corner, inkColor);
        body = back.rectTransform;
        paper = TempUi.CreateRounded(body, "Paper", Vector2.zero, size, corner - edge, paperColor).rectTransform;
        text = TempUi.CreateText(body, "Text", Vector2.zero, size, fontSize, TextAnchor.MiddleCenter, font, inkColor);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        root.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!trip.IsOut)
            until = 0f;   // 가게로 돌아가면 하던 말도 사라진다
        Listen();
        Show();
    }

    private void Listen()
    {
        bool atEdge = trip.IsOut && edges.Any(IsNear);
        if (!atEdge)
            told = false;
        pushed = atEdge && player.IsWalking && edges.Any(IsPushing) ? pushed + Time.deltaTime : 0f;
        if (told || pushed < pushSeconds)
            return;
        told = true;
        List<string> lines = GameText.KeysUnder(Lines).ToList();
        if (lines.Count > 0)
            Say(GameText.Get(lines[next++ % lines.Count]));
    }

    private bool IsNear(Collider wall) => wall != null && Way(wall).magnitude <= reach;
    private bool IsPushing(Collider wall) => IsNear(wall) && Vector3.Dot(player.transform.forward, Way(wall).normalized) > 0.5f;

    // 주인공에서 벽의 가장 가까운 곳까지. 높이는 뺀다
    private Vector3 Way(Collider wall)
    {
        Vector3 from = player.transform.position;
        from.y = wall.bounds.center.y;
        return wall.ClosestPoint(from) - from;
    }

    private void Say(string line)
    {
        text.text = line;
        body.sizeDelta = new Vector2(text.preferredWidth, text.preferredHeight) + padding * 2f;
        paper.sizeDelta = body.sizeDelta - Vector2.one * edge * 2f;
        bornAt = Time.time;
        until = Time.time + staySeconds + letterSeconds * line.Length;
    }

    private void Show()
    {
        float left = until - Time.time;
        root.gameObject.SetActive(left > 0f);
        if (left <= 0f)
            return;
        float scale = transform.lossyScale.y;
        Vector2 head = trip.View.WorldToScreenPoint(player.transform.position + Vector3.up * headHeight);
        float side = (screenEdge + corner) * scale;
        head.x = Mathf.Clamp(head.x, side, Screen.width - side);   // 꼬리가 말풍선의 둥근 모서리 밖으로 나가지 않게
        root.position = head;
        float room = Mathf.Max(0f, (Screen.width / scale - body.sizeDelta.x) / 2f - screenEdge), center = (head.x - Screen.width / 2f) / scale;
        body.anchoredPosition = new Vector2(Mathf.Clamp(center, -room, room) - center, tail + body.sizeDelta.y / 2f);   // 화면 옆으로 나가지 않는다. 꼬리는 머리 쪽에 남는다
        float come = Mathf.Clamp01((Time.time - bornAt) / popSeconds);
        root.localScale = Vector3.one * (Mathf.Lerp(0.6f, 1f, come) + 0.12f * Mathf.Sin(come * Mathf.PI));
        group.alpha = Mathf.Min(come, Mathf.Clamp01(left / fadeSeconds));
    }
}
